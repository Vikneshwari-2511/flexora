param([string]$OutputDirectory = "$PSScriptRoot/../artifacts", [switch]$UseInstalledDependencies)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$root = (Resolve-Path "$PSScriptRoot/..").Path
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$out = (Resolve-Path $OutputDirectory).Path
$stage = Join-Path ([IO.Path]::GetTempPath()) ("flexora-" + [guid]::NewGuid())
New-Item -ItemType Directory -Path $stage | Out-Null
Push-Location "$root/frontend/flexora-web"
try {
    if (!$UseInstalledDependencies) { npm.cmd ci }
    $env:NG_BUILD_MAX_WORKERS = '2'
    npm.cmd run build -- --configuration production
    if (!$UseInstalledDependencies) { dotnet restore "$root/backend/Flexora/Flexora.slnx" }
    dotnet publish "$root/backend/Flexora/Flexora.API" -c Release --self-contained false -p:UseAppHost=false -p:DebugType=None -o "$stage/app" --no-restore
    Copy-Item -LiteralPath 'dist/flexora-web/browser' -Destination "$stage/app/wwwroot" -Recurse
    Copy-Item -LiteralPath 'dist/flexora-web/3rdpartylicenses.txt' -Destination $stage
    Copy-Item -Path "$root/scripts/release/*" -Destination $stage
    if (!(Test-Path "$stage/app/wwwroot/index.html")) { throw 'Missing Angular application' }
    $zip = Join-Path $out 'Flexora-Windows-x64.zip'
    $archive = Join-Path $stage 'package.zip'
    $bundle = [IO.Compression.ZipFile]::Open($archive, 'Create')
    try {
        foreach ($file in Get-ChildItem $stage -Recurse -File -Force) {
            $entry = [IO.Path]::GetRelativePath($stage, $file.FullName).Replace('\','/')
            if ($entry -eq 'package.zip' -or $entry -match '\.pdb$|^app/runtimes/(?!win-x64/)|appsettings.Development.json$') { continue }
            if ($entry -match '(^|/)(secrets\.json|\.env)|\.(pem|key|pfx|p12)$') { throw "Unexpected private file: $entry" }
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($bundle,$file.FullName,$entry)
        }
    } finally { $bundle.Dispose() }
    Copy-Item -LiteralPath $archive -Destination $zip -Force
    (Get-FileHash $zip -Algorithm SHA256).Hash + '  Flexora-Windows-x64.zip' | Set-Content "$zip.sha256" -Encoding ascii
    Get-Item $zip | Select-Object FullName,Length
} finally {
    Pop-Location
}
