# Brief: make Avaris look better

For the coding agent the owner gives this to. Read all of it before changing anything, then read `GAME_DESIGN.md` (style),
`DEVELOPMENT.md` and `ASSET_LICENSES.md`. Pull `main` first.

## The goal

A calm, cinematic, premium look for a first-person puzzle game on phones, in landscape. Sand and stone in chapter 1, deep forest in
chapter 2. It should look designed, not decorated: strong shapes, good light, few things, each of them well made.

## What to improve, in this order

1. **Light and colour** (`Look.cs`, `Palette.cs`, the light in `Desert.cs` and `Forest.cs`): richer shade that is never plain black,
   warm sun against cool shadow, fog with depth, one clear mood for each level.
2. **Materials** (`Art/Textures`, `Art/Shaders`, `Tools/generate_textures.py`): stone, bark, moss, sand, water and gold that can be told
   apart at a glance. Wood in shade is too dark and flat now.
3. **Scenery** (`Forest.cs`, `Desert.cs`, `GateScenery.cs`, `MeshBuilder.cs`): better trees, leaves, roots, rocks, dunes and ruins, with
   less obvious repetition.
4. **Air and effects** (`Air.cs`, `SurfaceEffects.cs`, `ContactShadow.cs`): shafts of light, dust, drifting leaves, water and the portal.
5. **Camera** (only the `Introduction` and `Consequence` methods of the level classes): slower, better framed shots with something close
   to the camera, something in the middle and something far away. Never through a wall, never longer than they are now by more than
   two seconds, and always possible to skip as today.

## What must stay as it is

- Rules, answers and texts of the puzzles, waypoints, colliders, positions of mechanisms, names of objects, and saves. Tests depend on
  them, and so do people who are in the middle of a game.
- `Assets/Avaris/Core`, `Hud.cs`, `Menus.cs`, `Game.cs`, `PlayerRig.cs` and `InteractionController.cs`: other work happens there.
- Everything a puzzle shows has to stay easy to read, in sun and in shade, and nothing may be told by colour alone.
- *Reduced motion* and the quality settings have to work with everything new.
- Unity 6000.3.31f1 and URP. No new packages, nothing paid, no cloud service.

## Assets

Everything in the game is made by code or by the scripts in `Tools`. Keep it that way where you can. Anything from outside has to be CC0,
downloaded from its original source, small, and listed in `ASSET_LICENSES.md` with its address, author and licence. Nothing copied from
other games.

## Speed

It has to run at a steady 60 frames per second on a mid-range Android phone. Join meshes, keep to one shadow-casting light, no heavy
full-screen effects, textures of 1024 at most, few transparent layers over each other.

## How to work

- Small commits directly to `main`, as the owner. No pull request, and no co-author or tool lines in commit messages. Never force a push;
  if one is refused, pull with rebase and look at what came in.
- Before every push run `dotnet test Tools/CoreTests`. It does not compile the Unity part, so say plainly what you could not compile or see.
- Do not install Unity and do not start Unity Cloud builds. Their free minutes are limited; the owner has them started.
- Update `CHANGELOG.md`, `ASSET_LICENSES.md` and `BUGS.md` where it applies, and add an entry to the Log in `conversation.md`: what changed,
  what was checked and how, what was **not** checked, and what you are unsure about.
- No passwords, keys, tokens or e-mail addresses in the repository.
