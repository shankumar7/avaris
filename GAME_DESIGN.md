# AVARIS: The Forgotten Civilization — Game Design Document

First-person 3D puzzle adventure. Landscape, mobile first, playable offline from start to end.
The only thing it ever asks of the network is whether there is a new version; that can be switched off and sends nothing about the player.
No combat, no timers, no ads, no purchases.

## 1. Pillars

1. **The place is the puzzle.** Mechanisms are architecture. Every solution visibly changes the world.
2. **Everything is deducible.** Each answer is stated somewhere in the world, in shapes. Nothing depends
   on colour or hearing alone, and no solution requires guessing.
3. **Nothing can be broken.** All puzzle state spaces are closed: from any state the solution is reachable.
4. **Say little.** Inscriptions are at most two or three sentences.

## 2. Story

### What the player believes
A traveller finds a ruin of Avaris, a civilization that vanished thousands of years ago.

### What is true
Avaris learned that its sun was entering a long dimming. It could not be prevented, only waited out.
They built one instrument the size of a world, and every temple is a component of it. They then stored
themselves in it, as light, until the sun recovered. They did not die and they did not leave. **They set, as a sun sets.**

They did not trust themselves to judge when to wake. Those inside would always vote for one more safe
century. So they made someone from outside the choice: the **Waker**, assembled from the memories of those
who disagreed. That is the player. The gateways do not lead to places. They lead to *recollections*.

### How it is revealed
| Chapter | Belief overturned | Told by |
|---|---|---|
| 1 Lost Sands | "They worshipped the sun" → temples are instruments that *measure* it | Murals of figures without shadows; one trail of footprints leading *out* of the gate |
| 2 Silent Forest | "It was abandoned" → everything was shut down in order, by schedule | Tools cleaned and put away; waterways closed upstream-first |
| 3 Frozen Kingdom | "Their dates are ancient" → the calendar counts *down* | Observatory records that end at today |
| 4 Beyond the Clouds | "These are places" → architecture repeats, with someone's errors in it | The same room remembered by two people, differently |
| 5 Forgotten Core | "I found the artifact" → it was made for your hand | Your own footprints, already in the dust |

### Endings
Evaluated by `Endings.Evaluate()` from what was found, plus one decision in 5-6.

| Ending | Condition | Meaning |
|---|---|---|
| **Daybreak** | Choose *wake* | The stored light is released. They return to a world they no longer know. |
| **The Long Night** | Choose *keep* | You close the core and stay as its keeper. |
| **Ember** (hidden) | Every memory and at least 80 % of inscriptions, choose *carry* | You take them with you, a few at a time, asking each one. |

Collectibles are never needed for the first two endings or for level progression.

## 3. Structure — 5 chapters × 6 levels

**Status: Chapter 1 and Chapter 2 are written and their rules are tested; it builds in the real Unity, but nobody has played that build yet. The rest is designed only at the level of this table.**

| # | Level | New idea |
|---|---|---|
| 1-1 | **The Gate of Awakening** | Turning stone, coupled levers, sunlight, rings |
| 1-2 | The Weighing Hall | Sliding blocks as counterweights |
| 1-3 | Street of Shadows | Shadows cast by movable statues complete reliefs |
| 1-4 | The Granary of Hours | Falling sand as energy: fill, drain, balance |
| 1-5 | The Buried Colossus | One figure, puzzles in its hands, eyes and heart |
| 1-6 | Meridian | A solar clock the size of a level |
| 2-1 | Root and Lintel | Order: what is closed first keeps the rest dry |
| 2-2 | The Turning Bridge | Bridges that turn in pairs and change where one can walk |
| 2-3 | Still Water | Shapes complete only in reflection |
| 2-4 | The Quiet Mill | Interlocking gears and flow |
| 2-5 | Canopy Choir | Patterns in leaves, birds, sound (all with visual equivalents) |
| 2-6 | The Last Sluice | Close the forest's machine in the right order |
| 3-1 | Whiteout Stair | Sliding ice platforms |
| 3-2 | The Prism Vault | Splitting and recombining beams by shape-coded bands |
| 3-3 | Cold Engine | Warm/cold states change what moves |
| 3-4 | Observatory of the Downward Count | Star charts and dates |
| 3-5 | Parallax | Forms aligned by viewpoint |
| 3-6 | Glass Heart | Mirrors, heat and ice together |
| 4-1 | First Island | Moving platforms |
| 4-2 | Which Way Is Down | Gravity plates |
| 4-3 | The Folded Temple | Rotating rooms |
| 4-4 | Carrier | Moving energy between islands |
| 4-5 | Two Rooms | Two memories of one place, compared |
| 4-6 | Zenith | Architecture that assembles from one viewpoint |
| 5-1 | Descent | Energy circuits |
| 5-2 | The Schedule | Decoding the full glyph language |
| 5-3 | Quorum | Machines that need several solved states at once |
| 5-4 | The Waker's Room | Your own origin |
| 5-5 | Five Engines | One from each chapter, coupled |
| 5-6 | Sunrise | The decision |

## 4. Art direction

Low-poly monumental masses with bevelled edges, warm raking light and cool ambient shade.
Detail comes from light, joints and engraving, never clutter. Glow is reserved for **Avarian light**, so
glowing always means *active*.

| Chapter | Palette |
|---|---|
| Lost Sands | sandstone `#D9A871`, amber `#E8913A`, gold `#C79A3B`, turquoise `#3FB8AF` |
| Silent Forest | emerald, moss, stone grey, warm sun |
| Frozen Kingdom | ice blue, silver, white, violet |
| Beyond the Clouds | sky blue, ivory, gold, lavender |
| Forgotten Core | obsidian, dark blue, purple, cyan |

**Glyphs.** Avarian writing is a set of original stroke glyphs defined once in `Assets/Avaris/Core/Glyphs.cs`.
The same data makes 3D engravings and interface icons.

## 5. Level 1-1 — The Gate of Awakening

### Map
```
                 N (+Z)
          ┌──── sanctum ────┐   portal
          │                 │
   ═══════╧══ GATE + DIAL ══╧═══════     crystal above the gate
                 ☼ floor (light reveals the three glyphs)
  west mirror                       singing stones (secret)
  WEIGHT SHRINE      DAIS        HELIOSTAT      east mirror
   (levers)     (hidden lens)
              IV ▮       ▮ II
                              colossus head
             III ▮       ▮ I
             stela (clue)
                 START
```

### Chain
| Step | Puzzle | Clue | Opens |
|---|---|---|---|
| 1 | **The Four Hours** — turn four pillar drums so the right glyph faces the path | Fallen stela: the sun over pillars of 1–4 notches | Slab of the weight shrine |
| 2 | **The Three Weights** — three levers, each lifting a different *set* of weights; wraps after the top | Dots on each lever show its weights; gold marks show target heights | The dais unfolds: **Sun Lens** |
| 3 | **The Borrowed Sun** — set the lens in the heliostat, then turn it and two mirrors until light meets the crystal | The beam itself; mirrors' sight-lines | Crystal projects three glyphs on the floor |
| 4 | **The Dial** — turn three rings to the projected glyphs | Large glyph = outer ring, small = inner | The gate |
| 5 | Walk through the sanctum to the portal | | Level complete |

Each step uses what the previous one gave: the pillars power the shrine, the shrine lifts the lens, the lens carries light, light writes
the answer to the dial.

**Optional — The Singing Stones.** Every so often wind makes five stones ring in order. They glow and shed sand as they sound, and a relief shows the
order, so it can be solved in silence. Opens a niche with a memory.

### Collectibles
| Kind | Name | Where |
|---|---|---|
| Artifact (story) | Sun Lens | Dais |
| Artifact (hidden) | The Unlit Lamp | Behind the colossus head |
| Memory (hidden) | First Memory: *Shadowless* | Singing Stones niche |
| Inscriptions ×4 | Stela, Colossus, Shrine, Sanctum | |

### Teaching without tutorials
The opening frame faces down the processional way. The first waypoint is a pulsing ring in the centre of view. The stela stands at the first stop,
the pillars at the second. Short control prompts appear once and only if the player has not yet done the action.

### Target length
10–20 minutes for a first-time player. **Not yet playtested with people.**

## 5b. Levels 1-2 to 1-6

How difficulty rises: 1-1 shows its answers, 1-2 makes the player measure, 1-3 makes them combine written clues, 1-4 adds
mechanisms that disturb each other, 1-5 asks for long plans in which the right step first looks like a step back, and 1-6 asks for
reasoning before anything is touched. Shortest solutions in moves are given as a rough measure.

| Level | Step | Puzzle | Where the clue is | Shortest |
|---|---|---|---|---|
| **1-2 Weighing Hall**, noon | 1 | **The Bolt**: slide blocks until the golden one leaves its frame | Tablet at the door | 9 |
| | 2 | **The Great Scales**: six unknown stones and a fixed gold weight of six; the needle counts the difference | Tablets: *The Needle*, *An Old Sum* | — |
| | 3 | **The Ledger**: write five stones by weight, lightest in the west | What was measured; tablets *A Correction*, *How to Write a Ledger* | — |
| | ○ | **Four Seeds** hidden in the hall | Only looking | 4 |
| **1-3 Street of Shadows**, evening | 1 | **The Lamplighter**: a touched lamp also changes its neighbours | Gold grooves on the ground; tablet | 5 |
| | 2 | **The Hour of Long Shadows**: a disc turns the sun; three obelisks slide until all shadows touch their marks at once | Marks light up; tablet | — |
| | 3 | **Five Families**: put five signs in order from west to east | Four tablets, each with part of the order | — |
| | ○ | **The Knocking Game** on four doors | Scratches at a child's height | 5 |
| **1-4 Granary of Hours**, after sunset | 1 | **Three Vessels** of 12, 7 and 5 measures: halve the sand | Gold marks; tablet | 11 |
| | 2 | **The Channels**: turn twenty tiles so sand reaches three mouths | Sand shows how far it gets; tablet | — |
| | 3 | **Rings That Lean**: each of four rings drags others along; the signs are the answers to four riddles | Four riddle tablets with 1–4 notches | 8 |
| | ○ | **The Stacked Jars**: a larger frame than the bolt | — | 22 |
| **1-5 Buried Colossus**, afternoon | 1 | **The Closed Hand**: a finger moves only while its neighbour toward the thumb is closed and all before that are open | Tablet beside the hand | 21 |
| | 2 | **One Gaze**: turn two eyes until their lines cross on a stone, close them, three times in the right order | Three riddle tablets with 1–3 notches; the third lies inside the fist | — |
| | 3 | **Two Chambers**: two rings share two places; sort evening, noon and morning stones | Tablet in the chamber; signs above the rings | 8 |
| | ○ | **The Counting Hand**: hold up a number, where each finger is worth twice the last | Nineteen small figures on three walls; two tablets | 3 |
| **1-6 Meridian**, morning until noon | 1 | **The First Wheel**: four of six wheels, two pairs that must just touch, so that the last turns eight times as fast as the first | Dots on the wheels; two tablets | 8 taps |
| | 2 | **Eight Watches**: each hour stands twice, with one, two, three and four stones between | Three tablets; exactly one order fits | — |
| | 3 | **The Long Way Round**: five mirrors lead light once around the square; shorter ways reach the gate too but do not open it | The beam itself; tablet; notches on the feet | — |
| | ○ | **The Broken Sun**: slide eight picture tiles into place | The picture; dots number the tiles | 22 |

○ not on the way to the gate; opens a niche with a memory. The gate lets nobody through until every writing, artifact and memory of the level is found. Every level also hides one artifact. What has been read is kept under **Notes**.

### Chapter 2, The Silent Forest

| Level | Step | Puzzle | Where the clue is | Shortest |
|---|---|---|---|---|
| **2-1 Root and Lintel**, morning | 1 | **Fair Forks**: a seed takes the way a fork points to and tips it over; leave the forks as the marks show | Marks beside the forks; two tablets | 8 seeds |
| | 2 | **The Sluices**: seven gates on one stream that crosses itself; each must be closed while no water stands behind it | The water itself; tablet | 7 |
| | 3 | **The Root Court**: sixteen trees, each age once in every row and column; stones at the edge count how many trees they see | Two tablets | — |
| | ○ | **The Narrow Log**: two families pass each other on seven hollows | Tablet | 15 |
| **2-2 The Turning Bridge**, afternoon | 1 | **Stepping Stones**: one walk over all twenty-seven, from gold to pale | Tablet; exactly one walk fits | 26 |
| | 2 | **The Deck**: six planks of five squares cover six by five | Tablet | 6 planks |
| | 3 | **The Turning Bridge**: four bridges, eight islands; each wheel turns two bridges, and only from its own island | A map on every island that shows the lake as it is; two tablets | 9 turns |
| | ○ | **The Night Crossing**: four walkers, one lamp, fifteen measures of oil | Tablet | 5 crossings |
| **2-3 Still Water**, late afternoon | 1 | **Half Figures**: turn four stones and sink them, until each shows a whole figure together with its reflection | The four figures on the wall behind; tablet; exactly one arrangement fits | 4 stones |
| | 2 | **Five Knots**: five knots each carry four places round; the lower half of the table has to mirror the upper | Tablet | 7 turns |
| | 3 | **The Other Walker**: a figure mirrors every step on its own field of stones; meet it at the line. Gaps in its field hold it back | The figure; a map stone; tablet | 18 steps |
| | ○ | **Four Lamps**: they hang only in the reflection, where the ruined hall is still whole | The water itself; tablet | 4 |
| **2-4 The Quiet Mill**, around noon | 1 | **Shares of the Stream**: ten weirs send sixteen measures left, right or half each way, into five troughs | Marks on the troughs, lights that count the water; tablet; exactly one setting fits | — |
| | 2 | **Idle Wheels**: hang at most seven wheels, so that three gold ones turn the way their arrows show and nothing jams | Arrows; tablet; exactly one train fits | 7 wheels |
| | 3 | **The Drum**: five pegs repeat until the cart is home or walks in a circle | The cart; tablet; exactly one drum fits | 5 pegs |
| | ○ | **The Long Count**: wheels of five, six and seven teeth on one crank, one of which can be lifted out | Tablet | 10 |
| **2-5 Canopy Choir**, early evening | 1 | **Light Through Five Leaves**: five leaves with holes, turned by quarters, until light falls on three marks | The screen shows what all five let through; tablet; one answer | 11 turns |
| | 2 | **The Hanging Choir**: seven birds of weight one to seven on five beams that all have to hang level | Notches on the arms, dots on the birds; tablet; one answer | — |
| | 3 | **The Round**: five rings of notes, turned until every beat has exactly one voice | The rim: lit, dark or crossed out; the golden bell plays it; tablet; one answer | 4 rings |
| | ○ | **Answering**: whoever has an odd number of singing neighbours sings next; all nine have to sing on the fourth beat | Tablet; one beginning fits | — |
| **2-6 The Last Sluice**, dusk | 1 | **Ten Hearths**: one fire at a wall of each house, none touching another | Notches count them by row and column; tablet; one answer | 10 |
| | 2 | **Eight Gates, Four Wedges**: a gate moves only while all that feeds it is shut, and each shut gate holds a wedge | Small lights say what can move; tablet | 25 moves |
| | 3 | **The Bridges Last**: planks between fourteen posts, never crossing, all joined | Dots on the posts; tablet; one answer | — |
| | ○ | **The Last Ember**: embers leap over each other until one is left | Tablet; the half ring takes back a leap | 16 leaps |

Story clue in 1-3: one trail of footprints, and all of it leads *out* of the portal.
In 1-5 nineteen people said no, and each had the player's voice. In 1-6 the needle does not tell the hour but how much is left, and when
the light arrives the sun climbs to noon and the shadows of the square draw in.

## 6. Interaction

| Gesture | Exploring | At a mechanism |
|---|---|---|
| Two taps on the ground | Walk there | — |
| One tap on the ground | Stops a walk; otherwise nothing, and after a moment a word about the second tap | — |
| Tap object | Use it, or a few steps closer; two taps if it is further than 4.5 m | Use / one step |
| Drag on a moving part | Moves the part | Moves the part |
| Drag elsewhere | Look: 200° for the short side of the screen, up to half as much again when quick, up and down 90°; levels itself while walking | Look a little around the subject |
| Stick (lower left or right, optional) | Walk freely; the other finger looks. The whole corner belongs to it | — |
| Pinch / wheel | — | Zoom |
| Back / Esc | Pause | Step back |

A gesture belongs to whatever was under the finger when it began, so looking and manipulating never conflict.

**Nobody is walked by accident.** Players were sent off by touches they did not mean. So a walk of more than a few steps needs two taps in the same place
within half a second; a drag between them cancels, a third in haste means nothing, and one tap ends any walk. Settings → Controls offers *two taps* (at first),
*one tap*, or *only the stick*. The stick gathers pace and comes to rest, looking around while being walked is not pulled back, and there are three speeds.
Settings can never leave a phone without a way to walk.

## 7. Hints
Things that have not been found have three clues as well: *what it is → where it is → a line of light over the place*, and the last one offers to walk there.

Three stages for each puzzle: *what to do and how → how it works and where to look → the next move.* Free, optional, counted locally and never punished.
All of them use short sentences and everyday words, and call a thing what it looks like: a sign is named with its shape, a place with its row and number.
The third is worked out from the state the puzzle is in, never from the beginning, says how many moves are left, and changes when something is moved.
Doing only what it says always solves the puzzle; `AdviceTests` plays all of them that way, also after random other moves.
The clue stands in a strip at the bottom, between the stick and the artifacts, and the level goes on behind it, so that it can be compared with what it
speaks of. It shows one stage at a time: **Next**, **Show me** (for the last one) and **Earlier**; it opens again where the reader left off.
It refers to the first available unsolved puzzle on the main path, or to the optional one the player stands at.
After every solved puzzle a note at the top names the next one with the first sentence of its first clue. A tap on it opens the strip; reading the note
does not count as a hint. It can be switched off under *Display and reading*.

## 8. Accessibility
Text size, sensitivity, reduced motion (cuts replace camera moves, no head bob, no portal rush), high-contrast markers, captions for meaningful sounds,
optional tutorial prompts, invert look, optional marks on things that can be touched, a screen that stays awake. Pictures of clues
replace remembering or writing down. Shape carries all puzzle meaning; colour and sound only repeat it.
