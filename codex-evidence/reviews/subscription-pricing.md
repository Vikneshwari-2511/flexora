# Step 34 · Subscription pricing · 2026-12-23

Reviewed ADR-001, ADR-002 and AC-002. Reused the shared domain price calculation
and entitlement rules. Added time-limited server-protected quotes and simulated
confirmation with history. Tested on the isolated PostgreSQL database.

The browser integration scenario verified that preview left the plan unchanged,
a second owner had no access, duplicate and missing-base selections failed, and
an old quote could not be applied to another selection or replayed after activation.
A temporary add-on changed from INR 20 to 30. Confirmation rejected the previous
INR 219 estimate with HTTP 409 and recalculation returned INR 229.

Activation, upgrade and downgrade produced totals of 199, 248 and 199 with gallery
limits of 10, 50 and 10. The test checked three persisted history records.
The integration scenario extends the existing two-session test. It does not test
concurrent requests or payment processing.
