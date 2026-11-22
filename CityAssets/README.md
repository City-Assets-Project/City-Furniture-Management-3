# CityAssets — team starter repository

Repository: https://github.com/City-Assets-Project/City-Assets

**Status:** starter scaffold only. The 26 Angular routes display placeholder pages. The backend provides a health endpoint only; business features, JWT, database migrations, authorization, reports and workflows are **not implemented**.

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
8 entities are declared in backend/CityAssets.Api/Models. The TechnicianSpecialty join is also declared. EF Core DbContext, migrations, actual persistence and seed data are TODOs.
