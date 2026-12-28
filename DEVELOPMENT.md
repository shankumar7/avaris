# Development

## Layers
| Assembly | Folder | Holds | May use Unity |
|---|---|---|---|
| `Avaris.Core` | `Assets/Avaris/Core` | Puzzle rules, save format, journey, catalogue, level data | No |
| `Avaris.Runtime` | `Assets/Avaris/Runtime` | Player, interaction, shapes, level scene, interface, sound | Yes |
| `Avaris.Editor` | `Assets/Avaris/Editor` | Project setup and Android build | Editor only |
| `Avaris.Core.Tests` | `Assets/Avaris/Tests` | NUnit tests of the core | No |

A `Puzzle` holds whole-number state and knows when it is solved. The scene sends player actions to it with `Set`,
and follows `Changed`, `SolvedNow`, `AvailabilityChanged` and `Restored`. Rules never depend on the scene, so every
puzzle can be tested, and proven solvable, without Unity.

The world is built from code when a level starts (`LevelScene` and one class per level). There are no hand-made scenes to merge:
`Main.unity` contains one object with the `Game` component.

## Conventions
- Metres. X east, Y up, Z north. The player starts in the south and looks along +Z.
- Shapes show their front to -Z. A positive turn around Y is clockwise seen from above.
- Solid world: *Default* layer. Things to touch: trigger boxes on layer 8. Player: *Ignore Raycast*.
- Positions that a puzzle depends on belong in the core (for example `GateOfAwakening`), not in the scene code.

## Everyday tasks
| Task | How |
|---|---|
| Test the rules | `dotnet test Tools/CoreTests` (.NET 8 SDK), or the Test Runner window in Unity |
| Create or refresh materials, quality levels, settings | Menu **Avaris → Set Up Project** (safe to repeat; it resets the values it owns) |
| Android build | Menu **Avaris → Build Android APK** → `Builds/Avaris.apk` |
| Same, from a command line | `Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod Avaris.Editor.ProjectSetup.BuildAndroid` |
| Regenerate textures | `python3 Tools/generate_textures.py` |
| Regenerate the icon | `python3 Tools/generate_icon.py` |
| Regenerate music | `python3 Tools/generate_music.py` (numpy and ffmpeg; about two minutes) |

After the first import, commit the `.meta` files and the assets that the setup menu creates.

## Cloud builds
Unity Build Automation builds from the `main` branch. The owner does this in the browser: make this repository public,
create the project `Avaris` in the Unity Dashboard, create a service account with a key and a role that may change builds
(*Automation User* can only read), and add Unity's public key to GitHub. Everything else goes over the
Build Automation API (`https://build-automation.services.api.unity.com/v2`): the source, the build target, starting builds, logs.

| Setting | Value |
|---|---|
| Source | Git, `git@github.com:shankumar7/avaris.git`, branch `main`. Unity turns every GitHub address into this form, so the project's public key from Unity must be a read-only deploy key on GitHub, even though the repository is public |
| Platform | Android |
| Machine | Windows Micro (`win11_micro_v1`, `windows11_24h2`) |
| Unity version | 6000.3.31f1 |
| Bundle ID | `com.shankumar7.avaris` |
| Signing | The debug key that Unity Build Automation made for this project and keeps. Every build so far has the same one, so updates install over each other |
| Advanced settings → Pre-Export Method | `Avaris.Editor.ProjectSetup.Run` |
| Auto-build | Off, so that the free minutes are spent only on purpose |

The pre-export method creates the materials, quality levels and settings, which are not in the repository. The scene, the
scene list and the input setting are, because Unity reads those before the method runs. Build 1 (2026-12-27)
succeeded with these settings, in 23 minutes, of which 18 count against the free minutes. The machine that made it cannot
show the game, so a finished build says nothing about how it looks or plays.

### Trying a build in an emulator
A finished cloud build can be played without a phone: **Actions → Emulator** on GitHub starts Android 15 on a free runner, installs the build, follows a list of steps and keeps pictures, the log and the memory use as the artifact `result-…` for three days. `Tools/Emulator/play.sh` lists the steps, for example `level 2-3; wait 5; shot start; drag 900 400 600 400 500; shot turned`. Positions are in a picture of 1520 × 720.

- `share` is the share id of the build in Unity Build Automation. It leads to download addresses, so it is kept out of the log and must not be written down in this public repository.
- Keep the graphics mode `swangle_indirect` (or `lavapipe`). With `swiftshader_indirect` every lit surface stays black, because that mode has too few shader values.
- Keep Android 15. The older images stop at an ARM instruction that Unity uses.
- It shows errors, layout and the picture. It says nothing about speed on a phone, as everything is drawn by the processor.

### The version for the Mac
The build target *Avaris Mac* (`avaris-mac`, platform `standaloneosxuniversal`, a macOS machine, same pre-export method, auto-build off) makes a zipped app
for processors by Apple and Intel. The first build, on 2026-12-27, took 7 minutes. **Actions → Mac** opens such a build on a real Mac and keeps pictures;
`Tools/Mac/play.sh` lists its steps. The step `gate 1-1` in both scripts begins in front of the lit gate, with every puzzle solved.
**Actions → Release for the Mac** adds the Mac build to a release that exists already. The app is not notarised by Apple, so macOS asks before it opens it the first time.

**Initial values of static fields.** On a phone they are set before a class is first used in any way, in the editor and in the desktop tests only when a value is read. Two classes whose initial values need each other therefore work everywhere except on a phone. `StartupOrderTests` looks for this in the rules.

## Releasing an update
The game reads one small public file and compares its version with its own. It never downloads or installs anything by itself:
**Get it** opens the store or download page.

1. Raise `Catalog.Version` and `bundleVersion` in `ProjectSettings.asset` together (a test compares them). The Android version code follows by itself.
2. Build with the **same signing key as before**. Android refuses an update that is signed with another key, and the only way
   around that is to uninstall, which deletes the saves. The key is the credential *Auto Generated Debug Keystore* of the Unity project: **never delete it**.
   Google Play does not accept a debug key, so a version for the store needs its own.
3. Publish the build, then change `latest.json`, in this order, so that nobody is sent to a page that has nothing yet.

To publish a build on the releases page, write `Releases/VERSION.md` and start **Actions → Release** with the share id of the build, the version
and the commit it was made from. It checks the version inside the app and attaches the APK. It also stops when the key differs from that of the release before.

`latest.json` stands at the top of this repository. The game reads it from the `main` branch, at `UpdateNotice.Address` in `Core/Updates.cs`,
**which works only while the repository is public**. A change to it on `main` reaches every installed game, so change it last. An entry
for a platform is left out until there is something to download.
```json
{ "version": "0.3.0", "notes": "Two new levels.", "android": "https://github.com/shankumar7/avaris/releases/latest" }
```
Only `https` addresses of known store and project pages are opened; `UpdateNotice.IsTrusted` lists them.

## Controls while developing
Tap or click to touch and take, twice to walk (Settings → Controls has other ways) · drag to look, or to turn a mechanism · **WASD** or the on-screen stick (Settings) to walk freely · **Esc** to pause.

## Adding a level
1. Write its rules, positions, hints and waypoints in `Core`, next to `GateOfAwakening`. A puzzle has two written hints and `Next`, which gives an `Advice`: the next move from the current state. Say in `AdviceTests.Play` how the puzzle is played, and the tests try whether `Next` always leads to the end.
2. Add its items and stories to `Catalog`, and say in `Discoveries` where each of them is. The gate stays shut until all are found, so each must be reachable at any time, also after the last puzzle (`PuzzleDefinition.StaysOpen` if the way depends on one).
3. Add tests: solvable, not solvable by accident, and correct after `Capture`/`Restore`.
4. Build its scene on `LevelScene`: create mechanisms, `Bind` them, add doors with `AddDoor`, describe what each solution
   shows in `Consequence`. `LevelParts` has frames, drums, rings, tablets, niches and artifacts ready to use.
5. Add it to `LevelRules.All`, `LevelScene.Create` and the `Track` enum, and mark it playable in `Catalog`.

## Saves
Three slots in `Application.persistentDataPath/saves`, as versioned JSON with a checksum. Each write goes to a temporary
file first, and the last good file is kept as `.bak`. A damaged save falls back to it. Preferences are separate (`PlayerPrefs`).

## Secrets
Signing keys, passwords and Unity licence files never belong in the repository. `.gitignore` excludes the usual names.
