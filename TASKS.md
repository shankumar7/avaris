# Tasks

Status: all six levels of Chapter 1 are written. **No part has run in the real Unity yet.**

## What has been checked, and how
| Check | Result |
|---|---|
| Rule tests (`dotnet test Tools/CoreTests`) | 69 of 69 pass. They prove that every puzzle can be solved, and that the scales, the shadow hour, the five families, the clock wheels, the eight watches and the long way of the light each have one answer |
| Code compiled against the Unity 6000.3 programming interface | No errors. The render pipeline package was represented by stand-ins |
| Levels 1-1 to 1-6 played start to end in a small stand-in for Unity, with simulated taps and drags | All complete at 100 %, with save-and-reload between the puzzles, every clue read and every collectible found. All walking lines are clear of walls |
| Layout, from simple pictures drawn by the same stand-in | Reviewed; the problems found were fixed |
| Stick and view with two fingers, in the stand-in | Walking, looking with the other finger and tapping beside a resting stick work. The drawn stick itself was not part of this |
| Music files | Same result on every run, equal loudness (-19 LUFS), no jump at the loop point. **Nobody has listened to them** |

## Not tested yet — all of it needs the real Unity editor or a phone
- [ ] A cloud build, or opening the project, **Avaris → Set Up Project** and pressing Play
- [ ] The hand-written `Main.unity`, `ProjectSettings.asset` and `EditorBuildSettings.asset`
- [ ] Materials, light, sky, reflections and the overall look
- [ ] Interface: menus, level select, settings, volume sliders, notes, the look of the stick, hints, captions (compiled only)
- [ ] Sound effects and music in the game (compiled only, never heard)
- [ ] Real touch input and comfort of the controls
- [ ] Android and iOS builds, frame rate, memory, battery
- [ ] Playing time, and whether the levels really feel harder one after another, with people who have not seen them

## Next, once Unity runs
1. Fix whatever the first run shows. Commit the `.meta` files and generated assets.
2. Visual pass: weathered stone, wind-blown sand, dust in the light, a proper portal, contact shadows.
3. Measure on a mid-range Android phone; tune the quality levels.
4. Playtest, then adjust hints and pacing.

## Planned, not built
- [ ] Ultra quality level (now: Low, Medium, High)
- [ ] Splash screen and app icon
- [ ] Marks on the ground that show where a tap will lead
- [ ] Simplified distant shapes; baked light
- [ ] Particles

## Later
- [ ] Chapters 2–5 (designed in GAME_DESIGN.md, not built)
- [ ] Mechanics for them: pressure plates, moving platforms, water, viewpoint alignment, and others
- [ ] The three endings
- [ ] Before selling: check that the Unity licence in use permits it. The Student plan is meant for learning
