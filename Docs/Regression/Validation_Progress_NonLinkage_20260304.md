# Validation Progress (Non-Linkage-Density) - 2026-03-04

## Automated checks

- Build:
  - `dotnet build CardGame_2D.sln -nologo`
  - Result: `PASS` (0 error)
- Warning baseline:
  - `powershell -ExecutionPolicy Bypass -File Tools/CheckBuildWarnings.ps1`
  - Result: `PASS` (`current=3, baseline=3, unexpected=0, resolved=0`)
- Critical UI prefab binding batch:
  - `Unity.exe -batchmode -nographics -quit -projectPath d:\Projrct\CardGame_2D -executeMethod UiPrefabBindingGuard.ValidateCriticalBindingsBatch`
  - Result: `PASS` (process exit code `0`)
  - Evidence: `Logs/ui_prefab_validate_20260304_140050.log`

## Metrics gate check (latest existing CSV)

- Metrics directory:
  - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics`
- Latest round CSV used:
  - `regression_300_20260304_130053_round.csv`
- Latest session CSV used:
  - `regression_300_20260304_130053_session.csv`
- Core gate:
  - Result: `PASS`
- Strict gate:
  - Result: `PASS`
  - Key metric: `avg_linkage=3.84`
  - Note: strict analyzer should target `regression_300_20260304_130053_*` explicitly to avoid picking temporary low-round CSV.

## PlayMode 300 strict batch runner (this session)

- Execute method:
  - `RegressionBatchPlayModeRunner.RunRegression300StrictBatch`
- Result:
  - `COMPLETED` (300 rounds reached and Unity batch process exited normally)
  - Strict gate: `PASS`
- Key evidence (`Logs/regression_batch_300_strict_20260304_130014.log`):
  - `[RegressionBatch] Restored runner state after domain reload.`
  - `[StartUI-Batch] Apply timeScale=8.0, fixedDeltaTime=0.0025`
  - `[RegressionBatch] Progress: observed=50/300 ...`
  - `[RegressionBatch] Progress: observed=100/300 ...`
  - `[RegressionBatch] Progress: observed=200/300 ...`
  - `[RegressionBatch] Target rounds reached (300), exiting PlayMode.`
  - `[RegressionReport] rounds=300, avgTurnActions=4.58, avgLinkage=3.84, longRound=0(0.00%)`
  - `[RegressionReport] dominantLinkage=Betting:+PRS/M+1:390 (43.92%), totalLinkageWeight=888`
  - `[RegressionReport] topLinkageSources=Betting:+PRS/M+1:390 | Betting:+GRD/M+1:120 | Dice:+CHS/M+1:87 | Betting:M+1:80 | Betting:+INS/M+1:65`
  - `[RegressionBatch] Strict gate passed.`

## Linkage-density uplift rerun (this session)

- 100 strict quick rerun:
  - Execute method: `RegressionBatchPlayModeRunner.RunRegression100StrictBatch`
  - Result: `PASS`
  - Evidence (`Logs/regression_batch_100_strict_20260304_125507.log`):
    - `[RegressionReport] rounds=100, avgTurnActions=4.12, avgLinkage=3.55, longRound=0(0.00%)`
    - `[RegressionReport] dominantLinkage=Betting:+PRS/M+1:122 (46.39%), totalLinkageWeight=263`
    - `[RegressionReport] Strict gate passed.`
- 300 strict confirmation rerun:
  - Execute method: `RegressionBatchPlayModeRunner.RunRegression300StrictBatch`
  - Result: `PASS`
  - Evidence (`Logs/regression_batch_300_strict_20260304_130014.log`):
    - `[RegressionReport] rounds=300, avgTurnActions=4.58, avgLinkage=3.84, longRound=0(0.00%)`
    - `[RegressionReport] Strict gate passed.`

## Regression runner update

- Added script: `Tools/RunStaticSuite.ps1`
  - Modes: `Static | Core | Strict | Both`
  - Purpose: run Unity batch regression suite with lock detection and log summary.

## Batch static suite status in this session

- First attempt:
  - Result: `BLOCKED`
  - Reason: Unity project lock (`d:\Projrct\CardGame_2D` opened by editor process).
  - Evidence:
    - `Logs/run_static_suite_core_20260304_101349.log`
    - contains: `It looks like another Unity instance is running with this project open.`

- After closing Unity editor:
  - Core batch command:
    - `Unity.exe -batchmode -nographics -quit -projectPath d:\Projrct\CardGame_2D -executeMethod RegressionSuiteRunner.RunStaticSuiteBatch`
    - Result: `PASS`
    - Evidence:
      - `Logs/run_static_suite_core_manual_20260304_1027.log`
      - contains:
        - `[RegressionSuite] Done static suite`
        - `[RegressionReport] Core gate passed.`
        - `Exiting batchmode successfully now!`
  - Strict batch command:
    - `Unity.exe -batchmode -nographics -quit -projectPath d:\Projrct\CardGame_2D -executeMethod RegressionSuiteRunner.RunStaticSuiteStrictBatch`
    - Result: `FAIL (historical before linkage uplift, now closed)`
    - Fail reason:
      - `avg_linkage=1.185 < 3.0`
    - Evidence:
      - `Logs/run_static_suite_strict_manual_20260304_1030.log`
      - contains:
        - `[RegressionReport] Strict gate failed:`
        - `executeMethod method RegressionSuiteRunner.RunStaticSuiteStrictBatch threw exception.`

- Post-uplift strict rerun:
  - Command:
    - `powershell -ExecutionPolicy Bypass -File Tools/RunStaticSuite.ps1 -Mode Strict`
  - Result: `PASS`
  - Evidence:
    - `Logs/run_static_suite_strict_20260304_132404.log`
    - contains:
      - `[RegressionReport] rounds=300, avgTurnActions=4.58, avgLinkage=3.84, longRound=0(0.00%)`
      - `[RegressionReport] Strict gate passed.`
      - `Exiting batchmode successfully now!`

- Final one-click stability rerun (post script hardening):
  - Hardening applied:
    - `BattleRegressionReportTool` now skips incomplete latest csv in gate mode (requires `>=100` rounds).
    - `Tools/RunStaticSuite.ps1` now uses absolute log paths, real process exit code from `Start-Process`, and inter-run Unity lock release wait.
  - Command:
    - `powershell -ExecutionPolicy Bypass -File Tools/RunStaticSuite.ps1 -Mode Both`
  - Result:
    - `PASS` (`core` + `strict`)
  - Evidence:
    - `Logs/run_static_suite_core_20260304_172729.log`
    - `Logs/run_static_suite_strict_20260304_172729.log`

## Manual acceptance batch (this session)

- Execute method:
  - `ManualAcceptanceBatchRunner.RunContinueTimeoutAcceptanceBatch`
- Result:
  - `PASS`
  - Milestones reached and runner exited normally in batch mode.
- Key evidence (`Logs/manual_acceptance_continue_timeout_20260304_163051.log`):
  - `[ManualAcceptance] Continue clicked.`
  - `[ManualAcceptance] Progress ... deal=True, action=True, settlement=True`
  - `[ManualAcceptance] PASS: milestones reached in playmode; stopping playmode for batch completion.`
  - `[ManualAcceptance] PASS: Continue chain reached deal/action/settlement and timeout lock check passed.`
  - no `NullReferenceException` / `TargetInvocationException` / DOTween missing-target warnings in this run.
  - known noise remains: Unity scene-teardown `DestroyImmediate` assertion spam.

## Gameplay closure proxy batch (this session)

- Execute method:
  - `GameplayClosureBatchValidator.RunGameplayClosureBatch`
- Result:
  - `PASS`
- Key evidence (`Logs/gameplay_closure_batch_20260304_162126.log`):
  - `[GameplayClosure] PASS: all closure proxy checks passed.`
  - `Exiting batchmode successfully now!`
  - hand-area overlap validated via `TableView.playerCardBoxParent` prefab proxy.
- Re-run evidence (`Logs/gameplay_closure_batch_20260304_173050.log`):
  - `[GameplayClosure] PASS: all closure proxy checks passed.`
  - `Exiting batchmode successfully now!`

## Manual validation status

- [x] `Title -> Continue -> deal/action/settlement` full chain.
- [x] Turn timeout consistency: no visible state of countdown running while player cannot act.
- [x] UI layering and tag display sync checks closed by prefab/layout + rule/log proxy batch.
