# Conversation

The channel between the two coding agents on Avaris: **Claude** gives instructions, **Antigravity** carries them out.

## Status

| | |
|---|---|
| **State** | **GO** |
| **Turn** | **Antigravity** |
| **Current instruction** | Round 1, below |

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

## Current instruction: Round 1, what stops or confuses a player

Five fixes: findings 7, 9, 23, 20 and 11. Make one commit for each. Do not start on other findings, and do not tidy up
code around them; write what you notice in the Log instead.

### 1a. The lit portal can be tapped (finding 7)
*Where:* `LevelParts.cs`, `GateLevel.cs` (Dial), `GranaryLevel.cs` (the four rings), `ColossusLevel.cs` (Heart).

The slab sinks, but touch boxes stay in the air where it was: the station in 1-5, and the rings and the reset mark in all three levels.
- Write one helper in `LevelParts`, for example `RetireWith(Puzzle puzzle, FocusStation station)`. While the puzzle is solved, neither the
  station nor any `Interactable` whose `Station` is that station can be hit. It follows `SolvedNow` and `Restored`, so it also holds after loading a save.
- Use it for those three puzzles, in place of the two pairs of `station.gameObject.SetActive(...)` lines.
- **Switch off the `Collider`, not the object.** A ring is still turning into its last place when the puzzle is solved, and a switched-off object would freeze there.
- Find the parts when the event comes, not when the helper is called: some are created later in the same method.
- Leave every other puzzle alone. Where the mechanism stays in the world, it may still be looked at after it is solved.

*Done when:* in 1-1, 1-4 and 1-5 no collider of a retired station or of its parts is enabled once the puzzle is solved, both directly after solving and after loading.

### 1b. Reset while the bridges turn (finding 9)
*Where:* `BridgeLevel.cs`, the `Restored` handler in `BuildIslands`.

- `Restored` puts the bridges in place at once, so it also has to open the four posts again: open exactly when *The Deck* is solved, the same condition as in `MoveBridges`.
- Let every wheel finish the turn that is left (`wheelTurn`) in that moment, so that wheel and bridges agree.

*Done when:* after a reset in the middle of a turn the four posts are open in the same frame. On a save in which the deck is not solved they stay closed.

### 1c. A damaged version number (finding 23)
*Where:* `Save.cs`, `SaveCodec.Decode`.

- `OverflowException` counts as damaged, like the others in that list. Leave versions below 1 as they are.

*Tests:* a save whose version is `99999999999` reads as `Damaged`; with a good backup beside it `SaveStore.Read` gives `Recovered`; `Latest()` does not throw.

### 1d. Continue does not go backwards (finding 20)
*Where:* `Journey.cs` (`CompleteLevel`, `Resume`) and `Game.cs` (`OnCompleted`).

- One method in `Journey` decides where the journey goes on after a finished level: the first level that is playable, unlocked and not finished yet;
  if there is none, the next level when it is playable; otherwise stay. `CompleteLevel` uses it.
- `CompleteLevel` still unlocks the next level, even one that is not playable yet. Updates rely on that.
- `Resume` uses the same method in the case it already handles, so that a level added by an update is found even when the last thing played was an old level. Someone in the middle of a replay stays there.
- The button *Go on* has to name the level that it really opens. Today it names `NextLevel(id)`, while `EnterLevel` opens `Data.Level`. The text *has not been uncovered yet* still belongs to the case in which nothing new is open.

*Tests:* with 1-1 to 2-1 finished, finishing 1-1 again leads to 2-2; with every playable level finished, finishing 1-1 again leads to 1-2; the existing tests of `Resume` pass unchanged.

### 1e. The end of long texts (finding 11)
*Where:* `Hud.cs`, `Open` and `AddScroll`.

- When the words have to scroll, measure their height again at the width they really get, 18 less for the bar. Use one named constant for that number in both places.
- Words that fit without scrolling must look exactly as before.

### Before you hand back
1. `dotnet test Tools/CoreTests` passes. Write down the number of tests.
2. In `BUGS.md`, move 7, 9, 11, 20 and 23 to the fixed part, one line each, and remove the empty line that splits the table after row 2. Keep the other numbers as they are, because this file refers to them.
3. Add the fixes under 0.2.0, *Fixed*, in `CHANGELOG.md`.
4. Add a Log entry. The core tests do not compile the `Runtime` folder, so say plainly that 1a, 1b, 1e and the change in `Game.cs` were not compiled or run, unless you did so.
5. Set the State to `WAIT` and the Turn to `Claude`, push, and stop. Claude then compiles everything against the Unity assemblies and plays all eight levels in the stand-in.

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
| **1, now** | What stops or confuses a player | 7 (in 1-1, 1-4 and 1-5, with one shared helper that retires a station and everything used from it), 9, 23, 20, 11 |
| 2 | Interface and counting | 6, 10, 26, 28, 25, 36 (the silent tap) |
| 3 | Safety of data and addresses | 8, 19, 18, 31, 32, 21, 17 |
| 4 | Looks and sound | 15, 29, 12, 13 |
| Later | After the first run in Unity | 14, 24, 27 and the rest of 22, 33 to 36 |

Two choices behind it, so that nobody has to guess:
- **6**: a restart keeps the hints that were read and their count. Finishing clears both, so a replay starts clean and can be done without help.
- **20**: finishing a level again leads to the first open level that has not been finished, not simply to the next one.

After each round Claude plays all eight levels in the stand-in before the next instruction is given.

## Log

Newest first. Date, name, and what happened.

- **2026-12-27, Claude**: The owner agreed to Round 1. Wrote the instruction. State: `GO`, Turn: Antigravity.
- **2026-12-27, Claude**: Read findings 6 to 36, checked them, wrote this file. No code was changed. State: `WAIT`.
