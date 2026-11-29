# CityAssets — team starter repository

Repository: https://github.com/City-Assets-Project/City-Assets

**Status:** starter scaffold only. The 26 Angular routes display placeholder pages. The database (entities, migrations, seed data) is done. The backend provides a health endpoint only; business features, JWT, authorization, reports and workflows are **not implemented** yet.

## Prerequisites
- Node.js and npm, Angular CLI (or `npx ng`)
- .NET SDK compatible with project (`net8.0`)
- PostgreSQL for future database work

## Frontend
```bash
cd frontend
npm install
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

The API references Core and Infrastructure. Infrastructure references Core. Core has no project dependencies. The health endpoint is ready to run. Authentication and persistence are planned for their respective layers.

## Backend

### 1. Database connection (once per computer)
Create an empty PostgreSQL database named `cityassets` (pgAdmin, or `createdb cityassets`), then store the connection string as a user secret. It is never committed to Git:
```bash
cd backend/CityAssets.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=cityassets;Username=postgres;Password=YOUR_PASSWORD"
```

### 2. Run
```bash
cd backend/CityAssets.Api
dotnet run --urls http://localhost:5050
```
On startup the API applies all EF Core migrations and seeds the demo data (only if the database has no users yet). Check http://localhost:5050/api/health.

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
