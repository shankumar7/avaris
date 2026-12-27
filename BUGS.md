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
