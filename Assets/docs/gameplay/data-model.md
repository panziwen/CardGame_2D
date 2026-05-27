# Data Model

## Overview

The game uses a three-layer data architecture:

```
BGDatabase (Excel)  ←→  ScriptableObjects (Assets)  ←→  DataStream (Runtime)
```

---

## ScriptableObjects

### `AllGameUseDataSet` (`AllGameUseDataSet.cs`)

Central asset registry loaded via `Resources.Load("DataSet/AllGameUseDataSet")`:

| Group | Fields | Description |
| --- | --- | --- |
| `OBJ` | Card, Dice, Table | Prefab references for pooling |
| `Poker` | Spade, Heart, Diamond, Club | Card suit sprites |
| `Character` | Character list, SelectBtn, TableBase | Character data + UI prefabs |
| `FX` | 25+ GameObject fields | VFX prefabs for all game events |
| `Dice` | DiceTypeSprites, FallbackSprite | Dice icon lookup |

### `GameOperation` (`GameOperation.cs`)

All tunable parameters — the "game config" asset:

| Group | Subgroups | Parameters |
| --- | --- | --- |
| CardCell | — | Player/NPC card count, max magic, deal settings, joker rates |
| DiceCell | — | Init count, roll time, recycle delay |
| Animation | — | DealStartPos |
| SaveSystem | — | AutoSaveTime |
| Debug | — | Auto-play, batch testing, CSV export |
| Flow | — | Turn timeout, tutorial settings |
| FX | — | VFX toggles |
| MetaProgress | — | Chapter count, unlock settings, fate points |
| AISystem | — | All AI profiles, difficulty layers, memory model |

### `RuleModifierSO` (`RuleModifierSO.cs`)

Per-rule ScriptableObject with weights, constraints, and effect params. Stored in `Resources/Rules/`.

---

## BGDatabase Layer

BansheeGz BGDatabase provides Excel-driven data (compiled to `Resources/bansheegz_database.bytes`):

### Key Tables (via `DBTool.cs`)

| Table | C# Accessor | Contents |
| --- | --- | --- |
| CardPoint | `DBTool.GetCardPointData()` | Hand type point values (RoyalFlush, Straight, etc.) |
| SkillData | `DBTool.GetSkillData()` | Skill definitions |
| CharacterData | `DBTool.AllCharacterData` | Character stats, passives, archetypes |
| PokerData | `DBTool.AllCardNoJoker` | Deck composition |
| RuleModifierData | `DBTool.AllRuleModifierData` | Rule weights and config |
| RuleGenPolicy | `DBTool.AllRuleGenPolicyData` | Chapter generation policy |
| RuleChapterWeight | `DBTool.AllRuleChapterWeightData` | Per-chapter category weights |
| RuleConflict | `DBTool.AllRuleConflictData` | Rule exclusivity conflicts |

---

## DataStream — Runtime Central State

`DataStream` is a singleton holding all live game state:

### Active Participants

| Property | Type | Description |
| --- | --- | --- |
| `Player` / `Npc` | `Character` | Scene objects |
| `PlayerAtt` / `NpcAtt` | `CharacterAttribute` | Data containers |
| `PlayerSaveData` / `NpcSaveData` | `CharacterSaveData` | Persisted state |
| `CurrentState` | `GameState` | Game flow state |
| `CurrentTurnActor` | `CharacterAttribute` | Whose turn |
| `CurrentTurnPhase` | `TurnPhaseExternal` | Betting / Dice / None |

### Saved Data Containers

| Container | Class | Contents |
| --- | --- | --- |
| `CurGameSaveData` | `CurGameSaveData` | Blinds, pot, public cards, dice pool, turn state |
| `GameSetting` | `GameSettingSaveData` | Volume, resolution, language, loadout prefs |
| `WorldProgress` | `WorldProgressSaveData` | Chapter, boss points, challenge state, battle history |
| `MetaProgress` | `MetaProgressSaveData` | Tutorial, unlock counts, obsession, trophies |

### RoundBehaviorTracker

Built into DataStream — tracks per-round player behavior patterns used by the AI profiling system.

---

## Character Data Model

### `CharacterData` (from BGDatabase)

| Field | Description |
| --- | --- |
| `f_CharacterName` | Display name |
| `f_CID` | Unique character ID |
| `f_CharacterType` | Player / Npc / Boss |
| `f_Chips` | Starting chips |
| `f_PositiveEffect` | Passive skill list ("Skill: A, B") |
| `f_LinkageArchetypeKey` | Control / Burst / Comeback |

### `CharacterAttribute` (Runtime)

Runtime data container per character:

| Property | Description |
| --- | --- |
| `HandCards` | List<CardAttribute> — hole cards |
| `dicePackger` | List<DiceAttribute> — current dice |
| `Chips` | Current chip count |
| `CurrentBet` / `RoundContribution` | Betting state |
| `Momentum` | 0-5 |
| `LinkageTags` | List of active tags |
| `ActionType` | Last action (Check/Call/Raise/Fold/AllIn) |
| `HasActed` / `HasUsedDice` | Turn state |
| `IsSilenced` / `OnlyCall` | Status effects |
| `IsLuckyMoment` / `AllDiceBadThisRound` | Buff states |

### `CharacterSaveData` (Persistent)

`SaveSystemClass.CharacterSaveData` — persisted version of character state. Contains:
- CardInHand / DiceInHand — persisted card/dice snapshots
- Chips, Score, ActionType, HasActed, etc.
- Momentum, LinkageTags — for linkage persistence
- BigJokerBoostUsedThisBattleCount — joker tracking
