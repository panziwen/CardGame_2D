# UI & Scene Flow

## Scene Flow

The game progresses through 6 scenes managed by `SceneFlowController`:

```
Game_Title
  │  (TitleSceneInterface)
  │
  ▼
Game_Start
  │  (StartSceneInterface) → New Game / Continue / Settings
  │
  ▼
Game_CharacterSelect
  │  (CharacterSelectInterface) → Pick character
  │
  ▼
Game_Table
  │  (TableSceneInterface) → Choose NPC → Start Battle
  │
  ▼
Game_Game
  │  (InGame / NotInGame panels) → Poker gameplay
  │
  ▼
Game_MetaUnlock
  │  (MetaUnlockPanel) → Spend fate points
  │
  └──→ Back to Game_Table or Game_Start
```

---

## UI Panel Architecture

### Base UI

All UI panels inherit from `BaseUI` (or extend it), which provides:
- `Event` — per-panel event center
- `EventListener()` — virtual binding method
- Common show/hide lifecycle

### Button Hierarchy

```
BaseBtn
  ├── TitleBtn — Main title screen buttons
  ├── CharacterSelectBtn — Character picker
  ├── DiceBtn — Dice interaction button
  └── UnlockBtn — Meta-unlock interaction
```

---

## Scene-by-Scene UI

### Title Scene (`Game_Title`)

| Component | File | Description |
| --- | --- | --- |
| `TitleSceneInterface` | UI/GameOperationPanel/ | Title screen handler |
| `TitleBtn` | UI/BtnGroup/ | Start, Settings buttons |

### Start Scene (`Game_Start`)

| Component | File | Description |
| --- | --- | --- |
| `StartSceneInterface` | UI/GameOperationPanel/ | Menu root |
| `StartSettingsPanel` | UI/GameOperationPanel/ | Sound, language, resolution settings |

### Character Select (`Game_CharacterSelect`)

| Component | File | Description |
| --- | --- | --- |
| `CharacterSelectInterface` | UI/GameOperationPanel/ | Character picker |
| `CharacterSelectBtn` | UI/BtnGroup/ | Per-character selection button |

### Table Scene (`Game_Table`)

| Component | File | Description |
| --- | --- | --- |
| `TableSceneInterface` | UI/GameOperationPanel/ | World map / NPC list |
| `CharacterTable` | OBJ/CharacterTable/ | NPC table entries on the board |
| `CharacterTableParent` | OBJ/CharacterTable/ | Parent container for tables |

NPC selection shows:
- Character icon + name
- Stake amount, power tier
- AI level indicator
- Boss / Destiny flags

### Game Scene (`Game_Game`)

Two main states:

#### In-Game Panel

| Component | File | Description |
| --- | --- | --- |
| `GameSceneInterfaceInGame` | UI/GameOperationPanel/ | Poker game UI root |
| `BettingPanel` | UI/GamePanel/ | Check/Call/Raise/Fold/AllIn buttons |
| `BettingRaise` | UI/GamePanel/ | Raise amount slider/input |
| `DicePanel` | UI/GamePanel/ | Dice selection and roll |
| `MagicJokerPanel` | UI/GamePanel/ | Magic/Joker card use buttons |
| `BetDis` | UI/GamePanel/ | Betting display (chips, pot) |
| `CharacterIcon` | UI/GamePanel/ | Character avatar + status |
| `StatusIconStrip` | UI/GamePanel/ | Active buffs/debuffs display |
| `ContinuePanel` | UI/GamePanel/ | Round result → continue/return |
| `InGameSettingsPanel` | UI/GamePanel/ | Pause settings overlay |

#### Not-In-Game Panel

| Component | File | Description |
| --- | --- | --- |
| `GameSceneInterfaceNotInGame` | UI/GameOperationPanel/ | Pre-match lobby UI |

### Meta-Unlock Scene (`Game_MetaUnlock`)

| Component | File | Description |
| --- | --- | --- |
| `MetaUnlockPanel` | UI/GameOperationPanel/ | Meta-progression hub |
| `CharacterUnlockPanel` | UI/GameOperationPanel/ | Character unlock |
| `DiceUnlockPanel` | UI/GameOperationPanel/ | Dice type unlock |
| `MigicUnlockPanel` | UI/GameOperationPanel/ | Magic card unlock |
| `TicketUnlockPanel` | UI/GameOperationPanel/ | Ticket exchange |
| `CurUnlock` / `NeedUnlock` | UI/GameOperationPanel/ | Unlock progress UI |
| `UnlockBtn` | UI/BtnGroup/ | Unlock action buttons |

---

## UI Transition System

`UITransition.cs` handles animated transitions between UI states:
- Show/hide with tweening (DOTween)
- Fade, slide, scale effects
- Configurable duration and easing

---

## Rule Modifier UI

| Component | File | Description |
| --- | --- | --- |
| `RuleDisplayPanel` | UI/RuleModifier/ | Shows active rules during match |
| `RuleCardUI` | UI/RuleModifier/ | Individual rule card representation |

Auto-instantiated by `RuleModifierManager.TryInitUI()` when rules are generated.

---

## Key UI Interaction Flow (In-Game)

```
Player's turn
  │
  ├─ Betting Phase:
  │     └─ BettingPanel appears
  │          ├─ Check (if no outstanding bet)
  │          ├─ Call (match current bet)
  │          ├─ Raise (slider → BettingRaise panel)
  │          ├─ Fold
  │          └─ All-In
  │
  ├─ Dice Phase:
  │     └─ DicePanel appears
  │          ├─ Select a die
  │          ├─ View face values
  │          └─ Use / Cancel
  │
  ├─ Magic/Joker Phase:
  │     └─ MagicJokerPanel appears
  │          ├─ Select magic card
  │          ├─ Select joker
  │          └─ Confirm / Cancel
  │
  └─ Showdown:
        └─ ContinuePanel appears
             ├─ View settlement result
             ├─ Continue next round
             └─ Return to table
```
