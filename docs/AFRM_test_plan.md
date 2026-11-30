## Requirements

| Requirement    | Planned Verification                                                                                                       |
| -------------- | -------------------------------------------------------------------------------------------------------------------------- |
| FR-01, FR-02   | Load valid JSON. Try invalid JSON and a duplicate flight ID and rerun invalid input tests                                  |
| FR-03          | Check fuel components against the v1.0.0 tests. Check estimated range against docs/expected_values.xlsx.                   |
| FR-04, FR-05   | Check status boundaries. Compare all flight IDs, statuses, fuel values, ranges and displayed units before and after change |
| NFR-01, NFR-02 | Call Core without file or console access. Check locked restore, Release build and CI results                               |
| NFR-03         | Time the complete app on the 20 flights. Calculation timed separately                                                      |
## Suspected Issue and Impact
AFRM may use spare fuel from the planned trip when estimating maximum range. TR-01 will check whether the reported range requires more fuel than was loaded.

A user would use AFRM before a flight to decide whether the planned distance is achievable with the fuel loaded. An overestimated range has the highest impact because the user could accept an infeasible plan. An underestimated range could cause unnecessary replanning and cause excess time and money to be spent. Rejecting a valid input has a lower impact because the user sees the error before relying on a result.

Therefore, range and fuel rule boundaries receive the most testing. Coverlet will measure coverage of AFRM.Core. The aim is to test every branch of the spare fuel and range logic. Existing tests and  manual checks cover input handling and display.
## Methods
- A to E used to check both spare rules, the switch point and insufficient fuel. These cases cover the main situations, but only at selected inputs.
- Compare each range with the spreadsheet to check the maximum. This depends on the spreadsheet inputs and formulas being correct.
- Evaluate each positive reported range. A fuel deficit shows the range is too high. A short range could still pass so the spreadsheet comparison is also needed.
- Use F at 600, 625 and 650NM to test around switch point. Required fuel must never fall, although a consistently wrong calculation could still pass.
- Rerun the original 35 tests to catch changes to existing behaviour. They only cover the conditions already tested.
- Run the app manually to check invalid-file errors and the output for all 20 flights
## Test levels
Unit tests call FuelCalculator.Calculate() directly. System checks run the console app using JSON files and inspect output and exit code.
## Environment
Baseline Tag: v1.0.0

Machine: Dell Precision 5470, Windows 11, .NET SDK 10.0.401.

Dependencies: Microsoft.NET.Test.Sdk 17.14.1, xUnit 2.9.3 and Visual Studio runner 3.1.4, coverlet.collector 10.1.1 

Application inputs: aircraft.json and flights.json

TR-01 indicates pre-change and TR-02 indicates post-change.

Run:
```
$record = 'TR-01'
dotnet restore AFRM.slnx --locked-mode
dotnet build AFRM.slnx -c Release --no-restore
dotnet test AFRM.slnx -c Release --no-build --no-restore --logger trx --results-directory "docs/evidence/$record" --collect:"XPlat Code Coverage"
```

Same environment should be used before and after the change for reproducibility.

Run the app five times from launch to exit. Include file loading and console output. Save all five times and compare the mean with the one second target.

For Calculate(), untimed JIT warm-up passes are run first. 1000 runs are then executed 5 times to find the mean and range values for execution time per scenario. 
## Cases
Use the flight inputs in `docs/expected_values.xlsx` for A to E

| Case                 | Check                                                                                           | Expected result                                                                                        | Predicted Outcome |
| -------------------- | ----------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------ | ----------------- |
| A: S-020             | Minimum spare applies                                                                           | 616.25NM                                                                                               | Pass              |
| B: S-005             | The 5% spare grows with distance                                                                | 964.68 NM                                                                                              | Range too high    |
| C: Rule change       | Spare switches from minimum to 5%                                                               | 750 NM                                                                                                 | Range too high    |
| D: Low fuel          | Only 1100 kg loaded                                                                             | 0NM and INSUFFICIENT_FUEL                                                                              | Pass              |
| E: Switch point      | Both spare rules give the same amount                                                           | 625 NM                                                                                                 | Pass              |
| F: Longer flight     | Use E at 600, 625 and 650NM                                                                     | Required fuel never falls                                                                              | Pass              |
| G: OK range          | Add 500 kg to A, B, C and E, giving loads of 6110, 7800, 5700 and 5000kg. Plan at each OK range | OK ranges within 0.01NM of 616.25, 964.68, 750 and 625NM. Fuel left at least 500kg - 1mg and status OK | Pass after CR-01  |
| H: OK range limit    | Run D with 1600kg and compare both ranges for D and all four G cases                            | D returns 0NM OK range. OK range never exceeds estimated range                                         | Pass after CR-01  |
| I: Invalid fuel rule | Give the search a rule where required fuel drops as distance increases                          | The search reports an error                                                                            | Pass after CR-01  |
| J: Maximum range     | Plan B at its estimated range, then 0.01NM further.                                             | Fuel left at least -1mg at the returned range and less than -1mg at the longer distance.               | Pass after CR-01  |

The original 35 tests passed in Debug and Release.
## Acceptance criteria
- Range is within 0.01 NM of the spreadsheet value
- At any positive reported range, fuel left is above -1mg
- In TR-01, case E left -0.0000000000000000000000001kg at the exact switch point due to decimal rounding. This is far below 1 mg.
- For D, the original flight returns 0NM and INSUFFICIENT_FUEL without error
- Across all 20 flights, statuses and non-range fuel values stay the same
## Methodology
Hybrid approach: establish baseline, test it (TR-01), specify the change (CR-01), implement in reviewed commits and verify finished change (TR-02).
## Evidence

| Record | Save                                                                                                                        | Location             |
| ------ | --------------------------------------------------------------------------------------------------------------------------- | -------------------- |
| TR-01  | Baseline capture, actual A to F and regression results, console output, debugger capture, coverage, timings and environment | docs/evidence/TR-01/ |
| CR-01  | TR-01 finding, acceptance criteria, design decision, issue and PR                                                           | docs/CR-01.md        |
| TR-02  | Tested commit and CI link, test results, Core line and branch coverage, before and after outputs and timings                | docs/evidence/TR-02/ |