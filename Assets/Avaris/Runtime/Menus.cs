using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Avaris.Core;
using UnityEngine;
using Option = Avaris.Hud.Option;

namespace Avaris
{
    /// <summary>The main menu and its screens.</summary>
    public sealed partial class Game
    {
        UpdateNotice update;
        /// <summary>The lookup someone is watching. An answer to any other is kept quietly.</summary>
        object watched;

        IEnumerator OpenMenu()
        {
            if (changing) yield break;
            changing = true;
            yield return hud.Fade(level == null ? 1f : 0f, 1f, level == null ? 0.05f : 0.5f);
            Forget();
            hud.Close();
            yield return Clear();
            journey = null;
            backdrop = new GameObject("Menu backdrop");
            GateScenery.Build(backdrop.transform);
            backdrop.AddComponent<MenuCamera>();
            hud.ShowPlayControls(false, false);
            music.Play(Track.Gate);
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            Preferences.Store();
            if (trouble == null) MainMenu();
            else Show("This place did not open", trouble, Option.Back("Main menu", MainMenu));
            trouble = null;
            changing = false;
            if (UpdateCheck.IsDue) StartCoroutine(UpdateCheck.Ask(OnUpdateAnswer));
            yield return hud.Fade(1f, 0f, 1.2f);
        }

        bool atMainMenu;

        void MainMenu()
        {
            var latest = store.Latest();
            var options = new List<Option>();
            if (latest >= 0) options.Add(new Option($"Continue\t{Catalog.LevelTitle(new Journey(store, latest, LatestData()).Resume())}", () => Load(latest)));
            options.Add(new Option(Untouched ? "New journey" : "Journeys", Begin));
            options.Add(new Option("Chapters", ShowChapters));
            options.Add(new Option("Collection", ShowCollection));
            options.Add(new Option("Settings", () => ShowSettings(MainMenu)));
            options.Add(new Option("Credits", () => Show("Credits",
                "Made with Unity.\n\nTypefaces: Marcellus by Brian J. Bonislawsky, Jost by The Jost Project Authors. Both under the SIL Open Font License.\n\nStory, signs, architecture and sound are original to Avaris."
                + $"\n\nVersion {Catalog.Version}", Option.Back("Back", MainMenu))));
            if (update != null && !UpdateCheck.IsSkipped(update)) options.Insert(0, new Option($"Version {update.Version} is here", () => ShowUpdate(MainMenu)));
            if (Application.platform != RuntimePlatform.IPhonePlayer) options.Add(Option.Back("Quit", () => Show("Leave Avaris?", null, new Option("Leave", Application.Quit), Option.Back("Stay", MainMenu))));
            Show(Catalog.Title, Catalog.Subtitle, options.ToArray());
            atMainMenu = true;
        }

        void Show(string title, string body, params Option[] options)
        {
            atMainMenu = false;
            hud.Open(title, body, options);
        }

        // --- Starting

        /// <summary>Nothing is stored on this device, not even something that cannot be read.</summary>
        bool Untouched => Enumerable.Range(0, SaveStore.Slots).All(slot => store.Read(slot, out _) == LoadStatus.Empty);

        /// <summary>The first journey begins at once. Later there is something to choose.</summary>
        void Begin()
        {
            if (Untouched) BeginNew(0);
            else ShowJourneys();
        }

        void ShowJourneys()
        {
            var options = new List<Option>();
            for (var i = 0; i < SaveStore.Slots; i++)
            {
                var slot = i;
                var status = store.Read(slot, out var data);
                options.Add(status == LoadStatus.Empty
                    ? new Option($"Journey {slot + 1}\tbegin a new one", () => BeginNew(slot))
                    : new Option($"Journey {slot + 1}\t{Describe(status, data)}", () => ShowJourney(slot)));
            }
            options.Add(Option.Back("Back", MainMenu));
            Show("Journeys", "This device keeps three, for example one for each player.", options.ToArray());
        }

        void ShowJourney(int slot)
        {
            var status = store.Read(slot, out var data);
            var options = new List<Option>();
            if (status == LoadStatus.Ok || status == LoadStatus.Recovered) options.Add(new Option("Continue", () => Load(slot)));
            options.Add(new Option("Begin again", () => Show("Begin again?", $"Journey {slot + 1} will be erased, with its pictures. This cannot be undone.",
                new Option("Erase and begin", () => BeginNew(slot)), Option.Back("Keep it", () => ShowJourney(slot)))));
            options.Add(Option.Back("Back", ShowJourneys));
            Show($"Journey {slot + 1}", Describe(status, data), options.ToArray());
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
            pictures.Erase(slot);
            var fresh = new Journey(store, slot);
            fresh.Save();
            StartCoroutine(EnterLevel(fresh));
        }

        /// <param name="id">The level to enter, or null for where the journey goes on.</param>
        void Load(int slot, string id = null)
        {
            var status = store.Read(slot, out var data);
            if (status != LoadStatus.Ok && status != LoadStatus.Recovered)
            {
                Show("This journey cannot be opened", $"Journey {slot + 1}: {Describe(status, data)}. The file has not been changed.", Option.Back("Back", MainMenu));
                return;
            }
            var chosen = new Journey(store, slot, data);
            if (id != null) data.Level = id;
            else chosen.Resume();
            StartCoroutine(Enter(chosen, status == LoadStatus.Recovered));
        }

        IEnumerator Enter(Journey chosen, bool recovered)
        {
            yield return EnterLevel(chosen);
            if (recovered) hud.Caption("The last save was damaged, so the one before it was restored.", 6f);
        }

        void ShowChapters()
        {
            var known = new Journey(store, 0, LatestData());
            Show("Chapters", null, Catalog.Chapters.Select((chapter, index) =>
                    new Option($"{chapter.Title}\t{known.ChapterCompletion(index):P0}", () => ShowLevels(index)))
                .Append(Option.Back("Back", MainMenu)).ToArray());
        }

        void ShowLevels(int chapter)
        {
            var latest = store.Latest();
            var known = new Journey(store, 0, LatestData());
            if (latest >= 0) known.Resume(); // Opens a level that an update has just added.
            Show(Catalog.Chapters[chapter].Title, null, Catalog.Chapters[chapter].Levels.Select((title, index) =>
            {
                var id = Catalog.LevelId(chapter, index);
                if (!Catalog.Playable.Contains(id)) return new Option($"{index + 1}   {title}\tnot yet uncovered");
                if (latest < 0) return new Option($"{index + 1}   {title}", id == GateOfAwakening.LevelId ? Begin : (Action)null);
                if (!known.CanEnter(id)) return new Option($"{index + 1}   {title}\tclosed");
                var (found, total) = known.Discoveries(id);
                var best = known.Data.Completed.TryGetValue(id, out var result) ? $"   {Duration(result.Quickest)}" : "";
                return new Option($"{index + 1}   {title}\t{found}/{total}{best}", () => Load(latest, id));
            }).Append(Option.Back("Back", ShowChapters)).ToArray());
        }

        SaveData LatestData()
        {
            var latest = store.Latest();
            if (latest < 0) return new SaveData();
            store.Read(latest, out var data);
            return data ?? new SaveData();
        }

        // --- Collection

        void ShowCollection()
        {
            var data = LatestData();
            var known = new Journey(store, 0, data);
            string Line(bool found, string title, string text) => found ? $"<b>{title}</b>  {text.Replace('\n', ' ')}" : "—";
            string Page(IEnumerable<string> lines) => string.Join("\n\n", lines);
            var pages = new List<(string title, string body)>
            {
                ("Journey", Statistics(known)),
                ("Artifacts", Page(Catalog.Items.Select(i => Line(data.Artifacts.Contains(i.Id), i.Title, i.Text)))),
                ("Achievements", Page(Catalog.Achievements.Select(a => $"{(data.Achievements.Contains(a.Id) ? "<b>" + a.Title + "</b>" : a.Title)}  {a.Text}"))),
            };
            for (var chapter = 0; chapter < Catalog.Chapters.Length; chapter++)
            {
                var number = $"{chapter + 1}-";
                var stories = Catalog.Stories.Where(s => s.Level.StartsWith(number)).ToList();
                if (stories.Any(s => data.Stories.Contains(s.Id))) pages.Add((Catalog.Chapters[chapter].Title, Page(stories.Select(s => Line(data.Stories.Contains(s.Id), s.Title, s.Text)))));
            }
            void Open(int page) => Show(pages[page].title, pages[page].body, Option.Back("Back", List));
            void List() => Show("Collection", null, pages.Select((page, index) => new Option(page.title, () => Open(index))).Append(Option.Back("Back", MainMenu)).ToArray());
            List();
        }

        static string Statistics(Journey known)
        {
            var data = known.Data;
            var levels = Catalog.Playable.Count;
            var done = data.Completed.Keys.Count(Catalog.Playable.Contains);
            var finished = data.Completed.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => $"{Catalog.LevelTitle(p.Key)}   {Duration(p.Value.Quickest)}, {Hints(p.Value.LeastHelp)}");
            return $"Played   {Duration(data.Playtime)}\nLevels   {done} of {levels}\nWritings   {data.Stories.Count} of {Catalog.Stories.Length}\nArtifacts   {data.Artifacts.Count} of {Catalog.Items.Length}\nAchievements   {data.Achievements.Count} of {Catalog.Achievements.Length}"
                + (done > 0 ? "\n\n<b>Your best</b>\n" + string.Join("\n", finished) : "");
        }

        static string Hints(int count) => count == 0 ? "no hints" : count == 1 ? "1 hint" : $"{count} hints";

        // --- Settings

        void ShowSettings(Action back) => Show("Settings", null,
            new Option("Sound", () => ShowSound(() => ShowSettings(back))),
            new Option("Controls", () => ShowControls(() => ShowSettings(back))),
            new Option("Display and reading", () => ShowDisplay(() => ShowSettings(back))),
            new Option("Updates", () => ShowUpdates(() => ShowSettings(back))),
            Option.Back("Back", () =>
            {
                Preferences.Store();
                back();
            }));

        static string OnOff(bool value) => value ? "on" : "off";
        static float Next(float value, params float[] steps) => steps[(Array.FindIndex(steps, s => Mathf.Approximately(s, value)) + 1) % steps.Length];

        static Option Row(string label, Action change, Action again) => new Option(label, () =>
        {
            change();
            again();
        });

        void ShowSound(Action back) => Show("Sound", null,
            Option.Slider("Everything", Preferences.Volume, value => Preferences.Volume = value),
            Option.Slider("Music", Preferences.Music, value => Preferences.Music = value),
            Option.Slider("Effects", Preferences.Effects, value => Preferences.Effects = value),
            Option.Slider("Wind", Preferences.Ambience, value => Preferences.Ambience = value),
            Option.Back("Back", back));

        void ShowControls(Action back)
        {
            void Again() => ShowControls(back);
            Show("Controls", null,
                Row($"Walk by tapping\t{new[] { "two taps", "one tap", "off, only the stick" }[(int)Preferences.Walking]}", () =>
                {
                    Preferences.Walking = (WalkTaps)(((int)Preferences.Walking + 1) % 3);
                    if (Preferences.Walking == WalkTaps.Off) Preferences.Joystick = true; // There is always a way to walk.
                }, Again),
                Row($"On-screen stick\t{(!Preferences.Joystick ? "off" : Preferences.StickOnRight ? "on the right" : "on the left")}", () =>
                {
                    if (Preferences.Joystick && Preferences.StickOnRight)
                    {
                        Preferences.Joystick = false;
                        if (Preferences.Walking == WalkTaps.Off) Preferences.Walking = WalkTaps.Two;
                    }
                    else
                    {
                        Preferences.StickOnRight = Preferences.Joystick;
                        Preferences.Joystick = true;
                    }
                }, Again),
                Row($"Walking speed\t{(Preferences.WalkSpeed < 0.95f ? "calm" : Preferences.WalkSpeed > 1.05f ? "quick" : "normal")}", () => Preferences.WalkSpeed = Next(Preferences.WalkSpeed, 0.75f, 1f, 1.35f), Again),
                Row($"Look speed\t{Preferences.Sensitivity:0.0#}", () => Preferences.Sensitivity = Next(Preferences.Sensitivity, 0.5f, 0.75f, 1f, 1.4f, 1.8f), Again),
                Row($"Look ahead while walking\t{OnOff(Preferences.LevelView)}", () => Preferences.LevelView = !Preferences.LevelView, Again),
                Row($"Invert up and down\t{OnOff(Preferences.InvertY)}", () => Preferences.InvertY = !Preferences.InvertY, Again),
                Row($"Mark what can be touched\t{OnOff(Preferences.Markers)}", () => Preferences.Markers = !Preferences.Markers, Again),
                Option.Back("Back", back));
        }

        void ShowDisplay(Action back)
        {
            void Again() => ShowDisplay(back);
            Show("Display and reading", null,
                Row($"Graphics\t{new[] { "low, 30 fps", "medium", "high" }[Mathf.Clamp(Preferences.Quality, 0, 2)]}", () => Preferences.Quality = (Preferences.Quality + 1) % 3, Again),
                Row($"Text size\t{Preferences.TextScale:P0}", () => Preferences.TextScale = Next(Preferences.TextScale, 1f, 1.15f, 1.3f), Again),
                Row($"Reduced motion\t{OnOff(Preferences.ReducedMotion)}", () => Preferences.ReducedMotion = !Preferences.ReducedMotion, Again),
                Row($"Sound captions\t{OnOff(Preferences.Captions)}", () => Preferences.Captions = !Preferences.Captions, Again),
                Row($"Say what comes next\t{OnOff(Preferences.NextClue)}", () => Preferences.NextClue = !Preferences.NextClue, Again),
                Row($"Keep screen on while playing\t{OnOff(Preferences.KeepAwake)}", () =>
                {
                    Preferences.KeepAwake = !Preferences.KeepAwake;
                    if (level != null) Screen.sleepTimeout = Preferences.KeepAwake ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
                }, Again),
                Option.Back("Back", back));
        }

        // --- Updates

        void OnUpdateAnswer(bool answered, UpdateNotice notice)
        {
            update = notice ?? update;
            // Only the main menu itself is redrawn; nobody is pulled out of another screen.
            if (notice != null && atMainMenu && level == null && !changing) MainMenu();
        }

        void ShowUpdates(Action back)
        {
            void Again() => ShowUpdates(back);
            Show("Updates", $"This is version {Catalog.Version}.\n\nThe game reads one small public file to learn about a new version. It sends nothing about you, and it plays without a connection.",
                Row($"Look once a day\t{OnOff(Preferences.CheckUpdates)}", () => Preferences.CheckUpdates = !Preferences.CheckUpdates, Again),
                new Option("Look now", () =>
                {
                    var mine = watched = new object();
                    void Leave()
                    {
                        watched = null;
                        Again();
                    }
                    Show("Updates", "Looking…", Option.Back("Stop", Leave));
                    StartCoroutine(UpdateCheck.Ask((answered, notice) =>
                    {
                        update = notice ?? update;
                        if (watched != mine) return;
                        watched = null;
                        if (notice != null) ShowUpdate(Again);
                        else Show("Updates", answered ? $"Version {Catalog.Version} is the newest." : "No answer. Is there a connection? Everything else works without one.", Option.Back("Back", Again));
                    }));
                }),
                Option.Back("Back", back));
        }

        void ShowUpdate(Action back)
        {
            var options = new List<Option>();
            if (update.Download != null) options.Add(new Option("Get it", () => Application.OpenURL(update.Download)));
            options.Add(new Option("Skip this version", () =>
            {
                UpdateCheck.Skip(update);
                back();
            }));
            options.Add(Option.Back("Later", back));
            Show($"Version {update.Version}", $"{update.Notes}\n\nYour journeys stay on this device when you install it over this one." + (update.Download == null ? "\n\nLook where you got the game to download it." : ""), options.ToArray());
        }
    }

    /// <summary>Drifts slowly around the temple behind the main menu, framed cleanly beside the card across aspect ratios.</summary>
    public sealed class MenuCamera : MonoBehaviour
    {
        const float ReferenceCardWidth = 620f;
        const float ReferenceHeight = 720f;
        const float OrbitRadius = 44f;
        const float BaseAngleDegrees = -24f;
        const float SweepDegrees = 16f;
        const float SweepSpeed = 0.035f;
        const float LightDriftSpeed = 0.04f;
        const float LightYawSwing = 12f;
        const float LightPitchSwing = 4f;
        static readonly Color WarmSun = new Color(1.0f, 0.87f, 0.68f);
        static readonly Color LateSun = new Color(1.0f, 0.77f, 0.56f);

        Camera eyes;
        Transform view;
        Light sun;
        float baseSunYaw;
        float baseSunPitch;

        void Awake()
        {
            eyes = new GameObject("Menu camera") { tag = "MainCamera" }.AddComponent<Camera>();
            eyes.transform.SetParent(transform, false);
            eyes.farClipPlane = 900f;
            eyes.fieldOfView = 48f;
            Look.ConfigureCamera(eyes);
            eyes.gameObject.AddComponent<AudioListener>();
            Sounds.StartWind(eyes.gameObject);
            view = eyes.transform;
            sun = RenderSettings.sun;
            if (sun != null)
            {
                baseSunPitch = sun.transform.eulerAngles.x;
                baseSunYaw = sun.transform.eulerAngles.y;
            }
        }

        void Update()
        {
            var aspect = Screen.height > 0 ? Mathf.Max(0.8f, Screen.width / (float)Screen.height) : 16f / 9f;
            var cardRight = Mathf.Clamp(ReferenceCardWidth / (ReferenceHeight * aspect), 0.25f, 0.7f);
            var openMiddle = (1f + cardRight) * 0.5f;
            var fov = aspect < 1.5f ? 58f : aspect < 2f ? 48f : 44f;
            eyes.fieldOfView = fov;
            var tanHalfHorizontal = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * aspect;
            var shiftX = -(openMiddle - 0.5f) * 2f * OrbitRadius * tanHalfHorizontal * 0.90f;

            var time = Preferences.ReducedMotion ? 0f : Time.time;
            var angle = (BaseAngleDegrees + Mathf.Sin(time * SweepSpeed) * SweepDegrees) * Mathf.Deg2Rad;
            view.position = new Vector3(Mathf.Sin(angle) * OrbitRadius, 5.5f + Mathf.Sin(time * 0.05f), 10f - Mathf.Cos(angle) * OrbitRadius);
            view.LookAt(new Vector3(shiftX, 5.6f, 13f));

            if (sun != null && !Preferences.ReducedMotion)
            {
                var wave = Mathf.Sin(time * LightDriftSpeed);
                sun.transform.rotation = Quaternion.Euler(baseSunPitch + wave * LightPitchSwing, baseSunYaw + wave * LightYawSwing, 0f);
                sun.color = Color.Lerp(WarmSun, LateSun, wave * 0.5f + 0.5f);
            }
        }
    }
}
