# Browser sessions and onboarding

Use HTTPS on the same origin. Before a POST, GET /api/v1/auth/csrf and send the
returned token field as X-XSRF-TOKEN alongside the browser cookies. Refresh
after sign-in and sign-out. The session cookie is Secure, HttpOnly and
SameSite Strict. It expires after eight hours without sliding renewal.

| Method | Route | Input or result |
|---|---|---|
| GET | /api/v1/auth/csrf | Request token for the current identity |
| POST | /api/v1/auth/register | firstName, optional lastName, email, password. Returns 201 without signing in |
| POST | /api/v1/auth/login | email, password. Returns 204 and a session cookie |
| GET | /api/v1/auth/me | Current userId and email |
| POST | /api/v1/auth/logout | Clears the browser session |
| GET | /api/v1/business/categories | Active category IDs, names and codes |
| POST | /api/v1/business | name, slug, categoryId. Returns 201 with Location |
| GET | /api/v1/business | Active memberships of the current user |
| GET | /api/v1/business/{id} | Active member view with role and profile IDs |

Passwords require at least 12 characters with uppercase, lowercase, digit
and non-alphanumeric characters. Identity handles hashing and failed attempts.
Duplicate email and slug conflicts return 409. Inaccessible business IDs
return 404. Registration does not send a verification email.

The server assigns the creator as owner and activates the new business.
One SaveChanges transaction creates tenant, membership and profile.
A membership lookup bypasses the normal tenant filter only to resolve
the signed-in user's active memberships in active businesses. Profile
reads use the verified tenant context. Subscription features remain separate.

For a newly migrated local test database, verify the Development connection
points to flexora_test before running this optional command from the repo root.

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project backend/Flexora/Flexora.API --no-launch-profile -- --seed-categories
```

The command adds missing category codes and exits. It never reactivates disabled categories.
The opt-in browser integration test targets 127.0.0.1 port 55433 and flexora_test.
It creates random fixtures across HTTP requests and removes them in a finally block.
