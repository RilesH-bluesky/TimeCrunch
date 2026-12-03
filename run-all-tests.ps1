# Runs all four test levels and prints a pass/fail table for the metrics report.
# Usage (from the folder that holds TimeCrunch.slnx):
#   .\run-all-tests.ps1            # headless
#   .\run-all-tests.ps1 -Headed    # watch the browser (system + acceptance), e.g. for the demo
param([switch]$Headed)

$results = "TestResults"
if (Test-Path $results) { Remove-Item $results -Recurse -Force }
if ($Headed) { $env:HEADED = "1" } else { Remove-Item Env:HEADED -ErrorAction SilentlyContinue }

dotnet build TimeCrunch.slnx
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$levels = @(
    @{ Name = "Unit";        Project = "TimeCrunch.Tests";           Filter = "FullyQualifiedName~TimeCrunch.Tests.Unit" },
    @{ Name = "Integration"; Project = "TimeCrunch.Tests";           Filter = "FullyQualifiedName~TimeCrunch.Tests.Integration" },
    @{ Name = "System";      Project = "TimeCrunch.SystemTests";     Filter = "" },
    @{ Name = "Acceptance";  Project = "TimeCrunch.AcceptanceTests"; Filter = "" }
)

foreach ($level in $levels) {
    Write-Host "`n=== $($level.Name) tests ===" -ForegroundColor Cyan
    $testArgs = @($level.Project, "--no-build", "--results-directory", "$results/$($level.Name)",
              "--logger", "trx;LogFileName=$($level.Name).trx")
    if ($level.Filter) { $testArgs += @("--filter", $level.Filter) }
    if ($level.Name -in @("Unit", "Integration")) { $testArgs += @("--collect:XPlat Code Coverage") }
    dotnet test @args
}

# Summary from the .trx counters
Write-Host "`n=== Summary ===" -ForegroundColor Cyan
$rows = foreach ($level in $levels) {
    $trx = Get-ChildItem "$results/$($level.Name)" -Filter *.trx -Recurse | Select-Object -First 1
    if ($trx) {
        [xml]$xml = Get-Content $trx.FullName
        $c = $xml.TestRun.ResultSummary.Counters
        [pscustomobject]@{ Level = $level.Name; Total = [int]$c.total; Passed = [int]$c.passed; Failed = [int]$c.failed
                           "Pass %" = if ([int]$c.total) { [math]::Round(100 * [int]$c.passed / [int]$c.total, 1) } else { 0 } }
    }
}
$rows | Format-Table -AutoSize
Write-Host "Coverage files (unit/integration): $results/Unit and $results/Integration (coverage.cobertura.xml)"
Write-Host "Acceptance living documentation: TimeCrunch.AcceptanceTests/bin/Debug/net10.0/report/living_doc.html"
