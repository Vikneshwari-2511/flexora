$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or !$env:RUNNER_TEMP -or !$env:PGBIN) {
    throw 'This bootstrap script requires a GitHub-hosted Windows runner with PostgreSQL 17.'
}
$PSNativeCommandUseErrorActionPreference = $true
$work = Join-Path $env:RUNNER_TEMP ("flexora-" + [guid]::NewGuid())
$results = Join-Path $env:RUNNER_TEMP 'FlexoraResults'
New-Item -ItemType Directory -Path $work,$results | Out-Null
$bin = $env:PGBIN
$cluster = Join-Path $work 'db'
$passfile = Join-Path $work 'bootstrap.txt'
$password = [guid]::NewGuid().ToString('N')
Write-Output "::add-mask::$password"
$started = $false
try {
    if ((& "$bin/pg_ctl.exe" --version) -notmatch 'PostgreSQL\) 17\.') { throw 'Expected PostgreSQL 17' }
    Set-Content -LiteralPath $passfile -Value $password -Encoding ascii
    & "$bin/initdb.exe" -D $cluster -U flexora_test -A scram-sha-256 --pwfile=$passfile -E UTF8 --locale=C
    Remove-Item -LiteralPath $passfile
    & "$bin/pg_ctl.exe" -D $cluster -l "$work/server.log" -o '-h 127.0.0.1 -p 55433' -w start
    $started = $true
    $env:PGPASSWORD = $password
    & "$bin/createdb.exe" -h 127.0.0.1 -p 55433 -U flexora_test flexora_test
    Remove-Item Env:PGPASSWORD
    $env:FLEXORA_TEST_CONNECTION = "Host=127.0.0.1;Port=55433;Database=flexora_test;Username=flexora_test;Password=$password"
    $env:ConnectionStrings__Flexora = $env:FLEXORA_TEST_CONNECTION
    $api = 'backend/Flexora/Flexora.API'
    dotnet tool install dotnet-ef --version 10.0.16 --tool-path "$work/tools"
    & "$work/tools/dotnet-ef.exe" database update --project backend/Flexora/Flexora.Infrastructure --startup-project $api --configuration Release --no-build
    foreach ($seed in '--seed-features','--seed-categories') {
        dotnet "$api/bin/Release/net10.0/Flexora.API.dll" $seed
    }
    $PSNativeCommandUseErrorActionPreference = $false
    $failed = $false
    foreach ($suite in 'Flexora.UnitTests','Flexora.IntegrationTests') {
        dotnet test "backend/Flexora/$suite" -c Release --no-build --results-directory $results --logger "trx;LogFileName=$suite.trx"
        if ($LASTEXITCODE) { $failed = $true }
    }
    if ($failed) { throw 'Test suite failed' }
}
finally {
    if (Test-Path -LiteralPath $passfile) { Remove-Item -LiteralPath $passfile }
    if ($started) { & "$bin/pg_ctl.exe" -D $cluster -m fast -w stop }
}
