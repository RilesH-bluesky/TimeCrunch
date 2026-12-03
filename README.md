**Requirements:** .NET 10 SDK, and internet access the first time (NuGet packages, and the
Playwright Chromium browser, which is downloaded automatically on the first UI test run).
All commands are PowerShell, run from the folder that contains `TimeCrunch.slnx`.

### 1. Get and build the project
```powershell
git clone https://github.com/RilesH-bluesky/TimeCrunch.git
cd TimeCrunch\TimeCrunch
dotnet build TimeCrunch.slnx
```

### 2. Run the application
```powershell
dotnet run --project TimeCrunch.csproj
```
Open http://localhost:5102 and create an account, or start with sample data and sign in as
**demo / Demo1234**:
```powershell
dotnet run --project TimeCrunch.csproj -- --seed-demo
```

### 3. Run all four test levels (174 tests, pass/fail summary per level)
```powershell
powershell -ExecutionPolicy Bypass -File .\run-all-tests.ps1
```

### 4. Or run each level on its own
```powershell
dotnet test TimeCrunch.Tests --filter "FullyQualifiedName~TimeCrunch.Tests.Unit"          # Unit (62)
dotnet test TimeCrunch.Tests --filter "FullyQualifiedName~TimeCrunch.Tests.Integration"   # Integration (34)
dotnet test TimeCrunch.SystemTests                                                       # System, Playwright (35)
dotnet test TimeCrunch.AcceptanceTests                                                   # Acceptance, Reqnroll (43)
```
The system and acceptance suites start the app themselves (ports 5199 and 5198, each with a
new temporary database), so it does not need to be running.

### 5. Code coverage (unit + integration, Models and Services)
```powershell
powershell -ExecutionPolicy Bypass -File .\run-coverage.ps1
```
The summary is printed; the full report is at `TestResults\coverage\report\index.html`.

### 6. Optional
```powershell
# Watch one acceptance scenario run in a visible browser
$env:HEADED="1"; dotnet test TimeCrunch.AcceptanceTests --filter "Name~AGoalWithFourTasksOneOfThemDone"; Remove-Item Env:HEADED

# Regenerate the requirements traceability matrix (docs\TRACEABILITY.md); needs Python 3
python tools\traceability.py
```