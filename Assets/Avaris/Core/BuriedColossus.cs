using System;
using System.Linq;
using System.Numerics;

namespace Avaris.Core
{
    /// <summary>
    /// Rules and layout of level 1-5: open a stone fist whose fingers hold each other, cross the gaze of two eyes on
    /// three stones in the right order, then sort the two chambers of a heart that shares its stones.
    /// </summary>
    public static class BuriedColossus
    {
        public const string LevelId = "1-5";
        public const string Fist = "fist", Gaze = "gaze", Heart = "heart", Count = "count";

        // --- 1. The fist. Finger 0 is the thumb. 1 is closed.

        public static readonly int[] FistStart = { 1, 1, 1, 1, 1 };

        // --- 2. Two eyes, each on its own groove of notches. What she sees is where the two lines cross.

        public const int EyeNotches = 11;
        const int Ahead = 5;
        const double DegreesPerNotch = 7;
        /// <summary>Beyond this the lines hardly meet at all, and the gaze is lost in the distance.</summary>
        const float Farthest = 27f;
        public static readonly Vector3[] Eyes = { new Vector3(-2.6f, 10.6f, 8.4f), new Vector3(2.6f, 10.6f, 8.4f) };
        public static readonly int[] EyesStart = { 2, 8 };

        public static readonly string[] StoneSigns = { "water", "seed", "gate", "star", "mountain", "spiral" };
        /// <summary>The notches of the western and the eastern eye that meet on each stone.</summary>
        public static readonly (int west, int east)[] StoneNotches = { (4, 2), (8, 6), (3, 0), (10, 7), (7, 3), (6, 4) };
        public static readonly Vector3[] StonePlaces = StoneNotches.Select(n => Crossing(n.west, n.east).Value).ToArray();
        /// <summary>What she looked at each morning, in order, as three tablets tell it.</summary>
        public static readonly string[] GazeOrder = { "seed", "mountain", "gate" };
        public static readonly int[] GazeAnswer = GazeOrder.Select(s => Array.IndexOf(StoneSigns, s)).ToArray();

        /// <summary>The level direction an eye looks in at a notch.</summary>
        public static Vector3 Look(float notch)
        {
            var angle = (notch - Ahead) * DegreesPerNotch * Math.PI / 180.0;
            return new Vector3((float)Math.Sin(angle), 0f, -(float)Math.Cos(angle));
        }

        /// <summary>The point on the ground where the two gazes cross, or null when they do not.</summary>
        public static Vector3? Crossing(float west, float east)
        {
            Vector3 a = Look(west), b = Look(east);
            var spread = a.X / -a.Z - b.X / -b.Z;
            if (spread < 1e-4f) return null;
            var depth = (Eyes[1].X - Eyes[0].X) / spread;
            return depth > Farthest ? (Vector3?)null : new Vector3(Eyes[0].X + depth * a.X / -a.Z, 0f, Eyes[0].Z - depth);
        }

        /// <summary>Which stone she sees, or -1.</summary>
        public static int StoneSeen(int[] eyes) => Array.IndexOf(StoneNotches, (eyes[0], eyes[1]));

        // --- 3. The heart. Places 0 and 1 belong to both chambers, 2 to 4 to the west, 5 to 7 to the east.

        public static readonly CrossingRings Chambers = new CrossingRings(new[] { 0, 1, 2, 3, 4 }, new[] { 0, 5, 6, 7, 1 });
        public static readonly string[] HeartSigns = { "dusk", "zenith", "dawn" };
        public static readonly int[] HeartStart = { 0, 2, 2, 1, 0, 0, 1, 2 };
        public static readonly int[] HeartGoal = { 1, 1, 0, 0, 0, 2, 2, 2 };

        // --- Optional: the other hand counts the small figures. The thumb is one, each finger twice the last.

        /// <summary>How many figures stand together in each of the three places.</summary>
        public static readonly int[] Figures = { 7, 4, 8 };

        public static int Shown(int[] closed) => Enumerable.Range(0, closed.Length).Sum(f => closed[f] == 0 ? 1 << f : 0);

        public static readonly LevelRules Rules = new LevelRules
        {
            Id = LevelId, CreatePuzzles = CreatePuzzles, CreateWaypoints = CreateWaypoints,
            OptionalAt = { [Count] = "other_hand" },
            Farewell = "She has stopped counting. Behind her ribs the way goes on, toward the place where the counting was done.",
        };

        public static PuzzleSet CreatePuzzles() => new PuzzleSet(new[]
        {
            new PuzzleDefinition
            {
                Id = Fist, Title = "The Closed Hand",
                Initial = { ["closed"] = FistStart },
                Solution = { ["closed"] = new int[5] },
                Hints = new[]
                {
                    "The western hand wants to open, but its fingers hold one another. A tablet beside it says how.",
                    "The thumb always moves. Another finger moves only while its neighbour toward the thumb is closed and all before that are open. So there are never more than two moves, and one of them undoes what you just did. The little finger must open first, which means closing others again on the way.",
                    HintForFist(),
                },
            },
            new PuzzleDefinition
            {
                Id = Gaze, Title = "One Gaze", Requires = new[] { Fist },
                Initial = { ["eyes"] = EyesStart, ["seen"] = Array.Empty<int>() },
                Solution = { ["seen"] = GazeAnswer },
                Hints = new[]
                {
                    "From the stone desk you can turn each of her eyes. Three tablets with one, two and three notches say what she looked at. One of them lay in her closed hand.",
                    "Slide the two handles until the two beams meet on a stone, then press the eyelid between them. First what is alive under the ground, then what never moves, last where someone comes in.",
                    HintForGaze(),
                },
            },
            new PuzzleDefinition
            {
                Id = Heart, Title = "Two Chambers", Requires = new[] { Gaze },
                Initial = { ["stones"] = HeartStart },
                Solution = { ["stones"] = HeartGoal },
                Hints = new[]
                {
                    "Two rings share two stones. The tablet in the chamber says which stones belong where.",
                    "The three dusk stones belong in the west ring, the three dawn stones in the east ring, and the two noon stones where the rings cross. Turn a stone into the crossing with one ring, then carry it off with the other.",
                    HintForHeart(),
                },
            },
            new PuzzleDefinition
            {
                Id = Count, Title = "The Counting Hand", Optional = true,
                Initial = { ["fingers"] = FistStart },
                IsSatisfied = p => Shown(p.GetList("fingers")) == Figures.Sum(),
                Hints = new[]
                {
                    "The eastern hand asks for a number. Small figures are carved low on walls around the colossus.",
                    "The thumb counts one, the next finger two, then four, eight and sixteen. Raised fingers are added together. The figures stand in three groups: on the wall by the start, on the broken wall in the east, and on the back of the western hand.",
                    $"There are {string.Join(", ", Figures.Take(Figures.Length - 1))} and {Figures[Figures.Length - 1]} figures, {Figures.Sum()} in all. Raise the thumb, the finger beside it and the little finger. Keep the other two closed.",
                },
            },
        });

        static string HintForFist()
        {
            var names = new[] { "thumb", "2", "3", "4", "5" };
            return "Count the fingers from the thumb. From the closed fist: " + string.Join(", ", LockedFingers.Solve(FistStart).Select(f => names[f])) + ".";
        }

        static string HintForGaze() => "Count the notches from the left, beginning with one. " + string.Join(" ", GazeAnswer.Select((stone, i) =>
            $"{new[] { "First", "Second", "Third" }[i]}: left handle on {StoneNotches[stone].west + 1}, right handle on {StoneNotches[stone].east + 1}, then the eyelid."));

        static string HintForHeart() => "From the first arrangement: " + string.Join(", ", Chambers.Solve(HeartStart, s => s.SequenceEqual(HeartGoal))
            .Select(m => $"{(m.ring == 0 ? "west" : "east")} {(m.by > 0 ? "with" : "against")} the clock")) + ". Each is one step.";

        public static WaypointGraph CreateWaypoints()
        {
            var graph = new WaypointGraph();
            Vector3 P(float x, float z, float y = 0f) => new Vector3(x, y, z);
            graph.Add("start", P(0f, -29f)).Face = P(0f, 8f, 6f);
            graph.Add("desk", P(0f, -22.2f), "start").Face = P(0f, 0f, 3f);
            graph.Add("figures_south", P(-6.4f, -25f), "start", "desk").Face = P(-9f, -25f, 0.8f);
            graph.Add("hand", P(-12.4f, -15f), "figures_south", "desk").Face = P(-12.4f, -7f, 2.6f);
            graph.Add("other_hand", P(12.4f, -15f), "desk").Face = P(12.4f, -7f, 2.6f);
            graph.Add("figures_east", P(16.4f, -20.6f), "other_hand").Face = P(19f, -20.6f, 0.8f);
            graph.Add("yard", P(2.2f, -6.4f), "hand", "other_hand").Face = P(0f, 8f, 6f);
            graph.Add("chest", P(0f, 2.6f), "yard").Face = P(0f, 7f, 2.4f);
            graph.Add("west_side", P(-12f, 1.4f), "chest").Face = P(-12f, -6f, 1f);
            graph.Add("behind", P(-12.6f, 13f), "west_side").Face = P(-10.6f, 15f, 0.6f);
            graph.Add("chamber", P(0f, 11.2f), "chest").Face = P(0f, 16.6f, 2.5f);
            graph.Add("portal", P(0f, 17.6f), "chamber").Open = false;
            graph["chamber"].Open = false;
            return graph;
        }
    }
}
