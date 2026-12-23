# Step 42 — Local regression check

The owner flow now reloads the dashboard after registration and checks that
the onboarding form is available. After logout it requests the dashboard
directly and verifies the login redirect before signing back in.

- Existing .NET binaries, dotnet test --no-build with FLEXORA_TEST_CONNECTION
  set for local flexora_test: 330 unit and 5 integration tests passed, none skipped.
- Chrome, npm test with a unique FLEXORA_E2E_SLUG: 2 passed in 24.6 seconds.
  Coverage includes responsive pricing, demo plan selection, publishing,
  visitor enquiry, inbox update and unpublishing.

To repeat, run the API against a seeded test database and Angular on HTTPS
port 4200. Use a fresh slug per run. Without the slug the owner test skips.
The test leaves a synthetic owner and unpublished business in the test database.
Playwright ignores HTTPS errors. This run does not certify TLS or production readiness.
