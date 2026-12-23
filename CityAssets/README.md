# CityAssets — team starter repository

Repository: https://github.com/City-Assets-Project/City-Assets

**Status:** The 26 standalone Angular pages use browser-local demo data. The .NET backend exposes a health endpoint. Server authentication, authorization, persistence and business APIs are pending.

## Prerequisites
- Node.js and npm, Angular CLI (or `npx ng`)
- .NET SDK compatible with project (`net8.0`)
- PostgreSQL for future database work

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

The API references Core and Infrastructure. Infrastructure references Core. Core has no project dependencies. The health endpoint is ready to run. Authentication and persistence are planned for their respective layers.

## Backend
```bash
cd backend/CityAssets.Api
dotnet restore
dotnet run --urls http://localhost:5050
```
Check http://localhost:5050/api/health.

## Team collaboration
See TEAM_TASKS.md, docs/REQUIREMENTS.md and docs/WORKFLOWS.md. Each issue must reference an FR ID, branch from current main, and be merged only after teammate approval. Never commit secrets.

## Database
8 entities are declared in backend/CityAssets.Core/Entities. The TechnicianSpecialty join is also declared. EF Core DbContext, migrations, actual persistence and seed data are TODOs.
