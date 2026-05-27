# AI System

## Overview

The AI decision engine (`AISystem.cs`) handles NPC betting and dice usage decisions. It's a scored-pipeline system with configurable difficulty layers, opponent profiling, and long-term memory.

---

## Architecture

```
AIBet(character)
  │
  ├─ 1. EnsureLongTermMemoryBootstrapped()
  ├─ 2. TryBuildBettingContext() — gather state
  ├─ 3. ClassifyOpponentRead() — profiler
  ├─ 4. Score each action (Check/Call/Raise/Fold/AllIn)
  │     ├─ BaseScoreEquity() — hand strength
  │     ├─ ExploitLineScore() — exploit opponent tendencies
  │     ├─ PhaseReadScore() — phase-based adjustments
  │     ├─ BossStageScore() — boss-specific behavior
  │     └─ ApplyDifficultyLayer() — scale by AI level
  ├─ 5. IntroduceRandomness() — jitter
  ├─ 6. SelectBestAction()
  └─ 7. Execute via GlobalEventCenter
```

---

## AI Profiles (per AILevel)

Defined in `GameOperation.cs`:

| Parameter | Junior | Intermediate | Senior | Boss |
| --- | --- | --- | --- | --- |
| Aggression | 0.35 | 0.45 | 0.52 | 0.62 |
| BluffRate | 0.05 | 0.08 | 0.14 | 0.20 |
| RandomJitter | 0.22 | 0.17 | 0.10 | 0.06 |
| DiceUseBase | 0.38 | 0.48 | 0.55 | 0.60 |
| AllInThreshold | 0.88 | 0.82 | 0.74 | 0.68 |
| RaisePotFactorMin | 0.35 | 0.50 | 0.65 | 0.80 |
| RaisePotFactorMax | 0.75 | 1.00 | 1.25 | 1.50 |

### Difficulty Layers

Each level has a `DecisionLayer` tuning:

| Scale | Junior | Intermediate | Senior | Boss |
| --- | --- | --- | --- | --- |
| BaseScoreScale | 0.96 | 1.00 | 1.04 | 1.08 |
| RandomnessScale | 1.32 | 1.00 | 0.82 | 0.66 |
| CheckOffset | +0.04 | 0 | -0.02 | -0.04 |
| FoldOffset | +0.06 | 0 | -0.04 | -0.06 |
| RaiseOffset | -0.05 | 0 | +0.03 | +0.05 |
| PressureFoldBonus | 0.20 | 0.12 | 0.08 | 0.04 |

---

## Hand Strength Evaluation

The AI uses **equity sampling** to estimate hand strength:

1. Draw random opponent hand combinations from estimated opponent range
2. Simulate random board runouts
3. Compare `GameRule.EvaluateHand()` results
4. Return win% as equity score

Configurable parameters:
- `EquitySampleMultiplier` — scales sample count per difficulty
- `EquityEarlyStopError` — early termination when variance is low

---

## Opponent Profiling

### Opponent Type Classification

The AI classifies the player into one of 4 types based on observed behavior:

| Type | Characteristics |
| --- | --- |
| **Nit** | Low aggression, high fold threshold (>0.58) |
| **LAG (Loose-Aggressive)** | High aggression (>0.64), high raise rate (>0.28) |
| **Calling Station** | High call rate (>0.4), low fold rate (<0.26) |
| **Maniac** | Very high aggression (>0.78), high volatility (>0.62) |

Tracking metrics:
- Aggression rate (raise+allin / total actions)
- Fold rate
- Call rate
- Raise rate
- Volatility (action variance)
- Pot commitment level

### Opponent Read State

Per-match tracking:
```
OpponentReadState {
  actions: List<RecordedAction>
  classifiedType: OpponentType
  confidence: float
  aggressionHistory: float[]
  tiltEstimate: float
  pressureResponse: float
}
```

### Long-Term Memory

Cross-match memory using `OpponentLongTermMemory`:
- Keyed by opponent CID
- Stores: opponent type history, tendency deltas, bluff patterns, tilt indicators
- Memory blends affect decision weights per destiny tag (Madness/Cheat/Debt/Fate weights)

---

## Destiny Memory Model

Each destiny tag has a `MemoryBlendWeights` configuration:

| Weight | Madness | Cheat | Debt | Fate |
| --- | --- | --- | --- | --- |
| BlendScale | 1.10 | 0.95 | 0.92 | 1.04 |
| AggressionWeight | 1.18 | 0.88 | 0.82 | 1.00 |
| FoldWeight | 0.80 | 1.10 | 1.22 | 1.00 |
| RaiseWeight | 1.22 | 0.92 | 0.82 | 1.00 |

Memory is stored in a static dictionary `OpponentLongTermMemoryByKey` and persists for the game session.

---

## Boss Stage Script

Boss opponents have a staged behavioral script:
1. **Phase 1** — Normal play with heightened aggression
2. **Phase 2** (when behind) — Increased risk-taking, higher bluff rate
3. **Phase 3** (low chips) — Desperation mode, all-in tendencies

Configurable via `BossLinePackageTuning` in GameOperation.
