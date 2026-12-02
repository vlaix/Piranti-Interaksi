# AGENTS.md

## Critical Rules
1. **Use the Unity CLI (`unity`) for any change inside Unity.** Scenes, prefabs, GameObjects, components, materials, assets, project settings, builds, and tests must go through the CLI connected to the Editor (or by executing C# in the Editor via CLI). Never hand-edit Unity YAML files (`.unity`, `.prefab`, `.asset`, `.mat`, `.controller`, etc.).
2. **Do not touch Unity-generated files.** Never create, edit, move, or delete:
   - `.meta` files (Unity manages them; breaking them breaks references and GUIDs).
   - `Library/`, `Temp/`, `Logs/`, `obj/`.
   - `*.csproj`, `*.sln` (regenerated automatically).
3. **Compile & Error Verification:** After creating or modifying C# scripts, always trigger an asset refresh/recompile via the Unity CLI and read the CLI output to verify there are zero compilation errors before concluding a task.
4. **Stop on CLI Limitations:** If the Unity CLI cannot perform a specific action (e.g., physical COM port hardware testing), stop and ask for user intervention instead of attempting manual YAML workarounds.

## Project Structure
- `GDD.md` — **Single Source of Truth** for game design, 2D pseudo-3D perspective math, Arduino ADXL input thresholds, obstacle archetypes, endless difficulty scaling, and UI layout. Always read `GDD.md` before creating or modifying gameplay scripts, scenes, or prefabs. Keep `GDD.md` and `AGENTS.md` at the repository root (outside `Assets/`) to avoid unnecessary Unity re-imports.
- `Assets/` — Main game content. Respect existing numbered folders and do not create duplicate root folders (`Assets/Scripts/`, `Assets/Scenes/`, `Assets/Art/`, `Assets/Asset/`, `Assets/Audio/`):
  - `Assets/1. Scenes/` — Scene files (currently contains `SampleScene.unity`).
  - `Assets/2. Script/` — All C# scripts, organized by domain subfolders:
    - `Input/` (`ArduinoADXLReader.cs` *(implemented, namespace `TirtaBorneo.Input`, replacing legacy `ArduinoADX.cs`)*, `PlayerInputRouter.cs`, `TiltCalibrator.cs`)
    - `Track/` (`Pseudo3DProjection.cs`, `TrackEntity.cs`, `TrackSpawner.cs`, `ParallaxHorizonController.cs`)
    - `Player/` (`RunnerController.cs`, `AutoWaterShooter.cs`, `WaterProjectile.cs`, `PlayerHealth.cs`)
    - `Obstacles/` (`ObstacleBase.cs`, `BurningTrunkObstacle.cs`, `BurningBushObstacle.cs`, `LowLogObstacle.cs`, `HighBranchObstacle.cs`, `WaterPickup.cs`)
    - `Managers/` (`GameManager.cs`, `ScoreComboManager.cs`, `ObjectPoolManager.cs`, `DifficultyManager.cs`)
    - `UI/` (`HudController.cs`, `TiltIndicatorUI.cs`, `GameOverOverlay.cs`, `MainMenuController.cs`)
    - `Editor/` (`TirtaBorneoPlaceholderSetup.cs` — procedural placeholder sprite/prefab/scene builder via `Tirta Borneo > Build Gameplay Placeholder Scene`)
  - `Assets/3. Arts/` — 2D sprites, characters, obstacles, pickups, VFX, and track/horizon backgrounds.
  - `Assets/4. UI/` — UI sprites, HUD/menu prefabs, and Canvas assets.
  - `Assets/5. Audio/` — SFX, BGM, and Audio Mixer assets.
  - `Assets/6. Prefabs/` — Reusable gameplay & environment prefabs (`PF_BurningTrunk`, `PF_BurningBush`, `PF_LowLog`, `PF_HighBranch`, `PF_WaterPickup`, `PF_WaterProjectile`, `PF_SideTree`, `PF_SteamPuff`).
  - `Assets/Settings/` — URP 2D configuration (`UniversalRP.asset`, `Renderer2D.asset`, `UniversalRenderPipelineGlobalSettings.asset`, `DefaultVolumeProfile.asset`), `Lit2DSceneTemplate.scenetemplate`, `Scenes/URP2DSceneTemplate.unity`, and `InputSystem_Actions.inputactions`.
  - `Assets/Welcome/` — Default Unity 2D URP template welcome assets (`Welcome2DScript.cs`, `Unity.2D.Welcome.asmdef`, etc.).
- `Packages/manifest.json` — UPM dependencies (includes `com.unity.pipeline` `1.0.1`, `com.unity.render-pipelines.universal` `17.6.0`, `com.unity.inputsystem` `1.20.1`, `com.unity.ugui` `2.6.0`). Modify packages via CLI/package tooling, not manually unless strictly necessary.
- `ProjectSettings/` — Project configuration (`Unity 6000.6.8f1`, `activeInputHandler = 1` for New Input System, `api-compatibility-level = NET_4_6` / `.NET Framework` for `System.IO.Ports` on Windows); modify only via Unity CLI or Editor.

## Game Design Reference (`GDD.md` — Tirta Borneo)
- **Genre & Format:** Single-Player **2D Pseudo-3D 3-Lane Endless Runner + Auto-Shooter** (`1920x1080`, `60 FPS`) set during a Kalimantan tropical forest wildfire.
- **Camera & Grid Scale:** 2D Orthographic Camera (`Orthographic Size = 8.4375`, positioned at `(0, 8.4375, -10)`). Standard scale is **`1 unit = 64x64 px`** (`30 x 16.875` units; world X spans `-15` to `+15`, world Y spans `0` to `16.875`). Set sprite import **Pixels Per Unit (PPU) = `64`**.
- **2D Pseudo-3D Perspective Projection (`Pseudo3DProjection.cs`):**
  - All moving gameplay entities (obstacles, water projectiles, collectibles, roadside trees) live in **Logical Track Space** `(lanePos, heightOffset, zDepth)` and are projected onto 2D screen coordinates every frame:
    - `VanishingX = 0.0f`, `HorizonY = 11.2f`, `PlayerGroundY = 2.2f`
    - `FocalLength = 15.0f`, `LaneWidthAtPlayer = 5.0f` (Lanes `-1, 0, +1` map to `X = -5.0, 0.0, +5.0` at `zDepth = 0`)
    - `MaxSpawnDepth = 100.0f`, `DespawnDepth = -12.0f`
    - Perspective scale factor: `p = FocalLength / (FocalLength + Mathf.Max(zDepth, -FocalLength + 0.5f))`
    - `screenX = VanishingX + (lanePos * LaneWidthAtPlayer) * p`
    - `screenY = HorizonY - (HorizonY - PlayerGroundY) * p + (heightOffset * p)`
    - `transform.localScale = baseScale * p`
    - `spriteRenderer.sortingOrder = Mathf.Clamp(Mathf.RoundToInt(1000f - zDepth * 10f), -500, 1500)`
  - **Deterministic Logical Collision (CRITICAL):** Do **NOT** rely on Unity `Collider2D` overlap between player and obstacles, because pseudo-3D sprites visually overlap across different Z-depths. Resolve all collisions mathematically in Logical Track Space:
    - Collision window: `Mathf.Abs(entity.zDepth - player.zDepth) <= hitDepthWindow` (`1.6f` units) AND `Mathf.Abs(entity.lanePos - player.currentLaneFloat) <= 0.45f`.
    - Water projectile hit window: projectile `zDepth >= obstacle.zDepth` (from previous frame `prevZ <= obstacle.zDepth`) on the same lane (`Mathf.Abs(proj.lanePos - obstacle.lanePos) <= 0.45f`) while `obstacle.IsBurning == true`.

## Core Gameplay Systems
- **Player Kinematics (`RunnerController.cs`):**
  - Fixed at `zDepth = 0.0f`, switches across 3 discrete lanes (`-1`, `0`, `+1`) over `0.16s` with `0.15s` input buffering.
  - **Jump (Pitch Up / `W`):** Parabolic vertical arc (`JumpHeight = 3.6f` logical units, `JumpDuration = 0.65f`). Clears `LowLog` when `heightOffset >= 1.2f`. Triggering `Slide` mid-air executes an immediate **Fast-Fall** into `Slide`.
  - **Slide (Pitch Down / `S`):** Low crouch state (`SlideDuration = 0.70f`). Clears `HighBranch`. Triggering `Jump` during `Slide` cancels immediately into `Jump`.
  - **Health (`PlayerHealth.cs`):** `3 HP`, `1.5s` invulnerability frames (flashing sprite + camera shake) upon obstacle hit; `0 HP` triggers Game Over.
- **Auto-Shoot Water Gun (`AutoWaterShooter.cs`):**
  - Continuously fires pooled `WaterProjectile` sprites forward along the player's current lane (`FireRate = 10/s`, `DamagePerShot = 14`, `ProjectileSpeed = 95.0` Z-units/s, `MaxRange = 45.0` Z-units).
  - **Push-Your-Luck Loop:** Staying in front of burning obstacles extinguishes fire for high score + combo multipliers (`x1` to `x5`).
  - **Hydro Overdrive:** Picking up `WaterPickup` at full HP grants `2x` water damage (`28/shot`) for `5.0s`.
- **Obstacle Archetypes & Fairness Rules (`TrackSpawner.cs`):**
  - `BurningTrunk` (`FullLane`, `100 FireHP`): Extinguish crown fire for `+300` pts + combo, **then still dodge sideways** because the solid trunk remains collidable.
  - `BurningBush` (`FlameBarrier`, `60 FireHP`): Extinguish completely to remove collision and run straight through (`+150` pts + combo).
  - `LowLog` (`Low`, optional `40 FireHP` embers): Must **Jump** over (`+75` bonus if embers extinguished).
  - `HighBranch` (`High`): Flaming overhead branch/smoke; must **Slide** under.
  - `WaterPickup` (`Collectible`): Restores `+1 HP` (or triggers `Hydro Overdrive` + `+200` pts if already at `3 HP`).
  - **Guaranteed Solvable Path Rule:** Never spawn 3 un-extinguishable `BurningTrunk` obstacles on the same Z-row, and enforce minimum Z-spacing proportional to `currentRunSpeed` (`minZGap = currentRunSpeed * 0.62f`) so every sequence is physically clearable with tilt latency.
- **Endless Difficulty Scaling (`DifficultyManager.cs`):**
  - Initial `runSpeed = 28.0` Z-units/s; increases smoothly by `+1.5` Z-units/s every `250m` up to `62.0` Z-units/s cap.
  - Progressive wave phases unlock tighter patterns (`0–400m` Intro, `400–1200m` Escalation, `1200m+` Peak Wildfire).

## Arduino ADXL Serial Input & Keyboard Fallback
- **Hardware Compatibility (`Assets/2. Script/Input/ArduinoADXLReader.cs`):**
  - Default `portName = "COM17"`, `baudRate = 115200`, `ReadTimeout = 50`, parsing CSV `X,Y,Z` using gravity-based trigonometry:
    - `pitch = Mathf.Atan2(accelY, Mathf.Sqrt(accelX * accelX + accelZ * accelZ)) * Mathf.Rad2Deg`
    - `roll = Mathf.Atan2(-accelX, accelZ) * Mathf.Rad2Deg`
  - **Threaded Reading (CRITICAL):** Never call blocking `serialPort.ReadLine()` inside Unity's `Update()`. Run a dedicated background `Thread` with a `volatile` / locked latest-sample struct so main-thread FPS never stalls and stale serial buffers do not accumulate lag.
  - **Filtering & Zero Calibration:** Apply Exponential Moving Average smoothing (`alpha = 0.25f`). Support runtime `CalibrateZero()` (sets current smoothed `pitch`/`roll` as neutral `0°` offset) triggered at run start or via `C` key / UI button.
  - **Hysteresis Edge Triggers (`PlayerInputRouter.cs`):**
    - `MoveLeft`: `deltaRoll <= -22°` (re-arms when `deltaRoll >= -10°`)
    - `MoveRight`: `deltaRoll >= +22°` (re-arms when `deltaRoll <= +10°`)
    - `Jump`: `deltaPitch >= +20°` (re-arms when `deltaPitch <= +8°`)
    - `Slide`: `deltaPitch <= -20°` (re-arms when `deltaPitch >= -8°`)
    - Minimum `0.22s` per-axis debounce cooldown to prevent wrist-snap double triggers.
- **Mandatory Keyboard Fallback:** `PlayerInputRouter.cs` must always listen to Keyboard input alongside Serial input (`A`/`LeftArrow`, `D`/`RightArrow`, `W`/`UpArrow`/`Space`, `S`/`DownArrow`, `C` Calibrate, `Esc`/`P` Pause). Because the project uses the New Input System (`com.unity.inputsystem`, `activeInputHandler = 1`, `Assets/Settings/InputSystem_Actions.inputactions`), read keyboard input via `UnityEngine.InputSystem` (`Keyboard.current` / Input Actions) rather than legacy `UnityEngine.Input` unless `activeInputHandler` is set to Both. If `COM17` fails to open, log a single non-blocking warning and operate seamlessly in `Keyboard Mode`.

## Minimal HUD & Feedback
- `HudCanvas` (`Screen Space - Overlay`, `CanvasScaler` `Scale With Screen Size` `1920x1080`, `matchWidthOrHeight = 0.5`):
  - **Top-Left:** 3 HP Water-Drop icons + Sensor Status Pill (`ADXL COM17` / `KEYBOARD`) + `[C] Calibrate` hint.
  - **Top-Right:** Distance (`m`), Score, and Combo badge (`x1`–`x5`).
  - **Bottom-Center:** Compact `TiltIndicatorUI` reticle displaying live Pitch/Roll tilt relative to the `±20°/±22°` trigger ring for immediate physical control feedback.

## Technical Context & Conventions
- **Unity Version & API:** Unity `6000.6.8f1` (URP 2D workflow). Use `ObjectPoolManager` for all obstacles, water projectiles, pickups, and VFX particles (zero `Instantiate`/`Destroy` churn during active endless runs). If `Rigidbody2D` is ever used for cosmetic particles, use `rb.linearVelocity` instead of deprecated `rb.velocity`.
- **Code Style:**
  - Standard Unity C#: `PascalCase` for classes, structs, enums, public properties, and methods; `camelCase` for local variables and private fields.
  - One `MonoBehaviour` per `.cs` file, with the filename matching the class name exactly.
  - Keep `ArduinoADXLReader` thread-safe and cleanly terminate the thread + close `SerialPort` in both `OnDestroy()` and `OnApplicationQuit()`.
- **Skills Usage:** Always check installed global skills at `~/.gemini/config/skills/` (or `.agents/skills/` if added to the workspace later), such as `unity-cli`, `unity-pipeline`, `2d-pixel-perfect`, `sprite-editor`, `ui-ugui`, and `project-auditor-fixes`, when performing specialized tasks matching those domains.