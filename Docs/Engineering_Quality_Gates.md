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
- Script: `Assets/Script/Editor/RegressionSuiteRunner.cs`
- Included checks:
  - Critical UI prefab binding auto-fix/validate
  - Character table prefab binding rebuild
  - Settlement edge-case self-check
  - Continue-save snapshot rule validation

## 4) Save Version/Migration Hardening
- Current snapshot version: `8`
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
