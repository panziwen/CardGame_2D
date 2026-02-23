# Validation Progress (Non-Linkage-Density) - 2026-02-23

Scope: proceed with all validation items **except** `avg_linkage >= 3.0`.

---

## A. Automated Checks (Done)

### A1) Build
- Command:
  - `dotnet build CardGame_2D.sln -nologo`
- Result:
  - `PASS` (0 error)

### A2) Warning Baseline
- Command:
  - `powershell -ExecutionPolicy Bypass -File Tools/CheckBuildWarnings.ps1`
- Result:
  - `PASS`
  - `current=3, baseline=3, unexpected=0, resolved=0`

### A3) Metrics Core Gate (R100/R300)
- Commands:
  - `Tools/AnalyzeBattleMetrics.ps1 ... -Core`
- Result:
  - `PASS` on R100
  - `PASS` on R300
- Notes:
  - long_round=0%
  - big_joker_over_limit=0
  - dominant_linkage_rate within core threshold

---

## B. Blocked/Not Runnable in Batch (Current Session)

### B1) Static Suite Core
- Command:
  - `RegressionSuiteRunner.RunStaticSuiteBatch`
- Status:
  - `BLOCKED`
- Reason:
  - project lock by existing Unity instance.
- Evidence:
  - `Logs/run_static_suite_core.log`

### B2) Static Suite Strict
- Command:
  - `RegressionSuiteRunner.RunStaticSuiteStrictBatch`
- Status:
  - `BLOCKED`
- Reason:
  - project lock by existing Unity instance.
- Evidence:
  - `Logs/run_static_suite_strict.log`

---

## C. Manual Validation Pending (Non-Linkage-Density)

The following still need editor/runtime manual check:

1. UI layering
   - no overlap on hand cards / opponent info / action buttons
   - 1080p readability and interaction area not blocked
2. Tag display consistency
   - no ghost tags (UI state equals runtime state)
3. Continue flow
   - return title -> continue -> deal/act/settle still normal
4. Save/restore consistency
   - momentum/tag state after resume is correct
5. Turn timeout behavior
   - no "countdown moving but cannot act" lock state
6. Core gameplay loop continuity
   - new run -> battle -> settlement -> next battle
7. Perception checks
   - three archetypes are distinguishable in real play
   - new player can understand core loop within 3 rounds

---

## D. Explicitly Excluded in This Pass

- `avg_linkage >= 3.0` strict-density optimization (deferred by request).

