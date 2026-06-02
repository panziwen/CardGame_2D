# Testing Infrastructure

## Overview

The project currently has a **PlayMode test directory** with guidance/templates. The primary testing strategy relies on **Editor tools** (batch regression runners) rather than Unity Test Framework tests.

---

## PlayMode Tests (`Assets/Tests/PlayMode/`)

### Current State

The `PlayMode/` directory contains `README_PLAYMODE_TESTS.md` with setup guidance. No actual test files exist yet — the README provides templates and suggestions.

### Running Tests

**CLI:**
```powershell
"<UnityEditorPath>\Unity.exe" -projectPath . -runTests -testPlatform PlayMode -testResults TestResults\playmode-results.xml
```

**Editor:**
1. Open `Window → General → Test Runner`
2. Switch to **PlayMode** tab
3. Click **Run All**

### Suggested P0 Coverage (from README)

| Priority | Area | What to Test |
| --- | --- | --- |
| P0 | Save migration | Old snapshot → new fields compatibility |
| P0 | Momentum limits | Gain/spend caps per street |
| P0 | Linkage flow | Produce/consume tag lifecycle |
| P0 | Continue flow | Round end → continue save validity |
| P0 | Tutorial flow | First-run progression through all 5 steps |

---

## Regression Testing (Primary Testing Approach)

The regression system runs **AI-vs-AI matches in batch mode**, collecting metrics and validating outcomes. This is the project's main testing strategy.

### Key Components

| Tool | Purpose |
| --- | --- |
| `RegressionBatchPlayModeRunner` | Run N rounds, collect metrics |
| `RegressionSuiteRunner` | Run multiple scenarios in sequence |
| `BattleRegressionPresetTool` | Manage test configurations (presets) |
| `BattleRegressionReportTool` | Generate reports from CSV results |
| `ManualAcceptanceBatchRunner` | Human-evaluated test scenarios |

### Workflow

```
1. Configure presets (characters, table, chapter, rounds)
2. Run RegressionBatchPlayModeRunner
3. Collect CSV metrics
4. Run BattleRegressionReportTool for summary
5. Compare against baseline (BuildWarningBaseline.txt)
```

### Metrics Collected

Per-round CSV export includes:
- Round number, winner, pot size
- Player/NPC chip delta
- Hand type strength (pair, flush, etc.)
- Actions taken (Check/Call/Raise/Fold/AllIn)
- Momentum gained/spent per street
- Linkage tags produced/consumed
- Dice skills triggered
- Magic/Joker cards used

---

## Validation Tools

Runtime validation that can be run during manual testing:

| Tool | Checks |
| --- | --- |
| `GameplayClosureBatchValidator` | Pool balance, listener cleanup, no leaks |
| `GameplayClosureLiveKick` | Real-time invariant checks during PlayMode |
| `SettlementEdgeCaseValidator` | All pot split / refund scenarios |
| `SaveContinueValidationTool` | Continue save integrity |
| `GameRule.SettlementMath.RunSelfCheck()` | Settlement math correctness (5 test cases) |

---

## PowerShell Scripts

Located in `Tools/` directory:

| Script | Purpose |
| --- | --- |
| `RunStaticSuite.ps1` | Launch the static regression suite from CLI |
| `AnalyzeBattleMetrics.ps1` | Post-process CSV metrics into readable report |
| `CheckBuildWarnings.ps1` | Check build output for warnings (compares vs baseline) |
| `GenerateDiceTypeIcons.ps1` | Generate dice type icon sprites |
| `BuildWarningBaseline.txt` | Baseline file for warning regression checking |
