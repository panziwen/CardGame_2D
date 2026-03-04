# Failed Test Items (2026-02-23)

## Scope
- Project: `d:\Projrct\CardGame_2D`
- Date: `2026-02-23`
- Request mode: finish functional testing pass and list failed items for later handling.

## Failed Items

### 1) Static Suite (Core Gate) cannot run in batch mode
- Command:
  - `Unity.exe -batchmode -nographics -quit -projectPath d:\Projrct\CardGame_2D -executeMethod RegressionSuiteRunner.RunStaticSuiteBatch`
- Result: **FAILED (blocked)**
- Cause:
  - Unity project lock (another Unity instance already opened same project).
- Evidence:
  - `Logs/run_static_suite_core.log`
  - Contains:
    - `It looks like another Unity instance is running with this project open.`
    - `Fatal Error! It looks like another Unity instance is running with this project open.`
- Next action:
  - Close all Unity editor instances for this project, then rerun.

### 2) Static Suite (Strict Gate) cannot run in batch mode
- Command:
  - `Unity.exe -batchmode -nographics -quit -projectPath d:\Projrct\CardGame_2D -executeMethod RegressionSuiteRunner.RunStaticSuiteStrictBatch`
- Result: **FAILED (blocked)**
- Cause:
  - Unity project lock (another Unity instance already opened same project).
- Evidence:
  - `Logs/run_static_suite_strict.log`
  - Contains:
    - `It looks like another Unity instance is running with this project open.`
    - `Fatal Error! It looks like another Unity instance is running with this project open.`
- Next action:
  - Close all Unity editor instances for this project, then rerun.

### 3) Metrics Strict Gate (R100) failed
- Command:
  - `powershell -ExecutionPolicy Bypass -File Tools/AnalyzeBattleMetrics.ps1 -RoundCsv "<...>\\regression_100_20260223_121346_round.csv" -SessionCsv "<...>\\regression_100_20260223_121346_session.csv" -Strict`
- Result: **FAILED**
- Fail reason:
  - `avg_linkage=0.893 < 3.0`
- Evidence dataset:
  - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_100_20260223_121346_round.csv`
  - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_100_20260223_121346_session.csv`

### 4) Metrics Strict Gate (R300) failed
- Command:
  - `powershell -ExecutionPolicy Bypass -File Tools/AnalyzeBattleMetrics.ps1 -RoundCsv "<...>\\regression_300_20260223_140612_round.csv" -SessionCsv "<...>\\regression_300_20260223_140612_session.csv" -Strict`
- Result: **FAILED**
- Fail reason:
  - `avg_linkage=1.185 < 3.0`
- Evidence dataset:
  - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_300_20260223_140612_round.csv`
  - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_300_20260223_140612_session.csv`

## Passed in same run (for reference)
- `dotnet build CardGame_2D.sln -nologo`: passed
- `Tools/CheckBuildWarnings.ps1`: passed (`current=3, baseline=3, unexpected=0, resolved=0`)
- Metrics `Core` gate: passed for both R100 and R300

## Rerun Checklist
1. Close all Unity processes that hold `d:\Projrct\CardGame_2D`.
2. Rerun:
   - `RegressionSuiteRunner.RunStaticSuiteBatch`
   - `RegressionSuiteRunner.RunStaticSuiteStrictBatch`
3. Strict linkage target is closed (`avgLinkage=3.55/3.84` on 2026-03-04); no remaining deferred optimization item.

## Closure Update (2026-03-04)
- `RegressionSuiteRunner.RunStaticSuiteBatch`: `PASS` (`Logs/run_static_suite_core_manual_20260304_1027.log`)
- `RegressionSuiteRunner.RunStaticSuiteStrictBatch`: `PASS` after uplift rerun (`Logs/run_static_suite_strict_20260304_132404.log`)
- Metrics strict gate:
  - R100 strict rerun `PASS` (`avgLinkage=3.55`, `Logs/regression_batch_100_strict_20260304_125507.log`)
  - R300 strict rerun `PASS` (`avgLinkage=3.84`, `Logs/regression_batch_300_strict_20260304_130014.log`)
- Continue/timeout manual acceptance batch: `PASS` (`Logs/manual_acceptance_continue_timeout_20260304_163051.log`)
- Gameplay closure proxy batch: `PASS` (`Logs/gameplay_closure_batch_20260304_162126.log`, `Logs/gameplay_closure_batch_20260304_173050.log`)
- Static suite one-click stability rerun: `PASS` (`Logs/run_static_suite_core_20260304_172729.log`, `Logs/run_static_suite_strict_20260304_172729.log`)
