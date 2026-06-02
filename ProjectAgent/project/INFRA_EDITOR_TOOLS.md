# Editor Tools

A comprehensive set of Unity Editor tools supporting regression testing, validation, batch operations, and prefab management. Located in `Assets/Script/Editor/`.

---

## Regression Testing Tools

### `RegressionBatchPlayModeRunner.cs`
Automated PlayMode test runner for batch regression:
- Loads game scenes in PlayMode
- Configures AI-vs-AI matches
- Collects round metrics (chip delta, win/loss rate, hand distributions)
- Supports configurable round count and CSV export

### `RegressionSuiteRunner.cs`
Orchestrates multiple regression scenarios:
- Runs a suite of predefined test configurations
- Logs pass/fail per scenario
- Supports incremental test addition

### `BattleRegressionPresetTool.cs`
Manages preset configurations for regression battles:
- Save/load preset combinations of:
  - Player character, NPC character
  - Table type (normal/boss/destiny), chapter
  - Stake, power tier
  - Number of rounds
- Batch execution of all presets in a folder

### `BattleRegressionReportTool.cs`
Post-processing and report generation:
- Aggregates regression results from CSV files
- Generates summary statistics (avg chip delta, win rate, etc.)
- Highlights regressions against baseline

---

## Validation Tools

### `GameplayClosureBatchValidator.cs`
Validates game state closure invariants:
- Verifies no memory leaks after round end
- Checks object pool balance (all spawned objects returned)
- Validates event listener cleanup

### `GameplayClosureLiveKick.cs`
Runtime validation hook:
- Attaches to live PlayMode sessions
- Periodically checks closure invariants during gameplay
- Logs warnings on violations without interrupting play

### `SettlementEdgeCaseValidator.cs`
Tests settlement (payout) edge cases:
- All possible pot split scenarios
- Side pot calculations
- All-In with multiple over-calls
- Refund logic when one player has contributed more

### `SaveContinueValidationTool.cs`
Validates continue-save integrity:
- Checks that continue state doesn't leak intra-round data
- Verifies `ContinueEntryEnabled` flag lifecycle
- Ensures save migration doesn't corrupt data

### `MissingScriptFinder.cs`
Scans all prefabs and GameObjects in the project for missing script references. Reports:
- Path to broken GameObject
- Missing script type name
- GUID of the missing reference

### `SelectionNullGuard.cs`
Editor utility that guards against null reference errors in inspector selections. Automatically:
- Checks selected objects for missing references
- Highlights potential null issues in the inspector

### `UiPrefabBindingGuard.cs`
Validates UI prefab bindings:
- Ensures all serialized UI component references resolve correctly
- Detects broken prefab connections after refactoring
- Reports missing canvas, event system, or camera references

---

## Batch Operations

### `ManualAcceptanceBatchRunner.cs`
Runs manual-acceptance test scenarios in batch:
- Configures a series of game scenarios
- Waits for human evaluation after each scenario
- Records acceptance verdict

### `UIProductionPrefabInstaller.cs`
Batch prefab installation tool:
- Scans UI prefabs for production readiness
- Installs missing required components
- Applies consistent naming/canvas settings

### `CharacterTablePrefabAutoWire.cs`
Automation for character table prefabs:
- Auto-wires serialized references on `CharacterTable` prefabs
- Scans scenes for `CharacterTableParent` instances
- Connects character data (CID → prefab mapping)

### `PixelVfxPrefabBuilder.cs`
Builds pixel-art VFX prefab variants from source:
- Configures material overrides
- Sets sorting layers and order
- Generates output prefab in target folder

### `RuleModifierTestDataGenerator.cs`
Editor-only generator for rule modifier test assets:
- Lives under `Assets/Script/Editor/` so `UnityEditor` references stay out of runtime folders
- Creates sample `RuleModifierSO` assets under `Assets/Resources/Rules`
- Intended for local tooling and test-data setup, not runtime gameplay

---

## Rule Modifier Editor

### `Assets/Script/Editor/RuleModifier/`

Editor tools for the Rule Modifier system:
- Browse, filter, and inspect `RuleModifierSO` assets
- Preview rule generation for a given chapter + destiny tag
- Validate rule exclusivity and constraint satisfaction
- Batch-edit weights across multiple rule assets
