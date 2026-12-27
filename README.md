# AVARIS: The Forgotten Civilization

A first-person 3D puzzle adventure for Android and iOS. Playable offline, no ads, no purchases.
Built with **Unity 6.3 LTS (6000.3.31f1)**, C# and the Universal Render Pipeline.

> **Early development.** See [TASKS.md](TASKS.md) for what works, what has been tested, and what has not.

Playable in code: all six levels of Chapter 1 and the first four of Chapter 2, with music, separate volumes, notes, pictures of
clues, hints, an on-screen stick and an optional look for new versions.

## Build in the cloud, without installing Unity
Unity Build Automation makes the Android app on Unity's machines. The steps are in
[DEVELOPMENT.md](DEVELOPMENT.md#cloud-builds). Finished versions are on the
[releases page](https://github.com/shankumar7/avaris/releases).

## Open the project on a computer
1. Install Unity Hub, sign in, and install editor **6000.3.31f1** with *Android Build Support* (and *iOS* on a Mac).
2. Hub → Add → Add project from disk → this folder.
3. In the editor: menu **Avaris → Set Up Project**, once. Then open `Assets/Avaris/Main.unity` and press Play.

## Run the rule tests without Unity
```
dotnet test Tools/CoreTests
```
The same tests also appear in Unity under *Window → General → Test Runner*.

## Documents
[Design](GAME_DESIGN.md) · [Development](DEVELOPMENT.md) · [Tasks](TASKS.md) · [Known issues](BUGS.md) ·
[Changelog](CHANGELOG.md) · [Asset licences](ASSET_LICENSES.md)
