# P0 PlayMode Automation Notes

Goal: provide a practical checklist for running PlayMode regression around linkage/momentum systems.

## Important
- This folder currently contains guidance and templates.
- If you add real PlayMode tests, keep them stable and scene-independent where possible.

## Run Tests (CLI)
Replace `<UnityVersion>` with your local editor version.

```powershell
"C:\Program Files\Unity\Hub\Editor\<UnityVersion>\Editor\Unity.exe" -projectPath . -runTests -testPlatform PlayMode -testResults TestResults\playmode-results.xml
```

## Run Tests (Editor)
1. Open `Window -> General -> Test Runner`
2. Switch to `PlayMode`
3. Click `Run All` (or run selected tests)

## Failure Report
When a test fails, include:
- failed assertion text
- stack trace
- minimal reproduction steps

## Suggested Coverage (P0)
1. Save migration compatibility (old snapshot -> new fields)
2. Momentum gain/spend limits
3. Linkage tag produce/consume flow
4. Continue flow after round end
5. Tutorial first-run progression
