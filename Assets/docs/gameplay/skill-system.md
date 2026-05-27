# Skill & Buff System

## Overview

The skill system provides a flexible, event-driven ability framework. Skills respond to game events (`TriggerTiming`) and produce effects that can modify game state, grant momentum, or create linkage tags.

---

## Skill Hierarchy

```
Skill (abstract base)
  ├── CharacterSkill — Per-character passive abilities
  ├── DiceSkill — Skills attached to dice faces
  ├── BuffSkill — Duration-based status effects
  └── MagicCard — Playable magic cards (in MagicCard.cs)
```

### Skill Base Class (`Skill.cs`)

| Member | Description |
| --- | --- |
| `Setup(data, owner, globalEventCenter)` | Initialize from `SkillData`, bind events |
| `Execute()` | Calls abstract `OnEffect()` |
| `Trigger(context)` | Fires `SkillEff` event + dispatches context |
| `TriggerEnd()` | Fires `SkillEffEnd` (unload) |
| `ConfigureTiming(trigger, unload)` | Set when skill activates/deactivates |

Lifecycle: `OnInit()` → `EventListener()` → `Trigger()` → `OnEffect()` → `TriggerEnd()` → `OnUnload()`

### SkillTriggerContext (`SkillTriggerContext.cs`)

Carries all contextual data for a skill activation:

| Field | Type | Description |
| --- | --- | --- |
| `Timing` | `TriggerTiming` | When this skill fired |
| `SourceType` | `SkillSourceType` | Passive / Card / MagicCard / Joker / Dice / Betting / System |
| `SourceCharacter` | `Character` | Who triggered the skill |
| `TargetCharacter` | `Character` | Affected target |
| `SourceCard` | `CardCell` | Card involved |
| `BurnedCard` | `PokerData` | Burned card (if burn timing) |
| `DiceSkill` | `DiceSkill` | Dice skill being resolved |
| `JokerKind` | `JokerKind` | Small / Big |
| `BettingAction` | `ActionType` | Check / Call / Raise / Fold / AllIn |
| `LinkageTriggered` | `bool` | Whether linkage was produced |
| `MomentumDelta` | `int` | Momentum change this context |
| `ProducedLinkageTag` / `ConsumedLinkageTag` | `LinkageTagType` | Tags involved |

Helper methods:
- `AddLinkageTag(tag)` / `ConsumeLinkageTag(tag)` — modify owner's tag state
- `TryGainMomentum(amount)` / `TrySpendMomentum(amount)` — modify momentum
- `Clone()` — deep copy for passive skill dispatch

### SkillFlow — Timing Pipeline (`SkillFlow.cs`)

Static helper that emits skill-related events through the `GlobalEventCenter`:

```
EmitSkillTiming(timing, sourceType, ...)
  └─ OnSkillTrigger.Invoke(context)
      └─ (passive skills react via Character.OnSkillTrigger)
      └─ SkillVfxSystem resolves VFX
```

Card lifecycle:
```
EmitCardPlayStart → OnAnyCardPlayed + type-specific event
EmitCardSpecificTiming → OnMagicCardPlayed / OnJokerCardPlayed
EmitCardPlayEnd → OnAnyCardPlayedEnd + type-specific end event
```

### TriggerTiming Enum

| Timing | When It Fires |
| --- | --- |
| `OnRoundStart` / `OnTurnStart` / `OnTurnEnd` | Round/turn lifecycle |
| `BeforeBettingAction` / `OnBettingAction` / `AfterBettingAction` | Before/during/after bet |
| `OnCardPlayed` | Any poker card played |
| `OnMagicCardPlayed` / `OnMagicCardPlayedEnd` | Magic card lifecycle |
| `OnJokerCardPlayed` / `OnJokerCardPlayedEnd` | Joker card lifecycle |
| `BeforeBurnCard` / `OnBurnCard` / `AfterBurnCard` | Card burn lifecycle |
| `BeforeDiceSkill` / `OnDiceSkill` / `AfterDiceSkill` | Dice skill resolution |

---

## CharacterSkill (Passive Skills)

Each character can have multiple passive skills defined in `CharacterData.f_PositiveEffect`:
- Parsed from "Skill: SkillName1, SkillName2" format
- Loaded via `SkillLibrary.GenSKillByCellName()`
- Timing auto-detected from skill name keywords (or set in subclass)

### Boss Passive Skills (Injected by Chapter)

| Skill | Chapter | Effect |
| --- | --- | --- |
| `BossMomentumOverclock` | 2+ | Momentum gain bonus |
| `BossRelentlessRhythm` | 3+ | Turn flow manipulation |
| `BossPredatoryRaise` | 2+ | Raise behavior modifier |
| `BossFinaleBlitz` | 3+ | End-game pressure |
| `BossOpeningProbe` | 2+ | Early round insight |
| `BossMidfightClamp` | 3+ | Mid-round control |

---

## DiceSkill (Dice Face Skills)

Each die face can carry a skill (defined in `DiceSkillLibrary`). When rolled:
- **Negative event** (`f_EventType == "Negative"`) → gains Momentum + Chaos tag
- **Positive event** (`f_EventType == "Positive"`) → gains Insight tag

---

## Buff System (`Assets/Script/System/SkillSystem/Buff.cs`)

### Definitions

| Type | File | Description |
| --- | --- | --- |
| `BuffDefinition` | `Buff.cs` | ScriptableObject — holds buff config |
| `BuffInstance` | `Buff.cs` | Runtime instance with stack + duration |
| `BuffManager` | `BuffManager.cs` | Manages active buffs per character |

### BuffDurationType (Flags)

| Flag | Example Use |
| --- | --- |
| `ByRound` | Lasts N poker rounds |
| `ByGameState` | Tick on each game state advancement |
| `ByMatch` | Lasts N matches (tables) |
| `ByTurn` | Lasts N turn steps |

### BuffEnum — Active Buff Effects

| Buff | Effect |
| --- | --- |
| `LuckyDraw` | Random card draw from deck; if magic, gain immediately |
| `IncreaseChips` | Gain % of current bet |
| `DoubleDiceLuck` | Next dice roll +1 (no overflow) |
| `FriendshipBonus` | Peek at one opponent hole card |
| `StrongHandCombo` | Swap a hand card with a public card |
| `LuckyMoment` | Skip blind payment next round |
| `LoseChips` | Lose % of chips |
| `SelfSabotage` | Must discard a hand card |
| `MissedOpportunity` | Call-only restriction |
| `LockedGame` | Must fold next round |
| `ExchangeHands` | Swap a card with opponent |
| `ReversalOpportunity` | Reverse next dice event polarity |
| `ComebackChance` | Peek at opponent card before next phase |

---

## Momentum & Linkage System

### Momentum

Per-character resource (0–5, cap 5):
- Gained through actions (Check/Call/Raise = +1, AllIn = +1 ignore cap)
- Gained through negative dice faces
- Capped per street (`MomentumGainCapPerStreet = 2`)
- Spent on magic cards (costs defined in `MagicMomentumCostBySkill`)
- Reset between matches

### Linkage Tags

4 types:
| Tag | Associated Archetype | Produced By |
| --- | --- | --- |
| `Insight` | Control | Positive dice, Check/Call (Control), magic |
| `Pressure` | Burst | Raise/AllIn (Burst), magic |
| `Chaos` | Comeback | Negative dice, magic |
| `Guard` | Comeback | Check/Call (Comeback), magic |

### Linkage Combo

When a character produces one tag and consumes a different one:
- Triggers `OnSkillEffect` with `LinkageTriggered = true`
- Additional bonuses may apply
- Tracked in `SkillTriggerContext.LinkageNote`

### Character Archetypes

| Archetype | Primary Tags | Strategy |
| --- | --- | --- |
| `Control` | Insight | Information advantage, rhythm control |
| `Burst` | Pressure | High-risk high-reward aggression |
| `Comeback` | Chaos, Guard | Defensive, comeback from behind |
