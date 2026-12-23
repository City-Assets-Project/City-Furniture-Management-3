# CityAssets

CityAssets is an Angular 18 workspace for municipal asset inventory, inspections, and maintenance. The frontend includes 26 standalone pages and can run independently with sample data.

## Run the frontend

Requires Node.js 22 and npm.

```bash
cd CityAssets/frontend
npm ci
npm start
```

Open [http://localhost:4200](http://localhost:4200). Use **Switch account** to try the administrator, inspector, and technician workflows. To test completion of the sample assignment `WO-101`, switch to Omar Saleh, start work, and submit a cost and photo. Switch to Maya Haddad or Lina Nasser to verify it.

The demo stores records in the current browser. Use sample data when trying the public report form. The current .NET backend exposes a health endpoint. Shared persistence and server-side authentication still require API implementation.

## Build

```bash
cd CityAssets/frontend
npm run build
```

The output is in `CityAssets/frontend/dist/cityassets/browser`. Configure static hosts to serve `index.html` for Angular routes. GitHub Actions installs the locked dependencies and checks the production build on pushes and pull requests that affect the frontend.

See the [team project guide](CityAssets/README.md) for backend setup and requirements.
