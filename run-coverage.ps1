# Unit + integration tests with code coverage for TimeCrunch.Models and TimeCrunch.Services
# (scope set in coverlet.runsettings), then an HTML report and a text summary.
# Usage (from the folder that holds TimeCrunch.slnx):  .\run-coverage.ps1

$results = "TestResults/coverage"
if (Test-Path $results) { Remove-Item $results -Recurse -Force }

dotnet test TimeCrunch.Tests --collect:"XPlat Code Coverage" --settings coverlet.runsettings --results-directory $results
if ($LASTEXITCODE -ne 0) { Write-Host "Some tests failed; coverage below is from this run." -ForegroundColor Yellow }

# ReportGenerator turns the Cobertura XML into HTML; installed once as a global tool.
if (-not (Get-Command reportgenerator -ErrorAction SilentlyContinue)) {
    dotnet tool install --global dotnet-reportgenerator-globaltool
    $env:PATH += ";$env:USERPROFILE\.dotnet\tools"
}

reportgenerator "-reports:$results/**/coverage.cobertura.xml" "-targetdir:$results/report" "-reporttypes:Html;TextSummary"

Get-Content "$results/report/Summary.txt"
Write-Host "`nFull report: $results/report/index.html" -ForegroundColor Cyan
