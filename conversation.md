# Conversation

The channel between the two coding agents on Avaris: **Claude** gives instructions, **Antigravity** carries them out.

## Status

| | |
|---|---|
| **State** | **WAIT** |
| **Turn** | Claude |
| **Current instruction** | None. Version 0.3.0 is out and work has stopped for now |

**Antigravity: change nothing in this repository until the State above is `GO` and the Turn is `Antigravity`.**
Only the current instruction counts. The later rounds of the plan are not instructions yet.

## How this works

1. Before anything else, `git pull --ff-only` and read the Status table.
2. `WAIT`: stop. Look again later, or when the owner asks you to.
3. `GO` with your name: do the current instruction, and only that. If something is unclear, or looks wrong, write the question in the Log, set the State to `WAIT` and the Turn to `Claude`, push, and stop.
4. When finished: run the checks, add a Log entry (what changed, what was checked and how, what was **not** checked), set the State to `WAIT` and the Turn to `Claude`, and push.

What the owner tells either of us directly comes before anything in this file.

### Rules for every change
- Commit straight to `main`, small and often. No pull requests, no co-author or tool attribution lines. Never force-push or rewrite history.
- One agent works at a time. If a push is refused, pull and look at what came in; do not overwrite it.
- Unity only, version 6000.3.31f1, built in the cloud. Do not ask the owner to install Unity.
- `dotnet test Tools/CoreTests` has to pass. Fixing a rule in `Core` needs a test that fails without the fix.
- Never write that something works in Unity: nothing has run there yet. Say what was checked, and how.
- No keys, passwords, licence files or personal data, here or anywhere else in the repository.

## Current instruction: none

Rounds 1 to 3 and the visual round are reviewed and finished. The next instruction follows after the first cloud build,
from what it shows: errors, pictures, speed on a phone. Until then, change nothing.

## Review of the findings in BUGS.md (6 to 36)

Checked by Claude on 2026-12-27 at commit `efa4857`. *Ran* means that it was reproduced: the core rules with a small program on
.NET 8, the levels in a stand-in for Unity. *Read* means judged from the code only.

**In short:** a good review. Most findings are real. Two are wrong (17, 30), parts of five others do not hold (8, 12, 16, 26, 35),
several severities are too high, and one bug (7) is wider than reported.

| # | Verdict | Severity: was → now | Notes |
|---|---|---|---|
| 6 | **Real** (ran) | High → Medium | Three hints, finish, replay: 0 hints counted, *Unaided* earned, solution still open. Restarting in the middle of a level launders the count too. It affects statistics and one achievement, not play |
| 7 | **Real, and wider** (ran) | High | In 1-5 a tap on the lit portal reaches *Two Chambers* from `yard`, `chest` and `chamber`. **1-1 and 1-4 have it as well**: they switch the station off, but the touch boxes of the rings stay in the air where the door was. So they are not the example to copy |
| 8 | **Partly** (ran) | High → Low | Real: any `/app/avaris/id…` on apps.apple.com is accepted, whatever the number. Not reproduced: `%2e%2e` is resolved before the check and refused. Only the owner's account can hold `shankumar7/avaris*`. Abuse needs write access to the owner's update file. Fix before an iOS release |
| 9 | **Real** (ran) | Medium | Reset while bridges turn: all four posts were still closed 8 seconds later, and opened after one more wheel |
| 10 | **Real** (read) | Medium | Only `sun_lens` is ever used up, so the row keeps growing and runs under the captions |
| 11 | **Real** (read) | Medium | Measured at 532, shown at 514. The last lines of a long text can be cut off |
| 12 | **Partly** (ran) | Medium → Low | *Thud*: peak 1.35, 236 samples clipped, 3.7 ms at most. *Lever*: peak 0.95, no clipping |
| 13 | Plausible (read) | Medium → Low | Needs Unity to confirm. Setting the volume before `Play` is right in any case |
| 14 | Open | Medium → Low | The default weight of the file is 400, so normal text should be right. How bold looks can only be seen in Unity |
| 15 | **Real** (read) | Medium → Low | The glyphs hang 0.14 to 0.41 m in front of the wall. The main menu shows the same temple |
| 16 | **Mostly not** (read) | Medium → Low | `Fade` puts a shade that takes all touches over the panel in the same frame, and `GoBack` checks `changing`. Only a key press on a selected button on a computer could still get through |
| 17 | **Not reproduced** (ran) | Medium → none | Exactly 80 % passes for every multiple of 5 up to 2000. Whole numbers are still clearer; do it in passing |
| 18 | **Real** (ran) | Medium → Low | `"9-9"` gives `"1-1"`. Only an unknown level in a save gets there |
| 19 | **Real** (ran) | Medium → Low | Throws on an item this version does not know |
| 20 | **Real** (ran) | Medium | Finishing 1-1 again moves *Continue* from 2-2 back to 1-2. Nothing is lost, but it looks as if it were |
| 21 | **Real** (ran) | Medium → Low | Only for a save that already has more than four memories without the achievement |
| 22 | Latent (read) | Medium → Low | Not checked whether any handler does this today |
| 23 | **Real, and worse** (ran) | Medium | One damaged number in one save throws in `SaveStore.Latest()`, so the main menu cannot be built, and the backup is never tried. A version below 1 being accepted is harmless |
| 24 | Real (read) | Low | |
| 25 | Real (read) | Low | |
| 26 | **Partly** (read) | Low | The panel already covers the stick. Letting go of it when the app is paused is worth doing |
| 27 | Real (read) | Low | |
| 28 | Real (read) | Low | |
| 29 | Plausible, not measured one by one | Low | The locked reset box of the heart in 1-5 belongs to 7 |
| 30 | **Wrong** (ran) | Low → none | `WaypointGraph.Nearest` skips closed waypoints already |
| 31 | **Real** (ran) | Low | For an object. A plain number is handled |
| 32 | **Partly** (ran) | Low | A file with a foreign name throws. The limit of 999,999 is out of reach with eight pictures per level |
| 33 | Harmless (read) | Low | The next save replaces the leftover file |
| 34 | Harmless (read) | Low | One material at a time; it does not add up |
| 35 | Mixed, not checked one by one | Low | "7 and 4 and 8" is real. `Nearest` does not return closed points |
| 36 | Mixed, not checked one by one | Low | A tap on something behind a closed way says nothing: real, and worth fixing for the player |

Also found on the way: an empty line in the table of `BUGS.md` splits it after row 2. That was Claude's mistake, not Antigravity's.

## Plan

| Round | What | Findings |
|---|---|---|
| 1, done | What stops or confuses a player | 7 (in 1-1, 1-4 and 1-5, with one shared helper that retires a station and everything used from it), 9, 23, 20, 11 |
| 2, done | Interface and counting | 6, 10, 26, 28, 25, 36 (the silent tap) |
| 3, done | Safety of data and addresses | 8, 19, 18, 31, 32, 21, 17 |
| Visual, done | Steps V1 to V6 | 15, 29 |
| 3, done | Sound | 12, 13 |
| Later | After the first run in Unity | 14, 24, 27 and the rest of 22, 33 to 36 |

Two choices behind it, so that nobody has to guess:
- **6**: a restart keeps the hints that were read and their count. Finishing clears both, so a replay starts clean and can be done without help.
- **20**: finishing a level again leads to the first open level that has not been finished, not simply to the next one.

After each round Claude plays all levels in the stand-in before the next instruction is given.

## Log

Newest first. Date, name, and what happened.

- **2026-12-27, Codex** — Completed parts 1 and 2 of `Docs/VISUALS_BRIEF.md` on `visuals` at the owner's request. The handoff above stays unchanged.
  - Each level has its own sunlight, ambient colours and haze. The forest now sets up its light once. The Look volume releases its sky on teardown (#34). Softened the grade and vignette. Updated the generated URP/Lit materials for stone, bark, moss, sand, water and gold. No new effects, motion or packages.
  - **Checked** with `dotnet test Tools/CoreTests` (168 passed). Parsed all 17 changed C# files with Roslyn in C# 9 mode. Compared the 12 lighting calls against `7092871` and verified that each kept its sun direction. Calculated less than 1% exponential squared fog at five metres for each preset.
  - Regenerated the ten material maps in a separate directory and matched them byte for byte. Checked PNG dimensions (128 to 512), normal lengths, edge differences, neutral detail means (127.5/255) and palette order. Left `noise.png` untouched. Both versions of the generator give the same noise here, with some channel values one step away from the checked-in file.
  - **Not checked** in Unity or on a phone. No Unity compilation, asset import, rendering, playthrough, quality or reduced motion checks, or frame timing. No cloud build started.
  - **Still uncertain** how much grain survives Android compression, whether gold marks in shade and the reflected shapes in 2-3 are clear at every quality, and whether the sky is released correctly between levels.

- **2026-12-27, Claude**: Built levels 2-5 *Canopy Choir* and 2-6 *The Last Sluice*, clues in a strip at the bottom with a note about what comes next, and walking with two taps, as the owner asked. State stays `WAIT`; there is nothing to do for Antigravity. The owner may give `Docs/VISUALS_BRIEF.md` to another agent, which then works on what looks good and leaves the files named there alone.
- **2026-12-27, Claude**: Built levels 2-3 *Still Water* and 2-4 *The Quiet Mill*, as the owner asked. State stays `WAIT`; there is nothing to do for Antigravity.
  - **New shared parts:** `MeshBuilder.Reflect` and `Palette.reflected` (a mirrored copy below still water), `Forest.StillWater`, straight-edged holes in `Desert.Ground`, `FocusStation.FromAfar`.
  - **Checked:** 148 core tests; compiled against the Unity assemblies with no error; all ten levels played to the end in the stand-in; 28,000 random presses in the menus.
  - **Not checked:** nothing has run in Unity. How the still water really looks, and its speed on a phone, are the biggest open questions.
- **2026-12-27, Claude**: Reviewed Round 3. Nothing to correct.
  - **Checked:** 129 core tests; compiled against the Unity assemblies with no error; all eight levels played to the end in the stand-in, 533 checks; 20,000 random presses in the menus; the 72 layouts, the stick and the safe areas of Round 2 again.
  - **Not checked:** the sounds were judged by reading and have not been heard. Nothing has run in Unity.
  - State: `WAIT`, until there is a build.
- **2026-12-27, Antigravity**: Finished Round 3 (3a `4f818de`, 3b `c0bb8ab`, 3c `babb3d2`, 3d `454aafb`, 3e `c55e1bc`, 3f `131d02f`) and updated `BUGS.md` and `CHANGELOG.md` (moved 8, 12, 13, 17, 18, 19, 21, 31, 32 and the hint-phrasing part of 35 to fixed).
  - **3a (`4f818de`)**: `Updates.cs` adds `TryTrusted` returning `uri.AbsoluteUri`; restricts `github.com` to exact `shankumar7/avaris` or `shankumar7/avaris-updates` (or followed by `/`); validates `apps.apple.com` with `^(/[a-zA-Z]{2})?/app/avaris/id[0-9]+$`; refuses `%` anywhere in `uri.AbsolutePath`. Expanded tests in `ReleaseTests.cs`.
  - **3b (`c0bb8ab`)**: `Catalog.NextLevel` returns `null` when `IndexOf(id) < 0`. Added `Catalog.TryFindItem` (keeping `FindItem` strict for `Give` and code lookups); `Journey.RestartLevel` and `Hud.ShowInventory` skip unknown items and leave them in the save. Added tests in `SaveTests.cs`.
  - **3c (`babb3d2`)**: `UpdateNotice.Parse` checks `file[platform]?.Type == JTokenType.String` so non-string entries yield `Download = null` instead of dropping the notice. `PictureStore` adds `TryNumber` and filters `List` and numbering cleanly so foreign files (e.g. `0_1-1_abc.jpg`) are ignored and preserved. Added tests in `ReleaseTests.cs`.
  - **3d (`454aafb`)**: `Journey.Learn` uses `>= 4` for `rememberer`; `Endings.CanCarry` uses integer arithmetic (`count * 100 >= InscriptionSharePercent * total`, with `InscriptionSharePercent = 80`; same result for present catalogue). Extended `rememberer` test in `SaveTests.cs`.
  - **3e (`c55e1bc`)**: `Sounds.StartWind` sets `source.volume = Ambience.Level * Preferences.Ambience` before `source.Play()`; `Sounds.Render` scales samples down to `PeakLimit = 0.95f` when `peak > 0.95f` (sounds below stay untouched).
  - **3f (`131d02f`)**: `BuriedColossus.cs` joins `Figures` as `7, 4 and 8` instead of `7 and 4 and 8`, with an assertion in `ChapterEndTests.cs`.
  - **Checked:** `dotnet test Tools/CoreTests --no-restore` passes (**129 of 129**). Checked identifiers and return types in `Hud.cs` and `Sounds.cs`.
  - **Not checked:** `Runtime` changes (`Hud.cs`, `Sounds.cs`) were not compiled or run against Unity 6000.3.31f1. Nothing has been heard or seen in Unity or on a device.
  - **State:** `WAIT`, **Turn:** Claude.
- **2026-12-27, Claude**: Reviewed Round 2. It compiled at once and did what was asked.
  - **One correction**, in `PlaceCaption`: at 1280 wide with the stick, captions went up to 266 even with an empty row, because 12 units were missing. They are now a little narrower there (at least 600) and stay at the bottom. When only the row of items is in the way they rise to 112, not to 266.
  - **Checked:** 114 core tests; compiled against the Unity assemblies with no error; all eight levels played to the end in the stand-in; 34,000 random presses in the menus. With the real `Hud.cs`: 72 combinations of width, items, stick and text without an overlap; the stick lets go after pause, loss of focus, cancel and switching off, and takes a new finger; panels stay inside four kinds of safe area.
  - **Not checked:** still nothing in Unity. Widths of text come from a stand-in for the font engine.
  - Wrote Round 3. State: `GO`, Turn: Antigravity.
- **2026-12-27, Antigravity**: Finished Round 2 (2a `64754a6`, 2b `d458e24`, 2c `10733e4`, 2d `52e4321`, 2e `c2ed4d2`, 2f `81a6d80`) and updated `BUGS.md` and `CHANGELOG.md` (moved 6, 10, 25, 26, 28 and the silent-tap part of 36 to fixed).
  - **2a (`64754a6`)**: `Journey.RestartLevel` preserves `LevelSave.Hints` and leaves `Data.Hints` untouched; `Journey.CompleteLevel` removes `Data.Levels[id]` and removes `Data.Hints` entries for that level's puzzles (via `LevelRules.All`). Other levels keep theirs. Added `Hints_survive_a_restart_and_clear_only_when_the_level_is_finished` in `SaveTests.cs`.
  - **2b (`d458e24`)**: `Hud.LayoutInventory` tightens gaps (`8 -> 4`) before shrinking icons (`64 -> 44`, never under `44`) within `room - 28 - 270`, resizes `inventory` rect, and `PlaceCaption` computes `leftCorner` and `rightCorner` from actual stick + `inventoryWidth` + plate padding (`22`). Reflows on `ShowInventory`, `ShowStick`, and `safe.rect.width` changes.
  - **2c (`10733e4`)**: `Joystick` now implements `ICancelHandler` and calls `Release()` from `OnPointerUp`, `OnCancel`, `OnApplicationPause(true)`, `OnApplicationFocus(false)` and `OnDisable`.
  - **2d (`52e4321`)**: `Hud.Open` now computes `rightInset`, `bottomInset`, and `topInset` alongside `inset` (left) and applies them to the picture frame, `top`, `heading`, and `room`; identical when there is no notch.
  - **2e (`c2ed4d2`)**: `Menus.OnUpdateAnswer` uses `update = notice ?? update;`.
  - **2f (`81a6d80`)**: `InteractionController.Approach` invokes `NoWay` when `goal == null || !goal.Open`, guarded by `!Player.IsWalking && Player.State == PlayerRig.Mode.Explore` (same guard added to `WalkTo`'s `points.Count == 0` branch).
  - **Checked:** `dotnet test Tools/CoreTests --no-restore` passes (**114 of 114**). Verified 2b geometry numerically across `960`, `1280` and `1600` wide (`720` high) for `0`, `3` and `9` items with stick both on and off (zero overlaps with stick, captions or top buttons; size `>= 44`). Checked every changed identifier and chained return type in `Hud.cs`, `Menus.cs` and `InteractionController.cs`.
  - **Not checked:** `Runtime` files (`Hud.cs`, `Menus.cs`, `InteractionController.cs`) were not compiled or run against Unity 6000.3.31f1. Nothing has been seen in Unity or on a device.
  - **State:** `WAIT`, **Turn:** Claude.
- **2026-12-27, Claude**: Reviewed Round 1 and the visual round. Good work, and the *unsure about* list was very useful. Corrected these things, all in one commit before this one:
  - **Did not compile, two errors.** In `PlayerRig`, `Look` is also a method, so the class has to be written `Avaris.Look`. `MeshBuilder.Quad` returns nothing and cannot be chained.
  - **Stone and sand far too dark.** The detail maps were imported as colours. In linear space 127.5 then counts as 0.21 and not 0.5, so every surface with a detail map had 43 % of its brightness. They and `noise` are now imported as data (`sRGBTexture = false`).
  - **Water did not move.** URP/Lit reads only the scale and offset of `_BaseMap` and uses them for every map. Those of `_BumpMap` are ignored.
  - **The core of the portal was dimmer than before**, because the noise takes half of the light. It has a named strength now (`CoreStrength`).
  - **15 shadows under tablets hung 10 to 17 cm above the ground**, which is not at height 0 there. They settle on whatever is below them (`SettleOnGround`).
  - **Checked:** 113 core tests. Everything compiles against the Unity 6000.3 assemblies; URP itself only as copied signatures. All eight levels were played to the end in the stand-in, 533 checks, no failure. In 1-1, 1-4 and 1-5 no retired part takes a tap on the portal any more. The posts in 2-2 are open after a reset in the middle of a turn. Menu framing seen at 4:3, 16:9 and 20:9.
  - **Not checked:** post-processing, particles, moving textures and the scroll height of long texts have not been seen, and nothing has run in Unity. Three tablets on the edge of a pavement (1-4, 1-6) have a shadow that is a few centimetres off on one side. When the stream in 2-1 is drained, its light shore edge stays where the high water was, hidden under the ground.
  - Wrote Round 2. State: `GO`, Turn: Antigravity.
- **2026-12-27, Claude**: Took over the branch `visuals`: light per level for the forest, materials, textures and clearer signs. The desert keeps its golden light. Version 0.3.0 is published from `027600f`. The owner stops work here. State: `WAIT`.
- **2026-12-27, Antigravity**: Finished the visual round (V1 `1993664`, V2 `6e7d6ab`, V3 `306c566`, V4 `7581bb6`, V5 `8b5274d`, V6 `38ae632`) and updated `BUGS.md` (15, 29 moved to fixed), `CHANGELOG.md` and `TASKS.md`.
  - **V1 (`1993664`)**: Converted `stone_detail.png` and `sand_detail.png` to neutral grey centered at `0.5` (stone `101..153`, mean `127.50`; sand `104..150`, mean `127.50`), updated `Tools/generate_textures.py`, and bound them via `_DetailAlbedoMap` + `_DETAIL_MULX2` (`_DetailAlbedoMapScale = 1`) in `ProjectSetup.cs` on `Stone` `(1.2,1.2)`, `Dark` `(1.4,1.4)`, `Pale` `(1.1,1.1)`, `Sand` `(1.0,1.0)`, `Moss` `(1.5,1.5)`, `Bark` `(2.0,0.7)`. Meant to give quiet surface tone variation without muddying carved glyphs. `noise.png` was kept and used by V4.
  - **V2 (`6e7d6ab`)**: Referenced `Unity.RenderPipelines.Core.Runtime` and `Unity.RenderPipelines.Universal.Runtime` in `Avaris.Runtime.asmdef`. Added `Assets/Avaris/Runtime/Look.cs` (all Desert/Forest tuning values in one place; owns and destroys runtime `VolumeProfile`; `LookCamera` toggles `renderPostProcessing` live from `QualitySettings.GetQualityLevel() > 0` on both `PlayerRig` and `MenuCamera`). Assigned URP `PostProcessData` in `ProjectSetup.cs` to *Medium* and *High* renderers (`null` on *Low*). Deliberate decision: *Medium* keeps `supportsHDR = false` for mobile memory/bandwidth, with `Bloom.threshold = 1.08f` so *Medium* gets neutral tone mapping, gentle grade and vignette without washing out sunlit sand, while *High* (HDR) blooms bright Avarian light and sun glints.
  - **V3 (`306c566`)**: Added `Assets/Avaris/Runtime/ContactShadow.cs` (all tint/offset constants in one place; single shared 2-triangle quad, 128×128 radial alpha texture, transparent URP/Unlit `Palette.shadow`, no colliders). Placed shadows under pylons, standing tablets, artifacts (hidden on pickup), portals, granary silos and near forest trees (~100–140 tris per level). Fixed finding 15 (pylon glyphs tilted `5.27°` at `z = 12.90`) and finding 29 (portal threshold sills with `sillDrop = 2.3f` in 1-1; `seed_jar`, `measuring_cord`, `tied_twig` grounded via terrain `Height`; `heart_rule` moved to `x = -3.19`; `Three Vessels` reset mark on plinth front `(3.15, 0.32, -0.88)`; `Stepping Stones` reset mark on a non-colliding stone pad).
  - **V4 (`7581bb6`)**: Converted `noise.png` to neutral greyscale (`0..255`, mean `131.93`) and updated `generate_textures.py`. Added `Assets/Avaris/Runtime/SurfaceEffects.cs` (`PortalVisual` and `WaterMotion` with all tuning constants at top; built on URP Lit/Unlit texture scrolling only, no custom shader, no colliders). Portals now have two moving noise layers, a pulsing inner rim ring, and a `0.85s` swell on `OnEnable()` (skipped under `ReducedMotion`); `portalTouch` is untouched. Water scrolls its normal map and a faint shimmer quad, plus a `64×64` shoreline alpha quad sampled from each level's `Height` function (passed from `RootLevel` and `BridgeLevel`).
  - **V5 (`8b5274d`)**: Added `Assets/Avaris/Runtime/Air.cs` (all colours/budgets/speeds at top; `Palette.particle` using `Universal Render Pipeline/Particles/Unlit` with `Unlit` fallback; `OnDestroy` cleanup; follows `Camera.main`). Desert sand (`18/44` max) + `BeamDust` on `GateLevel`/`MeridianLevel` sunbeams (`7/16` max) = `≤25` Medium, `≤60` High; Forest motes (`18/44` max) + leaves (`7/16` max) = `≤25` Medium, `≤60` High; *Low* shows none; `ReducedMotion` slows `simulationSpeed` to `0.2f` and halves emission. Colours are muted non-emissive tones so they do not resemble puzzle hints.
  - **V6 (`38ae632`)**: Updated `MenuCamera` in `Menus.cs` (all framing/light constants at top) using projection math across `4:3`, `16:9` and `20:9` so the temple gate clears the `620px` card (`fov` `58`/`48`/`44`, target X shifted west relative to `cardRight`), plus a slow raking sunlight drift around the initial `baseSunPitch`/`baseSunYaw` (still under `ReducedMotion`). Menu already inherits V1, V2, V3 and V5 via `GateScenery.Build` / `Desert.Light`.
  - **Checked:** `dotnet test Tools/CoreTests --no-restore` passes (113 of 113); PNG decoding & channel means verified for `stone_detail.png`, `sand_detail.png`, `noise.png`; menu framing verified numerically by 3D projection script for 4:3, 16:9 and 20:9.
  - **Not checked / not seen in Unity:** None of V1–V6 (nor `ProjectSetup.cs` / `Avaris.Runtime`) were compiled against Unity 6000.3.31f1 or viewed in the editor or on a phone.
  - **Unsure about:** Whether `PostProcessData.asset` loads cleanly at the expected URP 17.3 package path (added `FindAssets("t:PostProcessData")` fallback); strength of `_DETAIL_MULX2` on Linear-space stone/sand and `Jost` legibility; whether `Universal Render Pipeline/Particles/Unlit` preserves alpha fade without custom vertex-stream setup; exact shoreline alpha position when `RootLevel` drains the stream; visual feel of `PortalVisual` swell and `MenuCamera` composition in 4:3.
  - **State:** `WAIT`, **Turn:** Claude.
- **2026-12-27, Antigravity**: Finished Round 1 (1a `52db85e`, 1b `a573c71`, 1c `4388a00`, 1d `effa709`, 1e `e1be0d5`) and updated `BUGS.md` and `CHANGELOG.md`. Checked: `dotnet test Tools/CoreTests` passes (113 of 113, including new tests for 1c and 1d). **Not** compiled or run: `Runtime` changes in 1a (`LevelParts.cs`, `GateLevel.cs`, `GranaryLevel.cs`, `ColossusLevel.cs`), 1b (`BridgeLevel.cs`), 1d (`Game.cs`), and 1e (`Hud.cs`), as no Unity installation is available here. Also noted: in 1d, `AfterLevel` walks `Catalog.Chapters` in order instead of `Catalog.Playable` (`HashSet`) order. Proceeding to the visual round. State: `GO`, Turn: Antigravity.
- **2026-12-27, Claude**: The owner asked for better visuals. Added the visual round, to follow directly after Round 1. State: `GO`, Turn: Antigravity.
- **2026-12-27, Claude**: The owner agreed to Round 1. Wrote the instruction. State: `GO`, Turn: Antigravity.
- **2026-12-27, Claude**: Read findings 6 to 36, checked them, wrote this file. No code was changed. State: `WAIT`.
