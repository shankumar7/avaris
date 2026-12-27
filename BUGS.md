# Known issues

Nothing here has been seen in the real Unity editor yet, so expect this list to grow after the first run.

## Open
| # | Issue | Severity |
|---|---|---|
| 1 | The first press of Play after **Set Up Project** needs an editor restart, because the input system changes. The Console says so | Low |
| 2 | `ProjectSettings.asset` was written by hand without an editor. Unity should fill in what is missing; if it does not, delete the file and run **Set Up Project** | Medium |

| 3 | The look for updates finds nothing until `latest.json` stands at its public address (DEVELOPMENT.md, *Releasing an update*). The game then says that it could not find out | Medium |
| 4 | The two forest levels hold about 82,000 triangles each, against 43,000 to 67,000 in the desert. Frame rate on phones is unknown | Medium |
| 5 | Only the general app icon is set. Android launchers that want a separate foreground and background may show it smaller, in a frame | Low |

### Found in code review
All 111 core tests pass (`dotnet test Tools/CoreTests`). These issues were found by reviewing Core, Runtime, Editor, and all 8 level scenes against their rules:

| # | Issue | Where | Severity |
|---|---|---|---|
| 6 | Hint tracking bypasses `unaided` / `FewestHints = 0` on restart or replay: `Data.Hints` is global (keyed only by `puzzle`) and never cleared by `RestartLevel()` (which `CompleteLevel()` calls). On replay, unlocked solutions are shown while `ReadHint()` returns early on `stage <= read`, leaving `Hints == 0`. `ReadHint()` also increments by `1` instead of `stage - read` if a stage is skipped, and future duplicate puzzle IDs would collide | `Assets/Avaris/Core/Journey.cs:64-68, 76-99, 136-142`; `Assets/Avaris/Runtime/Game.cs:241-243` | High |
| 7 | 1-5: `Two Chambers` `FocusStation` stays active after solving `Heart` (`station.gameObject.SetActive(!puzzle.Solved)` is never called, unlike `GateLevel` and `GranaryLevel`). Its trigger box (`z = 15.6–16.6`) sits between the `chamber` waypoint (`z = 11.2`) and the lit portal (`z = 20.4`), so tapping the portal focuses the empty doorway instead of entering it | `Assets/Avaris/Runtime/ColossusLevel.cs:424-426, 434` | High |
| 8 | Weak URL validation in `UpdateNotice.IsTrusted`: `apps.apple.com` only checks `uri.AbsolutePath.Contains("/app/avaris/")` without validating the numeric `id<digits>` segment or anchoring the path (allowing redirect to an arbitrary app ID). `github.com` allows any `shankumar7/avaris*` repo prefix and keeps percent-encoded traversal (`%2e%2e`) unrejected. `Parse()` also returns raw `download` rather than `uri.AbsoluteUri` | `Assets/Avaris/Core/Updates.cs:31, 54-64` | High |
| 9 | 2-2: Resetting `Bridges` mid-turn leaves `Graph["post_0..3"].Open = false` and stale `wheelTurn`. `Restored` snaps `bridgeTurn` back and calls `Bridge.Connect`, but next frame `MoveBridges()` sees `moving == false` and returns early, leaving all four posts closed until another wheel is pulled or the save is reloaded | `Assets/Avaris/Runtime/BridgeLevel.cs:352-357, 430-450, 560-566` | Medium |
| 10 | Inventory overflows its `400px` unmasked box (only `sun_lens` is ever consumed, so up to 8 of 9 items accumulate). On 1280×720, `captionPlate` spans `x = [248, 1032]`, overlapping the joystick (`x = 254`) by 6 px on the left and inventory slots 4–8 on the right | `Assets/Avaris/Runtime/Hud.cs:192, 234-246, 309-318` | Medium |
| 11 | Scrollable panel body height is measured at width `532 - inset`, then `AddScroll()` shrinks the text rect by `-18px` for the scrollbar (actual width `514 - inset`) without recomputing height. With `Clamped` `ScrollRect` and `RectMask2D`, extra wrapped lines are clipped and unreachable | `Assets/Avaris/Runtime/Hud.cs:393-403, 513-536` | Medium |
| 12 | Hard audio clipping in synthesized effects: `Sound.Thud` peaks at `1.375` (249/52,920 samples clipped) and `Sound.Lever` peaks at `1.114` (4/30,869 samples clipped) | `Assets/Avaris/Runtime/Sounds.cs:113, 115, 147` | Medium |
| 13 | `StartWind()` plays at default volume `1.0` for one frame before `Ambience.Start()` applies `0.7f * Preferences.Ambience`, causing a brief burst even when ambience is muted | `Assets/Avaris/Runtime/Sounds.cs:35-43, 73-81` | Medium |
| 14 | `Jost-Variable.ttf` (OpenType variable font with `fvar`/`gvar`/`HVAR`/`STAT`/`avar`, `wght` 100–900) is used with legacy `UnityEngine.Font` / uGUI `Text` and `<b>` rich-text tags, which lacks variable-axis selection for bold weight and can produce inconsistent metrics | `Assets/Avaris/Editor/ProjectSetup.cs:167`; `Assets/Avaris/Runtime/Hud.cs:204` | Medium |
| 15 | Carved `"zenith"` and `"eye"` glyphs float `0.15–0.42m` in front of the battered temple pylons (masonry shifts `+0.09m` per course into `+Z`, front face at `z = 12.86–13.13`, glyphs at `z = 12.72`) | `Assets/Avaris/Runtime/GateScenery.cs:61, 64` | Medium |
| 16 | Pause/Restart panel stays interactive during the 0.8s fade-out of `EnterLevel()`, because `hud.Close()` runs after the fade. `Restart` also calls `level.Retire(); journey.RestartLevel(...); journey.Save();` before `EnterLevel()` checks `changing`, so tapping `Restart` or `Keep going` mid-fade can retire the level without transitioning or wipe state repeatedly | `Assets/Avaris/Runtime/Game.cs:89-96, 156-163` | Medium |
| 17 | `Endings.CanCarry` uses `0.8f * inscriptions.Count`; single-precision `0.8f` exceeds exact `4/5`, so knowing exactly 80% fails on multiples of 5 (latent while count is 51). Use `found * 5 >= 4 * inscriptions.Count` | `Assets/Avaris/Core/Catalog.cs:238, 247-252` | Medium |
| 18 | `Catalog.NextLevel` returns `"1-1"` for unknown level IDs because `IndexOf(id) == -1` gives `next = 0` instead of `null` | `Assets/Avaris/Core/Catalog.cs:224-229` | Medium |
| 19 | Unknown item IDs throw `InvalidOperationException` via `Catalog.FindItem` (`.First(...)`) in `RestartLevel`, `CompleteLevel`, and `ShowInventory` | `Assets/Avaris/Core/Catalog.cs:213`; `Assets/Avaris/Core/Journey.cs:67`; `Assets/Avaris/Runtime/Hud.cs:240` | Medium |
| 20 | `Journey.CompleteLevel` unconditionally sets `Data.Level = next`, regressing progress when replaying and finishing an earlier level (e.g., `"2-2"` → `"1-2"`) | `Assets/Avaris/Core/Journey.cs:91-96` | Medium |
| 21 | `Journey.Learn` checks `== 4` instead of `>= 4` for the `rememberer` achievement, skipping it if a save already has more than 4 memories without the achievement | `Assets/Avaris/Core/Journey.cs:126` | Medium |
| 22 | Latent re-entrancy in `Puzzle.Set`: `Changed` runs before `Solved = true` with no `!Solved` guard, so a re-entrant `Set` can fire `SolvedNow` twice | `Assets/Avaris/Core/Puzzle.cs:59-64` | Medium |
| 23 | `SaveCodec.Decode` does not catch `OverflowException` on oversized `version` and accepts `version < 1` | `Assets/Avaris/Core/Save.cs:90-96` | Medium |
| 24 | Division by zero when `Screen.width`/`height == 0` produces `NaN` camera orientation in `PlayerRig.Look()` and `RenderTexture.GetTemporary(int.MinValue, ...)` crash in `Photographer.Take()` | `Assets/Avaris/Runtime/PlayerRig.cs:91`; `Assets/Avaris/Runtime/Photographer.cs:15-16` | Low |
| 25 | Update check race: `Menus.OnUpdateAnswer()` assigns `update = notice;` instead of `update = notice ?? update;`, so a slow failed automatic check can clear a valid notice fetched manually | `Assets/Avaris/Runtime/Menus.cs:265` | Low |
| 26 | `Hud.Open()` / `Game.Hold()` do not hide `Joystick` while paused, and `Joystick` lacks `ICancelHandler` / `OnApplicationPause` cleanup (dropped pointer-up can leave stick stuck) | `Assets/Avaris/Runtime/Hud.cs:120-125`; `Assets/Avaris/Runtime/Game.cs:126-130` | Low |
| 27 | Overlapping `Hud.Fade()` / `Flash()` coroutines can fight over `shade`, and `changing = false` is cleared before fade-in completes (allowing Escape/Back mid-fade) | `Assets/Avaris/Runtime/Hud.cs:273, 443-460`; `Assets/Avaris/Runtime/Menus.cs:35-37`; `Assets/Avaris/Runtime/Game.cs:110-111` | Low |
| 28 | `Hud.Open()` ignores top and right `Screen.safeArea` insets | `Assets/Avaris/Runtime/Hud.cs:364-387` | Low |
| 29 | Minor floating props, tablets, portals, and marks: portal rings hover ~8–10 cm (25 cm in 1-1); `seed_jar`, `measuring_cord`, and `tied_twig` sit at hardcoded `y = 0 / 0.02` over uneven terrain; floating reset marks in 1-4 and 2-2; `heart_rule` tablet ~14 cm off chest wall in 1-5; `LevelParts.AddReset()` parents its collider to `transform` instead of `carrier`, leaving a locked collider in mid-air after the `Heart` slab sinks | `Assets/Avaris/Runtime/LevelScene.cs:234`; `Assets/Avaris/Runtime/GateLevel.cs:329`; `Assets/Avaris/Runtime/GranaryLevel.cs:47, 119`; `Assets/Avaris/Runtime/ColossusLevel.cs:50, 56`; `Assets/Avaris/Runtime/RootLevel.cs:70`; `Assets/Avaris/Runtime/BridgeLevel.cs:153`; `Assets/Avaris/Runtime/LevelParts.cs:104-111` | Low |
| 30 | `CatchFall()` uses `Graph.Nearest(...)` without filtering to `Open` waypoints, so falling can teleport into a locked area | `Assets/Avaris/Runtime/LevelScene.cs:141-146` | Low |
| 31 | Non-string platform URL in `latest.json` drops the entire update notice instead of only clearing `Download` | `Assets/Avaris/Core/Updates.cs:30-36` | Low |
| 32 | `PictureStore.Add` parses filenames outside `Try(...)` and breaks ordinal sort past 999,999 (`:D6`) | `Assets/Avaris/Core/Pictures.cs:20-31` | Low |
| 33 | `SaveStore.Write`/`Erase` can leave orphaned `.tmp` files; `LevelResult.Quickest` uses `0` as sentinel | `Assets/Avaris/Core/Save.cs:38, 127-158` | Low |
| 34 | Cloned forest skybox `Material` stays referenced by `RenderSettings.skybox` until a later transition replaces it and runs `Resources.UnloadUnusedAssets()` | `Assets/Avaris/Runtime/Forest.cs:27-30` | Low |
| 35 | Latent core edge cases: `LightTracer` `NaN` on vertical rays / collinear `NormalBetween`; `SlidingTiles.Slide` missing bounds check; `RootAndLintel.CourtAgrees` missing `1..4` range check; `BalanceScale.IsLevel` ignores invalid placements; `EnergyNetwork.Place` duplicate/stale sources; `"7 and 4 and 8"` phrasing in `BuriedColossus`; `WaypointGraph.Route`/`Nearest` closed/`NaN` handling; `Catalog.LevelTitle` unchecked parse; `Glyphs.Strokes` unchecked `degreesPerSegment <= 0` | `Assets/Avaris/Core/LightTracer.cs:68-79`; `Assets/Avaris/Core/SlidingTiles.cs:15-22`; `Assets/Avaris/Core/RootAndLintel.cs:95-100`; `Assets/Avaris/Core/BalanceScale.cs:23-27`; `Assets/Avaris/Core/EnergyNetwork.cs:22-27`; `Assets/Avaris/Core/BuriedColossus.cs:126`; `Assets/Avaris/Core/WaypointGraph.cs:39-81`; `Assets/Avaris/Core/Catalog.cs:217-221`; `Assets/Avaris/Core/Glyphs.cs:69` | Low |
| 36 | Minor runtime items: `Pickup.OnTap()` doesn't flush `StoreState()`; `Sounds.Run()` destroys sound objects on scaled time; `InteractionController.Approach()` gives no `NoWay` feedback for closed goals; `Hud` defensive gaps (`Update`, `Caption`, `ShowMarks`, tab-split); `MeshBuilder.Create()` empty `subMeshCount = 0`; `UpdateCheck` buffers full body before checking `LargestFile`; `generate_music.py` lossy Vorbis loop seam | `Assets/Avaris/Runtime/LevelParts.cs:315-323`; `Assets/Avaris/Runtime/Sounds.cs:97`; `Assets/Avaris/Runtime/InteractionController.cs:249`; `Assets/Avaris/Runtime/Hud.cs:212, 252, 291, 424`; `Assets/Avaris/Runtime/MeshBuilder.cs:47`; `Assets/Avaris/Runtime/UpdateCheck.cs:34`; `Tools/generate_music.py:97-98` | Low |

## Fixed before the first Unity run
Found by tests, the simulated playthrough and its pictures:
- 2-2: arriving on an island left the view on the water, two planks had the colour of the bench, pond water showed outside its rim, and a tablet stood in a walking line.
- 2-1: walking lines ran through the stones around the court.
- A first journey could not begin on a new installation.
- 1-5: the ring of the heart covered its own reset mark, a drift buried the hidden cord, and the reset mark stayed in the air after the heart sank.
- 1-3: the five-sided drums showed an edge to the player, so no sign could be read.
- 1-2: the ledger said "west" on a wall that runs north to south.
- 1-2: stones on the scales hid each other and could not be tapped.
- 1-3: the knocking clue was hidden behind a lamp, and a tablet stood in a walking line.
- Joints between floor tiles were deep enough to make the view jump.
- A finger on the interface blocked every other finger.
- The weights could be solved without the middle lever.
- The colossus faced away from the path.
- The beam from the crystal covered the glyphs it writes, and then crossed the view of the dial.
- The portal's touch area covered the sanctum inscription.
- The middle singing stone hid the memory behind it.
- The weighing room was too dark to read its marks.
- Paused time counted as playing time.
