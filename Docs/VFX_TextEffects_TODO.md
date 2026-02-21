# Pixel VFX & Text FX TODO

## Scope
- Style: pixel-art only.
- Goal: improve combat readability and feedback.
- Rule: all UI/layout remains prefab-driven; do not create runtime layout by code.

## P0 - Must Do First
- [x] Turn phase banner feedback (`GameSceneInterfaceInGame`)
  - Text FX: phase change pop + outline flash.
  - Pixel VFX: small sweep/glint on banner.
- [x] Turn timeout pressure feedback (`TurnFlow`, `GameSceneInterfaceInGame`)
  - Text FX: pulse at low time.
  - Pixel VFX: warning sparks at critical threshold.
- [x] Betting action impact (`BettingSystem`)
  - Text FX: floating action text for Check/Call/Raise/Fold/All-In.
  - Pixel VFX: chips/smoke impact, stronger burst for All-In.
- [x] Card phase beats (`TableSystem`, `CardSystem`, `CardCell`)
  - Text FX: Flop/Turn/River stamp.
  - Pixel VFX: deal trail, flip flash, burn ash.
- [x] Dice result feedback (`DiceCell`, `DicePanel`)
  - Text FX: final value bounce.
  - Pixel VFX: impact ring + tiny debris on settle.
- [x] Magic/Joker cast feedback (`MagicJokerPanel`, `CardCell`)
  - Text FX: short cast toast with skill name.
  - Pixel VFX: color-coded cast burst (Magic/Joker).
- [x] Round result impact (`ContinuePanel`, `GameFlow`)
  - Text FX: Victory/Defeat/Draw intro.
  - Pixel VFX: confetti/sparks variant by result.

## P1 - High Value
- [x] World HUD number transitions (`GameSceneInterfaceNotInGame`)
  - Text FX: smooth count-up for Chips/BossPoint.
  - Pixel VFX: light sparks on gain.
- [x] Reward and bankruptcy popups (`GameSceneInterfaceNotInGame`)
  - Text FX: title reveal.
  - Pixel VFX: reward glitter / warning dust.
- [x] Character table hover feedback (`CharacterTable`)
  - Text FX: lock reason emphasis.
  - Pixel VFX: hover border glow, boss table ambient particles.
- [x] Shared button interaction feedback (`BaseBtn`)
  - Text FX: hover/click micro response.
  - Pixel VFX: 1-frame click spark.

## P2 - Polish
- [x] Start/settings page transitions (`StartSceneInterface`, `StartSettingsPanel`)
- [x] Skill trace panel readability polish (`BetDis`)

## Asset/Tech Tasks
- [x] Add pixel particle prefabs and assign to `AllGameUseDataSet` FX slots.
- [x] Add reusable text FX helper (TMP scale/color/alpha tween presets).
- [x] Add a small event-to-effect bridge for non-skill UI events (win/lose/timeout/button).
- [x] Add quick toggle to disable all FX for performance testing.
- [x] Add runtime FX stress probe for repeat-trigger GC smoke checks.
- [x] Add UI readability probe for multi-resolution/offscreen checks.

## Implemented But Needs Tuning
- [x] Re-tune all pixel VFX color palette and alpha curve consistency.
- [x] Re-tune `FxTurnPhaseChange` / `FxStreetStamp` position and burst size to avoid UI crowding.
- [x] Re-tune `FxDiceSettle` readability (less overlap with dice text, shorter tail).
- [x] Increase visual difference between `FxBettingAction` / `FxBettingFold` / `FxBettingAllIn`.
- [x] Re-tune round-end result effects (`FxRoundVictory` / `FxRoundDefeat` / `FxRoundDraw`) intensity.
- [x] Run one pass of low-spec performance tuning (particle count/lifetime cap).

## Validation Checklist
- [x] No UI overlap caused by effects.
- [x] Effects stay readable at 1920x1080 and lower resolutions.
- [x] Effects respect current prefab anchors/layout.
- [x] No runtime component creation for UI layout.
- [x] No GC spikes on repeated triggers.
