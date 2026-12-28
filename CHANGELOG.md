# Changelog

## 0.3.2, 2026-12-28
### Changed
- A new trailer: the levels of the game as a paper model, with their builders' plans on every wall.
- **Every hint in every level is written anew, in plain words.** The first says what to do and how to move things, the second how it works and where to look.
- **The third hint gives the next move from where the puzzle stands now**, and how many are left. It changes by itself when something is moved. Before, it listed all moves from the beginning, which was of no use to anyone who had already tried something.
- *Rings That Lean* (1-4) says that its rings are joined: a turned ring always moves another one with it.
### Fixed
- The hints of *Light Through Five Leaves* (2-5) spoke of marks that look different in the level.
- On a slow device a very quick tap on a button could also count as a tap on what lies behind it. After *Go there* that could stop the walk at once.

## 0.3.1, 2026-12-28
### Changed
- **The gate of a level opens when everything in it is found.** Its light is small at first and grows with every find. Whoever comes too early is told how many things are missing and gets a clue.
- **Clues for everything that can be found**, in three steps: what it is, where it is, and a line of light over the place, with *Go there* to be walked to it. They come with the clue button once the puzzles are solved, and at any time from *Notes → Still to find*.
- The writing in the handrail on the lake (2-2) stands on the last island, where everyone comes past.
### Fixed
- **Walking into the light ends the level.** Only a tap did, and in the first level one could walk through the light and stand behind it.
- The bridges on the lake (2-2) can still be turned after the last island is reached. Before, the way back could stay closed.
- The menu shows a new version after every start until it is installed or skipped. Before, it was gone for the rest of the day once the game was closed.

## 0.3.0, 2026-12-27
### Changed
- Each level of the forest has its own sunlight, shade and distance haze, down to the blue dusk of the Last Sluice, and shade is no longer nearly black. The desert keeps its golden light.
- The first journey starts at once. *Journeys* shows all three that a device can keep, and each of them can be continued. Before, only the newest one could.
- Wood is lighter in shade. Bark has a split grain, moss grows in patches, sandstone has shallow layers and sand has wind ridges. Flowing water has finer ripples and gold has a lightly hammered finish.
- **Clues are in a strip at the bottom**, one of three steps at a time, and the level goes on behind it. *Next* shows a little more, *Answer* everything, *Earlier* goes back.
- **Walking no longer starts by accident.** The ground, and things more than a few steps away, now want two taps. One tap stops a walk.
- The corner around the stick belongs to the stick: a thumb that misses the ring moves it there instead of tapping the world.
- **Looking around with one finger is quicker and calmer.** A swipe turns further, a quick one further still and with a short glide; up and down turn much less, a sideways swipe hardly tilts the view, and while walking the view comes back from the sky or the floor by itself (*Settings → Controls → Look ahead while walking*).
- The stick is a little faster, and nearly straight up means straight ahead.
- The stick gathers pace and comes to rest softly, and looking around while being walked is no longer pulled back.

### Added
- Level 2-5, *Canopy Choir*, platforms high between the trees: light through five leaves, seven birds that have to hang level, a round for five voices, birds that answer each other.
- Level 2-6, *The Last Sluice*, a village at dusk and the end of the forest: ten hearths, eight gates for four wedges, a map of bridges, the last ember.
- **What comes next:** after a solved puzzle a note at the top names the next one and gives the beginning of its clue. It can be switched off.
- Two more pieces of music, 15 writings, 2 artifacts and 2 achievements.
- Settings for a version for the Mac.
- *Settings → Controls*: walk with two taps, one tap or only the stick; the stick on the left or the right; walking speed.
- A full README with the trailer and pictures of the app (`Docs/Media`), and a licence for the project (`LICENSE`).
- Terms for contributions, in `LICENSE` and the README.
- A way to film the game for a trailer (`Tools/Film`): camera shots as text files, a desktop build that writes every picture, moving titles, and an edit on the beats of a song.

### Fixed
- The first press of the Android back button is no longer ignored.
- A ring that turns no longer answers in the corners of the square around it.
- The sun no longer shines through the joints of walls.
- Sliding along a railing with the stick can no longer push the player over an edge.
- The guard at edges no longer lets go when the player stands exactly on a gap between two planks.

## 0.2.0, 2026-12-27
The first version on the releases page, for Android (build 3).
### Added
- The first Android apps from Unity Build Automation, and a way to play a build in an emulator on GitHub (`Tools/Emulator`).
- Level 2-1, *Root and Lintel*, the start of The Silent Forest: seeds that fall through forks, sluices to close in the right order, a court of trees, a narrow log.
- Level 2-2, *The Turning Bridge*: one walk over all stones, planks to lay as a deck, a lake whose bridges turn in pairs, a night crossing.
- Level 2-3, *Still Water*: half figures that the water completes, five knots on a mirrored table, someone who walks when you walk, lamps that hang only in the reflection.
- Level 2-4, *The Quiet Mill*: a stream to share out over ten weirs, a train of wheels to hang, a cart that follows a drum of pegs, a long count.
- Still water with real reflections, built as mirrored shapes below the surface, so that it stays cheap on a phone.
- Four more pieces of music, forest light, water, and planks that can be dragged freely.
- **Pictures**: photograph a clue in the level and look at it again later.
- **Updates**: the game can look for a new version in `latest.json` of this repository, at most once a day or when asked. It can be switched off and sends nothing about the player.
- *Journey* page with playing time, findings and best times; what is still missing in each level is shown in the level list.
- A ring on the ground where a tap leads, optional marks on things that can be touched, and a word when no way leads there.
- On a phone that is too slow for the chosen quality, a level is drawn at a slightly lower resolution by itself.
- Notes button in the level, a setting that keeps the screen awake, and an app icon.
- Neutral grey detail textures on stone, pale stone, dark stone, sand, moss and bark.
- Desert and forest post-processing looks for *Medium* and *High* quality (neutral tone mapping, gentle colour grade and vignette; HDR bloom on *High*).
- Soft contact shadows under portals, standing tablets, artifacts, pylons, silos and near trees.
- Layered swirling portal surface with a brighter rim and a short swell on opening, and drifting water with soft shoreline edges.
- Quiet wind-blown sand in the desert, motes and occasional leaves in the forest, and dust in sunlight beams (*Medium* and *High* only).
- Aspect-aware main menu framing across 4:3, 16:9 and 20:9 with a slow raking sunlight drift.

### Fixed
- No level could be opened on a phone: the screen stayed dark after *New journey* and *Continue*.
- Quick taps in the level are no longer lost when the pictures come slowly, and a tap during a hitch no longer counts as a long press.
- When a level cannot be opened, the game returns to the menu and says why.
- A first journey could not be started on a new installation, because the save folder did not exist yet.
- Solving a puzzle works even when the device is full; Back no longer leaves the end-of-level page.
- Long texts scroll. Headings no longer cover options at the largest text size, and captions stay readable on bright sand.
- Nobody can walk off an edge, into deep water or out of the world.
- Level shapes are released on leaving. The ground of every level takes a third fewer triangles.
- Solved portal-gate stations and their part colliders are retired together in 1-1, 1-4 and 1-5, so the lit portal can always be tapped.
- Resetting the bridges in 2-2 mid-turn reopens the four posts when *The Deck* is solved and finishes any remaining wheel turn.
- A save with an overflowing version number is treated as damaged, so backup recovery and the latest-slot lookup keep working.
- Replaying and finishing an earlier level continues to the first open unfinished level (or the next playable one), and the *Go on* button names the level it opens.
- Scrolling panel text is re-measured at its real narrower width to clear the scrollbar, so the last lines are not clipped.
- Temple pylon glyphs now follow the battered wall angle; portals rest on stone sills; floating artifacts, tablets and reset marks are grounded.
- Restarting a level keeps the hints read and their count; finishing it clears both for that level only, so replays start clean.
- The inventory row stays clear of the on-screen stick and lifts captions above it when needed across 960, 1280 and 1600 wide screens.
- The on-screen stick lets go when cancelled, disabled, paused or when the app loses focus.
- Panels and clue pictures respect the top, right and bottom safe area insets as well as the left.
- A failed automatic update check no longer clears an update notice that was already found.
- Tapping a thing whose way is closed or unreachable now gives the same "no way" answer as tapping blocked ground (when standing in explore mode).
- Update addresses are checked more strictly (exact GitHub repositories, Apple numeric app ID, no `%` in paths) and returned as parsed URIs; non-string download entries keep the notice without a link.
- Unknown level IDs return no next level; unknown item IDs in a save are left alone on restart, completion and in the inventory bar.
- Foreign files in the pictures folder are ignored when listing, counting and numbering, and left untouched.
- The *Rememberer* achievement unlocks at four or more memories, and the ending share check uses whole-number arithmetic.
- Synthesised sound peaks are scaled down to 0.95 instead of clipping, and wind volume is set before playback begins.
- Fixed phrasing in the last hint of *The Counting Hand* (`7, 4 and 8`).

## 0.1.0, not released
### Added
- Level 1-2, *The Weighing Hall*: a sliding bolt, great scales to measure with, a ledger to fill in, four hidden seeds.
- Level 1-3, *The Street of Shadows*: linked lamps, a disc that turns the real sun over three obelisks, a five-family riddle, a knocking game.
- Level 1-4, *The Granary of Hours*: three vessels of sand, a wall of channels, four rings that turn each other, stacked jars.
- Level 1-5, *The Buried Colossus*: a fist whose fingers hold each other, two eyes to aim at stones, a heart of two crossing rings, a hand that counts.
- Level 1-6, *Meridian*, the end of the chapter: clock wheels that must mesh, eight watches to put in order, light led past five mirrors, a broken picture.
- Clue tablets in every level, and **Notes** in the pause menu that keep what has been read.
- Level select, and going on from one level to the next.
- Music: one original looping piece per level, written by `Tools/generate_music.py`.
- Separate volumes for everything, music, effects and wind.
- On-screen stick; the other finger can look and tap meanwhile.
- Scene and settings files that a cloud build needs.
- Level 1-1, *The Gate of Awakening*: four linked puzzles, one optional puzzle, two artifacts, a memory and four inscriptions.
- Tap-to-walk, drag-to-look and drag-to-turn controls; WASD on a computer.
- Main menu, chapters, collection, settings, pause, three-stage hints, captions, level completion.
- Three save slots with versioning, checksum and recovery from a damaged file.
- Rule library: puzzles, coupled weights, light paths, sequences, energy networks, waypoints.
- Setup and Android build menus; generated textures; synthesised sound.

### Changed
- Levels share one base (`LevelScene`); level 1-1 was moved onto it.
- The engine is Unity 6.3 LTS. The game is named Avaris.
- Colossus redesigned; daylight in the weighing room; real mirrors; sky and reflections; larger floor writing.
