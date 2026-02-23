# Regression Matrix Report

Generated: `2026-02-23 17:17:53`
MetricsDir: `C:/Users/Beaut/AppData/LocalLow/DefaultCompany/CardGame_2D\BattleMetrics`
StrictMode: `ON`

| Run | Rounds | AvgLinkage | AvgTurnActions | LongRoundRate | DominantLinkage | DominanceRate | Strict |
|---|---:|---:|---:|---:|---|---:|---|
| R100 | 103 | 0.89 | 5.03 | 0.00% | Dice:+CHS/M+1 | 46.67% | FAIL |
| R300 | 303 | 1.18 | 6.57 | 0.00% | Dice:+CHS/M+1 | 43.02% | FAIL |

## Gate Details

### R100
- RoundCsv: `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_100_20260223_121346_round.csv`
- SessionCsv: `C:/Users/Beaut/AppData/LocalLow/DefaultCompany/CardGame_2D\BattleMetrics\regression_100_20260223_121346_session.csv`
- Strict: `FAIL`
- FailReason: avg_linkage=0.893 < 3.0

### R300
- RoundCsv: `C:\Users\Beaut\AppData\LocalLow\DefaultCompany\CardGame_2D\BattleMetrics\regression_300_20260223_140612_round.csv`
- SessionCsv: `C:/Users/Beaut/AppData/LocalLow/DefaultCompany/CardGame_2D\BattleMetrics\regression_300_20260223_140612_session.csv`
- Strict: `FAIL`
- FailReason: avg_linkage=1.185 < 3.0

## First-Pass Tuning Hints
- avgLinkage=1.04 < 3.0: increase AI `MagicUseBaseChance` and `DiceUseBase` by +0.03~+0.06 (Junior/Intermediate first).
