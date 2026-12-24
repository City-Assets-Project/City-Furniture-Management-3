#!/usr/bin/env python3
"""API acceptance tests for the admin pages: roles, dashboard, notifications, reports, audit log, citizen reports,
asset edit and retire. Creates records, so the API must point at a private, disposable, freshly seeded database.
Requires Python 3.10+ and a running API. No external packages.
"""
import argparse
import datetime as dt
import json
import urllib.error
import urllib.request

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--base-url', default='http://localhost:5050')
parser.add_argument('--disposable-db', action='store_true', help='Confirm the API points at a private disposable seeded database')
args = parser.parse_args()
if not args.disposable_db:
    parser.error('Confirm with --disposable-db. Tests create records.')
passed = 0


def call(method, path, token=None, body=None, expected=200):
    global passed
    headers = {'Content-Type': 'application/json'}
    if token:
        headers['Authorization'] = 'Bearer ' + token
    request = urllib.request.Request(args.base_url.rstrip('/') + '/api' + path, method=method, headers=headers,
                                     data=None if body is None else json.dumps(body).encode())
    try:
        with urllib.request.urlopen(request, timeout=30) as response:
            status, raw = response.status, response.read()
    except urllib.error.HTTPError as error:
        status, raw = error.code, error.read()
    assert status == expected, f'{method} {path}: expected {expected}, got {status}: {raw[:400]}'
    passed += 1
    try:
        return json.loads(raw) if raw else None
    except ValueError:
        return raw


def check(condition, message):
    global passed
    assert condition, message
    passed += 1


def login(email, password):
    return call('POST', '/auth/login', body={'email': email, 'password': password})['token']


admin = login('admin@cityassets.local', 'Admin@123')
inspector = login('inspector1@cityassets.local', 'Inspector@123')
technician = login('technician1@cityassets.local', 'Technician@123')
soon = (dt.datetime.now(dt.timezone.utc) + dt.timedelta(days=5)).isoformat()

# Permissions
for path in ('/reports/maintenance', '/reports/work-orders.csv', '/audit-logs', '/citizen-reports', '/users'):
    call('GET', path, expected=401)
    call('GET', path, inspector, expected=403)
    call('GET', path, technician, expected=403)
for path in ('/dashboard', '/notifications', '/notifications/unread-count'):
    call('GET', path, expected=401)

# Dashboard: numbers equal the lists they link to
home = call('GET', '/dashboard', admin)
check(home['totalAssets'] == call('GET', '/assets', admin)['totalCount'], 'total assets')
check(home['openOrders'] == call('GET', '/work-orders?openOnly=true', admin)['totalCount'], 'open orders')
check(home['overdueOrders'] == call('GET', '/work-orders?overdue=true', admin)['totalCount'], 'overdue orders')
check(home['newCitizenReports'] == call('GET', '/citizen-reports?status=New', admin)['totalCount'], 'new reports')
check(sum(home['conditions'].values()) == home['totalAssets'], 'conditions add up')
me = call('GET', '/auth/me', inspector)
district = call('GET', '/dashboard', inspector)
check(district['scope'] == me['districtName'] and district['newCitizenReports'] is None, 'inspector scope')
check(district['totalAssets'] == call('GET', f"/assets?districtId={me['districtId']}", inspector)['totalCount'], 'district assets')
check(district['openOrders'] == call('GET', f"/work-orders?openOnly=true&districtId={me['districtId']}", inspector)['totalCount'], 'district orders')
mine = call('GET', '/dashboard', technician)
check(mine['totalAssets'] is None and mine['openOrders'] == call('GET', '/work-orders/my?openOnly=true', technician)['totalCount'], 'technician scope')

# Notifications belong to one user
page = call('GET', '/notifications', technician)
if page['items']:
    first = page['items'][0]['id']
    call('PATCH', f'/notifications/{first}/read', admin, expected=404)
    call('PATCH', f'/notifications/{first}/read', technician, expected=204)
call('PATCH', '/notifications/read-all', technician, expected=204)
check(call('GET', '/notifications/unread-count', technician)['count'] == 0, 'unread count')

# Citizen reports
reports = call('GET', '/citizen-reports?status=New&pageSize=100', admin)['items']
check(all('ip' not in key.lower() for key in reports[0] if key != 'description'), 'IP address is not exposed')
active = [a for a in call('GET', '/assets?status=Active&pageSize=100', admin)['items']]
with_asset = next(r for r in reports if r['assetId'])
without = next(r for r in reports if not r['assetId'])
order = {'title': 'Repair from report', 'priority': 'Urgent', 'dueDate': soon}
call('POST', f"/citizen-reports/{without['id']}/convert", inspector, order, 403)
call('POST', f"/citizen-reports/{without['id']}/convert", admin, order, 400)
call('POST', f"/citizen-reports/{without['id']}/convert", admin, {**order, 'assetId': active[0]['id'], 'dueDate': '2020-01-01T00:00:00Z'}, 400)
call('POST', f"/citizen-reports/{without['id']}/convert", admin, {**order, 'assetId': 999999}, 400)
converted = call('POST', f"/citizen-reports/{without['id']}/convert", admin, {**order, 'assetId': active[0]['id']})
check(converted['status'] == 'Converted' and converted['workOrderId'], 'converted')
created = call('GET', f"/work-orders/{converted['workOrderId']}", admin)
check(created['assetStatus'] == 'UnderMaintenance' and created['status'] == 'Open' and created['priority'] == 'Urgent', 'work order')
check(call('GET', '/notifications?unreadOnly=true', admin)['items'][0]['link'] == f"/work-orders/{created['id']}", 'urgent notification')
call('POST', f"/citizen-reports/{without['id']}/convert", admin, {**order, 'assetId': active[1]['id']}, 400)
call('PATCH', f"/citizen-reports/{without['id']}/dismiss", admin, expected=400)
call('PATCH', f"/citizen-reports/{with_asset['id']}/dismiss", admin)
call('PATCH', '/citizen-reports/999999/dismiss', admin, expected=404)

# Asset edit and retire
asset = active[2]
edit = {key: asset[key] for key in ('assetTypeId', 'districtId', 'latitude', 'longitude', 'installDate', 'photoUrl')}
call('PUT', f"/assets/{asset['id']}", inspector, {**edit, 'street': 'X'}, 403)
check(call('PUT', f"/assets/{asset['id']}", admin, {**edit, 'street': 'Test street'})['street'] == 'Test street', 'edit')
call('POST', f"/assets/{active[0]['id']}/retire", admin, expected=400)
check(call('POST', f"/assets/{asset['id']}/retire", admin)['status'] == 'Removed', 'retire')
call('POST', f"/assets/{asset['id']}/retire", admin, expected=400)

# Audit log: successes only, with the person, record and details
log = call('GET', '/audit-logs?pageSize=100', admin)['items']
actions = [(e['action'], e['entityId']) for e in log]
check(actions.count(('AssetRetired', asset['id'])) == 1, 'retire is logged once, the refused one is not')
check(('CitizenReportConverted', without['id']) in actions and ('CitizenReportDismissed', with_asset['id']) in actions, 'reports are logged')
check(asset['code'] in next(e for e in log if e['action'] == 'AssetRetired')['details'], 'details')
name = 'Audit district ' + dt.datetime.now().strftime('%H%M%S')
new = call('POST', '/districts', admin, {'name': name}, 201)
call('DELETE', f"/districts/{new['id']}", admin, expected=204)
latest = call('GET', '/audit-logs?entityName=District', admin)['items']
check([e['action'] for e in latest[:2]] == ['DistrictDeleted', 'DistrictCreated'] and latest[0]['entityId'] == latest[1]['entityId'] == new['id'], 'district audit')
check(call('GET', '/audit-logs?search=%25', admin)['totalCount'] == 0, 'search text is literal')

# Reports
report = call('GET', '/reports/maintenance', admin)
for group in ('byStatus', 'byPriority', 'byDistrict', 'byAssetType', 'byMonth'):
    check(sum(row['orders'] for row in report[group]) == report['totalOrders'], group)
check(round(sum(row['cost'] for row in report['byDistrict']), 2) == round(report['totalCost'], 2), 'cost')
call('GET', '/reports/maintenance?from=2026-05-01&to=2026-01-01', admin, expected=400)
call('GET', '/reports/maintenance?from=0001-01-01&to=9999-12-31', admin)
call('GET', '/reports/maintenance?to=0001-01-01', admin)
csv = call('GET', '/reports/work-orders.csv', admin)
check(csv.startswith(b'\xef\xbb\xbfOrder,') and csv.count(b'\r\n') == report['totalOrders'] + 1, 'csv')
print(f'{passed} checks passed')
