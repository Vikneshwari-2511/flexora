param([string]$PgBin = $env:PGBIN, [switch]$NoBrowser)
$ErrorActionPreference = 'Stop'
if (!$PgBin) { $PgBin = Join-Path $env:ProgramFiles 'PostgreSQL\17\bin' }
$ctl = Join-Path $PgBin 'pg_ctl.exe'
if (!(Test-Path $ctl) -or (& $ctl --version) -notmatch 'PostgreSQL\) 17\.') {
    throw 'Install PostgreSQL 17 or pass -PgBin with the path to its bin folder.'
}
if (!(Get-Command dotnet -ErrorAction SilentlyContinue) -or
    !((dotnet --list-runtimes) -match 'Microsoft.AspNetCore.App 10\.')) {
    throw 'Install the .NET 10 SDK for Windows x64 first.'
}
dotnet dev-certs https --check --trust
if ($LASTEXITCODE) { throw 'Run dotnet dev-certs https --trust, then start again.' }
foreach ($port in 55435,7443) {
    if (Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue) {
        throw "Port $port is in use. Close the previous demo first."
    }
}
$root = Join-Path $env:LOCALAPPDATA 'AGAM\FlexoraDemo'
$db = Join-Path $root 'postgres'
$key = Join-Path $root 'database.key'
$passFile = Join-Path $root 'init-password.tmp'
New-Item -ItemType Directory -Path $root -Force | Out-Null
$started = $false
$api = $null
try {
    if (!(Test-Path $key)) {
        if (Test-Path $db) { throw 'Demo cluster exists without its key. Refusing to replace it.' }
        $secret = ConvertTo-SecureString ([guid]::NewGuid().ToString('N')) -AsPlainText -Force
        ConvertFrom-SecureString $secret | Set-Content $key -Encoding ascii
    }
    $secret = ConvertTo-SecureString (Get-Content $key)
    $password = [Net.NetworkCredential]::new('', $secret).Password
    if (!(Test-Path (Join-Path $db 'PG_VERSION'))) {
        Set-Content $passFile -Value $password -Encoding ascii
        & "$PgBin/initdb.exe" -D $db -U flexora_demo -A scram-sha-256 --pwfile=$passFile -E UTF8 --locale=C
        if ($LASTEXITCODE) { throw 'Demo database initialization failed.' }
        Remove-Item -LiteralPath $passFile
    }
    & $ctl -D $db -l "$root/postgres.log" -o '-h 127.0.0.1 -p 55435' -w start
    if ($LASTEXITCODE) { throw "Cannot start demo database. See $root\postgres.log" }
    $started = $true
    $env:PGPASSWORD = $password
    $pgArgs = @('-h','127.0.0.1','-p','55435','-U','flexora_demo','-w')
    $found = & "$PgBin/psql.exe" @pgArgs -X -At -d postgres -c "SELECT 1 FROM pg_database WHERE datname='flexora_demo_test'"
    if ($LASTEXITCODE) { throw 'Cannot connect to demo database.' }
    if ($found -ne '1') {
        & "$PgBin/createdb.exe" @pgArgs flexora_demo_test
        if ($LASTEXITCODE) { throw 'Database creation failed.' }
    }
    Remove-Item Env:PGPASSWORD
    $env:ASPNETCORE_ENVIRONMENT = $env:DOTNET_ENVIRONMENT = 'LocalDemo'
    $env:Media__Root = Join-Path $root 'media'
    $env:ConnectionStrings__Flexora = "Host=127.0.0.1;Port=55435;Database=flexora_demo_test;Username=flexora_demo;Password=$password"
    $api = Start-Process -FilePath (Get-Command dotnet).Source -ArgumentList 'Flexora.API.dll' -WorkingDirectory "$PSScriptRoot\app" -WindowStyle Hidden -PassThru -RedirectStandardOutput "$root/api.log" -RedirectStandardError "$root/error.log"
    Remove-Item Env:ConnectionStrings__Flexora
    $url = 'https://localhost:7443/'
    $ready = $false
    for ($i=0; $i -lt 60; $i++) {
        if ($api.HasExited) { break }
        try {
            $response = Invoke-WebRequest -Uri $url -UseBasicParsing -TimeoutSec 2
            if ($response.StatusCode -eq 200 -and $response.Content -match 'app-root') { $ready=$true; break }
        } catch { Start-Sleep -Milliseconds 500 }
    }
    if (!$ready) { throw "Demo failed to start. See $root\error.log and $root\api.log" }
    Write-Host "Flexora is ready at $url"
    if (!$NoBrowser) { Start-Process $url }
    Read-Host 'Press Enter to stop Flexora and its private database' | Out-Null
}
finally {
    if (Test-Path $passFile) { Remove-Item -LiteralPath $passFile }
    if ($api -and !$api.HasExited) { Stop-Process -InputObject $api }
    if ($started) { & $ctl -D $db -m fast -w stop }
}
