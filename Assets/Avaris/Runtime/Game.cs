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
    /// <summary>Starts the game and moves between the menu and the level. The only component in Main.unity.</summary>
    public sealed class Game : MonoBehaviour
    {
        SaveStore store;
        Hud hud;
        Journey journey;
        GateLevel level;
        GameObject backdrop;

        void Start()
        {
            Preferences.Apply();
            store = new SaveStore(Path.Combine(Application.persistentDataPath, "saves"));
            hud = Hud.Create(transform);
            hud.BackPressed += () => level?.Player.Unfocus();
            hud.PausePressed += Pause;
            hud.HintPressed += () => ShowHint(0);
            StartCoroutine(OpenMenu());
        }

        void Update()
        {
            // Escape is also the Android back button.
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame || level == null) return;
            if (hud.PanelOpen) Resume();
            else if (level.Player.State == PlayerRig.Mode.Focused) level.Player.Unfocus();
            else if (level.Player.State == PlayerRig.Mode.Cinematic) level.Player.Skip();
            else Pause();
        }

        // --- Menu

        IEnumerator OpenMenu()
        {
            yield return hud.Fade(1f, 1f, 0.05f);
            Time.timeScale = 1f;
            if (level != null) Destroy(level.gameObject);
            level = null;
            journey = null;
            if (backdrop != null) Destroy(backdrop);
            yield return null;
            backdrop = new GameObject("Menu backdrop");
            GateScenery.Build(backdrop.transform);
            backdrop.AddComponent<MenuCamera>();
            hud.ShowPlayControls(false, false);
            MainMenu();
            yield return hud.Fade(1f, 0f, 1.2f);
        }

        void MainMenu()
        {
            var latest = store.Latest();
            var options = new List<Option>();
            if (latest >= 0) options.Add(new Option("Continue", () => Load(latest)));
            options.Add(new Option("New journey", ChooseSlot));
            options.Add(new Option("Chapters", ShowChapters));
            options.Add(new Option("Collection", ShowCollection));
            options.Add(new Option("Settings", () => ShowSettings(MainMenu)));
            options.Add(new Option("Credits", () => hud.Open("Credits",
                "Made with Unity.\n\nTypefaces: Marcellus by Brian J. Bonislawsky, Jost by The Jost Project Authors. Both under the SIL Open Font License.\n\nStory, signs, architecture and sound are original to Avaris.",
                new Option("Back", MainMenu))));
            if (!Application.isMobilePlatform) options.Add(new Option("Quit", Application.Quit));
            hud.Open(Catalog.Title, Catalog.Subtitle, options.ToArray());
        }

        void ChooseSlot()
        {
            var options = new List<Option>();
            for (var i = 0; i < SaveStore.Slots; i++)
            {
                var slot = i;
                var status = store.Read(slot, out var data);
                var used = status != LoadStatus.Empty;
                options.Add(new Option($"Slot {slot + 1}   {Describe(status, data)}", () =>
                {
                    if (used)
                        hud.Open("Replace this journey?", $"Slot {slot + 1} will be erased. This cannot be undone.",
                            new Option("Erase and begin", () => BeginNew(slot)), new Option("Keep it", ChooseSlot));
                    else BeginNew(slot);
                }));
            }
            options.Add(new Option("Back", MainMenu));
            hud.Open("New journey", null, options.ToArray());
        }

        static string Describe(LoadStatus status, SaveData data)
        {
            switch (status)
            {
                case LoadStatus.Empty: return "empty";
                case LoadStatus.Damaged: return "cannot be read";
                case LoadStatus.FromNewerVersion: return "from a newer version";
                default: return $"{Catalog.LevelTitle(data.Level)}, {Duration(data.Playtime)}";
            }
        }

        static string Duration(double seconds)
        {
            var time = TimeSpan.FromSeconds(seconds);
            return time.TotalHours >= 1 ? $"{(int)time.TotalHours} h {time.Minutes} min" : $"{time.Minutes} min {time.Seconds} s";
        }

        void BeginNew(int slot)
        {
            store.Erase(slot);
            var fresh = new Journey(store, slot);
            fresh.Save();
            StartCoroutine(EnterLevel(fresh));
        }

        void Load(int slot)
        {
            var status = store.Read(slot, out var data);
            if (status != LoadStatus.Ok && status != LoadStatus.Recovered)
            {
                hud.Open("This journey cannot be opened", $"Slot {slot + 1}: {Describe(status, data)}. The file has not been changed.", new Option("Back", MainMenu));
                return;
            }
            StartCoroutine(EnterLevel(new Journey(store, slot, data)));
            if (status == LoadStatus.Recovered) hud.Caption("The last save was damaged, so the one before it was restored.", 6f);
        }

        void ShowChapters()
        {
            var data = LatestData();
            var known = new Journey(store, 0, data);
            hud.Open("Chapters", null, Catalog.Chapters.Select((chapter, index) =>
                    new Option($"{chapter.Title}   {known.ChapterCompletion(index):P0}", () => ShowLevels(index)))
                .Append(new Option("Back", MainMenu)).ToArray());
        }

        void ShowLevels(int chapter)
        {
            var latest = store.Latest();
            var data = LatestData();
            var known = new Journey(store, 0, data);
            hud.Open(Catalog.Chapters[chapter].Title, null, Catalog.Chapters[chapter].Levels.Select((title, index) =>
            {
                var id = Catalog.LevelId(chapter, index);
                if (!Catalog.Playable.Contains(id)) return new Option($"{index + 1}   {title}   not yet uncovered");
                return new Option($"{index + 1}   {title}   {known.Completion(id):P0}", latest >= 0 ? () => Load(latest) : (Action)ChooseSlot);
            }).Append(new Option("Back", ShowChapters)).ToArray());
        }

        SaveData LatestData()
        {
            var latest = store.Latest();
            if (latest < 0) return new SaveData();
            store.Read(latest, out var data);
            return data;
        }

        void ShowCollection()
        {
            var data = LatestData();
            string Line(bool found, string title, string text) => found ? $"<b>{title}</b>  {text.Replace('\n', ' ')}" : "—";
            string Page(IEnumerable<string> lines) => string.Join("\n\n", lines);
            var pages = new (string title, string body)[]
            {
                ("Artifacts", Page(Catalog.Items.Select(i => Line(data.Artifacts.Contains(i.Id), i.Title, i.Text)))),
                ("Story", Page(Catalog.Stories.Select(s => Line(data.Stories.Contains(s.Id), s.Title, s.Text)))),
                ("Achievements", Page(Catalog.Achievements.Select(a => $"{(data.Achievements.Contains(a.Id) ? "<b>" + a.Title + "</b>" : a.Title)}  {a.Text}"))),
            };
            void Show(int page) => hud.Open(pages[page].title, pages[page].body,
                new Option(pages[(page + 1) % 3].title, () => Show((page + 1) % 3)), new Option("Back", MainMenu));
            Show(0);
        }

        void ShowSettings(Action back)
        {
            string OnOff(bool value) => value ? "on" : "off";
            float Next(float value, params float[] steps) => steps[(Array.FindIndex(steps, s => Mathf.Approximately(s, value)) + 1) % steps.Length];
            Option Row(string label, Action change) => new Option(label, () =>
            {
                change();
                ShowSettings(back);
            });
            hud.Open("Settings", null,
                Row($"Volume   {Preferences.Volume:P0}", () => Preferences.Volume = Next(Preferences.Volume, 0f, 0.3f, 0.6f, 0.9f)),
                Row($"Graphics   {new[] { "low, 30 fps", "medium", "high" }[Mathf.Clamp(Preferences.Quality, 0, 2)]}", () => Preferences.Quality = (Preferences.Quality + 1) % 3),
                Row($"Look speed   {Preferences.Sensitivity:0.0#}", () => Preferences.Sensitivity = Next(Preferences.Sensitivity, 0.5f, 0.75f, 1f, 1.4f, 1.8f)),
                Row($"Invert up and down   {OnOff(Preferences.InvertY)}", () => Preferences.InvertY = !Preferences.InvertY),
                Row($"Text size   {Preferences.TextScale:P0}", () => Preferences.TextScale = Next(Preferences.TextScale, 1f, 1.15f, 1.3f)),
                Row($"Reduced motion   {OnOff(Preferences.ReducedMotion)}", () => Preferences.ReducedMotion = !Preferences.ReducedMotion),
                Row($"Sound captions   {OnOff(Preferences.Captions)}", () => Preferences.Captions = !Preferences.Captions),
                new Option("Back", back));
        }

        // --- Level

        IEnumerator EnterLevel(Journey chosen)
        {
            yield return hud.Fade(0f, 1f, 0.8f);
            hud.Close();
            if (backdrop != null) Destroy(backdrop);
            if (level != null) Destroy(level.gameObject);
            Time.timeScale = 1f;
            yield return null;
            journey = chosen;
            void RefreshInventory(string _) => hud.ShowInventory(journey.Data.Inventory);
            journey.ItemGained += RefreshInventory;
            journey.ItemUsed += RefreshInventory;
            journey.AchievementUnlocked += id => hud.Caption($"Achievement: {Catalog.Achievements.First(a => a.Id == id).Title}");
            level = new GameObject("Level 1-1").AddComponent<GateLevel>();
            level.Begin(journey, hud);
            level.Player.FocusChanged += RefreshControls;
            level.Completed += OnCompleted;
            RefreshControls();
            RefreshInventory(null);
            yield return hud.Fade(1f, 0f, 1f);
        }

        void RefreshControls()
        {
            var state = level.Player.State;
            hud.ShowPlayControls(state != PlayerRig.Mode.Cinematic, state == PlayerRig.Mode.Focused);
        }

        void Pause()
        {
            if (level == null || hud.PanelOpen) return;
            level.StoreState();
            level.Interaction.Active = false;
            Time.timeScale = 0f;
            hud.Open("Paused", Catalog.LevelTitle(GateOfAwakening.LevelId),
                new Option("Resume", Resume),
                new Option("Settings", () => ShowSettings(PauseAgain)),
                new Option("Restart level", () => hud.Open("Restart this level?", "Every mechanism returns to its first position. What you have read and found stays in your collection.",
                    new Option("Restart", () =>
                    {
                        journey.RestartLevel(GateOfAwakening.LevelId);
                        journey.Save();
                        StartCoroutine(EnterLevel(new Journey(store, journey.Slot, journey.Data)));
                    }), new Option("Back", PauseAgain))),
                new Option("Main menu", () => StartCoroutine(OpenMenu())));
        }

        void PauseAgain()
        {
            hud.Close();
            Pause();
        }

        void Resume()
        {
            hud.Close();
            Time.timeScale = 1f;
            if (level != null) level.Interaction.Active = true;
        }

        void ShowHint(int stage)
        {
            if (level == null) return;
            level.Interaction.Active = false;
            Time.timeScale = 0f;
            // Close to an unsolved optional puzzle, the hint is about that one.
            var stones = level.Puzzles[GateOfAwakening.Stones];
            var nearStones = !stones.Solved && Vector3.Distance(level.Player.transform.position, level.Graph["stones"].Position.ToUnity()) < 4f;
            var puzzle = nearStones ? stones : level.Puzzles.Current;
            if (puzzle == null)
            {
                hud.Open("The way is open", "Nothing here is left to solve. Walk through the gate.", new Option("Close", Resume));
                return;
            }
            var read = journey.Data.Hints.TryGetValue(puzzle.Id, out var highest) ? highest : 0;
            stage = Mathf.Clamp(Mathf.Max(stage, read), 0, 3);
            if (stage > 0) journey.ReadHint(GateOfAwakening.LevelId, puzzle.Id, stage);
            var text = stage == 0
                ? "There are three hints for this, from a nudge to the full answer. They are free."
                : string.Join("\n\n", puzzle.Definition.Hints.Take(stage));
            var labels = new[] { "Show a nudge", "Explain the mechanism", "Show the solution" };
            var options = new List<Option>();
            if (stage < 3) options.Add(new Option(labels[stage], () => ShowHint(stage + 1)));
            options.Add(new Option("Close", Resume));
            hud.Open(puzzle.Definition.Title, text, options.ToArray());
        }

        void OnCompleted()
        {
            var result = journey.CompleteLevel(GateOfAwakening.LevelId);
            hud.ShowPlayControls(false, false);
            hud.Open("The gate is open", $"Time   {Duration(result.Seconds)}\nHints   {result.Hints}\nDiscovered   {journey.Completion(GateOfAwakening.LevelId):P0}\n\n"
                + "Beyond it lies the Weighing Hall, which has not been uncovered yet.",
                new Option("Main menu", () => StartCoroutine(OpenMenu())));
        }
    }

    /// <summary>Drifts slowly around the temple behind the main menu.</summary>
    public sealed class MenuCamera : MonoBehaviour
    {
        Transform view;

        void Awake()
        {
            var eyes = new GameObject("Menu camera") { tag = "MainCamera" }.AddComponent<Camera>();
            eyes.transform.SetParent(transform, false);
            eyes.farClipPlane = 900f;
            eyes.fieldOfView = 48f;
            eyes.gameObject.AddComponent<AudioListener>();
            Sounds.StartWind(eyes.gameObject);
            view = eyes.transform;
        }

        void Update()
        {
            var time = Preferences.ReducedMotion ? 0f : Time.time;
            var angle = (-24f + Mathf.Sin(time * 0.035f) * 16f) * Mathf.Deg2Rad;
            view.position = new Vector3(Mathf.Sin(angle) * 44f, 5.5f + Mathf.Sin(time * 0.05f), 10f - Mathf.Cos(angle) * 44f);
            view.LookAt(new Vector3(-7f, 6f, 12f)); // Leaves room for the panel on the left.
        }
    }
}
