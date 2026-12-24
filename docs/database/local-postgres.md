# Local PostgreSQL verification

Use a dedicated PostgreSQL 17 database named flexora_test on 127.0.0.1.
Its owner needs permission to install btree_gist for non-overlapping price intervals.
Keep passwords outside source control. Run from the repository root in PowerShell.
Use port 55433 for the integration suite. The commands save the test connection to API user secrets. Use a dedicated local checkout and review the target first.

```powershell
$api = 'backend/Flexora/Flexora.API'
$infra = 'backend/Flexora/Flexora.Infrastructure'
$credential = Get-Credential -UserName flexora_test -Message 'Local test database'
$env:FLEXORA_TEST_CONNECTION = "Host=127.0.0.1;Port=55433;Database=flexora_test;Username=flexora_test;Password=""$($credential.GetNetworkCredential().Password.Replace('"','""'))"""
dotnet user-secrets set ConnectionStrings:Flexora $env:FLEXORA_TEST_CONNECTION --project $api
$env:ASPNETCORE_ENVIRONMENT = 'Development'
# Use dotnet-ef 10.0.16. Review the target before applying the initial migration.
$env:ConnectionStrings__Flexora = $env:FLEXORA_TEST_CONNECTION
dotnet ef database update --project $infra --startup-project $api
if ($LASTEXITCODE) { throw "Migration failed" }
dotnet run --project $api --no-launch-profile -- --seed-features
if ($LASTEXITCODE) { throw "Feature seeding failed" }
dotnet run --project $api --no-launch-profile -- --seed-categories
if ($LASTEXITCODE) { throw "Category seeding failed" }
dotnet test backend/Flexora/Flexora.slnx -c Release
Remove-Item Env:FLEXORA_TEST_CONNECTION, Env:ConnectionStrings__Flexora
```

Only the packaged LocalDemo environment migrates automatically. Development GET /health/db
queries the category table. A successful request returns HTTP 200.
The integration test skips without FLEXORA_TEST_CONNECTION. It uses a transaction
and rolls back fixtures. It substitutes a tenant in the test host only.
Owner requests bind a tenant after membership verification. BrowserTests creates separate test owners and removes its database fixtures in cleanup.

The optional address is an EF complex property. The address_present column
distinguishes a missing address from an address with only nullable fields.
Tenant checks and auditing run on the profile when an address changes.
