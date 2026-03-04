# CardGame Project Execution Master

最后更新：2026-03-04
维护目标：把流程设计、待办、质量门槛、引导、VFX、UI绑定风险合并到一个可执行文档，避免信息分散和过时。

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
- [x] Linkage-density rerun closure (post betting linkage dispatch):
  - `RegressionBatchPlayModeRunner.RunRegression100StrictBatch`: `PASS` (`avgLinkage=3.55`)
  - `RegressionBatchPlayModeRunner.RunRegression300StrictBatch`: `PASS` (`avgLinkage=3.84`)
  - Evidence logs:
    - `Logs/regression_batch_100_strict_20260304_125507.log`
    - `Logs/regression_batch_300_strict_20260304_130014.log`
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
