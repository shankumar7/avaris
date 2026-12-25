using System;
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
                    "Gold marks show where the sand should stand. The smallest vessel has none: it should be empty.",
                    "Pouring stops only when one vessel is empty or the other is full. Keep a steady round: fill the middle from the large, the small from the middle, and return the small to the large.",
                    HintForSand(),
                },
            },
            new PuzzleDefinition
            {
                Id = Channels, Title = "The Channels", Requires = new[] { Hoppers },
                Initial = { ["tiles"] = TileTurns },
                IsSatisfied = p => Outlets.All(o => Delivers(p.GetList("tiles"), o)),
                Hints = new[]
                {
                    "Sand enters the wall from above, in the middle. Three mouths below are waiting for it.",
                    "Nothing was wasted here: when the wall is right, every open end meets another open end, the inlet or a mouth. No channel points at bare stone, so begin with the corners and edges.",
                    "Quarter turns from the first arrangement, row by row from the top: " + HintForChannels() + ".",
                },
            },
            new PuzzleDefinition
            {
                Id = Rings, Title = "Rings That Lean", Requires = new[] { Channels },
                Initial = { ["rings"] = RingsStart },
                Solution = { ["rings"] = RingsGoal },
                Hints = new[]
                {
                    "Four tablets in the granary describe four signs. Each tablet has one to four notches, and there are four rings.",
                    "One notch is the outermost ring: what grows. Two: what it drinks. Three: what is small, bright and far. Four: what you came through. Turning a ring drags one other along, always the same one, so watch which.",
                    HintForRings(),
                },
            },
            new PuzzleDefinition
            {
                Id = Jars, Title = "The Stacked Jars", Optional = true,
                Initial = { ["blocks"] = Stack.Start },
                IsSatisfied = p => Stack.IsFree(p.GetList("blocks")),
                Hints = new[]
                {
                    "One of the stacked jars is marked with gold, and one side of the shelf is open.",
                    "Two upright jars stand on the right. Clear a way for the one in the golden jar's row before anything else, and expect to move the same jar more than once.",
                    HintForJars(),
                },
            },
        });

        static string HintForSand()
        {
            var names = new[] { "large", "middle", "small" };
            return "From the full large vessel: " + string.Join(", ", Measures.Solve(SandStart, SandGoal).Select(p => $"{names[p.from]} to {names[p.to]}")) + ".";
        }

        static string HintForChannels() => string.Join(" / ", Enumerable.Range(0, Rows).Select(y =>
            string.Join(" ", Enumerable.Range(0, Columns).Select(x => (4 - TileTurns[y * Columns + x]) % 4))));

        static string HintForRings()
        {
            var names = new[] { "outermost", "second", "third", "innermost" };
            var moves = Gears.Solve(RingsStart, RingsGoal);
            var parts = Enumerable.Range(0, 4).Select(ring => (ring, sum: moves.Where(m => m.ring == ring).Sum(m => m.by))).Where(p => p.sum != 0)
                .Select(p => $"{names[p.ring]} {Math.Abs(p.sum)} {(p.sum > 0 ? "against the clock" : "with the clock")}");
            return "From outside in: seed, water, star, gate. From the first arrangement, in any order: " + string.Join(", ", parts) + ".";
        }

        static string HintForJars()
        {
            // The shelf has many jars, so this names the row or column and where the jar should end up.
            var state = (int[])Stack.Start.Clone();
            var steps = Stack.Solve(Stack.Start).Select(move =>
            {
                var b = Stack.Blocks[move.block];
                var by = move.to - state[move.block];
                var cell = Stack.Cells(state, move.block).First();
                state[move.block] = move.to;
                return $"{cell.x + 1}.{cell.y + 1} {(b.Upright ? (by > 0 ? "up" : "down") : (by > 0 ? "right" : "left"))} {Math.Abs(by)}";
            });
            return "Each jar is named by the column and row of its lower left corner at that moment, counted from the lower left: " + string.Join(", ", steps) + ".";
        }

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
