# Step 44B — FR-032 cancellation and re-subscription

Owners can cancel the current plan after confirmation. The API checks membership,
role and the last change timestamp under the same transaction lock as plan
confirmation. Other tenants, duplicate requests and stale requests are rejected.
The website retains its publication flag. Public access stops while cancelled.
A fresh preview uses current pricing. Confirmation activates the existing
subscription again and records another history entry. Previously published
sites become visible again. No payment provider is called.

## Verification

- Release tests against local flexora_test passed (330 unit, 5 integration).
  The HTTP scenario checks cancellation, access loss, retained logo and text,
  stale cancellation rejection after restart and five history rows.
- Production Angular build passed.
- Chrome passed 3 scenarios in 22.6 seconds. The owner and visitor scenario
  checked dismissal, cancellation, reload, re-subscription and retained enquiry.
  Admin responses were simulated. Early runs found overlapping dialog handlers
  and an ambiguous status locator. Both test issues were fixed before rerun.
- For a separate Release API on HTTPS localhost port 7144 set FLEXORA_RELEASE_TEST
  to 1 and FLEXORA_E2E_SLUG to a fresh test slug. Run npm test from frontend/flexora-web.
  Otherwise use the regular Angular proxy. Browser runs leave synthetic records
  in the local test database, including unfinished sites on failed runs.
