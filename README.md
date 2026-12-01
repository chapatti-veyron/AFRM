## AFRM
The AFRM calculates fuel requirements and estimated range, then classifies flights using  available fuel amounts.
## Requirements

| ID     | Requirement                                                                                                                                                                                                                                              | Verification Method      |
| ------ | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------ |
| FR-01  | Load only valid aircraft and flight data                                                                                                                                                                                                                 | Manual Check             |
| FR-02  | Reject invalid input values                                                                                                                                                                                                                              | Automated Tests          |
| FR-03  | Calculate fuel components, total required fuel and estimated range using the spare fuel required at that distance. Report the OK range, the furthest distance that preserves the warning buffer (500 kg with the supplied settings). Revised under CR-01 | Automated Tests          |
| FR-04  | Classify flights as OK, MARGINAL or INSUFFICIENT_FUEL                                                                                                                                                                                                    | Automated Tests          |
| FR-05  | Output results for each flight                                                                                                                                                                                                                           | Manual Check             |
| NFR-01 | Isolate calculation logic from input and output                                                                                                                                                                                                          | Automated Tests          |
| NFR-02 | Support reproducible builds using shared settings and locked dependencies.                                                                                                                                                                               | CI Pipeline              |
| NFR-03 | Process the  dataset in under one second                                                                                                                                                                                                                 | Performance Measurements |

## Prerequisites
- .NET SDK 10.0.401, specified in global.json
- Windows x64
- Visual Studio 2026 (development)
## Build, Run and Test
Commands to restore, build, run and test:

```
dotnet restore AFRM.slnx --locked-mode
dotnet build AFRM.slnx -c Release --no-restore
dotnet run --project AFRM.App -c Release --no-build --no-restore
dotnet test AFRM.slnx -c Release --no-build --no-restore
```

Calculation timing harness in solution folder:

```
dotnet run --project AFRM.Timing -c Release
```

Coverage supported tests:

```
dotnet test AFRM.slnx -c Release --no-build --no-restore --collect:"XPlat Code Coverage"
```
## Project Structure
- AFRM.Core: aircraft settings, input validation, fuel calculations and status rules.
- AFRM.App: loads JSON data and prints results.
- AFRM.Tests: boundary checks, invalid-input and range tests.
- AFRM.Timing: measures time taken for FuelCalculator.Calculate() on given flights.
- docs: contains test plan, expected values spreadsheet, CR-01 and test evidence.
## Status Rules
Required fuel includes the 30min reserve and spare fuel, based on CAA regulations.

MARGINAL means the leftover fuel is below 15mins of waiting fuel
## Input Data
flights.json settings: flight IDs, distances in nautical miles, wind in knots, ground time in minutes and fuel quantities in kilograms. Positive wind represents a tailwind and negative wind represents a headwind.

Flight data values were generated using AI.

aircraft.json settings: speed in knots, capacity in kg, fuel consumption in kg/hour, contingency percentage and reserve and warning times in minutes.
## Assumptions
- Fuel consumption and wind are constant.
- The backup route uses the main route’s wind and fuel usage rate.
- Estimated range and OK range are rounded down to 0.1 NM for display. Calculations use the unrounded values.
## Verification
The test plan in `docs/AFRM_test_plan.md` covers automated calculator tests and manual checks of data loading and console output. Baseline results are in TR-01 and results after CR-01 are in TR-02 (`docs/evidence/`)

GitHub Actions is configured to restore, build and test pull requests targeting main, and pushes to main. Merges are blocked for PRs failing the check

The recorded runtimes are stored in TR-01 and TR-02 (`docs/evidence/`)

The CR-01 assessment is in (`docs/CR-01.md`)
## Version history
- v1.0.0: App baseline.
- v1.1.0: CR-01 corrects estimated range, adds OK range and rounds both displayed ranges down to 0.1 NM.
