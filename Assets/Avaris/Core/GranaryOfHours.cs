using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Avaris.Core
{
    /// <summary>
    /// Rules and layout of level 1-4: halve a measure of sand with three vessels, lead it through a wall of
    /// channels, then set four rings that will not turn alone to signs that four riddles describe.
    /// </summary>
    public static class GranaryOfHours
    {
        public const string LevelId = "1-4";
        public const string Hoppers = "hoppers", Channels = "channels", Rings = "rings", Jars = "jars";

        // --- 1. Three vessels

        public static readonly Vessels Measures = new Vessels(12, 7, 5);
        public static readonly int[] SandStart = { 12, 0, 0 };
        public static readonly int[] SandGoal = { 6, 6, 0 };

        // --- 2. A wall of channels, from the top row down. Sand enters above Inlet and must leave below every outlet.

        public const int Columns = 5, Rows = 4, Inlet = 2;
        public static readonly int[] Outlets = { 0, 2, 4 };
        /// <summary>The open ends of each tile when it is set right, as in <see cref="EnergyNetwork"/>.</summary>
        public static readonly int[] TileEnds =
        {
            6, 12, 3, 14, 12,
            5, 3, 14, 9, 5,
            5, 6, 9, 6, 9,
            5, 3, 12, 3, 12,
        };
        public static readonly int[] TileTurns =
        {
            2, 3, 1, 1, 1,
            3, 3, 2, 3, 1,
            1, 1, 2, 3, 2,
            1, 2, 2, 1, 3,
        };

        /// <summary>The tiles that carry sand, by index.</summary>
        public static bool[] Carrying(int[] turns)
        {
            var wall = Wall(turns);
            var carrying = new bool[turns.Length];
            if ((wall.EndsAt(Inlet, 0) & EnergyNetwork.North) == 0) return carrying;
            foreach (var (x, y) in wall.Powered()) carrying[y * Columns + x] = true;
            return carrying;
        }

        public static bool Delivers(int[] turns, int outlet) =>
            Carrying(turns)[(Rows - 1) * Columns + outlet] && (Wall(turns).EndsAt(outlet, Rows - 1) & EnergyNetwork.South) != 0;

        static EnergyNetwork Wall(int[] turns)
        {
            var wall = new EnergyNetwork();
            for (var i = 0; i < turns.Length; i++) wall.Place(i % Columns, i / Columns, TileEnds[i], turns[i], i == Inlet);
            return wall;
        }

        // --- 3. Four rings, outermost first

        public static readonly CoupledRings Gears = new CoupledRings(8, new[] { 1, 0, 1, 0 }, new[] { 0, 1, 0, -1 }, new[] { 0, 1, 1, 0 }, new[] { 1, 0, 0, 1 });
        public static readonly int[][] RingOrder =
        {
            new[] { 4, 0, 2, 7, 5, 1, 6, 3 }, new[] { 6, 3, 0, 4, 7, 1, 5, 2 }, new[] { 5, 7, 4, 2, 0, 6, 3, 1 }, new[] { 1, 6, 3, 5, 0, 7, 2, 4 },
        };
        public static readonly int[] RingsStart = { 0, 0, 0, 0 };
        /// <summary>The answers to the riddles, outermost first.</summary>
        public static readonly string[] RiddleAnswers = { "seed", "water", "star", "gate" };

        public static string RingShows(int ring, int step) => Glyphs.GateWords[RingOrder[ring][step]];

        public static readonly int[] RingsGoal = Enumerable.Range(0, 4)
            .Select(ring => Array.FindIndex(RingOrder[ring], i => Glyphs.GateWords[i] == RiddleAnswers[ring])).ToArray();

        // --- Optional: the stacked jars

        public static readonly SlidingBlocks Stack = new SlidingBlocks(6,
            (false, 3, 2, 0), (true, 5, 2, 3), (true, 4, 2, 2), (true, 5, 2, 1), (false, 0, 2, 4), (true, 0, 3, 0),
            (false, 5, 2, 0), (true, 3, 2, 3), (false, 0, 2, 2), (true, 2, 2, 4), (false, 2, 3, 1), (false, 5, 3, 3));

        public static readonly LevelRules Rules = new LevelRules
        {
            Id = LevelId, CreatePuzzles = CreatePuzzles, CreateWaypoints = CreateWaypoints,
            OptionalAt = { [Jars] = "jars" },
            Farewell = "The granary is full, and nobody ever came back to eat. It was not stored for them.",
        };

        public static PuzzleSet CreatePuzzles() => new PuzzleSet(new[]
        {
            new PuzzleDefinition
            {
                Id = Hoppers, Title = "Three Vessels",
                Initial = { ["sand"] = SandStart },
                Solution = { ["sand"] = SandGoal },
                Hints = new[]
                {
                    "Share the sand so that the large and the middle box are both filled to their gold marks. Tap the box to pour from, then the box to pour into.",
                    "The boxes hold 12, 7 and 5. You need 6 in the large one, 6 in the middle one and nothing in the small one. Pouring stops only when one box is empty or the other one is full.",
                },
                Next = NextPour,
            },
            new PuzzleDefinition
            {
                Id = Channels, Title = "The Channels", Requires = new[] { Hoppers },
                Initial = { ["tiles"] = TileTurns },
                IsSatisfied = p => Outlets.All(o => Delivers(p.GetList("tiles"), o)),
                Hints = new[]
                {
                    "Lead the sand from the opening at the top to all three openings at the bottom. Tap a tile to turn it.",
                    "Every channel has to lead on into the next one, never into the wall. Begin with the corners and the edges: those tiles fit in only one way.",
                },
                Next = NextTile,
            },
            new PuzzleDefinition
            {
                Id = Rings, Title = "Rings That Lean", Requires = new[] { Channels },
                Initial = { ["rings"] = RingsStart },
                Solution = { ["rings"] = RingsGoal },
                Hints = new[]
                {
                    "Turn the four rings until each one has the right sign at the top. They are joined on purpose: when you turn one, another one turns with it. Four tablets in this yard tell you the signs.",
                    "At the top you need, from the outer ring to the inner ring: seed (a drop with a dot), water (two waves), star, gate (an arch). The outer ring also moves the third, the third moves the second, the second moves the inner ring, and the inner ring moves the outer one.",
                },
                Next = NextRing,
            },
            new PuzzleDefinition
            {
                Id = Jars, Title = "The Stacked Jars", Optional = true,
                Initial = { ["blocks"] = Stack.Start },
                IsSatisfied = p => Stack.IsFree(p.GetList("blocks")),
                Hints = new[]
                {
                    "Slide the jars out of the way, so that the golden jar can slide out to the right. Drag a jar to move it.",
                    "A lying jar moves only left and right, a standing one only up and down. You may have to move the same jar more than once. The open gold ring beside it starts the puzzle again.",
                },
                Next = p => Stack.Next(p, "blocks", "jar", "the golden jar"),
            },
        });

        // --- The next move

        static Advice NextPour(Puzzle p)
        {
            var names = new[] { "large", "middle", "small" };
            var sand = p.GetList("sand");
            var pours = Measures.Solve(sand, SandGoal);
            var (from, to) = pours[0];
            return new Advice($"Pour from the {names[from]} box into the {names[to]} box.", pours.Count - 1, "sand", Measures.Pour(sand, from, to));
        }

        static Advice NextTile(Puzzle p)
        {
            var now = p.GetList("tiles");
            int[] Set(IEnumerable<int> tiles)
            {
                var next = (int[])now.Clone();
                foreach (var tile in tiles) next[tile] = 0;
                return next;
            }
            // Where the sand does not come by, a tile may lie as it likes.
            var wrong = Enumerable.Range(0, now.Length).Where(i => now[i] != 0).ToList();
            foreach (var tile in wrong.ToArray())
                if (Outlets.All(o => Delivers(Set(wrong.Where(w => w != tile)), o))) wrong.Remove(tile);
            var first = wrong[0];
            // A straight tile is right again after half a turn.
            var taps = TileEnds[first] == 5 ? 1 : 4 - now[first];
            return new Advice($"Row {first / Columns + 1} from the top, tile {first % Columns + 1} from the left: tap it {Words.Times(taps)}.", wrong.Count - 1, "tiles", Set(new[] { first }));
        }

        public static readonly string[] RingNames = { "outer", "second", "third", "inner" };

        static Advice NextRing(Puzzle p) => Advice.First(StateSearch.Grouped(p.GetList("rings"), RingsGoal.SequenceEqual, 8, Gears.Steps / 2, (rings, kind) => Gears.Turn(rings, kind / 2, kind % 2 == 0 ? 1 : -1)), "rings",
            (kind, times) => Words.Ring($"the {RingNames[kind / 2]} ring", kind % 2 == 0 ? times : -times, Gears.Steps));

        public static WaypointGraph CreateWaypoints()
        {
            var graph = new WaypointGraph();
            Vector3 P(float x, float z, float y = 0f) => new Vector3(x, y, z);
            graph.Add("start", P(0f, -29f)).Face = P(0f, 0f, 2f);
            graph.Add("yard", P(0f, -19f), "start").Face = P(0f, 0f, 2f);
            graph.Add("riddle_seed", P(-6.4f, -21f), "yard", "start").Face = P(-9f, -23f, 1.2f);
            graph.Add("riddle_water", P(8f, -14f), "yard").Face = P(11f, -14f, 1.2f);
            graph.Add("silo", P(14.6f, -9f), "riddle_water").Face = P(16.4f, -9.8f, 0.4f);
            graph.Add("hoppers", P(0f, -6.4f), "yard").Face = P(0f, 0f, 2f);
            graph.Add("west", P(-6.8f, -3f), "hoppers", "yard");
            graph.Add("east", P(6.8f, -3f), "hoppers", "riddle_water");
            graph.Add("channels", P(-7f, 1f), "west").Face = P(-12f, 1f, 2f);
            graph.Add("jars", P(7f, 1f), "east").Face = P(12f, 1f, 2f);
            graph.Add("riddle_star", P(-8f, 8.4f), "channels").Face = P(-11f, 8.4f, 1.2f);
            graph.Add("riddle_gate", P(8f, 8.4f), "jars").Face = P(11f, 8.4f, 1.2f);
            graph.Add("rings", P(0f, 8.4f), "channels", "jars", "riddle_star", "riddle_gate").Face = P(0f, 13.6f, 2.7f);
            graph.Add("portal", P(0f, 16.6f), "rings").Open = false;
            return graph;
        }
    }
}
