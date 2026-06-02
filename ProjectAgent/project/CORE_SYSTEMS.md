# Core Systems

## CardSystem (`Assets/Script/System/CardSystem/CardSystem.cs`)

### Responsibilities
- Deck management: shuffle, draw, burn
- Joker card grant (pity system)
- `[RuleModifier]` integration (Info_OneOpen)

### Key Methods

| Method | Trigger | Description |
| --- | --- | --- |
| `NewGameInit()` | `StartGameCardSystemInit` | Creates shuffled deck from `DBTool.AllCardNoJoker` |
| `DrawCards()` | `CardSystemDrawCard` | Pools a CardCell, assigns PokerData, checks joker |
| `DrawCardsToOwner(owner)` | `CardSystemDrawCardToOwner` | Wraps DrawCards with BelongTo override |
| `BurnOneCard()` | `CardSystemBurnCard` | Skips one card from deck (no visual) |
| `SetDeck(n)` | `CardSystemSetDeck` | Sets number of decks (default 1) |

### Joker Grant Logic

On each card draw to a character:
1. `CanRollJokerNow()` — must be in a dealing/betting phase
2. `ShouldTriggerJokerNow()` — random chance + pity counter
3. `RollJokerKind()` — small vs big (weighted by `BigJokerRate`)
4. `GrantJokerToCharacter()` — adds joker charge to `CharacterAttribute`
5. Public jokers: grants to **both** players, capped per round

Joker Pity: After N consecutive draws without joker (`JokerPityDraws`), next draw is guaranteed.

---

## DiceSystem (`Assets/Script/System/DiceSystem/DiceSystem.cs`)

### Responsibilities
- Generate dice pool per match
- Distribute dice to players each round
- Execute dice skill effects
- Track public/used dice inventory

### Dice Generation

```
NewGameInit()
  └─ CalculateDiceDistribution(playerCount)
       ├─ total = f(playerCount) — logarithmic growth
       ├─ 60% Common (D4, D6)
       ├─ 30% Advanced (D8, D10)
       └─ 10% Rare (D12, D20)
```

Dice rarity weights respect unlock state (`IsDiceUnlocked()`) and loadout preference (2.4x weight for preferred type).

### Dice Distribution per Round

```
GetDiceToCharacter()
  ├─ Return all previous dice to public pool
  ├─ Draw N dice for player (dealer gets +1)
  ├─ Draw N dice for NPC
  └─ Assign to CharacterAttribute.dicePackger
```

### Dice Skills

When a player uses a die:
1. `CharacterUseDice()` → UI picks face
2. `DiceSkillEffect(skill)` → emitted timing pipeline
3. Negative face → gain Momentum + Chaos tag
4. Positive face → gain Insight tag
5. `TurnActionCompleted` → advance turn

### Dice 6-Face Event Mapping (Design Reference)

The following maps standard D6 faces to event outcomes. These are the baseline events used when no special dice skills or rule modifiers apply:

| Face | Type | Effect |
| --- | --- | --- |
| 1 | **Good** | Draw one new hand card, discard one hand card |
| 2 | **Good** | Peek at one opponent's hole card |
| 3 | **Bad** | Discard one hole card automatically |
| 4 | **Bad** | Only call/check — cannot raise this betting phase |
| 5 | **Special** | Exchange one of your hole cards with the opponent |
| 6 | **Special** | Replace one public card with a new one from the deck |

**Multi-face dice** (D8/D10/D12) extend this table with additional event faces. Full event pool reference: `docs/gameplay/event-pool.md`.

### Dice Conservation Invariant

`VerifyDiceConservation(source)` — ensures:
```
totalCreated = publicCount + usedCount + playerDice + npcDice
```
No overlap between public and used pools.

---

## BettingSystem (`Assets/Script/System/BettingSystem/BettingSystem.cs`)

### Actions

| Action | Validation | Effect |
| --- | --- | --- |
| `Check` | Must have 0 toCall | Sets action, no chips |
| `Call` | Must match opponent's bet | Commits chips to pot |
| `Raise` | Must have chips > toCall | Commits chips, resets opponent HasActed |
| `Fold` | Always valid (if not already acted) | Exits round |
| `AllIn` | Must have chips > 0 | Commits all chips |

### Validation Pipeline

`TryGetBettingContext(character, actionType)` checks, in order:
1. Valid actor (character + attribute + enemy not null)
2. Inside betting phase
3. Is current turn actor
4. Not already acted
5. Not in Fold/AllIn state
6. Enemy hasn't folded
7. Check if toCall > 0 (forces Call)

### Rule Modifier Integration

| Rule ID | Effect |
| --- | --- |
| `Proc_ForceBet` | Check replaced by minimum raise |
| `Proc_NoRaise` | Raise blocked → fallback to Call |
| `Proc_NoBluff` | (affects AI bluff rate) |

### Momentum/Linkage on Actions

Each action type grants different linkage tags:

| Action | Momentum | Tag |
| --- | --- | --- |
| Check | +1 | Guard (+Insight for Control) |
| Call | +1 | Guard (+Insight for Control) |
| Raise | +1 (higher if Burst) | Pressure (+Insight for Control) |
| AllIn | +1 (ignore cap) | Pressure |

---

## Event System (`Assets/Script/System/CusEvent/`)

### CustomEvent

A lightweight multicast delegate supporting:
- AddListener(handler, optionalTimes) — times=-1 = permanent
- RemoveListener(handler)
- Invoke() — iterate with exception isolation
- Auto-removal after N invocations

### EventCenter

Central event bus holding ~90 named events, categorized:

| Category | Examples |
| --- | --- |
| Game Flow | `GameStart`, `GameFlowEndRound`, `OnPhaseCompleted` |
| Card System | `CardSystemDrawCard`, `CardSystemBurnCard` |
| Betting | `BettingSystemRaise`, `PlaceBet`, `AllIn` |
| Dice | `DiceTurn`, `DiceSkillEffect`, `DrawDice` |
| Character | `CharacterBet`, `CharacterFold`, `CharacterAddChips` |
| Skill | `OnSkillTrigger`, `BeforeSkillEffect`, `AfterSkillEffect` |
| Table/UI | `TableGetCard`, `TableSetAllDice`, `TurnStart` |

The `GlobalEventCenter` is accessed through `DataStream.I.EventCenter`.

---

## PoolManager (`Assets/Script/System/PoolManager/PoolManager.cs`)

### API

| Method | Description |
| --- | --- |
| `Spawn<T>(prefab, parent)` | Get pooled instance (or instantiate if empty) |
| `Recycle(instance)` | Return to pool, deactivate |
| `RecycleAfter(instance, delay)` | Delayed recycle (for VFX) |
| `Prewarm(prefab, count)` | Pre-create N instances |

### Prewarm (in GameManager.SystemInit)

~30 prefabs prewarmed on startup: cards (16), dice (8), various VFX (2-8 each).

### PooledObject Identity

Each pooled instance carries a `PooledObject` component with `PrefabId` (GetInstanceID key) for bucket lookup.

---

## SkillVfxSystem (`Assets/Script/System/EventEffect/EventEffect.cs`)

Listens to `OnSkillTrigger` and maps timing → VFX prefab:

| Timing | VFX Prefab |
| --- | --- |
| `OnCardPlayed` | FxCardPlayed |
| `OnMagicCardPlayed` | FxMagicCardPlayed |
| `OnJokerCardPlayed` | FxJokerCardPlayed |
| `OnDiceSkill` | FxDiceSkill |
| `OnBettingAction (AllIn)` | FxBettingAllIn |
| `OnBettingAction (Fold)` | FxBettingFold |
| `OnBettingAction (other)` | FxBettingAction |
| `OnBurnCard` | FxBurnCard |

Also handles: turn start VFX, round result VFX (victory/defeat/draw), public joker VFX.
