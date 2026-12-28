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
 

## Assets and QR tags (Person 2)

Backend and frontend for assets, the map and QR tags: FR-10, FR-11, FR-12, FR-14 and the QR tags of section 6.2 of the brief.

### Endpoints
| Method | Route | Who | What it does |
| --- | --- | --- | --- |
| GET | `/api/assets` | Everyone | One page of assets with search by code or street, filters (type, district, status, condition), sorting and paging (FR-11) |
| GET | `/api/assets/map` | Everyone | Markers for the visible area only, with the same filters. Each marker has a condition group for its colour (FR-12) |
| GET | `/api/assets/{id}` | Everyone | One asset with its type and district |
| POST | `/api/assets` | Admin | Creates an asset. The code (for example `BEN-000123`) is built from the asset type prefix (FR-10) |
| PUT | `/api/assets/{id}` | Admin | Edits an asset. The code and the asset type do not change (FR-14) |
| POST | `/api/assets/{id}/retire` | Admin | Sets the status to Removed, which is final (FR-14) |
| GET | `/api/assets/{id}/qr` | Everyone | The QR code of an asset as a PNG image |
| GET | `/api/assets/scan/{code}` | Everyone | Finds an asset from the code inside a scanned link |
| GET | `/api/assets/labels?ids=1&ids=2` | Admin | A PDF sheet of QR labels, 12 per page |

### Rules in the service layer
- A new asset starts as Active. Removed is final.
- An asset under maintenance cannot be retired until its work order is closed.
- A removed asset cannot be edited and does not appear in the list or on the map, but keeps its history.
- A scanned code that does not exist, or belongs to a removed asset, returns 404 with a clear message.

### QR link
The QR code holds a link like `http://localhost:4200/assets/scan/BEN-000123`. The address comes from the setting `App:FrontendUrl` (default `http://localhost:4200`).

### Screenshots
![Asset inventory](docs/screenshots/assets-list.png)
![Assets map](docs/screenshots/assets-map.png)
![Asset details](docs/screenshots/asset-details.png)
![Register an asset](docs/screenshots/create-asset.png)
![QR labels](docs/screenshots/qr-labels.png)