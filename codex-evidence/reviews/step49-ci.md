# Step 49 — Continuous integration

The [workflow](../../.github/workflows/ci.yml) runs on pushes, pull requests
and manual dispatch. It has read-only repository permissions. It does not deploy.

- The Windows job uses the native SkiaSharp binaries and PostgreSQL 17 tools
  provided by the [runner image](https://github.com/actions/runner-images/blob/main/images/windows/Windows2025-Readme.md).
  It creates a fresh cluster on loopback port 55433 with a random password,
  applies migrations, seeds the feature and category catalogues, then runs
  both .NET suites. Runner disposal removes the temporary database.
- Missing, empty, failed or skipped test results fail the report check.
  The job summary shows totals. The flexora-test-reports artifact holds TRX files.
- The Ubuntu job uses Node 24, npm ci and the Angular production build.
  It checks the browser entry point and uploads flexora-angular.
  Artifacts are retained for seven days. Chrome scenarios remain local.

## Evidence

Local Release build succeeded without warnings. The existing test database
passed 330 unit and 7 integration tests. The report checker accepted both TRX
files and rejected a simulated skipped result in a temporary copy. Angular
production build passed with existing dependencies. YAML and PowerShell parsed.

A hosted clean checkout, fresh database bootstrap and artifact upload still
need a GitHub run. After pushing, open Actions → Flexora CI, select the commit,
verify both jobs and retain the run URL with the challenge evidence.
