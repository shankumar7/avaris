# Known issues

Build 3 opens its menus and all ten levels in an Android 15 emulator without errors in the log. On a real phone only build 1 has been tried, which could not open any level.

## Open
| # | Issue | Severity |
|---|---|---|
| 1 | The first press of Play after **Set Up Project** needs an editor restart, because the input system changes. The Console says so | Low |
| 2 | `ProjectSettings.asset` was written by hand without an editor. Unity should fill in what is missing; if it does not, delete the file and run **Set Up Project** | Medium |
| 4 | The two forest levels hold about 82,000 triangles each, against 43,000 to 67,000 in the desert. Frame rate on phones is unknown | Medium |
| 5 | Only the general app icon is set. Android launchers that want a separate foreground and background may show it smaller, in a frame | Low |

### Found in code review
All 129 core tests pass (`dotnet test Tools/CoreTests`). These issues were found by reviewing Core, Runtime, Editor, and all 8 level scenes against their rules:

| # | Issue | Where | Severity |
|---|---|---|---|
| 14 | `Jost-Variable.ttf` (OpenType variable font with `fvar`/`gvar`/`HVAR`/`STAT`/`avar`, `wght` 100–900) is used with legacy `UnityEngine.Font` / uGUI `Text` and `<b>` rich-text tags, which lacks variable-axis selection for bold weight and can produce inconsistent metrics | `Assets/Avaris/Editor/ProjectSetup.cs:167`; `Assets/Avaris/Runtime/Hud.cs:204` | Medium |
| 16 | Pause/Restart panel stays interactive during the 0.8s fade-out of `EnterLevel()`, because `hud.Close()` runs after the fade. `Restart` also calls `level.Retire(); journey.RestartLevel(...); journey.Save();` before `EnterLevel()` checks `changing`, so tapping `Restart` or `Keep going` mid-fade can retire the level without transitioning or wipe state repeatedly | `Assets/Avaris/Runtime/Game.cs:89-96, 156-163` | Medium |
| 24 | Division by zero when `Screen.width`/`height == 0` produces `NaN` camera orientation in `PlayerRig.Look()` and `RenderTexture.GetTemporary(int.MinValue, ...)` crash in `Photographer.Take()` | `Assets/Avaris/Runtime/PlayerRig.cs:91`; `Assets/Avaris/Runtime/Photographer.cs:15-16` | Low |
| 27 | Overlapping `Hud.Fade()` / `Flash()` coroutines can fight over `shade`, and `changing = false` is cleared before fade-in completes (allowing Escape/Back mid-fade) | `Assets/Avaris/Runtime/Hud.cs:273, 443-460`; `Assets/Avaris/Runtime/Menus.cs:35-37`; `Assets/Avaris/Runtime/Game.cs:110-111` | Low |
| 30 | `CatchFall()` uses `Graph.Nearest(...)` without filtering to `Open` waypoints, so falling can teleport into a locked area | `Assets/Avaris/Runtime/LevelScene.cs:141-146` | Low |
| 33 | `SaveStore.Write`/`Erase` can leave orphaned `.tmp` files; `LevelResult.Quickest` uses `0` as sentinel | `Assets/Avaris/Core/Save.cs:38, 127-158` | Low |
| 35 | Latent core edge cases: `LightTracer` `NaN` on vertical rays / collinear `NormalBetween`; `SlidingTiles.Slide` missing bounds check; `RootAndLintel.CourtAgrees` missing `1..4` range check; `BalanceScale.IsLevel` ignores invalid placements; `EnergyNetwork.Place` duplicate/stale sources; `WaypointGraph.Route`/`Nearest` closed/`NaN` handling; `Catalog.LevelTitle` unchecked parse; `Glyphs.Strokes` unchecked `degreesPerSegment <= 0` | `Assets/Avaris/Core/LightTracer.cs:68-79`; `Assets/Avaris/Core/SlidingTiles.cs:15-22`; `Assets/Avaris/Core/RootAndLintel.cs:95-100`; `Assets/Avaris/Core/BalanceScale.cs:23-27`; `Assets/Avaris/Core/EnergyNetwork.cs:22-27`; `Assets/Avaris/Core/WaypointGraph.cs:39-81`; `Assets/Avaris/Core/Catalog.cs:217-221`; `Assets/Avaris/Core/Glyphs.cs:69` | Low |
| 36 | Minor runtime items: `Pickup.OnTap()` doesn't flush `StoreState()`; `Sounds.Run()` destroys sound objects on scaled time; `Hud` defensive gaps (`Update`, `Caption`, `ShowMarks`, tab-split); `MeshBuilder.Create()` empty `subMeshCount = 0`; `UpdateCheck` buffers full body before checking `LargestFile`; `generate_music.py` lossy Vorbis loop seam | `Assets/Avaris/Runtime/LevelParts.cs:315-323`; `Assets/Avaris/Runtime/Sounds.cs:97`; `Assets/Avaris/Runtime/Hud.cs:212, 252, 291, 424`; `Assets/Avaris/Runtime/MeshBuilder.cs:47`; `Assets/Avaris/Runtime/UpdateCheck.cs:34`; `Tools/generate_music.py:97-98` | Low |

## Fixed in 0.3.1
- Walking into the light of a gate did nothing. Only a tap ended the level, and in 1-1 one could pass through and stand behind it. No test had walked in: all of them tapped.
- 2-2: the bridges stopped for good when the last island was reached, so what was missing on the shore could stay out of reach.
- #22. A puzzle that is changed again while it reports a change can no longer be solved twice.

## Fixed with the new light
- #34. Each level now releases its sky material with its Look volume. Leaving a level clears the global reference only if that sky is still current.

## Fixed after the first run on a phone
- Build 1 showed the menu, but every level stayed a dark, empty screen. `LevelRules.All` and the ten levels needed each other's initial values, which only fails under IL2CPP. The list is now made when first asked for, and `StartupOrderTests` looks for such circles in all rules.
- Taps on the level itself were read once per picture, so at a low frame rate a quick tap was lost or timed too long. Touches now come from the input system's own record (`EnhancedTouch`) with their real times. Buttons were never affected.
- The first press of the Android back button after starting the app did nothing (seen in build 3, in the emulator). It is now heard by an input action from every device. Not yet in a build.
- An error while a level is being built no longer leaves the screen dark: the game returns to the menu and says what happened. This has only been compiled, as nothing fails to open now.

## Fixed before the first Unity run
Found by tests, the simulated playthrough and its pictures:
- 6: hints read and their count survive `RestartLevel`, and both are cleared only for the finished level on `CompleteLevel` so replays start clean.
- 7: 1-1, 1-4 and 1-5: solved portal-gate stations and their part colliders are retired together through `RetireWith`, so tapping the lit portal works.
- 8: `UpdateNotice.IsTrusted` restricts GitHub to exact `avaris`/`avaris-updates` repos, validates Apple paths (`/[cc]/app/avaris/id<digits>`), rejects `%` in paths, and returns `Uri.AbsoluteUri`.
- 9: 2-2: resetting the bridges while they turn reopens the four posts (when *The Deck* is solved) and finishes any remaining wheel turn.
- 10: the inventory row tightens gaps then icon size (min `44px`) and `PlaceCaption` lifts captions above the stick and inventory row so nothing overlaps at 960, 1280 or 1600 wide.
- 11: scrolling panel body text is re-measured at the narrower width that clears the scrollbar, using one shared constant (`ScrollBarRoom`).
- 12: `Sounds.Render` scales peaks above `0.95` down instead of hard-clipping, eliminating clipping in *Thud*.
- 13: `Sounds.StartWind` sets `source.volume` from `Ambience.Level * Preferences.Ambience` before calling `Play`.
- 15: temple pylon glyphs now tilt (`5.27°`) to follow the battered masonry face instead of floating in front of it.
- 17: `Endings.CanCarry` now compares the inscription share using exact whole-number math.
- 18: `Catalog.NextLevel` returns `null` for unknown level IDs.
- 19: `RestartLevel` and `Hud.ShowInventory` skip unknown item IDs and leave them in the save.
- 20: finishing an earlier level again continues to the first open unfinished level (or the next playable one), and the *Go on* button names the level it opens.
- 21: `Journey.Learn` unlocks `rememberer` at four or more memories (`>= 4`).
- 23: an overflowing `version` number in a save reads as `Damaged` instead of throwing, so backup recovery and `SaveStore.Latest()` work.
- 25: `Menus.OnUpdateAnswer()` keeps an existing `update` notice when a late automatic check fails.
- 26: `Joystick` clears its finger and returns to zero on pointer cancel, application pause, focus loss and disable.
- 28: `Hud.Open` respects top, right and bottom `Screen.safeArea` insets as well as the left.
- 29: portals rest on stone threshold sills, `seed_jar`/`measuring_cord`/`tied_twig` sit on terrain height, `heart_rule` sits flush against the chest wall, `Three Vessels` reset mark sits on the plinth front, and the `Stepping Stones` reset mark rests on a non-colliding stone pad.
- 31: a non-string platform download token in `latest.json` returns a notice with `Download = null` instead of discarding the notice.
- 32: `PictureStore` ignores foreign filenames when listing, counting and numbering.
- 35 (hint phrasing): 1-5 *The Counting Hand* final hint formats figure counts as `7, 4 and 8`.
- 36 (silent tap): `InteractionController.Approach` (and `WalkTo`) reports `NoWay` when a goal is closed or unreachable in explore mode while not already walking.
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
