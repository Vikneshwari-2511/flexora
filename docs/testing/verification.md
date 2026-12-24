# Verification guide

These are local results for the packaged build at `1b56299`. The unit and integration totals count test cases. The browser total counts multi-step scenarios.

| Suite | Passed | Evidence |
| --- | ---: | --- |
| .NET unit | 330 | [Domain and application tests](../../backend/Flexora/Flexora.UnitTests/) |
| .NET integration | 7 | [API, database and image tests](../../backend/Flexora/Flexora.IntegrationTests/) |
| Chrome | 4 | [Browser scenarios](../../frontend/flexora-web/browser.spec.ts) and [release review](../../codex-evidence/reviews/step50-windows-demo.md) |

## Reproduce

1. Follow [database setup](../database/local-postgres.md) for backend tests. Verify both suites pass with zero skips. The hosted workflow also checks [TRX counters](../../scripts/check-test-reports.ps1).
2. For browser tests launch the [packaged demo](../../scripts/release/README.txt) first. Install Node 24 and Chrome on the test machine. Use PowerShell from the repository root in a clean checkout.

```powershell
Set-Location frontend/flexora-web
npm.cmd ci
$env:FLEXORA_PACKAGED_DEMO = '1'
$env:FLEXORA_E2E_SLUG = 'verify-' + [guid]::NewGuid().ToString('N').Substring(0,10)
Remove-Item Env:FLEXORA_RELEASE_TEST -ErrorAction SilentlyContinue
npm.cmd test
```

The slug is required for the owner scenario. It leaves synthetic records in the demo database. Admin UI responses are simulated. The HTTP integration suite checks real operator permissions. Browser tests use desktop Chrome with viewport emulation.

## Limits

The ZIP ran locally with fresh and persistent demo data. A second Windows machine, hosted CI run, live billing, physical mobile devices and production load remain unverified. The [performance review](../../codex-evidence/reviews/step48-performance.md) describes a local comparison of API request groups.
