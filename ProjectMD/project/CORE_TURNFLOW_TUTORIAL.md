# Turn Flow & Tutorial Systems

## TurnFlow (`Assets/Script/System/TurnFlowController/TurnFlow.cs`)

### Responsibilities
- Manage turn order between Player and NPC
- Handle turn timeout (countdown → auto-action)
- Coordinate betting-phase and dice-phase turn progression
- Track whose turn it is and what phase

### Turn Lifecycle

```
TurnFlow.Init() → EventListener()
  │
  └─ TurnStart(turnPhaseExternal) [via GlobalEventCenter]
       │
       ├─ Determine current actor (dealer alternation rules)
       ├─ Set DataStream.CurrentTurnActor and CurrentTurnPhase
       ├─ Start turn timeout countdown (if player's turn)
       ├─ Invoke phase-specific event:
       │     ├── Betting phase → GlobalEventCenter.PlaceBet(actor)
       │     └── Dice phase → GlobalEventCenter.DiceTurn(actor)
       │
       ├─ TurnActionCompleted [listener]
       │     └─ If both actors completed their action → TurnEnd
       │
       └─ TurnEnd(turnPhaseExternal)
             ├─ Reset per-turn state
             └─ Invoke GlobalEventCenter.OnTurnEnd
```

### Turn Timeout

Manages a visible countdown timer during the player's turn:

| Setting | Config | Default |
| --- | --- | --- |
| Timeout duration | `GameOperation.TurnTimeoutSeconds` | 15s |
| Auto-action | `EnableTurnTimeoutAutoAction` | true |
| Pause when settings open | `PauseTurnTimeoutWhileSettingsOpen` | true |
| AI control for timeout | `TurnTimeoutControlPlayerByAI` | true |

On timeout, the player's action is delegated to the AI system (`AISystem.AIBet`).

### Turn Order Rules

- **PreFlop**: Small blind acts first
- **PostFlop (Flop/Turn/River)**: Dealer acts first
- **After Raise**: The raiser's opponent gets to re-act
- **All-In**: No further betting actions; auto-deal remaining cards

---

## TutorialFlow (`Assets/Script/System/Tutorial/TutorialFlow.cs`)

### Responsibilities
- Guide first-time players through the game mechanics
- 5-step tutorial: Betting → Dice → Magic/Joker → Linkage → Round End
- Display hint text on the UI at appropriate moments

### Tutorial Steps

| Step | ID | Trigger | Hint |
| --- | --- | --- | --- |
| 0 | `TutorialStage` | Game start | (wait for first turn) |
| 1 | T1/5 | Betting phase start | "Open Betting, then choose Check or Call." |
| 2 | T2/5 | Betting done | "Open Dice, pick one, then press Use or Cancel." |
| 3 | T3/5 | Dice done | "Try using a Magic or Joker card when available." |
| 4 | T4/5 | Magic/Joker used | "Trigger a linkage combo by producing or consuming a tag." |
| 5 | T5/5 | Round ending | "Round ending soon. Press Continue after result." |

Hint text is configured in `GameOperation`:

| Setting | Example |
| --- | --- |
| `TutorialHintIntroOnTurn` | "T1/5: Open Betting, then choose Check or Call." |
| `TutorialHintIntroWait` | "T1/5: Wait until betting turn comes to you." |
| `TutorialHintBettingDoneOnTurn` | "T2/5: Open Dice, pick one..." |
| `TutorialHintBettingDoneWait` | "T2/5: Betting done. Wait for your dice phase." |
| `TutorialHintDiceDone` | "T3/5: Try using a Magic or Joker card..." |
| `TutorialHintMagicOrJoker` | "T4/5: Trigger a linkage combo..." |
| `TutorialHintLinkage` | "T5/5: Round ending soon..." |

### State Persistence

Tutorial progress is saved in `MetaProgressSaveData`:
- `TutorialCompleted` — whether tutorial is finished
- `TutorialStage` — current step (0-5)
- Can be turned off via `GameOperation.EnableTutorialGuide`

---

## Turn-Driven vs State-Driven Phases

This distinction is critical for correct flow behavior:

**Turn-Driven States** (wait for player/NPC input):
- `PreFlopBetting`, `FlopBetting`, `TurnBetting`, `RiverBetting`
- `SomeOneAllIn` (interrupt — dealt with separately)

**State-Driven States** (auto-advance):
- `StartRound`, `DealHoleCards`, `DealFlop`, `DealTurn`, `DealRiver`
- `Showdown`, `EndRound`

The `GameFlow.IsTurnDrivenState()` method gates `HandlePhaseCompleted()`:
- Turn-driven phases advance only after both actors have completed their actions
- State-driven phases advance automatically after setup logic completes
