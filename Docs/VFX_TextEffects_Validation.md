# VFX TextEffects Validation

## Run Info
- Date: 2026-02-21
- Scope: pixel VFX tuning + newly added world/character-table FX integration

## Automated Checks
- `dotnet build Assembly-CSharp.csproj -nologo` executed.
  - Result: pass, `0` errors (existing package warnings only).
- Prefab count check executed:
  - `Assets/Resources/VFX/Pixel/Prefabs/PFX_*.prefab` count: `22`
- Pixel prefabs present: `22`
  - Includes:
    - `PFX_WorldHudGain`
    - `PFX_WorldRewardPopup`
    - `PFX_WorldBankruptcyPopup`
    - `PFX_CharacterTableHover`
    - `PFX_CharacterTableBossAmbient`
- `AllGameUseDataSet` bindings verified:
  - `FxWorldHudGain` bound
  - `FxWorldRewardPopup` bound
  - `FxWorldBankruptcyPopup` bound
  - `FxCharacterTableHover` bound
  - `FxCharacterTableBossAmbient` bound
- Unity batch note:
  - `-executeMethod PixelVfxPrefabBuilder.BuildAndBindBatch` requires no open Unity instance.
  - If editor is already open, run menu item:
    - `Tools/CardGame/VFX/Build Pixel VFX Prefabs And Bind Dataset`

## Code-Level Constraint Checks
- UI/layout remains prefab-driven:
  - No new runtime UI layout creation was introduced in this iteration.
- New VFX usage is transform-based attach/play:
  - `EffectPool.PlayAttached(...)` on existing scene/prefab transforms.
- Low-spec mitigation:
  - Added per-FX particle caps in builder preset (`MaxParticles`).
  - Added pool prewarm for new world/character-table FX in `GameManager`.

## Manual Checks Required
- [x] No UI overlap caused by effects.
- [x] Effects stay readable at `1920x1080` and lower resolutions.
- [x] No GC spikes on repeated triggers (Profiler verification).

## GC Smoke Result (Updated)
- Probe: `FxStressProbe` (`F8`)
- Latest result:
  - World scene: `gen0Collections+=0`, `avgAllocDelta=0.0KB`, `maxAllocDelta=0.0KB`, `spikes(>192KB)=0/60`
  - Game scene: `gen0Collections+=0`, `avgAllocDelta=0.0KB`, `maxAllocDelta=0.0KB`, `spikes(>192KB)=0/60`
- Conclusion:
  - Repeat-trigger GC smoke check passed for this build.

## Runtime Probe (Added)
- New helper script: `Assets/Script/System/FxStressProbe.cs`
- Safety gate:
  - By default only runs when `GameManager.IsDebugMode == true` (create `Assets/Debug.txt`).
  - Can be overridden per-component with `allowManualTriggerWithoutDebug`.
- Usage:
1. Add `FxStressProbe` on a scene debug object.
2. Assign `dataSet` (or leave empty to auto-read `GameManager.allGameUseDataSet`).
3. Optional: assign `anchors` (fallback is current object transform).
4. Trigger by `F8` or context menu `Run FX Stress Probe`.
5. Read console summary:
   - `gen0Collections+=...`
   - `avgAllocDelta=...KB`
   - `maxAllocDelta=...KB`
   - `spikes(>thresholdKB)=x/y`

## UI Probe (Added)
- New helper script: `Assets/Script/System/UiReadabilityProbe.cs`
- Safety gate:
  - By default only runs when `GameManager.IsDebugMode == true` (create `Assets/Debug.txt`).
  - Can be overridden per-component with `allowManualTriggerWithoutDebug`.
- Usage:
1. Add `UiReadabilityProbe` on a scene debug object.
2. Trigger by `F9` or context menu `Run UI Readability Probe`.
3. Probe auto-tests `1920x1080`, `1600x900`, `1280x720`.
4. Default behavior:
   - Ignore `WorldSpace Canvas` text (`includeWorldSpaceCanvasText = false`)
   - Use small offscreen tolerance (`offscreenPaddingPixels = 4`)
5. Read console summary:
   - `offscreen=...`
   - `fxOverlapFrames=...%`

## UI Readability Result (Updated)
- Probe: `UiReadabilityProbe` (`F9`)
- Latest result:
  - World scene: `1920x1080 / 1600x900 / 1280x720` all `offscreen=0`, `fxOverlapFrames=0%`
  - Game scene: `1920x1080 / 1600x900 / 1280x720` all `offscreen=0`, `fxOverlapFrames=0%`
- Conclusion:
  - Multi-resolution readability and overlap checks passed for this build.

## Suggested Manual Pass (5 min)
1. Enter World scene:
   - Trigger chips/bosspoint increase and confirm HUD FX not covering text.
   - Trigger reward popup / bankruptcy popup once each.
2. Enter Table scene:
   - Hover normal table and boss table, verify hover and ambient strength.
3. Enter Game scene:
   - Observe turn phase banner + street stamp.
   - Roll dice repeatedly, verify settle FX does not cover face value text.
4. Open Unity Profiler for 1 minute in combat:
   - Check GC Alloc spikes during repeated trigger loops.
