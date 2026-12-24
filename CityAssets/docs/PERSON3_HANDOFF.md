# Person 3 — inspections and work orders (FR-15–21)

## Scope and provenance

- Original team archive: `City-Furniture-Management-3.zip` (exported `main`, recorded commit `5504015c8f40d0c8544864a9ce5d3e2f8c35d929`). The patch is against the supplied working-tree snapshot, not a fetched current remote branch.
- Responsibilities: `TEAM_TASKS.md`, `docs/REQUIREMENTS.md`, `docs/WORKFLOWS.md`, official `CityAssets_Final_Project_Brief.pdf` sections 2, 3.4–3.5, 5 and 6.
- Reference implementation: `CityAssets_Backend_Audited.zip` (Learning). Its inspection/work-order checks and event logic have been adapted to the team project's DTOs, entities, `RoleNames`, `ServiceResult`, claims extensions, `AppDbContext`, and seed data. The Learning projects and namespace have not been copied into this repository.
- The six assigned Angular screens are implemented. Their existing route names are retained. `work-orders/:id` is an alias for existing notification links; the temporary `maintenance-access` sign-in bridge is gone: the route now redirects to the real `login`.
- Existing Core entities, schema, seed data, migrations, BCrypt auth, user/settings services and other members' screens remain untouched. No migration is required by these changes. Shared startup, routes, npm dependencies, map styles, dev proxy and gitignore have narrowly scoped edits.

## Requirements and status

| ID | Implemented in this branch | Acceptance still required |
|---|---|---|
| FR-15 | QR camera and photo decoding with ZXing; code lookup; removed/unknown errors; inspection form; file upload and low-rating photo validation; asset-id/code entry from P2 | Camera and photo tests in browser; P2 deep-link/map integration |
| FR-16 | Inspection and asset rating/time saved in the same transaction | PostgreSQL verification |
| FR-17 | Create from eligible inspection, own inspection for Inspector, priority and future date; one non-final order per asset; partial unique index and serializable writes | Concurrent creation and validation tests |
| FR-18 | Eligible technician query and Admin assignment with active account and specialty verification | Seeded assignment test |
| FR-19 | Technician-scoped list, details, map with priority markers/clustering, start and completion with actual photo/cost | Browser map and ownership tests |
| FR-20 | Verify sets Active/rating 5; reopen requires reason and resets current repair-attempt fields; cancel allowed only before start | Both branches of completed-order workflow and final-state tests |
| FR-21 | Computed overdue indicator, list filter, map indicator | Dashboard integration is Person 4's responsibility |

All of these are implementation claims, not a claim that the new project has passed its full runtime test suite.

## Backend contracts

Base URL in development: `http://localhost:5050/api`. Every endpoint requires JWT. Roles and actor IDs come from authenticated claims, never a submitted actor ID. Technician ownership violations return 404 to avoid revealing somebody else's order; role authorization itself returns 403. Invalid transitions return 400; duplicate active work orders / serialization conflicts return 409. Status and priority use names rather than numeric enum values.

### Inspections

| Method and path | Who | Request / response |
|---|---|---|
| GET `/inspections/scan/{code}` | staff | Asset summary or 400 retired / 404 unknown |
| GET `/inspections/assets/{id}` | staff | Asset summary for opening the form from P2 |
| POST `/inspections/photos` | staff | multipart `file` (JPEG/PNG <= 5 MB); `{ photoUrl }` |
| POST `/inspections` | Admin, Inspector | `{ assetId, conditionRating, notes, photoUrl }`; 201 InspectionDto |
| GET `/inspections/{id}` | staff | InspectionDto including canCreateWorkOrder |
| GET `/inspections/asset/{assetId}` | staff | inspection history, newest first |
| GET `/inspections/eligible` | Admin, Inspector | eligible inspections (Inspector restricted to own) |

New photo URLs must refer to a stored maintenance upload. Existing seed SVG files remain readable as old demo history, not accepted as new photo uploads. The store uses bounded size, generated names, path validation and file signatures. This is not a full image decoder or malware scanner; uploads are public static files under the starter's current policy. Persistent storage, retention and access control beyond this policy should be coordinated if deployed outside the coursework setting.

### Work orders

| Method and path | Who | Body / behavior |
|---|---|---|
| GET `/work-orders` | staff | paged response; optional `assetId`, `search`, `status`, `priority`, `overdue`, `openOnly`, `page`, `pageSize`; Technician scoped to self |
| GET `/work-orders/{id}` | staff | details; Technician scoped to self |
| GET `/work-orders/my` | Technician | same paged list, only own |
| GET `/work-orders/my/map` | Technician | own non-final orders with coordinates/priority |
| GET `/work-orders/{id}/eligible-technicians` | Admin | matching active technicians |
| POST `/work-orders` | Admin, Inspector | `{ inspectionId, title, description, priority: "Urgent", dueDate: "2027-01-15T12:00:00Z" }`; 201 |
| PATCH `/work-orders/{id}/assign` | Admin | `{ technicianId }` |
| PATCH `/work-orders/{id}/start` | assigned Technician | no body |
| PATCH `/work-orders/{id}/complete` | assigned Technician | `{ afterPhotoUrl, actualCost }` |
| PATCH `/work-orders/{id}/verify` | Admin, Inspector | no body |
| PATCH `/work-orders/{id}/reopen` | Admin, Inspector | `{ reason }` |
| PATCH `/work-orders/{id}/cancel` | Admin | no body |

Due dates are ISO-8601 and converted to UTC using DateTimeOffset. `isOverdue` is calculated for Open/Assigned/InProgress past due, not for Completed/Verified/Cancelled. `openOnly` means not Verified/Cancelled, as in the brief. Dates in the example are illustrative; use a future date when testing. Cost has decimal(18,2) precision. Reopen retains the assigned technician and reason; current-attempt timestamps, cost and after photo are cleared. If the old technician is no longer active/qualified, reopening returns 409 until eligibility is restored. No general status-edit endpoint exists.

## Integration boundaries

- **Person 1 (auth/users):** *Done: the bridge described here was replaced by `core/auth` (service, interceptor, guards).* The supplied frontend had a placeholder login and no shared interceptor. A feature-local `MaintenanceAuth`/`MaintenanceApi` bridge and guard use the original `POST /api/auth/login` (`token` property) and `GET /api/auth/me`. `cityassets.token` is the agreed *proposed* storage key in sessionStorage (localStorage fallback), not a pre-existing team convention. When merging Person 1's real auth service/interceptor/guards, replace the bridge with that contract and remove the temporary `maintenance-access` route. Avoid double registration of `provideHttpClient`. P1's account deactivation/role/specialty mutations must protect technicians with non-final orders; this includes Completed orders that may be reopened. No P1 services were edited.
- **Person 2 (assets/QR):** Keep QR generation and label printing in P2. The P3 scanner resolves a QR URL locally and opens `/new-inspection?assetId=ID`. P2 map/detail pages can link to `/new-inspection?assetId=ID` or `/new-inspection?code=BEN-000123`. External links `/assets/scan/:code` must be handled by P2's scan-result route and offer the same form for permitted roles. P2 can consume `/api/inspections/asset/{id}` and `/api/work-orders?assetId=ID` (paged, role scoped). Coordinate retirement with the work-order state rule and concurrency; P3 uses serializable transactions but cannot protect another member's unguarded write path on its own. No P2 screen/service was edited.
- **Person 4 (notifications/dashboard):** Work-order transitions insert in-app `Notification` rows atomically for assignment, completion, reopening, verification, and urgent creation (active Admins). Links use `/work-orders/{id}`, matching original seed links. Completion notifies the inspection's Inspector (creator fallback if no inspection). `IMaintenanceNotificationObserver.OnCommittedAsync(...)` is an optional after-commit seam for P4's SMTP delivery. Register P4's implementation using DI; avoid duplicating notification insertion. Without an observer, in-app rows are saved but no email is sent. P4 owns unread counter, email delivery and dashboard/report queries; the overdue predicate must be aligned. No P4 screen/service was edited.
- **Shared:** `/uploads` dev proxy is needed to display API-hosted photos. Production deployment must route `/api` and `/uploads` correctly and use HTTPS for camera access. Shared files (`Program.cs`, `main.ts`, `app.routes.ts`, `package.json`, `angular.json`) may require manual merge if other teammates edited them after this snapshot.

## Run on Windows

Use a private, separate development database, not the Learning or shared team database. Configure secrets according to the original README. To run acceptance tests create a fresh disposable database such as `cityassets_person3_test` using a connection string set in user secrets. **Never drop shared data.** The original startup migrates and seeds only when appropriate. The original seed includes 64 assets, 80 inspections, 25 orders and six users; it was not replaced by Learning seed data.

```powershell
cd CityAssets\backend\CityAssets.Api
# Use your local PostgreSQL password and a fresh random JWT key (at least 32 characters).
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=cityassets_person3_test;Username=postgres;Password=YOUR_LOCAL_PASSWORD"
dotnet user-secrets set "Jwt:Key" "YOUR_FRESH_RANDOM_KEY_AT_LEAST_32_CHARACTERS"
dotnet restore
dotnet build
dotnet run
```

In a second terminal from repository root:

```powershell
cd CityAssets\frontend
npm install
npm run build
npm start
```

Open `http://localhost:4200/qr-scanner`, `http://localhost:4200/work-orders-list` or `http://localhost:4200/my-work-orders`. Before P1's auth is integrated, the route guard takes you to the feature-local access form. Sign in with an original team demo login from the root README (`inspector1@cityassets.local`, `admin@cityassets.local`, or `technician1@cityassets.local`; use the corresponding demo passwords). Swagger is at `http://localhost:5050/swagger`.

## Test instructions

**Observed in the preparation environment:** 49 dependency-free TypeScript rule assertions passed; all 35 TypeScript source files transpiled with zero syntax diagnostics; Python acceptance test source compiled. npm registry lookup failed with DNS/network error; Angular dependencies could not be installed. .NET SDK and PostgreSQL client/server were unavailable; backend build, EF SQL translation and live HTTP acceptance tests were not run. Do not treat a static check as a successful application build.

1. Run the dependency-free frontend rule tests after installing Angular dependencies (from `CityAssets/frontend`):

```powershell
npx --no-install tsc --strict --target es2022 --module commonjs --outDir "$env:TEMP\person3-rule-build" src/app/shared/maintenance/maintenance-models.ts src/app/shared/maintenance/maintenance-rules.ts
node ../tests/person3/test_frontend_rules.cjs "$env:TEMP\person3-rule-build\maintenance-rules.js"
```

2. Run API integration tests from `CityAssets/` **only while API is using a disposable, freshly seeded database**. They create real records and upload small test photos; they do not delete records or reset the database.

```powershell
python tests/person3/test_workflow.py --disposable-db --base-url http://localhost:5050
```

They check 401/403, scan lookup, invalid images, conditional photo, rating update, own inspection, invalid/duplicate creation, concurrent duplicate prevention, specialist assignment, technician ownership, map isolation, valid transitions, invalid cancellation, required cost/photo, reopen, verify, final status and overdue. Check `Notifications` in pgAdmin for the newly generated urgent, assignment, completion, reopen and verification events; test SMTP after P4's observer is registered. For scanner acceptance, use camera and an uploaded photo of a QR containing an actual seeded code, test blocked permission and unknown/removed code, and confirm the form opens. Confirm responsive layout, open technician map, verify priority colours, popup details and no other technician's pins. Network access is required for OSM tiles.

3. Before a PR, run .NET restore/build, `npm install` and `npm run build` on your own machine. Review errors rather than merging unverified code. Keep generated `bin`, `obj`, `node_modules`, `.angular`, `dist`, secrets and uploaded maintenance files out of Git. Commit the generated package lock after a successful package restore if your team uses npm lockfiles.

## GitHub handoff

The full ZIP is a reviewable working-tree snapshot, not a Git repository. Use the separate `CityAssets_Person3.patch` to apply just these changes on your assigned branch. The patch paths are relative to the **repository root** containing the `CityAssets` directory. Check out your actual branch, ensure the working tree is clean, and compare with current main; do not overwrite teammates' newer files. For example, after downloading the patch outside the repo:

```powershell
git status
git apply --check C:\path\to\CityAssets_Person3.patch
git apply C:\path\to\CityAssets_Person3.patch
git status --short
git diff --stat
```

If the check fails, reconcile shared file conflicts manually, rather than forcing an apply. After local builds/tests and integration review, stage only reviewed files and commit under your own GitHub identity. Push to your assigned branch and open a PR for FR-15–21, not directly to main. No GitHub remote was accessed, and no branch was pushed during preparation.
