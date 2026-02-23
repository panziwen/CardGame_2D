# Tutorial Guide v0.1

## Scope
- First-battle onboarding in `Game` scene.
- Prefab-safe: no runtime UI layout creation, only reuse existing bound texts/toast channels.
- Progress persists in save data and only runs once by default.

## Runtime Flow
1. Enter `Game` scene and trigger tutorial when `MetaProgress.TutorialCompleted == false`.
2. Stage 1: wait for player betting action and show hint near turn indicator.
3. Stage 2: after betting action, wait for player dice action and show hint.
4. Stage 3: after dice action, wait round end and show continue behavior.
5. On round end, mark completed and stop auto tutorial in later battles.

## Data Fields
- `MetaProgressSaveData.TutorialCompleted`
- `MetaProgressSaveData.TutorialStage`

## Main Files
- `Assets/Script/System/Tutorial/TutorialFlow.cs`
- `Assets/Script/System/GameManager.cs`
- `Assets/Script/System/DataStream/DataStream.cs`
- `Assets/Script/System/SaveSystem/SaveSystemClass.cs`
- `Assets/Script/OBJ/UI/GameOperationPanel/GameSceneInterfaceInGame.cs`
- `Assets/Script/OBJ/UI/GamePanel/BetDis.cs`

## Validation Checklist
1. New save, enter battle: see tutorial hint.
2. Complete one betting action: hint switches to dice guidance.
3. Complete one dice action: hint switches to round-end guidance.
4. End round: console/toast shows tutorial complete.
5. Start another battle: tutorial no longer auto appears.
