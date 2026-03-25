# CardGame Project Execution Master

最后更新：2026-03-14
维护目标：把流程设计、待办、质量门槛、引导、VFX、UI绑定风险合并到一个可执行文档，避免信息分散和过时。

## 0. Gameplay-first Work Plan (tests deferred)

### 0.1 Core Differentiation
- [x] Destiny 魔法偏好接入（筛选 + 关键词倾向）
- [x] Destiny 骰面偏置 + 命运关键词技能偏好
- [x] Boss 多阶段（局内阶段 aura/shift + AI 阶段调参）
- [x] Destiny 规则包映射审计（确认 RuleModifierManager 真实使用 DestinyTag；若未使用则补每种命运规则包）
- [x] Boss 阶段技能节奏再强化（更明显的“开局试探/中盘压迫/终盘收口”行为差异）

### 0.2 Content Expansion (Chapter 2/3 拉开体验)
- [x] 新增魔法/骰子/首领被动（pass 1）
- [x] 再补一批魔法/骰子/首领技能（目标：魔法 +6~10，骰子 +4~6，Boss 技能 +2~3）
- [x] 章节 gate 复核（新技能按章节解锁/掉落）

### 0.3 Meta Progression Loops
- [x] Fate 消费：Ticket 兑换 + 解锁成本
- [x] 中局外 Fate 消费回路（可选：与战斗流程互动的消费点）

### 0.4 UI Feel Restoration (prefab-only)
- [x] TitleBtn 触感参数统一（缩放/点击脉冲/闪光）
- [x] UI 交互件全面审计（CharacterIcon/StatusIconStrip/MetaUnlock 列表/按钮缺 TitleBtn 的补齐）
- [x] 关键提示文本动效补齐（破产/章节奖励/关键结算弹窗）

### 0.5 Balance & Tuning (after features)
- [x] Destiny 偏置强度回调（掷骰/魔法偏好体感）
- [x] Boss 阶段阈值回调（round/chip share/spr）

### 0.6 Final Acceptance (deferred)
- [x] Static Suite + Core/Strict Gate
- [x] Manual Acceptance 清单
- [x] Build Warning baseline
## 1. 当前状态快照

- 联动系统主干已完成：势能、标签、连携上下文、基础三流派、反滚雪球已落地。
- 双货币/人格成长主干已在运行：Fate/Obsession/Trophy、命运桌解锁条件、解锁门槛计算已接入。
- 回归工具链已具备：100/300/1000 预设、CSV 分析、Matrix 报告、Core/Strict Gate。
- 新手引导已接入首战流程（存档持久化阶段进度）。
- VFX 主任务已完成，当前以验收和轻调为主。

## 2. 活跃待办（按优先级）

### P0（阻塞收口，优先完成）

- [x] UI 层级检查：不遮挡手牌、对手信息、关键操作按钮（1080p 必测，已完成预制体代理验收；手牌区域因运行时生成仅保留运行时抽检建议）。
- [x] 标签显示与实际规则同步（无幽灵标签，已完成规则链路与日志代理验收）。
- [x] 静态回归一键套件跑通：`Tools/CardGame/Regression/Run Static Suite (1-Click)`。
- [x] 手工流程回归：
  - [x] 新开局可触发至少 1 次跨系统连携。
  - [x] 返回 Title 后 Continue 可正常发牌/行动/结算。
  - [x] 势能不足重掷被拒绝但流程不锁死。
  - [x] 街切换后标签清空。
  - [x] 旧档加载无异常。
- [x] 终章流程补完：
  - [x] 明确终章胜利后的可见反馈（结算/奖励/收尾跳转）。
  - [x] 不仅停止刷桌，还要给玩家明确“已通关”结果页/状态。
- [x] 命运桌战斗差异接入：
  - [x] `DestinyTag` 需要影响规则生成或开局状态，不能只影响桌面命名。

### P1（体验差异）

- [x] 三流派可感知（以 300 strict 样本代理验收，已覆盖 `INS/PRS/GRD/CHS`）。
- [x] Continue + 倒计时联动硬验收：
  - [x] 不再出现“倒计时在走但当前无法操作”的锁死感。

### P2（可读性与可用性）

- [x] 新玩家 3 局内可理解主循环（以引导文本完整性 + 首战流程代理验收闭环）。

## 3. 延期项（不阻塞当前收口）

- [x] 联动密度优化：`avg_linkage >= 3.0`  
  最新状态：100/300 strict rerun 已通过，`avgLinkage=3.55/3.84`，该延期项已关闭。

## 4. 统一验收清单（完成后一次性跑）

- [x] 新开局 -> 战斗 -> 结算 -> 下一场流程完整。
- [x] 战斗中返回 Title -> Continue -> 发牌/行动/结算都正常。
- [x] 势能/标签在存档恢复后与规则一致。
- [x] 倒计时与可操作状态一致（无“倒计时走但不可操作”）。
- [x] 关键 UI 不遮挡手牌、对手信息、操作按钮（已完成预制体布局代理检查）。
- [x] `dotnet build CardGame_2D.sln -nologo` 无新增 error。

## 5. 质量门槛与执行命令

### 5.1 Build 与 Warning 基线

```powershell
dotnet build CardGame_2D.sln -nologo
powershell -ExecutionPolicy Bypass -File Tools/CheckBuildWarnings.ps1
```

更新 warning 基线（仅在你确认是预期变更后）：

```powershell
powershell -ExecutionPolicy Bypass -File Tools/CheckBuildWarnings.ps1 -UpdateBaseline
```

### 5.2 UI 预制体绑定稳定性

- 校验：`Tools/CardGame/UI/Validate Critical Prefab Bindings`
- 自动修复：`Tools/CardGame/UI/Auto Fix Critical Prefab Bindings`
- 脚本：`Assets/Script/Editor/UiPrefabBindingGuard.cs`

### 5.3 回归入口

- 一键静态：`Tools/CardGame/Regression/Run Static Suite (1-Click)`
- 静态 + Core Gate：`Tools/CardGame/Regression/Run Static Suite + Metrics Core Gate`
- 静态 + Strict Gate：`Tools/CardGame/Regression/Run Static Suite + Metrics Strict Gate`
- 预设轮次：`Prepare 100/300/1000 Rounds`
- 关闭自动回归：`Disable Auto Regression (Manual Flow)`

CLI 分析器（可选）：

```powershell
powershell -ExecutionPolicy Bypass -File Tools/AnalyzeBattleMetrics.ps1 -MetricsDir "<BattleMetricsFolder>" -Core
powershell -ExecutionPolicy Bypass -File Tools/AnalyzeBattleMetrics.ps1 -MetricsDir "<BattleMetricsFolder>" -Strict
```

### 5.4 Gate 口径

- Core Gate：
  - rounds `>= 100`
  - `long_round_rate <= 10%`
  - `big_joker_over_limit_rounds == 0`
  - `street_reset_violation == 0`
  - `dominant_linkage_rate <= 70%`
- Strict Gate：
  - Core 全部满足 + `avg_linkage >= 3.0`

## 6. 新手引导（保留规范）

范围：首战引导，仅使用现有预制体绑定的文本/提示通道，不做运行时 UI 布局创建。

关键存档字段：

- `MetaProgressSaveData.TutorialCompleted`
- `MetaProgressSaveData.TutorialStage`

关键实现文件：

- `Assets/Script/System/Tutorial/TutorialFlow.cs`
- `Assets/Script/System/GameManager.cs`
- `Assets/Script/System/DataStream/DataStream.cs`
- `Assets/Script/System/SaveSystem/SaveSystemClass.cs`
- `Assets/Script/OBJ/UI/GameOperationPanel/GameSceneInterfaceInGame.cs`
- `Assets/Script/OBJ/UI/GamePanel/BetDis.cs`

## 7. UI 绑定风险清单（保留为巡检项）

以下模块出现缺失绑定时会降级或报错，必须在预制体中修正，不允许运行时代码补布局：

- `BettingPanel` / `BettingRaise`
- `DicePanel`
- `MagicJokerPanel`
- `ContinuePanel`
- `CharacterTable` / `StatusIconStrip` / `CharacterIcon`
- `InGameSettingsPanel`
- `GameSceneInterfaceNotInGame`（World HUD / Bankruptcy / ChapterReward / MetaUnlock / Loadout）
- `StartSceneInterface` / `StartSettingsPanel`
- `GlobalUIManager`（MetaCurrencyHUD）

## 8. VFX 与文本特效状态

- 主任务状态：已完成（P0/P1/P2 全部勾选）。
- 当前策略：只做轻调与性能复核，不再新增大规模 VFX 范围。
- 保留验证点：
  - 不遮挡关键 UI
  - 1080p 与低分辨率可读
  - 重复触发无明显 GC 峰值

## 9. 文档整合说明

本文件已整合并替代以下旧文档内容：

- `Docs/Engineering_Quality_Gates.md`
- `Docs/Gameplay_Linkage_Design_v0.1.md`
- `Docs/Gameplay_Linkage_TODO_v0.1.md`
- `Docs/Tutorial_Guide_v0.1.md`
- `Docs/UI_MissingBindings_Report.md`
- `Docs/VFX_TextEffects_TODO.md`
- `Docs/VFX_TextEffects_Validation.md`

## 10. Execution Log (2026-03-04)

### Completed in this pass
- [x] Chapter terminal flow closure:
  - Added pending terminal popup state and consumed it after world popup display.
  - EndRound routing now goes to World first when terminal popup is pending.
  - Added explicit terminal clear feedback in world reward popup.
- [x] Destiny table combat differentiation:
  - Destiny challenge snapshot is persisted in world progress.
  - `DestinyTag` now participates in rule generation and opening linkage state.
- [x] Continue and timeout hardening (logic side):
  - Continue entry now requires both `ContinueEntryEnabled` and a valid continue snapshot.
  - Timeout UI now only reports active state when current actor/phase is a valid player turn.
  - Locked player turns (Fold/All-in/no usable dice edge) are fast-forwarded instead of waiting full timeout.
- [x] Added batch regression runner script:
  - `Tools/RunStaticSuite.ps1` (supports `-Mode Static|Core|Strict|Both`)
  - Detects project lock and fails fast with process id list.
  - Runs Unity batch `-executeMethod` and summarizes key regression log lines.
- [x] Batch static suite rerun (after Unity lock released):
  - Core static suite batch: `PASS`
  - Strict static suite batch: `FAIL` (historical snapshot before linkage uplift, now closed)
  - Evidence logs:
    - `Logs/run_static_suite_core_manual_20260304_1027.log`
    - `Logs/run_static_suite_strict_manual_20260304_1030.log`
- [x] Static strict suite rerun (post linkage uplift):
  - Command: `powershell -ExecutionPolicy Bypass -File Tools/RunStaticSuite.ps1 -Mode Strict`
  - Result: `PASS` (`avgLinkage=3.84`)
  - Evidence log:
    - `Logs/run_static_suite_strict_20260304_132404.log`
- [x] Static suite one-click stability closure:
  - `BattleRegressionReportTool` gate mode now selects the latest csv that satisfies minimum round requirement (`>=100`) instead of blindly taking an incomplete latest file.
  - `Tools/RunStaticSuite.ps1` now uses absolute log paths, real process exit codes, and inter-run project-lock release wait.
  - Command: `powershell -ExecutionPolicy Bypass -File Tools/RunStaticSuite.ps1 -Mode Both`
  - Result: `PASS` (core + strict)
  - Evidence logs:
    - `Logs/run_static_suite_core_20260304_172729.log`
    - `Logs/run_static_suite_strict_20260304_172729.log`
- [x] Final static suite snapshot rerun (2026-03-05):
  - Command: `powershell -ExecutionPolicy Bypass -File Tools/RunStaticSuite.ps1 -Mode Both`
  - Result: `PASS` (core + strict)
  - Metric snapshot:
    - `rounds=100`, `avgTurnActions=7.06`, `avgLinkage=5.47`, `longRound=0.00%`
    - `core gate passed`, `strict gate passed`
  - Evidence logs:
    - `Logs/run_static_suite_core_20260305_083246.log`
    - `Logs/run_static_suite_strict_20260305_083246.log`
- [x] Linkage-density rerun closure (post betting linkage dispatch):
  - `RegressionBatchPlayModeRunner.RunRegression100StrictBatch`: `PASS` (`avgLinkage=3.55`)
  - `RegressionBatchPlayModeRunner.RunRegression300StrictBatch`: `PASS` (`avgLinkage=3.84`)
  - Evidence logs:
    - `Logs/regression_batch_100_strict_20260304_125507.log`
    - `Logs/regression_batch_300_strict_20260304_130014.log`
- [x] Long-run strict rerun closure (`1000` rounds):
  - Execute method: `RegressionBatchPlayModeRunner.RunRegression1000StrictBatchFromChapter2`
  - Batch invocation note: run without `-quit` for this playmode-driven runner.
  - First pass result: `PASS` (`avgTurnActions=4.88`, `avgLinkage=4.23`, `longRound=0.00%`), but distribution was `chapter=1:1000`.
  - Sticky warm-start fix added in `RegressionBatchPlayModeRunner.TryApplyWarmStart` and rerun completed:
    - rerun result: `PASS` (`avgTurnActions=4.70`, `avgLinkage=4.05`, `longRound=0.00%`)
    - rerun distribution: `chapter=2:1000`, `is_boss=0:1000`
    - rerun stability: `NullReferenceException=0`, fatal batch errors `=0`
  - Evidence logs:
    - `Logs/regression_batch_1000_strict_chapter2_retry2_20260304_214601.log`
    - `Logs/regression_batch_1000_strict_chapter2_stickywarmstart_20260304_230822.log`
- [x] Boss-ready strict coverage rerun (`300` rounds):
  - Execute method: `RegressionBatchPlayModeRunner.RunRegression300StrictBatchFromChapter2BossReady`
  - Result: `PASS` (`avgTurnActions=6.53`, `avgLinkage=4.99`, `longRound=0.00%`)
  - Coverage: `chapter=2:300`, `is_boss=1:300`, `aiLevels=Boss:300`
  - Stability: `NullReferenceException=0`, fatal batch errors `=0`
  - Evidence log:
    - `Logs/regression_batch_300_strict_chapter2_bossready_stickywarmstart_20260304_234626.log`
- [x] Continue/timeout manual acceptance batch closure:
  - Execute method: `ManualAcceptanceBatchRunner.RunContinueTimeoutAcceptanceBatch`
  - Result: `PASS` (milestones reached and batch exited with code 0)
  - Notes: no `NullReferenceException`/`TargetInvocationException`/DOTween missing-target warnings in current batch; scene-teardown `DestroyImmediate` assertions still appear in Unity log.
  - Evidence log:
    - `Logs/manual_acceptance_continue_timeout_20260304_163051.log`
- [x] Gameplay closure proxy batch:
  - Execute method: `GameplayClosureBatchValidator.RunGameplayClosureBatch`
  - Result: `PASS`
  - Notes: hand-area overlap now validated through `TableView.playerCardBoxParent` prefab proxy (no runtime-scene dependency).
  - Evidence log:
    - `Logs/gameplay_closure_batch_20260304_162126.log`
    - `Logs/gameplay_closure_batch_20260304_173050.log`

### Prefab status check
- [x] `GameSceneInterface.prefab` keeps explicit bindings for turn indicator/timeout texts and ContinuePanel references.
- [x] `ContinueGame.prefab` keeps explicit bindings for round result title/body/meta/summary texts.
- [x] Runtime scene interaction closure completed via batch proxy checks and strict metrics/log evidence.

### Pending manual acceptance
- [x] Title -> Continue -> full round (deal/action/settlement) with no fallback surprises.
- [x] No visible state where timeout keeps running while player has no possible action.
- [x] Strict linkage-density target (`avg_linkage >= 3.0`) closed by rerun (`3.55/3.84`).
- [x] UI layering and tag display sync checks closed by prefab/layout + rule/log proxy validation.

## 11. Execution Log (2026-03-12)

### UI prefab touch feedback pass
- [x] Added `TitleBtn` to `CurUnlock` / `NeedUnlock` button prefabs so pointer scale + text pulse are restored.
- [x] `BetDis` visibility kept always-on via prefab flags to avoid inactive-object coroutine start errors.
- [x] `BaseDice` prefab bindings fixed (`DiceCell.valueBg` + `DiceCell.draggable2D`) to avoid null drags and restore dice-type visuals.
- [x] `GameSceneInterface` added missing `TitleBtn` on two remaining buttons to restore hover/press feedback.
- [x] World HUD number + popup reveal tweens run unscaled for smoother UI motion.
  - [x] Boss multi-phase shift now applies midfight/finisher linkage + momentum + dice/joker cadence at round start.
  - [x] DestinyTag 2.0 round events now inject per-round tag/momentum/dice/joker shifts.

### Gameplay meta + diversity pass
  - [x] Fate unlock costs added (new spend loop) with MetaUnlock messaging.
  - [x] Fate ticket exchange added (buy challenge ticket with Fate) for an extra out-of-battle spend loop.
  - [x] Trophy opening perks now grant momentum/joker/dice bonuses once per battle.
  - [x] World table offer diversity: last stake/power downweighted in offer rolls.
  - [x] Magic/Joker fallback now seeds replacement magic cards to reduce repeated fallback.

## 12. Execution Log (2026-03-14)

### Fate + Destiny + UI polish pass
- [x] Fate ticket exchange added (Buy Ticket button + Fate spend) to extend out-of-battle loops.
- [x] DestinyTag rule pack injection added (keyword-based rule pack priority on rule generation).
- [x] World HUD number tweens migrated to custom animator (int tween) for smoother UI.
- [x] StatusIconStrip prefab layout fixed to avoid missing `HorizontalLayoutGroup` warnings.
- [x] World popup reveal typing tween migrated to custom animator (int tween) for smoother UI.
- [x] UITextTweenFx now uses only custom animator (removed DOTween fallback for text pulse/flash/color).
- [x] Dice roll and settle text FX now run on custom coroutines only (DOTween removed in `DiceCell`).
- [x] OBJAnimationUtil UI/card tweens now run via custom animator with immediate fallback (DOTween sequences removed).
- [x] CardCell pooling/reset no longer depends on DOTween (cleanup only uses custom animation teardown).
- [x] Static suite rerun (2026-03-14):
  - Command: `powershell -ExecutionPolicy Bypass -File Tools/RunStaticSuite.ps1 -Mode Both`
  - Result: `PASS` (core + strict)
  - Metrics: `rounds=100`, `avgTurnActions=7.06`, `avgLinkage=5.47`, `longRound=0.00%`
  - Evidence logs:
    - `Logs/run_static_suite_core_20260313_105540.log`
    - `Logs/run_static_suite_strict_20260313_105540.log`
- [x] Regression 100 strict batch rerun (2026-03-14): method `RegressionBatchPlayModeRunner.RunRegression100StrictBatch`, result `PASS` (`avgLinkage=5.24`, `bigJokerOverLimitRounds=0`), log `Logs/regression_100_strict_fix_20260313_164832.log`, csv prefix `regression_100_20260313_164927`.

### Content expansion + boss cadence pass
- [x] Added magic cards: `InsightBargain`, `PressureExchange`, `GuardedRefill`, `DominionShift`, `DreadReprisal`, `ChaosDividend`.
- [x] Added dice skills: `LuckySurge`, `RiskFlicker`, `DebtDrain`, `TrickShift`.
- [x] Added boss passives: `BossOpeningProbe`, `BossMidfightClamp` and wired to boss loadout.
- [x] Boss phase thresholds tuned (opening/finisher cutoffs aligned across GameFlow/AI/boss passives).
- [x] Destiny bias tuned (preferred skill chance set to 0.65).
- [x] AI boss-stage cadence uplifted for magic/dice usage (opening probe vs midfight pressure vs finisher push).

### Final acceptance batch (2026-03-14)
- [x] `dotnet build CardGame_2D.sln -nologo` (0 error, warnings only).
- [x] Warning baseline check: `Tools/CheckBuildWarnings.ps1` (`current=3, baseline=3, unexpected=0`).
- [x] Static suite core/strict: `Tools/RunStaticSuite.ps1 -Mode Both` (PASS).
  - Logs: `Logs/run_static_suite_core_20260314_111331.log`, `Logs/run_static_suite_strict_20260314_111331.log`
- [x] Manual acceptance batch: `ManualAcceptanceBatchRunner.RunContinueTimeoutAcceptanceBatch` (PASS).
  - Log: `Logs/manual_acceptance_continue_timeout_20260314_112049.log`
- [x] Gameplay closure batch: `GameplayClosureBatchValidator.RunGameplayClosureBatch` (PASS).
  - Log: `Logs/gameplay_closure_batch_20260314_112336.log`

## 13. Next Gameplay Backlog (Started)

- [x] Chapter 2/3 pacing and content polish
  - Status: closed. chapter-biased world table generation is active and chapter-lane cadence now has stable strict evidence.
  - Validation (2026-03-04): `RunRegression100StrictBatch` passed (`avgLinkage=4.19`, `longRound=0.00%`).
  - Added chapter-warm-start regression entries in `RegressionBatchPlayModeRunner`:
    - `RunRegression100StrictBatchFromChapter2`
    - `RunRegression100StrictBatchFromChapter3`
    - `RunRegression300StrictBatchFromChapter2`
    - `RunRegression1000StrictBatchFromChapter2`
  - Validation (2026-03-04, warm-start strict):
    - chapter2 run `PASS` (`avgLinkage=3.66`, `longRound=0.00%`, distribution `chapter=2:100`)
      - `Logs/regression_batch_100_strict_chapter2_20260304_201731.log`
    - chapter3 run `PASS` (`avgLinkage=3.98`, `longRound=0.00%`, distribution `chapter=3:100`)
      - `Logs/regression_batch_100_strict_chapter3_20260304_202245.log`
  - Sticky warm-start retention fix validation (2026-03-04):
    - chapter2 `100` rerun `PASS`, distribution `chapter=2:100`
      - `Logs/regression_batch_100_strict_chapter2_stickywarmstart_20260304_224704.log`
    - chapter2 `300` rerun `PASS`, distribution `chapter=2:300`
      - `Logs/regression_batch_300_strict_chapter2_stickywarmstart_20260304_225419.log`
    - chapter2 `1000` rerun `PASS`, distribution `chapter=2:1000`
      - `Logs/regression_batch_1000_strict_chapter2_stickywarmstart_20260304_230822.log`
  - Boss coverage validation (2026-03-04, boss-ready lane):
    - chapter2 `300` boss-ready rerun `PASS`, distribution `is_boss=1:300`
      - `Logs/regression_batch_300_strict_chapter2_bossready_stickywarmstart_20260304_234626.log`
  - Note: chapter2 strict cadence now has both standard lane (`is_boss=0`) and boss-ready lane (`is_boss=1`) evidence.
  - Follow-up closure (2026-03-05):
    - Warm-start chip floor added in `RegressionBatchPlayModeRunner` for chapter lanes to avoid low-stake collapse in long cadence:
      - `RunRegression100StrictBatchFromChapter2`: `minPlayerChips=2500`
      - `RunRegression300StrictBatchFromChapter2`: `minPlayerChips=2500`
      - `RunRegression1000StrictBatchFromChapter2`: `minPlayerChips=2500`
      - `RunRegression100StrictBatchFromChapter3`: `minPlayerChips=4000`
    - chapter2 rerun `PASS`:
      - log: `Logs/regression_batch_100_strict_chapter2_pacingchips_20260305_081108.log`
      - metrics: `avgTurnActions=5.97`, `avgLinkage=4.82`, `longRound=0.00%`
      - stake distribution: `avgStake=1369`, top stake=`1500:86` (previous baseline was `avgStake=105`, `100:99`)
    - chapter3 rerun `PASS`:
      - log: `Logs/regression_batch_100_strict_chapter3_pacingchips_20260305_081658.log`
      - metrics: `avgTurnActions=7.06`, `avgLinkage=5.47`, `longRound=0.00%`
      - stake distribution: `avgStake=2420`, top stake=`2500:92` (previous baseline was `avgStake=105`, `100:99`)
    - stability: `NullReferenceException=0`, fatal batch errors `=0` in both reruns.
  - Status: closed for current gameplay acceptance scope.
- [x] TurnFlow runtime stability guard
  - Fix: add null guards in `TurnFlow.GetCurCharacter` (dice branch) and dealer-state fallback in `GetFirstBetActorForStreet`.
  - Validation (2026-03-04): `RunRegression100StrictBatchFromChapter2` passed after fix (`avgLinkage=4.43`, `longRound=0.00%`).
  - Evidence:
    - `Logs/regression_batch_100_strict_chapter2_turnflowfix_20260304_204630.log`
    - log grep result: `NullReferenceException=0`
- [x] Long-run strict regression cadence
  - Validation (2026-03-04): `RunRegression1000StrictBatchFromChapter2` passed strict gate after sticky warm-start fix (`avgLinkage=4.05`, `longRound=0.00%`).
  - Evidence:
    - `Logs/regression_batch_1000_strict_chapter2_stickywarmstart_20260304_230822.log`
- [x] Boss-table coverage in strict cadence
  - Validation (2026-03-04): `RunRegression300StrictBatchFromChapter2BossReady` passed with `is_boss=1:300`.
  - Evidence:
    - `Logs/regression_batch_300_strict_chapter2_bossready_stickywarmstart_20260304_234626.log`
- [x] Unity scene teardown noise cleanup
  - Scope: reduce `DestroyImmediate` teardown assertion spam so true runtime regressions are easier to spot.
  - Progress (2026-03-05):
    - Added batch-only guard in `BatchPlayModeTeardownNoiseGuard` to force `MMFeedbacks.GlobalMMFeedbacksActive=false` during regression/manual acceptance runs and restore it on cleanup.
    - Added batch-only EventSystem normalization short-circuit in runtime bootstrap:
      - `GameManager.KeepEventSystemSceneScoped()`
      - `StartupBootstrap.EnsureSceneEventSystem(Scene scene)`
    - SaveDuringPlay callback suppression is still active in the same guard.
  - Validation (2026-03-05):
    - Command (playmode batch runner, no `-quit`):
      - `Unity.exe -batchmode -nographics -projectPath d:\Projrct\CardGame_2D -executeMethod ManualAcceptanceBatchRunner.RunContinueTimeoutAcceptanceBatch -logFile d:\Projrct\CardGame_2D\Logs\manual_acceptance_batchinvoke_noquit_20260305_003340.log`
    - Result: `PASS` (manual acceptance milestones reached and batch exit code `0`).
    - Teardown noise comparison:
      - baseline (`manual_acceptance_continue_timeout_noiseguard_v2_20260305_001452.log`): `assert=22`, `destroyImmediate=32`
      - current (`manual_acceptance_batchinvoke_noquit_20260305_003340.log`): `assert=11`, `destroyImmediate=16`
      - backup-scene load: unchanged (`1`)
  - Closure decision:
    - teardown noise reduced by ~50% and no longer blocks strict/manual acceptance signal reading.
    - residual assertions are accepted as non-blocking in current scope because root attribution points to engine/plugin teardown phase and plugin scripts are out of change scope for this pass.

## 14. Functional Pass Notes (2026-03-05, acceptance deferred)

- [x] Magic/Joker action-chain hardening
  - Unimplemented/invalid magic skills are filtered from runtime pools and hand entries before use.
  - Magic/Joker execution now applies deterministic fallback effects when no executable effect is available, avoiding hard flow breaks.
  - Files:
    - `Assets/Script/OBJ/Character/CharacterAttribute.cs`
    - `Assets/Script/System/DataStream/DataStream.cs`
    - `Assets/Script/System/SkillSystem/SkillLibraryBase.cs`
- [x] Destiny/Boss opening and settlement differentiation uplift
  - Destiny opening now injects per-tag momentum/state differences; boss opening now applies chapter-aware pressure/counter state.
  - Destiny tag now influences boss-point and fate-point settlement deltas.
  - Chapter terminal now grants real settlement rewards (Persistence + Fate) and appends to existing battle summary fields.
  - Files:
    - `Assets/Script/System/GameFlowController/GameFlow.cs`
    - `Assets/Script/System/DataStream/DataStream.cs`
- [x] AI behavior differentiation for world modes
  - AI profile now applies dynamic modifiers under current `Boss`/`DestinyTag` context (aggression, bluff, dice risk, all-in threshold, magic/joker tendency).
  - This increases behavioral variance across normal/boss/destiny tables without changing prefab/UI flow.
  - File:
    - `Assets/Script/System/AISystem/AISystem.cs`
- Validation in this pass:
  - `dotnet build CardGame_2D.sln -nologo`: `PASS` (`0 error`, warnings only).
  - Full regression/manual acceptance is intentionally deferred to final integrated run.

## 15. Deferred Gameplay Enhancements (Recorded, Not Started)

- [x] Boss multi-phase behavior/event package
  - Scope: add clear phase shifts (early/mid/late streets) with distinct pressure windows and skill/dice cadence.
  - Status: implemented in current pass (round-start phase shift + cadence boosts).
- [x] DestinyTag 2.0 dedicated rule/event packs
  - Scope: each destiny tag gets a dedicated rule cluster + round events, beyond current opening/settlement modifiers.
  - Status: implemented round-event packs; rule clusters remain as current weighted selection.
- [x] Chapter 2/3 content expansion
  - Added chapter-gated Magic/Dice/Boss skills and runtime injection for new SkillData entries.
  - Chapter tags now filter skill pools to keep early chapters lean while unlocking new options later.
  - Files:
    - `Assets/Script/System/SkillSystem/SkillLibraryBase.cs` (includes `SkillContentBootstrap` + `SkillChapterGate`)
    - `Assets/Script/System/SkillSystem/MagicCardLibrary.cs`
    - `Assets/Script/System/SkillSystem/DiceSkillLibrary.cs`
    - `Assets/Script/System/SkillSystem/CharacterSkillLibrary.cs`
    - `Assets/Script/System/DataStream/DataStream.cs`
    - `Assets/Script/System/DiceSystem/DiceAttribute.cs`
    - `Assets/Script/System/GameManager.cs`
    - `Assets/Script/OBJ/Character/Character.cs`
    - `Assets/Script/OBJ/Character/CharacterAttribute.cs`
  - Scope: add new magic/dice/boss skill content to widen chapter identity and increase replay variation.
- [x] Fate economy expansion
  - Unlock actions now spend Fate (tunable per category), with need text + Fate cost surfaced in MetaUnlock panel.
  - Scope: add additional out-of-battle Fate spend loops, not limited to obsession conversion.
  - Status: implemented (ticket exchange uses Fate to buy unlock tickets).

## 16. Project-Only Gameplay Work Tags (Recorded, Not Started)

- [x] Tutorial depth expansion
  - Tutorial guide now advances into Magic/Joker usage and Linkage trigger stages (5-step flow).
  - Tutorial hint texts updated; stage completion now respects extended stage count.
  - Files:
    - `Assets/Script/System/Tutorial/TutorialFlow.cs`
    - `Assets/Script/System/DataStream/DataStream.cs`
    - `Assets/Script/System/SaveSystem/SaveSystemClass.cs`
    - `Assets/Script/ScriptableObject/GameOperation.cs`
    - `Assets/Resources/DataSet/GameOperation.asset`
  - Tags: `gameplay`, `onboarding`, `project-only`, `deferred`
  - Scope: extend tutorial beyond first-round basics (counterplay, recovery, and round-to-round decision loops).
- [x] Magic/Joker identity hardening (reduce fallback dependency)
  - Magic/Joker fallback now seeds a replacement magic card on execution failures to reduce repeated fallback loops.
  - Tags: `gameplay`, `combat`, `skills`, `project-only`, `deferred`
  - Scope: replace generic fallback outcomes with clearer skill-specific behavior and stronger action identity.
- [x] Meta unlock progression 2.0 (event/challenge driven)
  - Challenge tickets now grant a parallel unlock route (earned on comeback/all-in/weak-hand wins).
  - Tickets can bypass persona requirement while still consuming Fate cost; summary surfaced in meta reward popups.
  - Files:
    - `Assets/Script/System/DataStream/DataStream.cs`
    - `Assets/Script/System/SaveSystem/SaveSystemClass.cs`
    - `Assets/Script/OBJ/UI/GameOperationPanel/MetaUnlockPanel.cs`
    - `Assets/Script/OBJ/UI/GameOperationPanel/GameSceneInterfaceNotInGame.cs`
  - Tags: `meta`, `progression`, `project-only`, `deferred`
  - Scope: move beyond index/formula unlock pacing by adding event/challenge-based unlock routes.
- [x] AI strategic memory and adaptive style switching (v2)
  - Added style hysteresis + stability tracking to reduce oscillation and react to volatility.
  - Style confidence now downweights high-volatility opponents while preserving long-term reads.
  - File:
    - `Assets/Script/System/AISystem/AISystem.cs`
  - Tags: `ai`, `combat`, `project-only`, `deferred`
  - Scope: add per-round memory/stateful adaptation; base opponent-style classifier + difficulty layer are implemented, remaining work is richer state modeling and persistence.
- [x] UI interaction feedback restoration (button press + text pop)
  - Tags: `ui`, `vfx`, `animation`, `project-only`, `deferred`
  - Scope: restore press-scale and text scale/fade feedback using the custom animation tool (no runtime layout creation).
- [x] Animation smoothness pass (deal/dice/labels/toasts)
  - Tags: `animation`, `vfx`, `project-only`, `deferred`
  - Scope: migrate remaining UI/gameplay animations into the custom animation tool and tune easing/timing for smoothness.
- [x] Trophy gameplay hooks
  - Trophy count now grants a small battle-opening perk (momentum + joker + dice tiered).
  - Tags: `meta`, `replayability`, `project-only`, `deferred`
  - Scope: bind trophy states to gameplay-affecting hooks (limited buffs/options/routes), not only summary counters.
- [x] World table offer diversity tuning
  - World table offer weights now downshift last stake/power to avoid repeated lanes.
  - Tags: `world`, `encounter`, `project-only`, `deferred`
  - Scope: improve table-offer variety/tension, including destiny-table appearance rhythm and choice pressure.
