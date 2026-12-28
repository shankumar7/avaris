# Tasks

Status: Chapters 1 and 2, twelve levels, are written. **It runs as an Android app in an emulator and on a phone.**

## What has been checked, and how
| Check | Result |
|---|---|
| Rule tests (`dotnet test Tools/CoreTests`) | 317 of 317 pass. Every puzzle is also solved by doing only what its third hint says, from the start and after 25 rounds of random other moves. They prove that every puzzle can be solved, and that the scales, the shadow hour, the five families, the clock wheels, the eight watches, the long way of the light, the root court, the stepping stones, the half figures, the weirs, the train of wheels, the drum, the leaves, the hanging choir, the round, the hearths and the bridges each have one answer |
| Code compiled against the Unity 6000.3 programming interface | No errors, no warnings. The render pipeline package was represented by stand-ins |
| Levels 1-1 to 1-6 and 2-1 to 2-6 played start to end in a small stand-in for Unity, with simulated taps and drags | All complete at 100 %, with save-and-reload between the puzzles, every clue read and every collectible found. All walking lines are clear of walls |
| Layout, from simple pictures drawn by the same stand-in | Reviewed; the problems found were fixed |
| Stick and view with two fingers, in the stand-in | Walking, looking with the other finger and tapping beside a resting stick work. The drawn stick itself was not part of this |
| The gate of every level, in the stand-in: walked into with something missing, then each find looked for by its own clue, then walked into again | It stays shut and says what is missing, every place can be reached, and it opens when all is found. Coming back through the ring from behind, on the way to something missing, it holds nobody up |
| Walking freely on the lake of 2-2, in the stand-in: 300 random pushes, and outward from every island in twelve directions | Nobody gets into deep water |
| The same around the lake of 2-3 (200 pushes) and the race of 2-4 (240) | Nobody gets into the water |
| The platforms of 2-5 and the canal and ravine of 2-6 (40 pushes from each of 15 places) | Nobody falls |
| The clue strip and the note about what comes next, in 384 arrangements of screen, text size, stick and artifacts | Nothing covers anything else |
| Menus, in the stand-in: every page in order, then 47,000 random presses | No errors, no dead ends |
| Interface pages drawn from the real interface code at three screen widths | Nothing leaves the screen. Letter shapes and exact spacing may differ in Unity |
| Music files | Same result on every run, equal loudness (-19 LUFS), no jump at the loop point. **Nobody has listened to them** |

## Not tested yet — all of it needs a phone or the real Unity editor
- [x] A cloud build: build 1 on 2026-12-27, commit `f855a94`, made an Android app of 44 MB. No compile errors; **Set Up Project** ran and its materials, settings and all ten pieces of music are in the app
- [x] Installing that app and starting it on a phone: the menu worked, no level opened. Fixed in build 2 (commit `07dd30d`)
- [x] Build 2 in an Android 15 emulator: a new journey, *Continue* after closing the app, all ten levels, looking around, the stick
- [x] Build 3 (commit `e559e82`) in the emulator: the same, and tapping to skip the opening, to walk to a pillar and to turn it, dragging a block, photos, hints, notes, pause, collection and settings, lowering the resolution when slow
- [x] Build 3 on a phone: the author played it and reported that everything feels okay
- [ ] Its frame rate on a phone, and other phones
- [x] Version 0.2.0 (build 3) on the releases page, signed with a debug key
- [x] A Windows build that films the game, commit `a9dc32c`
- [ ] A signing key for a store. For the releases page the key that Unity keeps for the project is enough: it is the same in every build
- [ ] The back button from its first press (fixed after build 3)
- [x] Version 0.3.0 (Android build 5, commit `027600f`) in the emulator: all twelve levels open, and the clue strip
- [x] Version 0.3.1 (Android build 8 and Mac build 6, commit `1ae259d`): all twelve levels open in the emulator; the gate stays shut in 2-1 and opens in 1-1 and 2-2 there, and in 1-1, 2-1 and 2-2 on a Mac; *Go there* ends in front of the thing. The update from 0.3.0 keeps the journey in its place
- [x] Version 0.3.2 (Android build 9 and Mac build 7, commit `77cc406`): in the emulator all three hints of the first puzzle in each of the twelve levels. In 1-4, on both, the third hint follows the rings when it is obeyed and when it is not. The update from 0.3.1 keeps the journey in its place
- [x] The update from 0.2.0 to 0.3.0 in the emulator: same key, installs over it, and the journey is kept
- [x] The version for the Mac (build 3, same commit) on a Mac at GitHub: four levels and the clue strip. Build 1, of an earlier commit, opened all twelve. It is not notarised, so macOS warns
- [ ] Walking with two taps, and playing 2-5 and 2-6 to the end, in the real Unity
- [ ] The hand-written `Main.unity`, `ProjectSettings.asset` and `EditorBuildSettings.asset`
- [ ] Materials, light, sky, reflections and the overall look
- [ ] Interface: its real look, and how it feels under a finger
- [ ] Pictures of clues (taking, storing and showing a real one)
- [ ] The look for updates over a real network, and opening the store page
- [ ] Sound effects and music in the game (compiled only, never heard)
- [ ] Real touch input and comfort of the controls
- [ ] An iOS build, frame rate, memory, battery
- [ ] Playing time, and whether the levels really feel harder one after another, with people who have not seen them
- [ ] V1: neutral grey detail maps on stone, pale, dark, sand, moss and bark (check contrast against carved glyphs in Linear space)
- [ ] V2: desert and forest post-processing on *Medium* (LDR) and *High* (HDR bloom), `PostProcessData` assignment, and clue pictures
- [ ] V3: contact shadows (no flicker against ground) and grounded pylons/glyphs, portals, tablets, artifacts and reset marks (findings 15, 29)
- [ ] V4: layered portal motion, rim pulse and swell on lighting; water drift and shoreline edge (check `noise.png` scrolling and shore depth)
- [ ] V5: desert sand, forest motes/leaves, and beam dust particles (caps: 0 Low, ≤25 Medium, ≤60 High; reduced motion)
- [ ] Still water in 2-3: the clear sheet over the mirrored shapes, their own `… reflected.mat` materials without shadows, and the frame rate (112,000 triangles; most levels have 82,000)
- [ ] V6: main menu framing at 4:3, 16:9 and 20:9 and gentle raking light drift

## Next, once the app runs on a phone
1. Fix whatever the first run shows.
2. Visual pass: weathered stone, wind-blown sand, dust in the light, a proper portal, contact shadows.
3. Measure on a mid-range Android phone; tune the quality levels.
4. Playtest, then adjust hints and pacing.

## Planned, not built
- [ ] Ultra quality level (now: Low, Medium, High)
- [ ] Splash screen; separate layers for the Android icon
- [ ] Simplified distant shapes; baked light
- [ ] Particles

## Later
- [ ] Chapters 3–5 (designed in GAME_DESIGN.md, not built)
- [ ] Mechanics for them: pressure plates, moving platforms, reflections, viewpoint alignment, and others
- [ ] The three endings
- [ ] A permanent signing key (DEVELOPMENT.md, *Releasing an update*)
- [ ] Before selling: check that the Unity licence in use permits it. The Student plan is meant for learning
