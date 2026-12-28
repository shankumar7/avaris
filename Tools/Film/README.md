# The trailer, and filming the game

## The trailer

The trailer shows the levels of the game as a paper model: the same walls, wheels and bridges, but cut from white card, covered with the
plans of their builders and lit like a small stage. Everything for it is in `paper/`.

| File | What it does |
|---|---|
| `model/*.xz`, `geo.py` | The geometry of the twelve levels, as the game builds it, with every moving part on its own |
| `model.py` | Turns a level into card, light and a camera in Blender (Cycles) |
| `plan.py`, `plan.png` | Draws the plans on the paper: the signs of Avaris, wheels, dials, the front of the gate |
| `shots.py` | The shots: camera, light, what moves, and on which bar of the song each one begins |
| `cut.py` | Titles that stand in the space of the model, the logo, colour, grain, and the music |
| `stencil.ttf` | Big Shoulders Stencil (SIL Open Font License 1.1, `Stencil-OFL.txt`) |

To make it again:

1. Start the workflow *Paper model*. It shares the 1706 pictures between twenty machines. The names of single shots draw only those.
2. Put all pictures into one folder.
3. `python3 Tools/Film/paper/cut.py PICTURES splash.mp4 SONG trailer.mp4`

One picture, to try something: `pip install bpy numpy`, then `python3 Tools/Film/paper/shots.py gate .5 960 16 out`.
The song has 100 beats a minute; its first beat is at 0.69 s. Pictures and song are not kept in the repository: the song belongs to somebody else.

The picture "Made with Unity" is a recording of what Unity itself shows when the game starts: run the workflow *Film* with the clip name
`splash`. Unity does not allow its logo to be redrawn, animated or recoloured, so `cut.py` leaves those pictures as they are, and
the last picture carries the notice that Unity asks for.

## Filming the game

Footage of the real game, as for the pictures in the README, comes out of the game itself. A desktop build started with `-film` plays camera shots and writes every
picture to disk, however long each takes to draw, so the films run smoothly even when the machine has no graphics card.
Phone builds do not contain any of this.

### A clip

One text file per shot in `clips/`. `#` starts a comment, names with spaces stand in quotation marks.

| Line | Meaning |
|---|---|
| `level 1-1` | Where it is |
| `state PUZZLE key=1,2,3 … solved` | How a puzzle stands when the shot begins. `solved` also opens what it opens |
| `item NAME` | Something the player already carries |
| `player x y z yaw` | Where the player stands |
| `hide NAME` | An object that is not wanted in the picture |
| `before 2` | Seconds that pass unseen first |
| `length 5` | Seconds of film |
| `camera TIME x y z  x y z  fov roll` | At this time the camera is here, looks there. It moves smoothly through all of them |
| `at TIME tap NAME` | Touches a mechanism |
| `at TIME turn NAME notches seconds` | Turns a drum or a ring as a slow finger would |
| `at TIME slide NAME x y z seconds` | Drags a part this far |
| `at TIME walk WAYPOINT` | The player walks there |
| `at TIME focus NAME` | The player steps up to it |

### Doing it

1. Build the target "Avaris Film" (Windows) in Unity Build Automation.
2. Start the workflow *Film* with the share id of that build and the names of the clips.
3. Its results hold one film per clip, a list of the sounds that were heard and when, and the sounds themselves.
