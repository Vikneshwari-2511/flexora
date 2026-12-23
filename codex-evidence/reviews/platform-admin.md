# Step 43 — Platform administration (FR-069)

The server accepts one authenticated Identity user ID configured by the operator.
Missing, empty or malformed settings deny access. Tenant ownership does not grant
platform permissions. No account is elevated during registration.

## Local setup

Sign in as the intended operator. Open /api/v1/auth/me on the Angular origin
and copy the userId of your own account. From the repository root replace
YOUR-GUID below and restart the API using the Development HTTPS profile.

```powershell
dotnet user-secrets set "Platform:AdminUserId" "YOUR-GUID" --project backend/Flexora/Flexora.API
```

Refresh and open /platform. To revoke access remove the same key using
dotnet user-secrets remove and restart the API.

The summary bypasses tenant query filters after the server checks the configured ID.
Feature counts represent active subscription items, not observed clicks.
Revenue is a demo estimate for monthly INR subscriptions of active businesses.
Suspension blocks business access and hides published sites. It leaves plan
records unchanged. Reactivation restores the prior publication state.

## Checks

330 unit and 5 integration tests passed on the isolated PostgreSQL test database.
The existing HTTP scenario now covers anonymous and owner denial, admin access,
suspension, duplicate suspension, restoration and privilege revocation.
The temporary shared output directory caused DLL copy retries during the build.
Angular production build passed. One Chrome test with simulated API responses
verified the amount, confirmation cancellation, suspension and reactivation.
No real account was granted access. Live admin browser verification remains open.
