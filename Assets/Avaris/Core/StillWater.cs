using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Avaris.Core
{
    /// <summary>
    /// Rules and layout of level 2-3: figures that only the water completes, knots that have to be stilled, and a
    /// walk with one's own reflection.
    /// </summary>
    public static class StillWater
    {
        public const string LevelId = "2-3";
        public const string Halves = "halves", Knots = "knots", Double = "double", Lanterns = "lanterns";

        // --- 1. Four stones of five by five plates. What stands above the water and its reflection make a figure.

        public const int StoneSize = 5, Depths = 4;
        /// <summary>The upper half of each figure, from its top down to the water.</summary>
        public static readonly (string name, string[] rows)[] Figures =
        {
            ("moth", new[] { "##.##", "#####", ".###." }),
            ("leaf", new[] { "..#..", ".###.", "#####" }),
            ("eye", new[] { ".###.", "##.##" }),
            ("hourglass", new[] { "#####", ".###.", "..#.." }),
        };
        /// <summary>The plates of each stone from the west as it was carved, from the top.</summary>
        public static readonly string[][] Stones =
        {
            new[] { "#####", ".###.", "..#..", "##.##", ".###." },
            new[] { ".###.", "##.##", "#...#", "..#..", "#####" },
            new[] { ".###.", "##.##", ".###.", "#####", "##.##" },
            new[] { "..#..", ".###.", "#####", ".#.#.", "##.##" },
        };
        /// <summary>For each stone its quarter turns with the clock and how many rows are under water.</summary>
        public static readonly int[] HalvesStart = { 1, 0, 2, 1, 3, 0, 1, 2 };

        /// <summary>Whether a stone has a plate at a row from the top and a column from the left, after turning.</summary>
        public static bool HasPlate(int stone, int turns, int row, int column)
        {
            for (var i = 0; i < (turns & 3); i++) (row, column) = (StoneSize - 1 - column, row);
            return Stones[stone][row][column] == '#';
        }

        /// <summary>The figure that a stone and its reflection make now, or -1.</summary>
        public static int FigureOf(int stone, int turns, int sunk)
        {
            for (var figure = 0; figure < Figures.Length; figure++)
            {
                var rows = Figures[figure].rows;
                if (rows.Length != StoneSize - sunk) continue;
                var same = true;
                for (var i = 0; i < rows.Length * StoneSize && same; i++)
                    same = rows[i / StoneSize][i % StoneSize] == '#' == HasPlate(stone, turns, i / StoneSize, i % StoneSize);
                if (same) return figure;
            }
            return -1;
        }

        public static bool ShowsAll(int[] state)
        {
            var shown = Enumerable.Range(0, Stones.Length).Select(i => FigureOf(i, state[i * 2], state[i * 2 + 1])).ToArray();
            return shown.All(f => f >= 0) && shown.Distinct().Count() == Figures.Length;
        }

        /// <summary>Every way to show all four figures at once.</summary>
        public static List<int[]> AllHalves()
        {
            var found = new List<int[]>();
            void Try(int[] state, int stone)
            {
                if (stone == Stones.Length)
                {
                    if (ShowsAll(state)) found.Add((int[])state.Clone());
                    return;
                }
                for (var turns = 0; turns < 4; turns++)
                    for (var sunk = 0; sunk < Depths; sunk++)
                    {
                        if (FigureOf(stone, turns, sunk) < 0) continue;
                        (state[stone * 2], state[stone * 2 + 1]) = (turns, sunk);
                        Try(state, stone + 1);
                    }
            }
            Try(new int[Stones.Length * 2], 0);
            return found;
        }

        // --- 2. Sixteen places, four by four from the top left. Five knots each carry four of them round with the clock.

        public const int Side = 4;
        /// <summary>The upper left place of each knot.</summary>
        public static readonly int[] KnotAt = { 0, 2, 5, 8, 10 };
        public static readonly string[] KnotNames = { "upper left", "upper right", "middle", "lower left", "lower right" };
        /// <summary>0 is an empty place, 1 a ring, 2 a cube.</summary>
        public static readonly int[] KnotsStart = { 0, 0, 0, 1, 2, 0, 0, 0, 0, 1, 1, 2, 2, 0, 1, 2 };

        /// <summary>The places a knot carries, in the order they are carried: each goes to the next.</summary>
        public static int[] Carries(int knot) => new[] { KnotAt[knot], KnotAt[knot] + 1, KnotAt[knot] + 1 + Side, KnotAt[knot] + Side };

        public static int[] Turn(int[] places, int knot)
        {
            var next = (int[])places.Clone();
            var round = Carries(knot);
            for (var i = 0; i < 4; i++) next[round[(i + 1) & 3]] = places[round[i]];
            return next;
        }

        /// <summary>The lower half answers the upper one, as water does.</summary>
        public static bool IsStill(int[] places) =>
            Enumerable.Range(0, Side * Side / 2).All(i => places[i] == places[(Side - 1 - i / Side) * Side + i % Side]);

        public static List<int> SolveKnots(int[] from) =>
            StateSearch.Shortest(from, IsStill, s => Enumerable.Range(0, KnotAt.Length).Select(k => (k, Turn(s, k))));

        /// <summary>Kept, because searching for it takes a moment. The tests check that there is no shorter one.</summary>
        public static readonly int[] KnotsAnswer = { 0, 2, 4, 4, 2, 4, 2 };

        // --- 3. The other walker. Both fields count columns from the west and rows toward the line between them.

        public const int FieldWide = 5, FieldLong = 5;
        /// <summary>From the row at the line down to the one at the far edge, as they look on the map.</summary>
        static readonly string[] Near = { "OOO.O", "OOOOO", "OO.OO", "OO..O", "O.OOO" }, Far = { "OOOOO", "O.OO.", "OO.OO", "OOOOO", "OOO.O" };

        public static int Cell(int column, int row) => row * FieldWide + column;
        public static readonly int Entry = Cell(2, 0), Meeting = Cell(2, FieldLong - 1);
        static bool Has(string[] field, int cell) => cell >= 0 && cell < FieldWide * FieldLong && field[FieldLong - 1 - cell / FieldWide][cell % FieldWide] == 'O';
        public static bool HasNear(int cell) => Has(Near, cell);
        public static bool HasFar(int cell) => Has(Far, cell);

        public static bool AreBeside(int a, int b) =>
            Math.Abs(a % FieldWide - b % FieldWide) + Math.Abs(a / FieldWide - b / FieldWide) == 1;

        /// <summary>Where the other one stands after the traveller went from one stone to the next.</summary>
        public static int Answer(int twin, int from, int to)
        {
            if (!AreBeside(from, to)) return twin;
            var next = twin + to - from;
            return AreBeside(twin, next) && HasFar(next) ? next : twin;
        }

        /// <summary>The stones to step on, in order. State: the traveller, the other one.</summary>
        public static List<int> SolveDouble(int you, int twin) =>
            StateSearch.Shortest(new[] { you, twin }, s => s[0] == Meeting && s[1] == Meeting, s =>
                new[] { s[0] + FieldWide, s[0] + 1, s[0] - FieldWide, s[0] - 1 }.Where(n => HasNear(n) && AreBeside(s[0], n)).Select(n => (n, new[] { n, Answer(s[1], s[0], n) })));

        // --- Optional: four lamps that hang only in the reflection of the two rows of columns.

        public const float ColumnRow = 9.6f, FirstColumn = 1.4f, ColumnStep = 4f;
        public const int Columns = 7;
        /// <summary>Which row, west or east, and after which column counted from the shore.</summary>
        public static readonly (int side, int after)[] Lamps = { (-1, 1), (1, 2), (-1, 4), (1, 5) };

        public static readonly LevelRules Rules = new LevelRules
        {
            Id = LevelId, CreatePuzzles = CreatePuzzles, CreateWaypoints = CreateWaypoints,
            OptionalAt = { [Lanterns] = "lamps" },
            Farewell = "You look back once. The water shows the hall, the columns, the sky. It takes you a moment to see who is missing.",
        };

        public static PuzzleSet CreatePuzzles() => new PuzzleSet(new[]
        {
            new PuzzleDefinition
            {
                Id = Halves, Title = "Half Figures",
                Initial = { ["stones"] = HalvesStart },
                IsSatisfied = p => ShowsAll(p.GetList("stones")),
                Hints = new[]
                {
                    "Look at each stone together with its reflection. The wall behind them shows the four whole figures. Tap a stone to turn it and the wheel above it to sink it.",
                    "The height of a whole figure tells how much of the stone has to stand out of the water. Three of the stones can show the eye, but one of them can show nothing else.",
                    HintForHalves(),
                },
            },
            new PuzzleDefinition
            {
                Id = Knots, Title = "Five Knots", Requires = new[] { Halves },
                Initial = { ["places"] = KnotsStart },
                IsSatisfied = p => IsStill(p.GetList("places")),
                Hints = new[]
                {
                    "The lower half of the table has to answer the upper half like water: the two rows at the line alike, and the outermost two alike.",
                    "Any arrangement will do, as long as both halves agree. First bring two rings and two cubes to each side of the line. Only the middle knot carries anything across it.",
                    HintForKnots(),
                },
            },
            new PuzzleDefinition
            {
                Id = Double, Title = "The Other Walker", Requires = new[] { Knots },
                Initial = { ["you"] = new[] { Entry }, ["twin"] = new[] { Entry } },
                IsSatisfied = p => p.Get("you") == Meeting && p.Get("twin") == Meeting,
                Hints = new[]
                {
                    "It walks when you walk: the same way to the sides, toward you when you go toward it. Meet it at the line, on the two middle stones. The map stone beside the line shows where both of you stand.",
                    "Where it has no stone to step on, it stays while you go on. Use the gaps in its field to bring the two of you level again.",
                    HintForDouble(),
                },
            },
            new PuzzleDefinition
            {
                Id = Lanterns, Title = "Four Lamps", Optional = true,
                Initial = { ["lamps"] = new int[Lamps.Length] },
                Solution = { ["lamps"] = Enumerable.Repeat(1, Lamps.Length).ToArray() },
                Hints = new[]
                {
                    "Four lamps hang in this hall, but not where one would look for a lamp.",
                    "Compare the two rows of columns with their reflections. The water remembers more than the stone does. What you see in it can be touched there.",
                    HintForLanterns(),
                },
            },
        });

        static string Times(int count) => count == 1 ? "once" : count == 2 ? "twice" : "three times";

        static string HintForHalves()
        {
            var answer = AllHalves()[0];
            return "From the first arrangement, which the gold mark brings back: " + string.Join("; ", Enumerable.Range(0, Stones.Length).Select(i =>
            {
                int turns = answer[i * 2] - HalvesStart[i * 2] & 3, sinks = (answer[i * 2 + 1] - HalvesStart[i * 2 + 1] + Depths) % Depths;
                var parts = new[] { turns > 0 ? "tap the stone " + Times(turns) : null, sinks > 0 ? "its wheel " + Times(sinks) : null }.Where(t => t != null);
                return $"{new[] { "first", "second", "third", "fourth" }[i]} stone, {string.Join(" and ", parts)}";
            })) + ".";
        }

        static string HintForKnots() => "From the first arrangement, turn these knots: " + string.Join(", ", KnotsAnswer.Select(k => KnotNames[k])) + ".";

        static string HintForDouble()
        {
            var way = SolveDouble(Entry, Entry).Prepend(Entry).ToList();
            var text = new List<string>();
            for (var i = 1; i < way.Count;)
            {
                var step = way[i] - way[i - 1];
                var count = 0;
                for (; i < way.Count && way[i] - way[i - 1] == step; i++) count++;
                text.Add($"{(step == 1 ? "right" : step == -1 ? "left" : step > 0 ? "forward" : "back")} {count}");
            }
            return "Tap the gold mark on the map stone to begin again on the first stone. Then, facing the other side: " + string.Join(", ", text) + ".";
        }

        static string HintForLanterns() => "In the water, counted from the shore: " + string.Join(", ", Lamps.Select(l =>
            $"{(l.side < 0 ? "left" : "right")} row after the {new[] { "first", "second", "third", "fourth", "fifth", "sixth" }[l.after - 1]} column")) + ".";

        // --- Places

        public const float StoneStep = 1.9f, FirstRow = 1.7f, Line = 10.6f;

        public static Vector3 NearPlace(int cell) => new Vector3((cell % FieldWide - 2) * StoneStep, 0f, FirstRow + cell / FieldWide * StoneStep);

        public static Vector3 FarPlace(int cell)
        {
            var at = NearPlace(cell);
            return new Vector3(at.X, 0f, 2f * Line - at.Z);
        }

        public static string StonePoint(int cell) => $"stone_{cell % FieldWide}_{cell / FieldWide}";

        public static readonly string[] BehindGate = { "court", "knots", "shore", "lamps", "west_quay" },
            OnTheWater = Enumerable.Range(0, FieldWide * FieldLong).Where(HasNear).Select(StonePoint).ToArray(),
            Across = { "crossing", "island" };

        public static WaypointGraph CreateWaypoints()
        {
            var graph = new WaypointGraph();
            Vector3 P(float x, float z, float y = 0f) => new Vector3(x, y, z);
            graph.Add("start", P(0f, -29f)).Face = P(0f, -10f, 1.8f);
            graph.Add("path", P(0f, -21.4f), "start").Face = P(0f, -10f, 1.8f);
            graph.Add("pool", P(-8.8f, -21.6f), "path").Face = P(-8.8f, -15f, 1f);
            graph.Add("glade", P(9.4f, -18.9f), "path").Face = P(11.2f, -17.1f, 0.5f);
            graph.Add("gate", P(0f, -13.4f), "path").Face = P(0f, -9f, 1.8f);
            graph.Add("court", P(0f, -5.6f), "gate").Face = P(0f, 10f, 0.4f);
            graph.Add("knots", P(5.2f, -5.6f), "court").Face = P(9f, -5.2f, 1.3f);
            graph.Add("shore", P(0f, -1.9f), "court").Face = P(0f, 12f, 0f);
            graph.Add("lamps", P(5.4f, -2f), "shore", "knots").Face = P(9.6f, 6f, -1.4f);
            graph.Add("west_quay", P(-6f, -1.6f), "shore").Face = P(-9.6f, -4.4f, 1f);
            for (var cell = 0; cell < FieldWide * FieldLong; cell++)
            {
                if (!HasNear(cell)) continue;
                var beside = new[] { cell - 1, cell - FieldWide }.Where(n => HasNear(n) && AreBeside(n, cell)).Select(StonePoint);
                var at = NearPlace(cell);
                graph.Add(StonePoint(cell), at, (cell == Entry ? beside.Append("shore") : beside).ToArray()).Face = P(at.X * 0.5f, 15f);
            }
            graph.Add("crossing", P(0f, Line), StonePoint(Meeting)).Face = P(0f, 25.6f, 1.6f);
            graph.Add("island", P(0f, 21.4f), "crossing").Face = P(0f, 25.6f, 2f);
            graph.Add("portal", P(0f, 22.8f), "island");
            foreach (var id in BehindGate.Concat(OnTheWater).Concat(Across).Append("portal")) graph[id].Open = false;
            return graph;
        }
    }
}
