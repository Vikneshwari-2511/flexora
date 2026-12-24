param([Parameter(Mandatory)][string]$Directory)
$ErrorActionPreference = 'Stop'
$failed = $false
foreach ($suite in 'Flexora.UnitTests', 'Flexora.IntegrationTests') {
    $path = Join-Path $Directory "$suite.trx"
    if (!(Test-Path -LiteralPath $path)) {
        Write-Warning "Missing $suite report"
        $failed = $true
        continue
    }
    [xml]$report = Get-Content -Raw -LiteralPath $path
    $summary = $report.TestRun.ResultSummary
    $counts = $summary.Counters
    $line = "- $suite — $($counts.passed) passed / $($counts.total) total, $($counts.notExecuted) skipped"
    Write-Output $line
    if ($env:GITHUB_STEP_SUMMARY) { Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY -Value $line }
    if ($summary.outcome -notin 'Completed','Passed' -or [int]$counts.total -lt 1 -or
        [int]$counts.total -ne [int]$counts.passed -or [int]$counts.notExecuted -ne 0) {
        $failed = $true
    }
}
if ($failed) { throw 'Both test suites must run with no failures or skips.' }
