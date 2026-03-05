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

## Chapter-curve v1 quick rerun (this session)

- Change scope:
  - `TableSceneInterface` world-offer generation is now chapter-biased for stake/power/reward.
- Execute method:
  - `RegressionBatchPlayModeRunner.RunRegression100StrictBatch`
- Result:
  - `PASS`
- Evidence (`Logs/regression_batch_100_strict_20260304_chaptercurve_v1_rerun.log`):
  - `[RegressionReport] rounds=100, avgTurnActions=4.91, avgLinkage=4.19, longRound=0(0.00%)`
  - `[RegressionReport] dominantLinkage=Betting:+PRS/M+1:135 (43.55%), totalLinkageWeight=310`
  - `[RegressionReport] Strict gate passed.`
- Dataset:
  - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_100_20260304_192215_round.csv`
  - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_100_20260304_192215_session.csv`
- Coverage note:
  - chapter distribution in this sample is `chapter=1` only; chapter 2/3 validation needs longer run or dedicated warm-start batch.

## Chapter warm-start strict reruns (this session)

- Runner update:
  - `RegressionBatchPlayModeRunner` now supports chapter warm-start execute methods:
    - `RunRegression100StrictBatchFromChapter2`
    - `RunRegression100StrictBatchFromChapter3`
    - `RunRegression300StrictBatchFromChapter2`
    - `RunRegression1000StrictBatchFromChapter2`
  - warm-start is injected once in PlayMode before table challenge generation and logged as:
    - `[RegressionBatch] Warm-start applied: chapter=..., bossPoint=.../...`

- Chapter 2 strict rerun:
  - Execute method:
    - `RegressionBatchPlayModeRunner.RunRegression100StrictBatchFromChapter2`
  - Result:
    - `PASS`
  - Evidence (`Logs/regression_batch_100_strict_chapter2_20260304_201731.log`):
    - `[RegressionReport] rounds=100, avgTurnActions=4.25, avgLinkage=3.66, longRound=0(0.00%)`
    - `[RegressionReport] Strict gate passed.`
  - Dataset:
    - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_100_20260304_201819_round.csv`
    - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_100_20260304_201819_session.csv`
  - Distribution check:
    - `chapter=2, rounds=100`
    - `is_boss=0, rounds=100`

- Chapter 3 strict rerun:
  - Execute method:
    - `RegressionBatchPlayModeRunner.RunRegression100StrictBatchFromChapter3`
  - Result:
    - `PASS`
  - Evidence (`Logs/regression_batch_100_strict_chapter3_20260304_202245.log`):
    - `[RegressionReport] rounds=100, avgTurnActions=4.58, avgLinkage=3.98, longRound=0(0.00%)`
    - `[RegressionReport] Strict gate passed.`
  - Dataset:
    - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_100_20260304_202325_round.csv`
    - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_100_20260304_202325_session.csv`
  - Distribution check:
    - `chapter=3, rounds=100`
    - `is_boss=0, rounds=100`

- Coverage conclusion:
  - chapter coverage for strict validation now includes chapter 1/2/3 samples.
  - boss-table sample density is still low in these warm-start runs (`is_boss=0`) and should be tracked separately if boss-specific pacing is a gate.

## TurnFlow NRE guard rerun (this session)

- Change scope:
  - `TurnFlow.GetCurCharacter` dice branch now guards null player/npc references and dealer-state access.
  - `GetFirstBetActorForStreet` dealer-state access now tolerates missing save snapshot.
- Execute method:
  - `RegressionBatchPlayModeRunner.RunRegression100StrictBatchFromChapter2`
- Result:
  - `PASS`
- Evidence (`Logs/regression_batch_100_strict_chapter2_turnflowfix_20260304_204630.log`):
  - `[RegressionReport] rounds=100, avgTurnActions=5.11, avgLinkage=4.43, longRound=0(0.00%)`
  - `[RegressionReport] Strict gate passed.`
  - comparison: previous chapter2 warm-start run (`Logs/regression_batch_100_strict_chapter2_20260304_201731.log`) had `NullReferenceException=3`
  - `NullReferenceException` count in this log: `0`
- Dataset:
  - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_100_20260304_204721_round.csv`
  - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_100_20260304_204721_session.csv`

## Long-run strict rerun (1000 rounds, this session)

- Execute method:
  - `RegressionBatchPlayModeRunner.RunRegression1000StrictBatchFromChapter2`
- Invocation note:
  - for this playmode-driven runner, batch invocation must not include `-quit`; otherwise Unity exits right after method return and the run does not advance.
- Result:
  - `PASS`
- Evidence (`Logs/regression_batch_1000_strict_chapter2_retry2_20260304_214601.log`):
  - `[RegressionBatch] Target rounds reached (1000), exiting PlayMode. roundCsv=1000, sessionCsv=1000`
  - `[RegressionReport] rounds=1000, avgTurnActions=4.88, avgLinkage=4.23, longRound=0(0.00%)`
  - `[RegressionReport] Strict gate passed.`
  - `[RegressionBatch] Strict gate passed.`
- Dataset:
  - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_1000_20260304_214641_round.csv`
  - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_1000_20260304_214641_session.csv`
- Runtime stability check:
  - `NullReferenceException=0`
  - `Fatal Error / Aborting batchmode due to failure = 0`
- Distribution check:
  - `chapter=1, rounds=1000`
  - `is_boss=0, rounds=1000`
- Coverage note:
  - this long-run sample passed strict gate and stability, but chapter2 warm-start was not retained across the run and boss-table density remained `0`; keep chapter/boss coverage as a separate follow-up gate.

## Warm-start retention fix reruns (this session)

- Change scope:
  - `RegressionBatchPlayModeRunner.TryApplyWarmStart` changed from one-shot to sticky re-apply policy in world state:
    - re-apply when chapter falls below warm-start chapter or boss point/threshold drops below warm-start target.
    - keep optional player chip top-up behavior intact.
  - Goal: keep chapter warm-start effective in long strict runs with frequent bankruptcy/restart loops.

- Chapter2 strict rerun after sticky fix (`100`):
  - Execute method:
    - `RegressionBatchPlayModeRunner.RunRegression100StrictBatchFromChapter2`
  - Result:
    - `PASS`
  - Evidence (`Logs/regression_batch_100_strict_chapter2_stickywarmstart_20260304_224704.log`):
    - `[RegressionReport] rounds=100, avgTurnActions=5.26, avgLinkage=4.72, longRound=0(0.00%)`
    - `[RegressionReport] Strict gate passed.`
  - Dataset:
    - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_100_20260304_224756_round.csv`
    - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_100_20260304_224756_session.csv`
  - Distribution check:
    - `chapter=2, rounds=100`
    - `is_boss=0, rounds=100`
  - Stability:
    - `NullReferenceException=0`

- Chapter2 strict rerun after sticky fix (`300`):
  - Execute method:
    - `RegressionBatchPlayModeRunner.RunRegression300StrictBatchFromChapter2`
  - Result:
    - `PASS`
  - Evidence (`Logs/regression_batch_300_strict_chapter2_stickywarmstart_20260304_225419.log`):
    - `[RegressionReport] rounds=300, avgTurnActions=4.45, avgLinkage=3.83, longRound=0(0.00%)`
    - `[RegressionReport] Strict gate passed.`
  - Dataset:
    - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_300_20260304_225458_round.csv`
    - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_300_20260304_225458_session.csv`
  - Distribution check:
    - `chapter=2, rounds=300`
    - `is_boss=0, rounds=300`
  - Stability:
    - `NullReferenceException=0`

- Chapter2 long-run strict rerun after sticky fix (`1000`):
  - Execute method:
    - `RegressionBatchPlayModeRunner.RunRegression1000StrictBatchFromChapter2`
  - Result:
    - `PASS`
  - Evidence (`Logs/regression_batch_1000_strict_chapter2_stickywarmstart_20260304_230822.log`):
    - `[RegressionBatch] Target rounds reached (1000), exiting PlayMode. roundCsv=1000, sessionCsv=1000`
    - `[RegressionReport] rounds=1000, avgTurnActions=4.70, avgLinkage=4.05, longRound=0(0.00%)`
    - `[RegressionReport] Strict gate passed.`
  - Dataset:
    - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_1000_20260304_230903_round.csv`
    - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_1000_20260304_230903_session.csv`
  - Distribution check:
    - `chapter=2, rounds=1000`
    - `is_boss=0, rounds=1000`
  - Stability:
    - `NullReferenceException=0`
    - `Fatal Error / Aborting batchmode due to failure = 0`

- Coverage conclusion update:
  - chapter2 warm-start retention is now validated in `100/300/1000` strict cadence.
  - boss-table density is still `0` in these samples; boss-specific pacing coverage remains a separate follow-up gate.

## Boss-ready strict coverage rerun (this session)

- Execute method:
  - `RegressionBatchPlayModeRunner.RunRegression300StrictBatchFromChapter2BossReady`
- Result:
  - `PASS`
- Evidence (`Logs/regression_batch_300_strict_chapter2_bossready_stickywarmstart_20260304_234626.log`):
  - `[RegressionReport] rounds=300, avgTurnActions=6.53, avgLinkage=4.99, longRound=0(0.00%)`
  - `[RegressionReport] aiLevels=Boss:300`
  - `[RegressionReport] Strict gate passed.`
- Dataset:
  - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_300_20260304_234705_round.csv`
  - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_300_20260304_234705_session.csv`
- Distribution check:
  - `chapter=2, rounds=300`
  - `is_boss=1, rounds=300`
- Stability:
  - `NullReferenceException=0`
  - `Fatal Error / Aborting batchmode due to failure = 0`

- Coverage conclusion:
  - chapter2 strict cadence now has both:
    - standard lane (`is_boss=0`) with `100/300/1000` retention evidence.
    - boss-ready lane (`is_boss=1`) with `300` strict evidence.

## Chapter pacing closure follow-up (2026-03-05)

- Change scope:
  - `RegressionBatchPlayModeRunner` chapter-lane warm-start now includes minimum player chips to prevent low-stake collapse:
    - chapter2 lanes (`100/300/1000`): `minPlayerChips=2500`
    - chapter3 lane (`100`): `minPlayerChips=4000`
- Baseline issue before this change:
  - chapter2 baseline dataset `regression_100_20260305_080153_round.csv`: `avgStake=105`, top stake distribution `100:99, 600:1`
  - chapter3 baseline dataset `regression_100_20260305_075514_round.csv`: `avgStake=105`, top stake distribution `100:99, 600:1`
- Chapter2 rerun:
  - Execute method:
    - `RegressionBatchPlayModeRunner.RunRegression100StrictBatchFromChapter2`
  - Command:
    - `D:\UnityEditor\2022.3.62f2c1\Editor\Unity.exe -batchmode -nographics -projectPath d:\Projrct\CardGame_2D -executeMethod RegressionBatchPlayModeRunner.RunRegression100StrictBatchFromChapter2 -logFile d:\Projrct\CardGame_2D\Logs\regression_batch_100_strict_chapter2_pacingchips_20260305_081108.log`
  - Result:
    - `PASS` (`avgTurnActions=5.97`, `avgLinkage=4.82`, `longRound=0.00%`)
    - strict gate: `PASS`
  - Evidence:
    - `Logs/regression_batch_100_strict_chapter2_pacingchips_20260305_081108.log`
    - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_100_20260305_081154_round.csv`
  - Distribution check:
    - `chapter=2, rounds=100`
    - stake distribution: `1500:86, 600:5, 1000:4, 100:3, 300:2`
    - `avgStake=1369` (baseline `105`)
- Chapter3 rerun:
  - Execute method:
    - `RegressionBatchPlayModeRunner.RunRegression100StrictBatchFromChapter3`
  - Command:
    - `D:\UnityEditor\2022.3.62f2c1\Editor\Unity.exe -batchmode -nographics -projectPath d:\Projrct\CardGame_2D -executeMethod RegressionBatchPlayModeRunner.RunRegression100StrictBatchFromChapter3 -logFile d:\Projrct\CardGame_2D\Logs\regression_batch_100_strict_chapter3_pacingchips_20260305_081658.log`
  - Result:
    - `PASS` (`avgTurnActions=7.06`, `avgLinkage=5.47`, `longRound=0.00%`)
    - strict gate: `PASS`
  - Evidence:
    - `Logs/regression_batch_100_strict_chapter3_pacingchips_20260305_081658.log`
    - `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_100_20260305_081735_round.csv`
  - Distribution check:
    - `chapter=3, rounds=100`
    - stake distribution: `2500:92, 1500:8`
    - `avgStake=2420` (baseline `105`)
- Stability:
  - chapter2 and chapter3 logs both show:
    - `NullReferenceException=0`
    - `TargetInvocationException=0`
    - `Fatal Error / Aborting batchmode due to failure = 0`

## Teardown noise cleanup follow-up (2026-03-05)

- Code-side hardening added:
  - `BatchPlayModeTeardownNoiseGuard` now also forces `MMFeedbacks.GlobalMMFeedbacksActive=false` during batch runs and restores it at runner cleanup.
  - Runtime batch short-circuit for EventSystem normalization:
    - `GameManager.KeepEventSystemSceneScoped()`: skip when `Application.isBatchMode`.
    - `StartupBootstrap.EnsureSceneEventSystem(Scene scene)`: skip when `Application.isBatchMode`.
- Verification runs:
  - first invoke (with lock): `Logs/manual_acceptance_batchinvoke_20260305_002716.log`
    - key line: `It looks like another Unity instance is running with this project open.`
  - rerun after lock release (playmode batch runner, no `-quit`):
    - command:
      - `Unity.exe -batchmode -nographics -projectPath d:\Projrct\CardGame_2D -executeMethod ManualAcceptanceBatchRunner.RunContinueTimeoutAcceptanceBatch -logFile d:\Projrct\CardGame_2D\Logs\manual_acceptance_batchinvoke_noquit_20260305_003340.log`
    - result: `PASS` (milestones reached, process exit `0`)
    - evidence:
      - `[ManualAcceptance] PASS: milestones reached in playmode; stopping playmode for batch completion.`
      - `[ManualAcceptance] PASS: Continue chain reached deal/action/settlement and timeout lock check passed.`
- Noise comparison:
  - baseline log (`Logs/manual_acceptance_continue_timeout_noiseguard_v2_20260305_001452.log`):
    - `Assertion failed on expression: '!IsDestroying()' = 22`
    - `DestroyImmediate should not be called... = 32`
  - current log (`Logs/manual_acceptance_batchinvoke_noquit_20260305_003340.log`):
    - `Assertion failed on expression: '!IsDestroying()' = 11`
    - `DestroyImmediate should not be called... = 16`
  - `Loaded scene 'Temp/__Backupscenes/0.backup'` remained `1` in both runs.
- Conclusion:
  - teardown spam is reduced by about 50% and does not block regression signal reading.
  - residual assertions are accepted as non-blocking for this pass because plugin-script level teardown internals are outside current change scope.

## Final static suite snapshot rerun (2026-03-05)

- Command:
  - `powershell -ExecutionPolicy Bypass -File Tools/RunStaticSuite.ps1 -Mode Both`
- Result:
  - `PASS` (`core` + `strict`)
- Evidence:
  - `Logs/run_static_suite_core_20260305_083246.log`
  - `Logs/run_static_suite_strict_20260305_083246.log`
- Key metrics from both logs:
  - `[RegressionReport] rounds=100, avgTurnActions=7.06, avgLinkage=5.47, longRound=0(0.00%)`
  - `[RegressionReport] Core gate passed.`
  - `[RegressionReport] Strict gate passed.`
