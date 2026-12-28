using System;
using System.Collections.Generic;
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
                    "Open the stone hand: all five fingers must stand up. Tap a finger to open or close it.",
                    "The thumb can always move. Another finger moves only when the finger beside it, on the side of the thumb, is closed and all fingers before that one are open. So you have to close some fingers again on the way.",
                },
                Next = NextFinger,
            },
            new PuzzleDefinition
            {
                Id = Gaze, Title = "One Gaze", Requires = new[] { Fist },
                Initial = { ["eyes"] = EyesStart, ["seen"] = Array.Empty<int>() },
                Solution = { ["seen"] = GazeAnswer },
                Hints = new[]
                {
                    "Make the statue look at three stones, one after another. Slide the two handles on the desk to turn her eyes, then tap the eyelid between the handles.",
                    "Both lines of light must meet on the stone. She looks first at the seed (a drop with a dot), then at the mountain (two triangles), then at the gate (an arch). Tap the eyelid once at each of them.",
                },
                Next = NextGaze,
            },
            new PuzzleDefinition
            {
                Id = Heart, Title = "Two Chambers", Requires = new[] { Gaze },
                Initial = { ["stones"] = HeartStart },
                Solution = { ["stones"] = HeartGoal },
                Hints = new[]
                {
                    "Sort the stones on the two rings. Tap a ring to turn it, or drag it.",
                    "The three setting suns belong in the left ring, the three rising suns in the right ring, and the two full suns where the rings cross. Turn a stone to the crossing with one ring, then take it away with the other. The open gold ring starts again.",
                },
                Next = NextTurn,
            },
            new PuzzleDefinition
            {
                Id = Count, Title = "The Counting Hand", Optional = true,
                Initial = { ["fingers"] = FistStart },
                IsSatisfied = p => Shown(p.GetList("fingers")) == Figures.Sum(),
                Hints = new[]
                {
                    "Show the number of small figures with this hand. Count the figures on the walls around the statue, then raise the right fingers by tapping them.",
                    "The thumb counts 1, the next finger 2, then 4, 8 and 16. Add up the raised fingers. There are three groups of figures: on the wall where you came in, on the broken wall on the right, and on the back of the other hand.",
                },
                Next = p => Advice.Places(p, "fingers", CountAnswer, 2, (finger, _) => $"There are {Figures.Sum()} figures: 16 and 2 and 1. Tap the {FingerNames[finger]} to {(CountAnswer[finger] == 0 ? "raise" : "fold")} it."),
            },
        });

        // --- The next move

        static readonly string[] FingerNames = { "thumb", "finger next to the thumb", "middle finger", "ring finger", "little finger" };
        static readonly int[] CountAnswer = Enumerable.Range(0, 5).Select(finger => 1 - (Figures.Sum() >> finger & 1)).ToArray();

        static Advice NextFinger(Puzzle p)
        {
            var closed = p.GetList("closed");
            var moves = LockedFingers.Solve(closed);
            return new Advice($"Tap the {FingerNames[moves[0]]} to {(closed[moves[0]] == 1 ? "open" : "close")} it.", moves.Count - 1, "closed", LockedFingers.Move(closed, moves[0]));
        }

        static Advice NextGaze(Puzzle p)
        {
            var moves = new List<(string, string, int[])>();
            var eyes = p.GetList("eyes");
            for (var look = p.GetList("seen").Length; look < GazeAnswer.Length; look++)
            {
                var (west, east) = StoneNotches[GazeAnswer[look]];
                moves.AddRange(Advice.PlaceMoves(eyes, "eyes", new[] { west, east }, 2 * EyeNotches,
                    (eye, by) => Words.Slide($"the {(eye == 0 ? "left" : "right")} handle", by < EyeNotches ? by : by - 2 * EyeNotches)));
                eyes = new[] { west, east };
                moves.Add(($"She looks at {Words.Sign(GazeOrder[look])} now. Tap the eyelid between the two handles.", "seen", GazeAnswer.Take(look + 1).ToArray()));
            }
            return Advice.First(moves);
        }

        static Advice NextTurn(Puzzle p) => Advice.First(StateSearch.Grouped(p.GetList("stones"), HeartGoal.SequenceEqual, 4, 2, (stones, kind) => Chambers.Turn(stones, kind / 2, kind % 2 == 0 ? 1 : -1)), "stones",
            (kind, times) => Words.Ring($"the {(kind < 2 ? "left" : "right")} ring", kind % 2 == 0 ? times : -times, 5, true));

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
