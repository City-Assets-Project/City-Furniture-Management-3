#!/usr/bin/env python3
"""Person 3 API acceptance tests. Writes to a deliberately disposable, freshly seeded DB.
Requires Python 3.10+ and a running CityAssets API. No external Python packages.
Do not run against shared/production data. Read docs/PERSON3_HANDOFF.md first.
"""
import argparse
import base64
import concurrent.futures
import datetime as dt
import json
import urllib.error
import urllib.request
import uuid

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--base-url', default='http://localhost:5050')
parser.add_argument('--disposable-db', action='store_true', help='Confirm API points at a private disposable seeded database')
args = parser.parse_args()
if not args.disposable_db:
    parser.error('Confirm the API uses a private disposable database with --disposable-db. Tests create records.')
BASE = args.base_url.rstrip('/')
passed = 0


def call(method, path, token=None, body=None, expected=200, content_type=None):
    global passed
    headers = {'Accept': 'application/json'}
    if token:
        headers['Authorization'] = 'Bearer ' + token
    data = None
    if isinstance(body, bytes):
        data = body
        headers['Content-Type'] = content_type or 'application/octet-stream'
    elif body is not None:
        data = json.dumps(body).encode()
        headers['Content-Type'] = 'application/json'
    request = urllib.request.Request(BASE + '/api' + path, data=data, headers=headers, method=method)
    try:
        with urllib.request.urlopen(request, timeout=30) as response:
            status, raw = response.status, response.read()
    except urllib.error.HTTPError as error:
        status, raw = error.code, error.read()
    try:
        value = json.loads(raw) if raw else None
    except ValueError:
        value = raw.decode(errors='replace')
    accepted = (expected,) if isinstance(expected, int) else tuple(expected)
    if status not in accepted:
        raise AssertionError(f'{method} {path}: expected {accepted}, got {status}: {value}')
    passed += 1
    print(f'PASS {status} {method} {path}', flush=True)
    return status, value


def login(email, password):
    return call('POST', '/auth/login', body={'email': email, 'password': password})[1]


def upload(token, raw, name='photo.png', expected=200):
    boundary = 'CityAssets' + uuid.uuid4().hex
    data = (f'--{boundary}\r\nContent-Disposition: form-data; name="file"; filename="{name}"\r\n'
            'Content-Type: image/png\r\n\r\n').encode() + raw + f'\r\n--{boundary}--\r\n'.encode()
    return call('POST', '/inspections/photos', token, data, expected, f'multipart/form-data; boundary={boundary}')[1]


def inspection(token, asset_id, photo=None, rating=2, expected=201):
    return call('POST', '/inspections', token, {'assetId': asset_id, 'conditionRating': rating,
                'notes': 'Person 3 acceptance test', 'photoUrl': photo}, expected)[1]


def new_order(token, iid, expected=201, priority='Urgent'):
    due = (dt.datetime.now(dt.timezone.utc) + dt.timedelta(days=7)).isoformat()
    return call('POST', '/work-orders', token, {'inspectionId': iid, 'title': 'Person 3 acceptance test',
                'description': 'Testing workflow on disposable database', 'priority': priority, 'dueDate': due}, expected)


def transition(token, oid, action, body=None, expected=200):
    return call('PATCH', f'/work-orders/{oid}/{action}', token, body, expected)[1]


def assert_asset(token, asset_id, state, rating=None):
    asset = call('GET', f'/inspections/assets/{asset_id}', token)[1]
    assert asset['status'] == state, asset
    if rating is not None:
        assert asset['conditionRating'] == rating, asset


# These are the ORIGINAL team seed accounts, not Learning database accounts.
admin = login('admin@cityassets.local', 'Admin@123')['token']
inspector = login('inspector1@cityassets.local', 'Inspector@123')['token']
inspector2 = login('inspector2@cityassets.local', 'Inspector@123')['token']
techs = [login(f'technician{i}@cityassets.local', 'Technician@123') for i in range(1, 4)]
tech_tokens = {item['user']['id']: item['token'] for item in techs}

call('GET', '/work-orders', expected=401)
call('GET', '/inspections/scan/NOT-000000', inspector, expected=404)
call('GET', '/inspections/eligible', techs[0]['token'], expected=403)

# Find a real Active asset in the starter's seeded range. Do not assume IDs from Learning.
asset = None
for asset_id in range(1, 101):
    status, item = call('GET', f'/inspections/assets/{asset_id}', inspector, expected=(200, 400, 404))
    if status == 200 and item['status'] == 'Active':
        asset = item
        break
assert asset, 'No active demo asset found; use a freshly seeded disposable database.'
asset_id = asset['id']
assert call('GET', '/inspections/scan/' + asset['code'], inspector)[1]['id'] == asset_id

# Real PNG bytes, not a fabricated URL.
png = base64.b64decode('iVBORw0KGgoAAAANSUhEUgAAAAwAAAAMCAIAAADZF8uwAAAAFklEQVR4nGOMqmhiIASYCKoYVTQAigBhigFsXJHrIQAAAABJRU5ErkJggg==')
upload(inspector, b'This is not a PNG', expected=400)
photo = upload(inspector, png)['photoUrl']
inspection(inspector, asset_id, expected=400)
inspection(inspector, asset_id, '/uploads/does-not-exist.png', expected=400)
inspection(techs[0]['token'], asset_id, photo, expected=403)
healthy = inspection(inspector, asset_id, rating=5)
new_order(inspector, healthy['id'], expected=400)
first = inspection(inspector, asset_id, photo)
assert first['canCreateWorkOrder'] is True
assert_asset(inspector, asset_id, 'Active', 2)
new_order(inspector2, first['id'], expected=404)

# Two requests for the same asset race. The partial index + transaction must admit exactly one.
second = inspection(inspector, asset_id, photo)
with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
    futures = [pool.submit(new_order, inspector, iid, (201, 409)) for iid in (first['id'], second['id'])]
    results = [future.result() for future in futures]
assert sorted(s for s, _ in results) == [201, 409], results
order = next(item for status, item in results if status == 201)
oid = order['id']
assert order['status'] == 'Open'
assert_asset(admin, asset_id, 'UnderMaintenance', 2)
new_order(inspector, order['inspectionId'], expected=409)
transition(admin, oid, 'start', expected=403)
transition(admin, oid, 'assign', {'technicianId': first['inspectorId']}, expected=400)

eligible = call('GET', f'/work-orders/{oid}/eligible-technicians', admin)[1]
selected = next((t for t in eligible if t['id'] in tech_tokens), None)
assert selected, 'Expected at least one seeded technician qualified for this type.'
owner_id = selected['id']
owner = tech_tokens[owner_id]
other = next(token for id_, token in tech_tokens.items() if id_ != owner_id)
assert transition(admin, oid, 'assign', {'technicianId': owner_id})['status'] == 'Assigned'
call('GET', f'/work-orders/{oid}', other, expected=404)
transition(other, oid, 'start', expected=404)
assert any(w['id'] == oid for w in call('GET', '/work-orders/my/map', owner)[1])
assert not any(w['id'] == oid for w in call('GET', '/work-orders/my/map', other)[1])
assert all(w['assignedToId'] == owner_id for w in call('GET', '/work-orders/my?pageSize=100', owner)[1]['items'])
assert transition(owner, oid, 'start')['status'] == 'InProgress'
transition(admin, oid, 'cancel', expected=400)
transition(owner, oid, 'complete', {'afterPhotoUrl': '/uploads/fake.png', 'actualCost': 25.5}, expected=400)
after = upload(owner, png)['photoUrl']
transition(owner, oid, 'complete', {'afterPhotoUrl': after}, expected=400)
transition(owner, oid, 'complete', {'afterPhotoUrl': after, 'actualCost': -1}, expected=400)
assert transition(owner, oid, 'complete', {'afterPhotoUrl': after, 'actualCost': 25.5})['status'] == 'Completed'
assert_asset(admin, asset_id, 'UnderMaintenance')
transition(owner, oid, 'verify', expected=403)
transition(inspector, oid, 'reopen', {'reason': ''}, expected=400)
reopened = transition(inspector, oid, 'reopen', {'reason': 'Repair requires another attempt'})
assert reopened['status'] == 'Assigned' and reopened['completedAt'] is None and reopened['actualCost'] is None
assert reopened['reopenReason'] == 'Repair requires another attempt'
assert transition(owner, oid, 'start')['status'] == 'InProgress'
assert transition(owner, oid, 'complete', {'afterPhotoUrl': after, 'actualCost': 30})['status'] == 'Completed'
assert transition(inspector, oid, 'verify')['status'] == 'Verified'
assert_asset(admin, asset_id, 'Active', 5)
transition(inspector, oid, 'reopen', {'reason': 'Final order must stay closed'}, expected=400)
assert not any(w['id'] == oid for w in call('GET', '/work-orders/my/map', owner)[1])
history = call('GET', f'/inspections/asset/{asset_id}', inspector)[1]
assert any(item['id'] == order['inspectionId'] and item['workOrderId'] == oid for item in history)
asset_orders = call('GET', f'/work-orders?assetId={asset_id}', admin)[1]['items']
assert any(item['id'] == oid for item in asset_orders) and all(item['assetId'] == asset_id for item in asset_orders)
completed = call('GET', '/work-orders/my?completedThisMonth=true', owner)[1]
assert any(item['id'] == oid for item in completed['items'])
assert call('GET', '/dashboard', owner)[1]['completedThisMonth'] == completed['totalCount']
lat, lng = order['latitude'], order['longitude']
area = f'minLat={lat - .01}&maxLat={lat + .01}&minLng={lng - .01}&maxLng={lng + .01}'
markers = call('GET', f'/assets/map?{area}&condition=good', inspector)[1]
assert any(item['id'] == asset_id and item['conditionRating'] == 5 for item in markers)

# The asset can enter a NEW lifecycle; cancellation must not pretend it was repaired.
third = inspection(inspector, asset_id, photo)
_, cancelled = new_order(inspector, third['id'], priority='Medium')
assert transition(admin, cancelled['id'], 'cancel')['status'] == 'Cancelled'
assert_asset(admin, asset_id, 'Active', 2)
transition(admin, cancelled['id'], 'assign', {'technicianId': owner_id}, expected=400)

for w in call('GET', '/work-orders?overdue=true&pageSize=100', admin)[1]['items']:
    assert w['isOverdue'] and w['status'] in ('Open', 'Assigned', 'InProgress')
assert call('GET', '/work-orders?status=Verified&pageSize=100', admin)[1]['totalCount'] >= 1
call('GET', f'/inspections/asset/{asset_id}', inspector)
print(f'\nPASS: {passed} HTTP response assertions and workflow invariants. Test data remains in the disposable database.')
