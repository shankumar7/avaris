# AVARIS: The Forgotten Civilization

A first-person 3D puzzle adventure for Android and iOS. Offline, no ads, no purchases.
Built with **Unity 6.3 LTS (6000.3.31f1)**, C# and the Universal Render Pipeline.

> **Early development.** See [TASKS.md](TASKS.md) for what works, what has been tested, and what has not.

## Open the project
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
