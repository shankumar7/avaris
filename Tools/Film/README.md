# Filming the game

Trailer footage comes out of the game itself. A desktop build started with `-film` plays camera shots and writes every
picture to disk, however long each takes to draw, so the films run smoothly even when the machine has no graphics card.
Phone builds do not contain any of this.

## A clip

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

## Filming

1. Build the target "Avaris Film" (Windows) in Unity Build Automation.
2. Start the workflow *Film* with the share id of that build and the names of the clips.
3. Its results hold one film per clip, a list of the sounds that were heard and when, and the sounds themselves.

## The trailer

`trailer.txt` is the edit, counted in beats of the song: which clip, from where, for how many beats, and the words over it.

    python3 Tools/Film/cut.py FILMS SONG trailer.mp4 --draft

FILMS is a folder with everything the workflow left behind. The titles are drawn by `titles.html` in Chromium, always the same for the
same time. Films and songs are not kept in the repository: a song usually belongs to somebody else.

The picture "Made with Unity" is a recording of what Unity itself shows when the game starts: run the workflow with the clip name
`splash`. Unity does not allow its logo to be redrawn, animated or recoloured, so `cut.py` leaves those pictures as they are, and
the last card carries the notice that Unity asks for.
