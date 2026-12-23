# PostgreSQL integration review · 2026-12-23

Scope requested by the developer: review existing code and connect only a local test database. Git publication stays with the developer.

Baseline: 313 unit tests passed. Real PostgreSQL exposed two failures.

- Without a tenant, evaluating Nullable.Value threw before a query ran. Six filters now compare nullable IDs and keep the explicit presence check.
- Replacing or clearing an owned address could propagate null to the profile tenant key. An EF complex property now tracks changes on the profile. The second migration backfills address presence for pre-existing values.

Verification: dotnet test Flexora.slnx --no-restore with FLEXORA_TEST_CONNECTION set.
313 unit tests and one PostgreSQL integration test passed, zero skipped.
The test exercises the development health endpoint, pending migration check, JSONB round trips, address changes, audit timestamps and tenant isolation using a test tenant provider.
After rollback, SQL counted 18 public tables excluding EF history, zero tenants and zero profiles.

Remaining boundary: production membership resolution and authenticated end-to-end tests are pending.
