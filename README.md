# CityAssets

CityAssets is an Angular 18 workspace for municipal asset inventory, inspections, and maintenance. Standalone pages are grouped by role.

## Run the frontend

Requires Node.js 22 and npm.

```bash
cd CityAssets/frontend
npm ci
npm start
```

Open [http://localhost:4200](http://localhost:4200). Sign in with a staff account. Each role (Admin, Inspector, Technician) gets its own dashboard, menu and pages.

Start the .NET API and PostgreSQL first. Follow the [backend setup and demo logins](CityAssets/README.md#backend). The public report form still saves in the browser only, so use sample data there.

## Build

```bash
cd CityAssets/frontend
npm run build
```

The output is in `CityAssets/frontend/dist/cityassets/browser`. Configure static hosts to serve `index.html` for Angular routes. GitHub Actions installs the locked dependencies and checks the production build on pushes and pull requests that affect the frontend.

See the [team project guide](CityAssets/README.md) for backend setup and requirements.
