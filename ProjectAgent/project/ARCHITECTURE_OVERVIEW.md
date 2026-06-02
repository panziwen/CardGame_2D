# Architecture Overview

## High-Level Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                        GameManager (Singleton)                   │
│  Initializes & owns all systems, bootstraps the game runtime     │
└────────────────┬────────────────────────────────────────────────┘
                 │
    ┌────────────┼─────────────────────────────────┐
    ▼            ▼                                 ▼
┌─────────┐ ┌─────────┐  ┌─────────────────┐ ┌──────────┐
│ Systems │ │ OBJ     │  │ ScriptableObject │ │ Database │
│ (logic) │ │ (scene) │  │ (config asset)   │ │ (BGDB)   │
└─────────┘ └─────────┘  └─────────────────┘ └──────────┘
```

## Core Design Patterns

### 1. Singleton Managers

| Singleton | Role |
| --- | --- |
| `GameManager` | Bootstrap, owns all systems, DontDestroyOnLoad |
| `DataStream` | Central runtime state — player, NPC, game data, event center |
| `SaveSystemSever` | Persistence layer — save/load/migrate |
| `RuleModifierManager` | Active rule pool management |
| `PoolManager` (static) | Object pooling for cards, dice, VFX |

### 2. Event-Driven Communication

The entire game logic is wired through `CustomEvent` (custom multicast delegate) and `EventCenter`:

```
User Action → UI → GlobalEventCenter.Invoke(event) → Systems react
```

**Key EventCenter declarations** in `EventCenter.cs`:
- `GameStart`, `GameResume`, `GameFlowEndRound` — Flow lifecycle
- `CardSystemDrawCard`, `BettingSystemRaise`, `DiceTurn` — System triggers
- `OnSkillTrigger`, `OnSkillEffect` — Skill pipeline
- `AllIn`, `TurnStart`, `OnPhaseCompleted` — Phase transitions
- `TableGetCard`, `CharacterSetCurrentDice` — Visual sync

### 3. Base Class Hierarchy

```
MonoBase
  └─ OBJ (scene objects with Event)
       ├─ CardCell
       ├─ DiceCell
       ├─ Character
       │    ├─ PlayerBoard
       │    ├─ NpcBoard
       │    └─ BossBoard
       ├─ CharacterTable
       ├─ TableView
       └─ UI panels (BaseUI, etc.)

BaseSystem (non-Mono, pure logic)
  ├─ CardSystem, DiceSystem, BettingSystem
  ├─ AISystem, GameFlow, GameRule
  ├─ TurnFlow, TutorialFlow
  ├─ SkillVfxSystem, BattleAnalyticsSystem
  ├─ SceneFlowController, TableSystem
  └─ EventCenter
```

### 4. Skill System (Strategy-like)

```
Skill (abstract)
  ├─ CharacterSkill — passive per-character abilities
  ├─ DiceSkill — dice face skills
  ├─ BuffSkill — status effects
  └─ MagicCard — playable magic cards

SkillLibrary (factory)
  └─ GenSKillByCellName(data) → creates appropriate Skill subclass
```

### 5. Dependency Flow

```
GameManager
 ├─ Loads AllGameUseDataSet + GameOperation (ScriptableObjects)
 ├─ DBTool.GetAllData() — loads from BGDatabase Excel
 ├─ Creates all system instances
 ├─ Prewarms object pools
 └─ Init chain: SceneFlow → TableSystem → AI → Betting → Dice
    → SkillVFX → Analytics → Card → TurnFlow → GameFlow → Tutorial → Audio
```

## Data Flow Per Round

```
1. Player selects table → WorldProgress.HasActiveChallenge = true
2. Load Game_Game scene
3. GameFlow.StartGame()
   ├─ CardSystem → shuffle deck, deal hole cards
   ├─ DiceSystem → generate pool, distribute dice
   ├─ RuleModifierManager → generate rules for this chapter
   └─ BettingSystem → choose dealer, set blinds
4. Per phase (PreFlop → Flop → Turn → River):
   ├─ Deal public cards (CardSystem)
   ├─ Betting round (BettingSystem + AISystem)
   ├─ Dice phase (DiceSystem)
   └─ Magic/Joker card phase
5. Showdown → GameRule.EvaluateHand() → settlement
6. WorldProgress updated, continue/return to table
```

## Namespace / Directory Layout

```
Assets/Script/
├── Editor/            — Editor tools (regression, validation, prefab builders)
├── Mono/              — OBJAnimationUtil
├── OBJ/               — Scene object classes
│   ├── Card/          — CardCell, CardBack, Face
│   ├── Character/     — Character, CharacterAttribute, boards
│   ├── CharacterTable/— Table entry points
│   ├── Dice/          — DiceCell
│   ├── Table/         — TableView, CardBox, CardParent
│   └── UI/            — All UI panels and buttons
├── ScriptableObject/  — Asset definitions (AllGameUseDataSet, GameOperation)
├── System/            — Core game logic
│   ├── AISystem/      — AI decision engine
│   ├── AudioSystem/   — BGM/SFX management
│   ├── BettingSystem/ — Check/Call/Raise/Fold/AllIn
│   ├── CardSystem/    — Deck, shuffle, draw, joker grant
│   ├── CusEvent/      — CustomEvent + EventCenter
│   ├── DataStream/    — Central runtime data
│   ├── DiceSystem/    — Dice pool, distribution, skill effect
│   ├── Enum/          — All enums
│   ├── EventEffect/   — SkillVfxSystem
│   ├── GameFlowController/ — Core + GameFlow (state machine)
│   ├── GameRules/     — Hand evaluation + scoring
│   ├── Interface/     — IClickable, IDraggable, etc.
│   ├── Localization/  — Chinese/English text
│   ├── PoolManager/   — Object pool framework
│   ├── PrefabFactory/ — Prefab instantiation helpers
│   ├── RuleModifier/  — Rule generation, SO definitions
│   ├── SaveSystem/    — Persistence
│   ├── SkillSystem/   — Skills, buffs, libraries
│   └── (additional subsystems)
└── Tool/              — Utility classes
```
