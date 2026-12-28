using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avaris.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Option = Avaris.Hud.Option;

namespace Avaris
{
    /// <summary>
    /// Starts the game and moves between the menu and the level. The only component in Main.unity. The screens of the
    /// main menu are in Menus.cs.
    /// </summary>
    public sealed partial class Game : MonoBehaviour
    {
        SaveStore store;
        PictureStore pictures;
        Hud hud;
        Journey journey;
        LevelScene level;
        Music music;
        Pace pace;
        GameObject backdrop;
        /// <summary>The screen is dark and the place is being changed. Nothing else may start meanwhile.</summary>
        bool changing;
        /// <summary>Why a level could not be opened, until the menu has said so.</summary>
        string trouble;
        Texture2D shownPicture;

        void Start()
        {
            Preferences.Apply();
#if UNITY_STANDALONE || UNITY_EDITOR
            if (Film.Wanted)
            {
                gameObject.AddComponent<Film>();
                enabled = false;
                return;
            }
#endif
            store = new SaveStore(Path.Combine(Application.persistentDataPath, "saves"));
            pictures = new PictureStore(Path.Combine(Application.persistentDataPath, "pictures"));
            hud = Hud.Create(transform);
            music = gameObject.AddComponent<Music>();
            pace = gameObject.AddComponent<Pace>();
            hud.BackPressed += () => level?.Player.Unfocus();
            hud.PausePressed += Pause;
            hud.HintPressed += () => WhilePlaying(() =>
            {
                if (hud.ClueOpen) CloseClue();
                else OpenClue(level.PuzzleForHint());
            });
            hud.NotesPressed += () => WhilePlaying(() => ShowNotes(Resume));
            hud.PicturePressed += () => WhilePlaying(TakePicture);
            StartCoroutine(OpenMenu());
        }

        void Update()
        {
            if (level != null && level.Player != null) level.Player.Stick = hud.Stick;
            pace.Playing = level != null && !changing && !hud.PanelOpen;
            if (clueFor != null && clueFor.Solved || findingFor != null && (journey == null || journey.Missing(findingFor.Level).All(d => d.Id != findingFor.Id))) CloseClue();
            KeepClueTrue();
            if (backWanted) GoBack();
            backWanted = false;
        }

        /// <summary>
        /// Escape is also the Android back button. An action hears it from every device, also from one that Android names only
        /// with its first key, whose first press asking <c>Keyboard.current</c> each frame would miss.
        /// </summary>
        InputAction back;
        bool backWanted;

        void OnEnable()
        {
            back = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");
            back.performed += _ => backWanted = true;
            back.Enable();
        }

        void OnDisable() => back.Dispose();

        void GoBack()
        {
            if (changing) return;
            if (hud.PanelOpen) hud.GoBack();
            else if (level == null) return;
            else if (hud.ClueOpen && level.Player.State != PlayerRig.Mode.Cinematic) CloseClue();
            else if (level.Player.State == PlayerRig.Mode.Focused) level.Player.Unfocus();
            else if (level.Player.State == PlayerRig.Mode.Cinematic) level.Player.Skip();
            else Pause();
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            Preferences.Store();
            // Coming back should not mean finding the level running.
            if (level != null && !changing && level.Player.State != PlayerRig.Mode.Cinematic) Pause();
        }

        // --- Level

        /// <summary>Everything a level built from code has to be let go of by hand, or each level would stay in memory.</summary>
        IEnumerator Clear()
        {
            if (level != null)
            {
                level.Retire();
                Destroy(level.gameObject);
            }
            level = null;
            if (backdrop != null) Destroy(backdrop);
            backdrop = null;
            hud.ClearCaption();
            hud.HideNext();
            CloseClue();
            Time.timeScale = 1f;
            yield return null;
            yield return Resources.UnloadUnusedAssets();
        }

        IEnumerator EnterLevel(Journey chosen)
        {
            if (changing) yield break;
            changing = true;
            if (level != null) level.Retire();
            yield return hud.Fade(0f, 1f, 0.8f);
            hud.Close();
            yield return Clear();
            journey = chosen;
            void RefreshInventory(string _) => hud.ShowInventory(journey.Data.Inventory);
            journey.ItemGained += RefreshInventory;
            journey.ItemUsed += RefreshInventory;
            journey.AchievementUnlocked += id => hud.Caption($"Achievement: {Catalog.Achievements.First(a => a.Id == id).Title}");
            try
            {
                level = LevelScene.Create(Catalog.Playable.Contains(journey.Data.Level) ? journey.Data.Level : GateOfAwakening.LevelId);
                level.Begin(journey, hud);
                level.Player.FocusChanged += RefreshControls;
                level.Completed += OnCompleted;
                level.ComesNext += SayWhatComesNext;
                level.GateRefused += SayWhatIsMissing;
                level.GateChanged += SayHowTheGateIs;
                music.Play(level.Music);
                Screen.sleepTimeout = Preferences.KeepAwake ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
                RefreshControls();
                RefreshInventory(null);
            }
            catch (Exception e)
            {
                // The screen is dark now. Without this it would stay so for good.
                Debug.LogException(e);
                trouble = $"{Catalog.LevelTitle(journey.Data.Level)} could not be opened. Your journey is stored and has not been changed.\n\n{e.GetType().Name}: {e.Message}";
            }
            changing = false;
            if (trouble != null)
            {
                yield return Clear();
                yield return OpenMenu();
                yield break;
            }
            yield return hud.Fade(1f, 0f, 1f);
        }

        void RefreshControls()
        {
            var state = level.Player.State;
            hud.ShowPlayControls(state != PlayerRig.Mode.Cinematic, state == PlayerRig.Mode.Focused);
        }

        /// <summary>For the corner buttons: does nothing while a panel is open or the place is changing.</summary>
        void WhilePlaying(Action action)
        {
            if (level != null && !changing && !hud.PanelOpen) action();
        }

        void Hold()
        {
            level.Interaction.Active = false;
            Time.timeScale = 0f;
        }

        void Resume()
        {
            Forget();
            hud.Close();
            Time.timeScale = 1f;
            if (level != null) level.Interaction.Active = true;
        }

        void Pause() => WhilePlaying(() =>
        {
            level.StoreState();
            Hold();
            ShowPause();
        });

        void ShowPause()
        {
            Forget();
            var (found, total) = journey.Discoveries(level.Id);
            hud.Open("Paused", $"{Catalog.LevelTitle(level.Id)}\n{Duration(journey.Level(level.Id).Seconds)}   ·   {found} of {total} discoveries",
                Option.Back("Resume", Resume),
                new Option("Notes and pictures", () => ShowNotes(ShowPause)),
                new Option("Settings", () => ShowSettings(ShowPause)),
                new Option("Restart level", () => hud.Open("Restart this level?", "Every mechanism returns to its first position. What you have read and found stays in your collection.",
                    new Option("Restart", () =>
                    {
                        level.Retire();
                        journey.RestartLevel(level.Id);
                        journey.Save();
                        StartCoroutine(EnterLevel(new Journey(store, journey.Slot, journey.Data)));
                    }), Option.Back("Keep going", ShowPause))),
                new Option("Main menu", () => StartCoroutine(OpenMenu())));
        }

        // --- Notes and pictures

        /// <summary>What has been read in this level, so that clues need not be remembered or walked back to.</summary>
        void ShowNotes(Action back)
        {
            Forget();
            Hold();
            var read = Catalog.Stories.Where(s => s.Level == level.Id && journey.Knows(s.Id)).Select(s => $"<b>{s.Title}</b>\n{s.Text}").ToList();
            var taken = pictures.List(journey.Slot, level.Id).Count;
            var missing = journey.Missing(level.Id).Count;
            hud.Open("Notes", read.Count == 0 ? "Nothing yet. What you read here is kept for you." : string.Join("\n\n", read),
                new Option(missing == 0 ? "Still to find\tnothing" : $"Still to find\t{missing}", missing == 0 ? (Action)null : () =>
                {
                    Resume();
                    OpenFinding();
                }),
                new Option(taken == 0 ? "Pictures\tnone taken here" : $"Pictures\t{taken}", taken == 0 ? (Action)null : () => ShowPicture(taken - 1, back)),
                Option.Back("Close", back));
        }

        void TakePicture()
        {
            if (pictures.List(journey.Slot, level.Id).Count >= PictureStore.PerLevel)
            {
                hud.Caption($"You carry {PictureStore.PerLevel} pictures of this place. Remove one under Notes to take another.");
                return;
            }
            var file = Photographer.Take(level.Player.Camera);
            if (file == null || !pictures.Add(journey.Slot, level.Id, file))
            {
                hud.Caption("The picture could not be kept on this device.");
                return;
            }
            hud.Flash();
            hud.Caption("Picture taken. You will find it under Notes.", 2.5f);
        }

        void ShowPicture(int index, Action back)
        {
            Forget();
            var files = pictures.List(journey.Slot, level.Id);
            if (files.Count == 0)
            {
                ShowNotes(back);
                return;
            }
            index = (index + files.Count) % files.Count;
            shownPicture = Photographer.Read(pictures.Read(files[index]));
            var options = new List<Option>();
            if (files.Count > 1)
            {
                options.Add(new Option("Next", () => ShowPicture(index + 1, back)));
                options.Add(new Option("Previous", () => ShowPicture(index - 1, back)));
            }
            options.Add(new Option("Remove", () =>
            {
                pictures.Remove(files[index]);
                ShowPicture(index, back);
            }));
            options.Add(Option.Back("Back to notes", () => ShowNotes(back)));
            hud.Open(shownPicture, "Pictures", $"{index + 1} of {files.Count}" + (shownPicture == null ? "\nThis picture cannot be read." : ""), options.ToArray());
        }

        /// <summary>Lets go of the picture on show.</summary>
        void Forget()
        {
            if (shownPicture != null) Destroy(shownPicture);
            shownPicture = null;
        }

        // --- Clues

        /// <summary>The puzzle that the clue on the screen is about.</summary>
        Puzzle clueFor;
        /// <summary>How far that clue goes, and the state of the puzzle that it was made for.</summary>
        int clueStage, clueVersion;
        float clueWait;

        /// <summary>Opens where the reader left off, at first with the first of three.</summary>
        void OpenClue(Puzzle puzzle)
        {
            hud.HideNext();
            if (puzzle == null)
            {
                OpenFinding();
                return;
            }
            ShowClue(puzzle, journey.Data.Hints.TryGetValue(puzzle.Id, out var read) ? read : 1);
        }

        void ShowClue(Puzzle puzzle, int stage)
        {
            stage = Mathf.Clamp(stage, 1, Puzzle.Clues);
            clueFor = puzzle;
            clueStage = stage;
            clueWait = 0f;
            clueVersion = puzzle.Version;
            findingFor = null;
            journey.ReadHint(level.Id, puzzle.Id, stage);
            var options = new List<Option>();
            if (stage > 1) options.Add(new Option("Earlier", () => ShowClue(puzzle, stage - 1)));
            // The last one gives everything away, so it is not called just "next".
            if (stage < Puzzle.Clues) options.Add(new Option(stage == Puzzle.Clues - 1 ? "Show me" : "Next", () => ShowClue(puzzle, stage + 1)));
            options.Add(Option.Back("Close", CloseClue));
            hud.ShowClue($"{stage} of {Puzzle.Clues}   {puzzle.Definition.Title}", puzzle.Clue(stage), options.ToArray());
        }

        /// <summary>The last clue names the next move. As soon as something was moved, that is another one.</summary>
        void KeepClueTrue()
        {
            if (clueFor == null || clueFor.Solved || clueStage < Puzzle.Clues || !hud.ClueOpen) return;
            if (clueVersion != clueFor.Version)
            {
                clueVersion = clueFor.Version;
                clueWait = 0.25f; // Something that is being dragged passes many states.
            }
            else if (clueWait > 0f && (clueWait -= Time.unscaledDeltaTime) <= 0f) hud.ChangeClue(clueFor.Clue(clueStage));
        }

        void CloseClue()
        {
            clueFor = null;
            findingFor = null;
            hud.HideClue();
        }

        /// <summary>The beginning of the first clue. Reading it counts as no help: most of the time it only says what can be touched.</summary>
        void SayWhatComesNext(Puzzle puzzle)
        {
            if (!Preferences.NextClue || changing || hud.ClueOpen) return;
            var clue = puzzle.Definition.Hints[0];
            var end = clue.IndexOf(". ", StringComparison.Ordinal);
            hud.ShowNext(puzzle.Definition.Title, end < 0 ? clue : clue.Substring(0, end + 1), 14f, () => WhilePlaying(() => OpenClue(puzzle.Solved ? level.PuzzleForHint() : puzzle)));
        }

        // --- What has not been found yet

        /// <summary>The discovery that the clue on the screen is about, and how far each has been read since the level was entered.</summary>
        Discovery findingFor;
        readonly Dictionary<string, int> findings = new Dictionary<string, int>();

        static string Things(int count) => count == 1 ? "1 thing" : $"{count} things";

        void OpenFinding()
        {
            hud.HideNext();
            var next = level.NextMissing();
            if (next == null) hud.Caption("Everything here is found. Walk into the light.");
            else ShowFinding(next, findings.TryGetValue(next.Id, out var read) ? read : 1);
        }

        void ShowFinding(Discovery discovery, int stage)
        {
            var clues = discovery.Clues(level.IsOpened(discovery));
            clueFor = null;
            findingFor = discovery;
            findings[discovery.Id] = stage;
            var options = new List<Option>();
            if (stage > 1) options.Add(new Option("Earlier", () => ShowFinding(discovery, stage - 1)));
            if (stage < clues.Length) options.Add(new Option(stage == clues.Length - 1 ? "Show me" : "Next", () => ShowFinding(discovery, stage + 1)));
            else
            {
                level.PointAt(discovery);
                options.Add(new Option("Go there", () =>
                {
                    if (level.WalkTo(discovery)) CloseClue();
                }));
            }
            options.Add(Option.Back("Close", CloseClue));
            hud.ShowClue($"{stage} of {clues.Length}   To find: {journey.Missing(level.Id).Count}", clues[stage - 1], options.ToArray());
        }

        /// <summary>The ring does not let anyone through yet: says why, and what to look for.</summary>
        void SayWhatIsMissing() => WhilePlaying(() =>
        {
            hud.Caption($"The gate opens when everything here is found. {Things(journey.Missing(level.Id).Count)} still missing.", 5f);
            OpenFinding();
        });

        void SayHowTheGateIs()
        {
            if (changing) return;
            var missing = journey.Missing(level.Id).Count;
            if (missing == 0) hud.ShowNext("The gate is open", "Everything here is found. Walk into the light.", 20f, () => WhilePlaying(level.WalkToGate));
            else if (!hud.ClueOpen) hud.ShowNext($"{Things(missing)} to find", "The gate opens when everything here is found. Tap here for a clue.", 14f, () => WhilePlaying(OpenFinding));
        }

        // --- The end of a level

        void OnCompleted()
        {
            var id = level.Id;
            var farewell = level.Rules.Farewell;
            var before = journey.Data.Completed.TryGetValue(id, out var last) ? last.Quickest : 0;
            var result = journey.CompleteLevel(id);
            var stored = journey.Save();
            hud.ShowPlayControls(false, false);
            var (found, total) = journey.Discoveries(id);
            var next = Catalog.NextLevel(id);
            var target = journey.Data.Level;
            var options = new List<Option>();
            var more = "";
            if (target != id && journey.CanEnter(target))
                options.Add(new Option($"Go on\t{Catalog.LevelTitle(target)}", () => StartCoroutine(EnterLevel(new Journey(store, journey.Slot, journey.Data)))));
            else if (next != null && !journey.CanEnter(next)) more += $"\n\n{Catalog.LevelTitle(next)} has not been uncovered yet.";
            if (!stored) more += "\n\nThis could not be stored. Is this device full?";
            options.Add(new Option("Main menu", () => StartCoroutine(OpenMenu())));
            var best = before > 0 ? result.Seconds < before ? "   your quickest" : $"   quickest {Duration(before)}" : "";
            hud.Open("The way is open", $"Time   {Duration(result.Seconds)}{best}\nHints   {result.Hints}\nDiscovered   {found} of {total}\n\n{farewell}{more}", options.ToArray());
        }
    }
}
