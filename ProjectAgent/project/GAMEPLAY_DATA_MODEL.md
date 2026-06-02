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

---

## Character Reference Tables

The following tables list the full character roster as defined in the original game design. Actual in-game data is loaded from BGDatabase `CharacterData` table.

### Player Characters (12)

| # | Name (CN) | Passive Skill | Archetype |
| --- | --- | --- | --- |
| 1 | 幸运少女 | First dice roll each round gets +1 (max 6) | Luck |
| 2 | 魔术师 | Gain one extra magic card at round start | Strategy |
| 3 | 赌徒 | When chips < 50% initial, max bet +20% | High-Risk |
| 4 | 预言者 | 10% chance to peek at next public card | Info |
| 5 | 捣蛋鬼 | 25% chance to negate a negative dice effect | Defense |
| 6 | 战术家 | One extra joker use per round (1/round) | Control |
| 7 | 变形者 | Randomly change one hand card to any type | Flex |
| 8 | 炼金术士 | One free hand exchange + magic card regen | Sustain |
| 9 | 掠夺者 | Chance to steal opponent chips/magic on dice roll | Aggression |
| 10 | 狡猾商人 | Randomly redistribute chips/cards via dice | Disruption |
| 11 | 战斗大师 | Two extra joker actions per round | Burst |
| 12 | 深渊使者 | Special skill leveraging end-of-round chip/board state | Global |

### NPCs (20)

| # | Name (CN) | Behavior |
| --- | --- | --- |
| 1 | 商人 | Occasionally uses magic cards to help player gain chips |
| 2 | 伪装者 | Uses random dice to change the situation |
| 3 | 法师 | Focuses on board control, occasionally uses jokers |
| 4 | 探险家 | Uses dice to increase income |
| 5 | 怪盗 | Steals player's magic cards or chips |
| 6 | 挑战者 | Uses lucky dice at key moments |
| 7 | 骗子 | Adjusts game pace via dice results, reduces opponent chips |
| 8 | 策略大师 | Heavy dice user, frequent card/public exchanges |
| 9 | 冒险者 | Once per round, doubles chip gain opportunity |
| 10 | 盗贼 | Specializes in stealing opponent cards |
| 11 | 变形者 | Randomly transforms cards on the table |
| 12 | 赌徒 | Risk-reward playstyle, increases win probability |
| 13 | 幸存者 | Recovers some chips after each win |
| 14 | 黑市商人 | Sells cards unpredictably to increase difficulty |
| 15 | 谋士 | Observes and adjusts opponent actions |
| 16 | 调皮鬼 | Adds a random event each round (positive or negative) |
| 17 | 深沉观察者 | Knows a player's hand in advance (with restrictions) |
| 18 | 鬼魅 | Uses jokers to disrupt opponent's situation |
| 19 | 幻术师 | Creates illusions to hinder opponent judgment |
| 20 | 战士 | Strong dice luck, gains more chips and opportunities |

### Bosses (6)

| # | Name (CN) | Mechanic |
| --- | --- | --- |
| 1 | 赌城之王 | Heavy joker user, controls game pace and player resources |
| 2 | 魔法掌控者 | Multiple magic cards per round, multi-face dice |
| 3 | 幸运之神 | Biases dice toward positive outcomes, strong reversal power |
| 4 | 黑暗交易者 | Swaps player cards/chips/magic to disrupt strategies |
| 5 | 诡异商会 | Unique per-round rules, uses blank dice faces to deceive |
| 6 | 狂赌者 | High-risk high-reward, multi-roll per round potential |

### EA Version Minimum Roster

| Type | Count | Notes |
| --- | --- | --- |
| Player Characters | 4 | Recommended: Lucky Girl, Magician, Gambler, Prophet |
| NPCs | 5–8 | Cover basic tactical variety |
| Bosses | 1–2 | 1 final boss + 1 optional mid-boss |
