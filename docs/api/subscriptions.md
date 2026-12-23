# Monthly subscription API

For the migrated local test database, verify the API Development connection targets
flexora_test before running this command from the repository root.

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project backend/Flexora/Flexora.API --no-launch-profile -- --seed-features
```

Run before the opt-in browser integration test. The seed adds missing feature codes
without replacing configured prices. The test expects the original INR 199 website
and INR 49 gallery prices. All demo add-ons require WEBSITE. AI uses the indicative
starting price of INR 299. Feature entries describe subscription options only.
Confirmation simulates billing. No payments, AI calls or external services run.

Use the [browser session](browser-onboarding.md) cookie and a fresh CSRF header.
All paths below start with /api/v1/subscriptions. The id identifies a business.

1. GET /catalogue returns feature codes, current prices, dependencies and limits.
2. POST /{id}/preview as owner with {"codes":["WEBSITE","EXTENDED_GALLERY"]}.
   The response contains preview.newAmount (248), item changes and token.
3. POST /{id}/confirm with the same codes and token. The server recalculates
   pricing and checks a protected 15-minute quote bound to the owner, tenant,
   subscription version and item prices. On 409 preview again and ask the owner
   to accept the updated price. A transaction lock serializes confirmations per tenant.
4. GET /{id} as active member returns current items, enabled codes and effective
   limits. A business without a plan returns status None.
5. To downgrade, repeat preview and confirm with only WEBSITE. The effective
   gallery limit returns from 50 to 10. Existing accepted item prices are retained.

The selection is the complete desired plan. Duplicate, unknown, inactive,
cyclic and incomplete bundles are rejected. Limit reporting does not meter usage.
Each future feature endpoint must check access before executing protected actions.
