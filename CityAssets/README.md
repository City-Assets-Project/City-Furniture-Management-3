# CityAssets — team starter repository

**Maintenance workflows:** See [docs/PERSON3_HANDOFF.md](docs/PERSON3_HANDOFF.md) for FR-15 to FR-21, API contracts, and test instructions.

Repository: https://github.com/City-Assets-Project/City-Assets

**Status:** Standalone pages are grouped by role. Sign-in and every admin, inspector and technician screen use the .NET API. Only the public damage report form and the old `scan-result` screen still use browser-local data.

## Prerequisites
- Node.js and npm, Angular CLI (or `npx ng`)
- .NET SDK compatible with project (`net8.0`)
- PostgreSQL for the API

## Frontend
```bash
cd frontend
npm ci
npm start
```
Open http://localhost:4200. Angular proxy forwards `/api` to http://localhost:5050.

## Backend structure

Open `backend/CityAssets.sln` in Visual Studio. The backend is split into three .NET 8 projects:

| Project | Responsibility |
| --- | --- |
| `CityAssets.Api` | HTTP controllers, request and response DTOs, startup configuration, and JWT setup |
| `CityAssets.Core` | Entities, interfaces, and business services |
| `CityAssets.Infrastructure` | EF Core, PostgreSQL, database configuration, migrations, and implementations of Core interfaces |

The API references Core and Infrastructure. Infrastructure references Core. Core has no project dependencies. The API uses JWT authentication and PostgreSQL persistence.

## Backend

### 1. Secrets (once per computer)
Secrets are stored with `dotnet user-secrets`, outside the repository, and are never committed. `appsettings.Example.json` lists every setting the API needs.
```bash
cd backend/CityAssets.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=cityassets;Username=postgres;Password=YOUR_PASSWORD"
dotnet user-secrets set "Jwt:Key" "ANY_RANDOM_STRING_OF_AT_LEAST_32_CHARACTERS"
```
The `cityassets` database is created automatically on the first run.

### 2. Run
```bash
cd backend/CityAssets.Api
dotnet run
```
The API listens on http://localhost:5050. On startup it applies all EF Core migrations and seeds the demo data (only if the database has no users yet).
- Health check: http://localhost:5050/api/health
- Swagger: http://localhost:5050/swagger. Call `POST /api/auth/login` with a demo login, copy the `token`, click **Authorize** and paste it.

### Authentication (FR-02)
- `POST /api/auth/login` returns a JWT (valid 120 minutes, `Jwt:ExpiryMinutes`) and the user. Wrong email or password: 401. Deactivated account: 403.
- `GET /api/auth/me` returns the logged-in user.
- Every endpoint requires a valid token (401 otherwise) unless it is marked `[AllowAnonymous]`. Restrict by role with `[Authorize(Roles = RoleNames.Admin)]`.
- The token carries `sub` (user id), `role` and `district_id`. In a controller use `User.GetUserId()`, `User.GetRole()`, `User.GetDistrictId()`.
- Deactivating a user or changing their role takes effect on their next request, even with an old token.

### 3. Changing the model (migrations)
The EF Core CLI is pinned in `backend/dotnet-tools.json`. Run these from `backend/`:
```bash
dotnet tool restore
dotnet ef migrations add <Name> --project CityAssets.Infrastructure --startup-project CityAssets.Api
```
To start again from empty demo data: `dotnet ef database drop --project CityAssets.Infrastructure --startup-project CityAssets.Api`, then run the API.

## Demo logins
| Role | Email | Password | District |
| --- | --- | --- | --- |
| Admin | admin@cityassets.local | Admin@123 | — |
| Inspector | inspector1@cityassets.local | Inspector@123 | Al-Balad |
| Inspector | inspector2@cityassets.local | Inspector@123 | Shmeisani |
| Technician | technician1@cityassets.local | Technician@123 | Bench, Bin, Planter |
| Technician | technician2@cityassets.local | Technician@123 | Streetlight, Sign |
| Technician | technician3@cityassets.local | Technician@123 | Bus Shelter, Bench, Sign |

## Team collaboration
UI work must follow the [design guide](docs/design-system/README.md).

See TEAM_TASKS.md, docs/REQUIREMENTS.md and docs/WORKFLOWS.md. Each issue must reference an FR ID, branch from current main, and be merged only after teammate approval. Never commit secrets.

## Database
EF Core Code First with PostgreSQL (Npgsql).

- **Entities** (`backend/CityAssets.Core/Entities`): the 8 required entities (User, Role, District, AssetType, Asset, Inspection, WorkOrder, Notification), the `TechnicianSpecialty` many-to-many join, and the optional `AuditLog` and `CitizenReport`. Statuses and priorities are C# enums stored as text.
- **Mapping** (`backend/CityAssets.Infrastructure/Data/Configurations`): one Fluent API class per table.
- **Rules protected by the database**:
  - `Asset.Code`, `User.Email` (always lower case), `AssetType.Name/Prefix`, `District.Name` are unique.
  - Latitude between -90 and 90, longitude between -180 and 180; ratings between 1 and 5.
  - An inspection rated 2 or below must have a photo.
  - Only one open work order per asset (partial unique index ignoring Verified and Cancelled).
  - A work order from Assigned onwards has a technician; a Completed/Verified one has an after photo, cost and completion date.
  - Money is `numeric(18,2)`; all dates are `timestamp with time zone` (UTC).
  - History is never cascade-deleted (inspections and work orders use `Restrict`).
- **Seed data** (`backend/CityAssets.Infrastructure/Data/Seed`): 3 roles, the 6 demo users above, 6 asset types, 4 districts of Amman, 64 assets, 80 inspections, 25 work orders in every status (some overdue, one reopened, one urgent), matching notifications and 3 citizen reports. The data is generated with a fixed random seed, so it is identical on every computer.

## Inspections and work orders (Person 3)

The Angular screens and .NET API cover field inspections, QR scanning and the work order lifecycle (FR-15 to FR-21).

### Endpoints

Staff includes Admin, Inspector and Technician. Technicians can only see work orders assigned to them.

| Method | Route | Who | What it does |
| --- | --- | --- | --- |
| GET | `/api/inspections/scan/{code}` | Staff | Finds an asset by its scanned or typed code |
| GET | `/api/inspections/assets/{id}` | Staff | Loads an asset by numeric ID |
| POST | `/api/inspections/photos` | Staff | Uploads an inspection or repair photo |
| POST | `/api/inspections` | Admin, Inspector | Records the asset condition, notes and photo |
| GET | `/api/inspections/{id}` | Staff | Gets one inspection |
| GET | `/api/inspections/asset/{assetId}` | Staff | Lists inspections for an asset |
| GET | `/api/inspections/eligible` | Admin, Inspector | Lists inspections that can become work orders |
| GET | `/api/work-orders` | Staff | Searches, filters and pages through work orders |
| GET | `/api/work-orders/{id}` | Staff | Shows order details, timeline, photos and cost |
| POST | `/api/work-orders` | Admin, Inspector | Creates an Open order from an eligible inspection |
| GET | `/api/work-orders/{id}/eligible-technicians` | Admin | Lists active technicians with the required specialty |
| PATCH | `/api/work-orders/{id}/assign` | Admin | Assigns an Open order to a technician |
| GET | `/api/work-orders/my` | Technician | Lists the signed-in technician’s orders |
| GET | `/api/work-orders/my/map` | Technician | Maps the technician’s orders except Verified and Cancelled |
| PATCH | `/api/work-orders/{id}/start` | Assigned technician | Changes Assigned to InProgress |
| PATCH | `/api/work-orders/{id}/complete` | Assigned technician | Records the repair photo and cost and marks the order Completed |
| PATCH | `/api/work-orders/{id}/verify` | Admin, Inspector | Approves a Completed repair |
| PATCH | `/api/work-orders/{id}/reopen` | Admin, Inspector | Returns a Completed order to the same eligible technician |
| PATCH | `/api/work-orders/{id}/cancel` | Admin | Cancels an Open or Assigned order |

### Rules in the service layer

- Ratings of 1 or 2 require a photo. Only these ratings qualify for a work order. Inspectors can create orders only from their own inspections.
- The asset must be Active. Each inspection can have only one order, and each asset can have only one non-final order at a time.
- A new order needs a title, description, future due date and priority (Low, Medium, High or Urgent). Creating it changes the asset to UnderMaintenance.
- Completion requires an after-repair photo and a nonnegative cost with up to two decimal places. The asset stays UnderMaintenance until verification.
- Verification returns the asset to Active and sets its rating to 5. Cancellation returns it to Active and keeps the existing rating.
- Reopening requires a reason. It resets the order to Assigned and clears the previous start and completion times, after-repair photo and cost.

### QR scanning and technician map

The scanner accepts an asset code such as `BEN-000123` or a QR link such as `http://localhost:4200/assets/scan/BEN-000123`. Inspectors can scan with a camera, upload a QR image or enter the code manually.

Map pins show work order priority by colour and number (1 for Low through 4 for Urgent). Select a pin to open the order.

### Screenshots

![QR scanner](docs/screenshots/qr-scanner.png)
![New inspection](docs/screenshots/new-inspection.png)
![Work orders](docs/screenshots/work-orders-list.png)
![Create work order](docs/screenshots/create-work-order.png)
![Inspection saved](docs/screenshots/inspection-saved.png)
![Technician map and orders](docs/screenshots/my-work-orders.png)
