# Game Flow & State Machine

## Game States

Defined in `GameState` enum (`PublicType.cs`):

```
NotStarted → StartRound → DealHoleCards → PreFlopBetting → DealFlop
  → FlopBetting → DealTurn → TurnBetting → DealRiver → RiverBetting
  → Showdown → EndRound → NotStarted
```

Interrupt states: `SomeOneAllIn`, `BornCard`

## Round Lifecycle

```
GameFlow.StartGame()
  │
  ├── 1. CardAndDiceInit() — shuffle deck, create dice pool
  ├── 2. ChoseDealer() — random or alternate dealer
  ├── 3. SetBlinds() — small blind + big blind
  ├── 4. StartRound → DealHoleCards
  │       ├── Deal 2 cards to each player
  │       ├── Joker grant checks on each draw
  │       └── [RuleModifier] Info_OneOpen: NPC first card face-up
  │
  ├── 5. PreFlopBetting
  │       ├── Small blind acts first
  │       ├── BettingSystem: Check/Call/Raise/Fold/AllIn
  │       ├── AISystem: NPC decision
  │       └── → OnPhaseCompleted
  │
  ├── 6. DealFlop → FlopBetting
  │       ├── Burn 1 card → Deal 3 public cards
  │       └── Betting round (dealer acts first)
  │
  ├── 7. DealTurn → TurnBetting
  │       └── Burn 1 → Deal 1 public → Betting
  │
  ├── 8. DealRiver → RiverBetting
  │       └── Burn 1 → Deal 1 public → Betting
  │
  ├── 9. Showdown
  │       ├── Reveal all hole cards
  │       ├── GameRule.EvaluateHand() → scores
  │       └── SettlementMath.ResolveHeadsUp() → payout
  │
  └── 10. EndRound → WorldProgress update
          └── Continue / Return to Table
```

## Turn Flow (Within a Betting Phase)

```
TurnFlow (TurnFlow.cs)
  │
  ├── TurnStart(Betting)
  │     ├── Determine current actor (dealer/non-dealer alternation)
  │     ├── Set CurrentTurnActor
  │     └── Invoke CharacterBet event → UI shows betting panel
  │
  ├── Player Action (via UI buttons)
  │     ├── BettingSystem.Check/Call/Raise/Fold/AllIn
  │     ├── Validate via TryGetBettingContext()
  │     ├── Emit skill timings (Before/On/AfterBettingAction)
  │     ├── Record action + momentum/linkage effects
  │     └── Invoke TurnActionCompleted
  │
  ├── NPC Action (via AISystem.AIBet)
  │     └── Same pipeline
  │
  ├── TurnEnd(Betting)
  │     ├── If fold → ForceEndRoundByFold
  │     ├── If both acted → CheckDiceSubPhase → turn end
  │     └── CompleteCurrentPhase → advance GameState
  │
  └── TurnStart(Dice)
        ├── Current actor uses dice (DiceSystem.CharacterUseDice)
        ├── DiceSkillEffect → emit skill timings
        └── TurnEnd(Dice) → return to betting or complete phase
```

## All-In Handling

When `BettingSystem.AllIn()` is invoked:
1. `GlobalEventCenter.AllIn.Invoke()` fired
2. `GameFlow` records `_allInOriginState`
3. After showdown (no further betting), remaining public cards are dealt
4. Go directly to Showdown

## Phase Completion

`CompleteCurrentPhase(reason)` in `GameFlow`:
1. Sets `_phaseCompletedStamp`
2. Invokes `OnPhaseCompleted` event
3. Logic in `ChangeNextStep()` advances the state machine:
   - Based on current `GameState`, determines next state
   - Handles special cases: All-In, Dice phases, fold scenarios
   - Initiates UI transitions via `SceneFlowController`

## Turn-Driven vs State-Driven States

Some states (`PreFlopBetting`, `FlopBetting`, etc.) are **turn-driven** — they wait for player/NPC actions.
Other states (`DealHoleCards`, `DealFlop`, `Showdown`) are **state-driven** — auto-advance after setup.

The `IsTurnDrivenState()` method gates `HandlePhaseCompleted()` to prevent race conditions.
