# Tasks

Status of the first milestone: level 1-1, *The Gate of Awakening*.

## What has been checked, and how
| Check | Result |
|---|---|
| Rule tests (`dotnet test Tools/CoreTests`) | 33 of 33 pass. They include every mirror position (exactly one solution) and every weight state (always solvable) |
| Code compiled against the Unity 6000.3 programming interface | No errors. The render pipeline package was represented by stand-ins |
| Level played start to end in a small stand-in for Unity, with simulated taps and drags | Completes, with three save-and-reload points and all collectibles |
| Layout, from simple pictures drawn by the same stand-in | Reviewed; the problems found were fixed |

## Not tested yet — all of it needs the real Unity editor or a phone
- [ ] Opening the project, **Avaris → Set Up Project**, and pressing Play
- [ ] Materials, light, sky, reflections and the overall look
- [ ] Interface: menus, settings, save slots, collection, hints, captions (compiled only)
- [ ] Sound (compiled only, never heard)
- [ ] Real touch input and comfort of the controls
- [ ] Android and iOS builds, frame rate, memory, battery
- [ ] Playing time of 10–20 minutes, and difficulty, with people who have not seen the level

## Next, once Unity runs
1. Fix whatever the first run shows. Commit the `.meta` files and generated assets.
2. Visual pass: weathered stone, wind-blown sand, dust in the light, a proper portal, contact shadows.
3. Measure on a mid-range Android phone; tune the quality levels.
4. Playtest, then adjust hints and pacing.

## Planned for this level, not built
- [ ] Music, and separate volumes for music, effects and ambience (now: one volume, effects and wind)
- [ ] On-screen joystick (free walking currently needs a keyboard; touch uses tap-to-walk)
- [ ] Ultra quality level (now: Low, Medium, High)
- [ ] Splash screen and app icon
- [ ] Footprints leading out of the gate, a story clue from the design
- [ ] Marks on the ground that show where a tap will lead
- [ ] Simplified distant shapes; baked light
- [ ] Particles

## Later
- [ ] Chapter 1, levels 2–6, then chapters 2–5 (designed in GAME_DESIGN.md, not built)
- [ ] Mechanics for them: sliding blocks, pressure plates, moving platforms, water, viewpoint alignment, and others
- [ ] The three endings
- [ ] Before selling: check that the Unity licence in use permits it. The Student plan is meant for learning
