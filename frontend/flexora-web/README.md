# Flexora by AGAM

Angular standalone browser client. Run from frontend/flexora-web with Node 24,
npm and Chrome. Install dependencies once with npm ci.

## Local demo

Use a migrated flexora_test database with the category and feature seeds.
See [database setup](../../docs/database/local-postgres.md),
[onboarding](../../docs/api/browser-onboarding.md) and
[subscriptions](../../docs/api/subscriptions.md). Start the ASP.NET API with
the https profile. From the repository root:

```powershell
dotnet run --project backend/Flexora/Flexora.API --launch-profile https
```

From a second terminal in frontend/flexora-web run npm start and open
https://localhost:4200. Angular uses a local development certificate.
The development proxy routes /api requests to https://localhost:7123.
Use the same origin for the UI and API in deployment. The development
proxy's certificate exception applies only to the local API.

The home calculator uses example monthly prices. The dashboard loads its
catalogue from the API, requests a fresh quote and submits the protected
token for simulated confirmation. Registration signs in automatically.
Each write requests a fresh antiforgery token.

## Verification

npm run build creates the production bundle. With both servers running,
npm test checks the landing page and mobile width. For the additional
write test use a unique slug against a disposable seeded test database:

```powershell
$env:FLEXORA_E2E_SLUG = "ui-" + [guid]::NewGuid().ToString("N")
npm test
Remove-Item Env:FLEXORA_E2E_SLUG
```

The optional test creates a test user, business and simulated subscription.
These records persist unless removed from the test database. Playwright uses
installed Chrome and ignores certificate errors only in its local test browser.

