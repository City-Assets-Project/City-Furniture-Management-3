# Team responsibilities — 26 views

Ownership is a starting point, not an implementation claim. Each member handles frontend, API and tests for their area.

## Person 1
- `login` — auth
- `my-profile` — auth
- `users-list` — users
- `create-user` — users
- `edit-user` — users
- `asset-types-management` — settings
- `districts-management` — settings

## Person 2
- `assets-list` — assets
- `assets-map` — assets
- `asset-details` — assets
- `create-asset` — assets
- `edit-asset` — assets
- `qr-labels` — assets
- `scan-result` — assets

## Person 3
- `qr-scanner` — inspections
- `new-inspection` — inspections
- `work-orders-list` — work-orders
- `work-order-details` — work-orders
- `create-work-order` — work-orders
- `my-work-orders` — work-orders

## Person 4
- `dashboard` — dashboard
- `notifications` — notifications
- `maintenance-reports` — reports
- `audit-logs` — extras
- `public-damage-report` — extras
- `citizen-reports-management` — extras

## Shared integration
- Person 1: JWT, user roles, shared auth guards and API permissions.
- Person 2: Asset lifecycle, map, QR generation and labels.
- Person 3: Inspection and work-order lifecycle; coordinate asset status changes with Person 2.
- Person 4: notifications, dashboard/report queries, optional audit log and public reports.
- Everyone: review PRs, tests, README and Swagger docs.
