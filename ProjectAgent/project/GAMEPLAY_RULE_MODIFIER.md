# Rule Modifier System

## Overview

The Rule Modifier system dynamically alters gameplay rules per table match. Rules are generated based on:
- **Chapter** — determines available rules and their weights
- **Boss table** — adds extra rules
- **Destiny tag** — injects themed rule packs

---

## RuleModifierSO (`RuleModifierSO.cs`)

ScriptableObject definition for each rule:

| Field | Description |
| --- | --- |
| `ruleId` | Unique identifier (e.g., "Base_HighCardOnly") |
| `ruleName` | Display name |
| `ruleDescription` | Tooltip / effect description |
| `category` | `Base` / `Process` / `Information` / `Dice` / `BuffDebuff` |
| `stability` | 1-5 scale (meta-progression impact) |
| `exclusiveRuleIds` | Mutually exclusive with these rules |
| `requiredRuleIds` | Prerequisite rules |
| `act1Weight` / `act2Weight` / `act3Weight` | Spawn weight per chapter |
| `bossWeight` | Weight on boss tables |
| `effectParams` | Key-value config (float + string) |

---

## RuleModifierManager (`RuleModifierManager.cs`)

### Generation Pipeline

```
GenerateRules(chapter, isBoss, destinyTag)
  │
  ├─ 1. Load policy for chapter (core count, extra min/max)
  ├─ 2. Apply destiny overrides (extra count, category preference)
  ├─ 3. Pick `coreCount` Base category rules (always active)
  ├─ 4. Build destiny rule pack (if destiny tag present)
  ├─ 5. Pick extra rules from non-Base pool
  │     ├─ Respect exclusivity + requirement constraints
  │     ├─ No duplicate categories (optional)
  │     └─ Prefer destiny-pack rules if available
  ├─ 6. Try inject preferred destiny category rule
  ├─ 7. Update DataStream.CurGameSaveData.ActiveRuleIds
  └─ 8. Fire RulesChanged event → UI refresh
```

### Rule Constraints

- **Exclusivity**: `exclusiveRuleIds` + database conflict table — prevents incompatible rules from coexisting
- **Requirements**: `requiredRuleIds` — some rules need other rules to be active
- **Category uniqueness**: Optional flag per policy — prevents two rules of same category
- **Weighted selection**: `PickWeightedRule()` — integrates chapter weights, boss weight, and per-act weights

### Destiny Rule Packs

Destiny tables inject theme-matching rules:

| Destiny Flavor | Keywords | Categories | Behavior |
| --- | --- | --- | --- |
| `Mad` | mad, chaos, crazy, rage | Dice, Chaos-focused | Extra: 2-3, no category uniqueness |
| `Cheat` | cheat, trick, rig, insight | Information | Extra: 1-2, prefers Information |
| `Debt` | debt, tax, interest, greed | BuffDebuff | Core: 2 min, prefers BuffDebuff |
| `Fate` | fate, destiny, oracle, wheel | Process | Extra: 2, prefers Process |

---

## Implemented Rule Modifiers

### Base Rules

| Rule ID | Effect |
| --- | --- |
| `Base_HighCardOnly` | Compare only high card — ignores all hand types |
| `Base_LowWin` | Lowest score wins (invert comparison) |

### Process Rules

| Rule ID | Effect |
| --- | --- |
| `Proc_ForceBet` | Can't Check — must raise minimum bet or fold |
| `Proc_NoRaise` | Can't Raise — only Call/Check/Fold allowed |
| `Proc_NoBluff` | AI bluffs disabled |

### Information Rules

| Rule ID | Effect |
| --- | --- |
| `Info_OneOpen` | NPC deals first card face-up |

### Dice Rules

(Defined via effectParams on the SO — checked at runtime by DiceSystem)

### Buff/Debuff Rules

| Rule ID | Effect |
| --- | --- |
| `Buff_DoubleGain` | Winner receives bonus % of payout |

---

## Database Drive

Some rule data is also stored in BGDatabase tables:
- `AllRuleModifierData` — ruleId, name, weight, etc.
- `AllRuleGenPolicyData` — chapter → core/extra counts
- `AllRuleChapterWeightData` — chapter → category weight multipliers
- `AllRuleConflictData` — exclusivity pairs

When both DB and SO data exist, DB weight takes priority.
