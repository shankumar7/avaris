#if UNITY_STANDALONE || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avaris.Core;
using UnityEngine;

namespace Avaris
{
    /// <summary>
    /// One camera shot of a level, described in a few lines of text. The commands are listed in Tools/Film/README.md.
    /// Everything that moves in it is moved through the same mechanisms a player uses.
    /// </summary>
    public sealed class FilmClip
    {
        struct View
        {
            public float Time, Fov, Roll;
            public Vector3 From, Toward;
        }

        sealed class Act
        {
            public float Time, Seconds;
            public string Verb, Target;
            public float[] Numbers;
            public bool Begun, Done;
            public Interactable Part;
            public Vector3 Grab;
            public float Progress;
        }

        public string Name { get; private set; }
        public string Level { get; private set; } = GateOfAwakening.LevelId;
        /// <summary>Seconds the level runs unseen before the first picture.</summary>
        public float Before { get; private set; } = 2f;
        public float Length { get; private set; } = 5f;

        readonly Dictionary<string, PuzzleSave> states = new Dictionary<string, PuzzleSave>();
        readonly List<string> items = new List<string>(), hidden = new List<string>();
        readonly List<View> views = new List<View>();
        readonly List<Act> acts = new List<Act>();
        PlayerSave player;

        public static FilmClip Parse(string name, string text)
        {
            var clip = new FilmClip { Name = name };
            var number = 0;
            foreach (var raw in text.Split('\n'))
            {
                number++;
                var line = raw.Split('#')[0].Trim();
                if (line.Length == 0) continue;
                try
                {
                    clip.Read(Words(line));
                }
                catch (Exception e) when (e is FormatException || e is IndexOutOfRangeException || e is ArgumentException)
                {
                    throw new FormatException($"{name}, line {number}: {line}", e);
                }
            }
            if (clip.views.Count == 0) throw new FormatException($"{name} has no camera");
            return clip;
        }

        /// <summary>Words between spaces. Names with spaces stand in quotation marks.</summary>
        static string[] Words(string line)
        {
            var words = new List<string>();
            var parts = line.Split('"');
            for (var i = 0; i < parts.Length; i++)
            {
                if (i % 2 == 1) words.Add(parts[i]);
                else words.AddRange(parts[i].Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries));
            }
            return words.ToArray();
        }

        static float Number(string word) => float.Parse(word, CultureInfo.InvariantCulture);

        void Read(string[] words)
        {
            var numbers = new Func<int, float>(i => Number(words[i]));
            switch (words[0])
            {
                case "level": Level = words[1]; break;
                case "before": Before = numbers(1); break;
                case "length": Length = numbers(1); break;
                case "item": items.Add(words[1]); break;
                case "hide": hidden.Add(words[1]); break;
                case "player": player = new PlayerSave { X = numbers(1), Y = numbers(2), Z = numbers(3), Yaw = numbers(4) }; break;
                case "state":
                    var state = new PuzzleSave();
                    foreach (var word in words.Skip(2))
                    {
                        if (word == "solved") state.Solved = true;
                        else state.State[word.Split('=')[0]] = word.Split('=')[1].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
                    }
                    states[words[1]] = state;
                    break;
                case "camera":
                    views.Add(new View
                    {
                        Time = numbers(1), From = new Vector3(numbers(2), numbers(3), numbers(4)), Toward = new Vector3(numbers(5), numbers(6), numbers(7)),
                        Fov = words.Length > 8 ? numbers(8) : 45f, Roll = words.Length > 9 ? numbers(9) : 0f,
                    });
                    break;
                case "at":
                    var act = new Act { Time = numbers(1), Verb = words[2], Target = words[3], Numbers = words.Skip(4).Select(Number).ToArray() };
                    act.Seconds = act.Verb == "turn" ? act.Numbers[1] : act.Verb == "slide" ? act.Numbers[3] : 0f;
                    if (!new[] { "tap", "turn", "slide", "walk", "focus" }.Contains(act.Verb)) throw new FormatException(act.Verb);
                    acts.Add(act);
                    break;
                default: throw new FormatException(words[0]);
            }
        }

        // --- Playing

        public SaveData CreateSave()
        {
            var data = new SaveData { Level = Level };
            foreach (var item in items) data.Inventory.Add(item);
            // With a place to stand, the level does not play its own opening.
            var start = LevelRules.Find(Level).CreateWaypoints()["start"].Position;
            data.Levels[Level] = new LevelSave { Puzzles = states, Player = player ?? new PlayerSave { X = start.X, Y = start.Y, Z = start.Z } };
            return data;
        }

        public void Prepare(LevelScene level)
        {
            foreach (var name in hidden)
                foreach (var part in level.GetComponentsInChildren<Transform>(true))
                    if (part.gameObject.name == name) part.gameObject.SetActive(false);
        }

        /// <summary>A smooth way through all camera positions, at the times they are given for.</summary>
        public void Place(Camera camera, float time)
        {
            var next = views.FindIndex(v => v.Time > time);
            if (next <= 0)
            {
                var only = next == 0 ? views[0] : views[views.Count - 1];
                Set(camera, only.From, only.Toward, only.Fov, only.Roll);
                return;
            }
            var a = views[next - 1];
            var b = views[next];
            var t = (time - a.Time) / (b.Time - a.Time);
            Vector3 Smooth(Func<View, Vector3> of) => Hermite(of(a), of(b), Speed(next - 1, of) * (b.Time - a.Time), Speed(next, of) * (b.Time - a.Time), t);
            var lens = Smooth(v => new Vector3(v.Fov, v.Roll, 0f));
            Set(camera, Smooth(v => v.From), Smooth(v => v.Toward), lens.x, lens.y);
        }

        Vector3 Speed(int at, Func<View, Vector3> of)
        {
            var before = views[Mathf.Max(at - 1, 0)];
            var after = views[Mathf.Min(at + 1, views.Count - 1)];
            return after.Time > before.Time ? (of(after) - of(before)) / (after.Time - before.Time) : Vector3.zero;
        }

        static Vector3 Hermite(Vector3 a, Vector3 b, Vector3 fromA, Vector3 intoB, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return a * (2f * t3 - 3f * t2 + 1f) + fromA * (t3 - 2f * t2 + t) + b * (3f * t2 - 2f * t3) + intoB * (t3 - t2);
        }

        static void Set(Camera camera, Vector3 from, Vector3 toward, float fov, float roll)
        {
            camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(toward - from) * Quaternion.Euler(0f, 0f, roll));
            camera.fieldOfView = fov;
        }

        /// <summary>Does what is due by this time. To be called once for every picture.</summary>
        public void Play(LevelScene level, float time)
        {
            foreach (var act in acts)
            {
                if (act.Done || time < act.Time) continue;
                if (!act.Begun) Begin(act, level);
                if (act.Verb != "turn" && act.Verb != "slide") continue;
                var progress = Mathf.SmoothStep(0f, 1f, (time - act.Time) / act.Seconds);
                Move(act, level.Player.Camera, progress);
                act.Progress = progress;
                if (progress < 1f) continue;
                act.Part.DragEnd();
                act.Done = true;
            }
        }

        static void Begin(Act act, LevelScene level)
        {
            act.Begun = true;
            if (act.Verb == "walk")
            {
                level.Interaction.WalkTo(level.Graph[act.Target], null);
                act.Done = true;
                return;
            }
            act.Part = level.GetComponentsInChildren<Interactable>(true).FirstOrDefault(p => p.gameObject.name == act.Target);
            if (act.Part == null) throw new ArgumentException($"There is no {act.Target} in {level.Id}");
            if (act.Part.Locked) Debug.LogWarning($"Film: {act.Target} is locked");
            act.Grab = act.Part.transform.position;
            if (act.Verb == "tap") act.Part.Tap();
            else if (act.Verb == "focus") level.Player.Focus((FocusStation)act.Part);
            else act.Part.DragBegin(Finger(level.Player.Camera, act.Grab, Vector2.zero, act.Grab));
            act.Done = act.Verb == "tap" || act.Verb == "focus";
        }

        static void Move(Act act, Camera camera, float progress)
        {
            if (act.Verb == "slide")
            {
                var way = new Vector3(act.Numbers[0], act.Numbers[1], act.Numbers[2]);
                Vector2 now = camera.WorldToScreenPoint(act.Grab + way * progress), last = camera.WorldToScreenPoint(act.Grab + way * act.Progress);
                act.Part.Drag(Finger(camera, act.Grab + way * progress, now - last, act.Grab));
                return;
            }
            // What a finger would have to do to turn the part by this many notches.
            var part = (StepMechanism)act.Part;
            var radians = act.Numbers[0] * (progress - act.Progress) * Mathf.PI * 2f / part.Steps;
            if (part.HowToTurn == StepMechanism.Grip.Drum)
            {
                var finger = Finger(camera, act.Grab, Vector2.zero, act.Grab);
                finger.Delta = new Vector2(-radians * finger.PixelsPerMetre(act.Grab) * part.Radius, 0f);
                part.Drag(finger);
                return;
            }
            if (part.Clockwise) radians = -radians;
            Vector2 centre = camera.WorldToScreenPoint(part.Pivot.position);
            var before = new Vector2(100f, 0f);
            var after = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * 100f;
            part.Drag(new DragInfo { Camera = camera, Grab = act.Grab, Position = centre + after, Delta = after - before });
        }

        static DragInfo Finger(Camera camera, Vector3 at, Vector2 delta, Vector3 grab) =>
            new DragInfo { Camera = camera, Position = camera.WorldToScreenPoint(at), Delta = delta, Grab = grab };
    }
}
#endif
