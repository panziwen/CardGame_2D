# Engineering Quality Gates

## Scope
This file is the execution guide for the current 1~5 engineering items:
1. UI prefab binding stability
2. Build warning governance
3. Static regression entry
4. Save version/migration hardening
5. Final readability polish

## 1) UI Prefab Binding Stability
- Tool: `Tools/CardGame/UI/Validate Critical Prefab Bindings`
- Auto-fix: `Tools/CardGame/UI/Auto Fix Critical Prefab Bindings`
- Script: `Assets/Script/Editor/UiPrefabBindingGuard.cs`
- Coverage:
  - `StartSettingsPanel` critical refs
  - `GameSceneInterfaceInGame/TurnPhaseIndicator` `CanvasGroup`
  - `BetDis` root `CanvasGroup`

## 2) Build Warning Governance
- Baseline file: `Tools/BuildWarningBaseline.txt`
- Check command:
```powershell
powershell -ExecutionPolicy Bypass -File Tools/CheckBuildWarnings.ps1
```
- Update baseline (intentional warning changes only):
```powershell
powershell -ExecutionPolicy Bypass -File Tools/CheckBuildWarnings.ps1 -UpdateBaseline
```

## 3) Static Regression Entry
- One-click menu:
  - `Tools/CardGame/Regression/Run Static Suite (1-Click)`
  - `Tools/CardGame/Regression/Run Static Suite + Metrics Core Gate`
  - `Tools/CardGame/Regression/Run Static Suite + Metrics Strict Gate`
- Script: `Assets/Script/Editor/RegressionSuiteRunner.cs`
- Included checks:
  - Critical UI prefab binding auto-fix/validate
  - Character table prefab binding rebuild
  - Settlement edge-case self-check
  - Continue-save snapshot rule validation (legacy/missing-field coverage: 8 cases)

## 4) Save Version/Migration Hardening
- Current snapshot version: `12`
- Files:
  - `Assets/Script/System/SaveSystem/SaveSystemClass.cs`
  - `Assets/Script/System/SaveSystem/SaveSystemSever.cs`
- Added migration guards:
  - normalize invalid side-pot keys/values
  - recover active challenge npc target from npc snapshot
  - fix inconsistent `LastRaiseSize` / `LastBet`

## 5) Readability Polish
- Files:
  - `Assets/Script/OBJ/CharacterTable/CharacterTable.cs`
  - `Assets/Script/OBJ/UI/GamePanel/DicePanel.cs`
- Main changes:
  - compact labels to reduce overflow
  - TMP auto-size + ellipsis/wrap strategy
  - dice detail preview formatting changed to multi-line

## 6) Battle Regression Gate
- Preset menus:
  - `Tools/CardGame/Regression/Prepare 100 Rounds`
  - `Tools/CardGame/Regression/Prepare 300 Rounds`
  - `Tools/CardGame/Regression/Prepare 1000 Rounds`
  - `Tools/CardGame/Regression/Disable Auto Regression (Manual Flow)`
- CSV analyzer menus:
  - `Tools/CardGame/Regression/Analyze Latest CSV`
  - `Tools/CardGame/Regression/Analyze Latest CSV (Core Gate)`
  - `Tools/CardGame/Regression/Analyze Latest CSV (Strict Gate)`
  - `Tools/CardGame/Regression/Analyze Matrix 100+300 (Core Gate)`
  - `Tools/CardGame/Regression/Analyze Matrix 100+300 (Strict Gate)`
- Editor script:
  - `Assets/Script/Editor/BattleRegressionReportTool.cs`
- Preset script:
  - `Assets/Script/Editor/BattleRegressionPresetTool.cs`
- Optional command-line analyzer (outside Unity):
```powershell
powershell -ExecutionPolicy Bypass -File Tools/AnalyzeBattleMetrics.ps1 -MetricsDir "<BattleMetricsFolder>" -Core
powershell -ExecutionPolicy Bypass -File Tools/AnalyzeBattleMetrics.ps1 -MetricsDir "<BattleMetricsFolder>" -Strict
```
- Core gate thresholds:
  - rounds `>= 100`
  - long round rate (`is_long_round`) `<= 10%`
  - big joker over-limit rounds (`big_joker_count > 1`) `== 0`
  - street reset violation total `== 0`
  - dominant linkage source share `<= 70%`
- Strict gate adds:
  - avg linkage `>= 3.0`
- New observability fields (for failure-branch coverage tracking):
  - round CSV: `failure_reasons` (top2 per round)
  - session CSV: `failure_reasons` (top6 per session)
  - matrix report: `TopFailure` column

