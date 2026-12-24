# Core

- `auth/`: one sign-in for everyone. `AuthService` holds the user, `authInterceptor` adds the JWT to `/api` calls and returns to sign-in on 401, `roleGuard('Admin')` protects a route.
- `api/`: `CityApi` (admin and shared pages), its models, and `describeError()` for messages.
- `navigation.ts`: the menu of each role.
- `demo-store.ts` and `pages.ts`: browser-local demo data, still used by `scan-result` and `public-damage-report` only.

Every `/api` permission is checked by the API. Route guards and hidden links are only for a clear screen.
