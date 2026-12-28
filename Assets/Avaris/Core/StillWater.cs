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

        static Dictionary<int, int> nearlyStill;

        /// <summary>
        /// The fewest turns to a still table, and among those the way that turns the fewest knots. There are close to a million arrangements, too many to look through while somebody
        /// waits. So everything within three turns of a still one is looked up from the other end, once.
        /// </summary>
        public static List<(int knot, int times)> SolveKnots(int[] from)
        {
            const int Near = 3;
            var knots = Enumerable.Range(0, KnotAt.Length).ToArray();
            int Key(int[] places) => places.Aggregate(0, (sum, place) => sum * 3 + place);
            if (nearlyStill == null)
            {
                // For each arrangement how many turns it is away.
                nearlyStill = new Dictionary<int, int>();
                var edge = new List<int[]>();
                void Fill(int[] places, int at, int rings, int cubes)
                {
                    if (at == Side * Side / 2)
                    {
                        if (rings == 0 && cubes == 0 && nearlyStill.TryAdd(Key(places), 0)) edge.Add((int[])places.Clone());
                        return;
                    }
                    for (var kind = 0; kind < 3; kind++)
                    {
                        if (kind == 1 && rings == 0 || kind == 2 && cubes == 0) continue;
                        places[at] = places[(Side - 1 - at / Side) * Side + at % Side] = kind;
                        Fill(places, at + 1, rings - (kind == 1 ? 1 : 0), cubes - (kind == 2 ? 1 : 0));
                    }
                }
                Fill(new int[Side * Side], 0, KnotsStart.Count(k => k == 1) / 2, KnotsStart.Count(k => k == 2) / 2);
                for (var away = 1; away <= Near; away++)
                {
                    var further = new List<int[]>();
                    foreach (var places in edge)
                        foreach (var knot in knots)
                        {
                            // Three turns on is one turn back.
                            var before = Turn(Turn(Turn(places, knot), knot), knot);
                            if (nearlyStill.TryAdd(Key(before), away)) further.Add(before);
                        }
                    edge = further;
                }
            }
            // The best first turns from an arrangement that is exactly so many turns away, and how many follow. Knot -1: it is not.
            var known = new Dictionary<(int key, int left), (int knot, int times, int count)>();
            (int knot, int times, int count) Best(int[] places, int left)
            {
                if (left <= Near && !(nearlyStill.TryGetValue(Key(places), out var away) && away == left)) return (-1, 0, 0);
                if (left == 0) return (0, 0, 0);
                if (known.TryGetValue((Key(places), left), out var best)) return best;
                best = (-1, 0, 0);
                foreach (var knot in knots)
                {
                    var then = places;
                    for (var times = 1; times <= Math.Min(3, left); times++)
                    {
                        then = Turn(then, knot);
                        var rest = Best(then, left - times);
                        if (rest.knot >= 0 && (best.knot < 0 || rest.count + 1 < best.count)) best = (knot, times, rest.count + 1);
                    }
                }
                return known[(Key(places), left)] = best;
            }
            var needed = 0;
            while (Best(from, needed).knot < 0) needed++;
            var way = new List<(int, int)>();
            while (needed > 0)
            {
                var (knot, times, _) = Best(from, needed);
                way.Add((knot, times));
                for (var i = 0; i < times; i++) from = Turn(from, knot);
                needed -= times;
            }
            return way;
        }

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
                    "Make the four pictures that you see on the wall. Each stone and its reflection in the water make one picture together. Tap a stone to turn it, and tap the wheel above it to let it down into the water.",
                    "Every picture must appear once. Look how high a picture is: the higher it is, the further the stone must stand out of the water. The open gold ring starts the puzzle again.",
                },
                Next = NextHalf,
            },
            new PuzzleDefinition
            {
                Id = Knots, Title = "Five Knots", Requires = new[] { Halves },
                Initial = { ["places"] = KnotsStart },
                IsSatisfied = p => IsStill(p.GetList("places")),
                Hints = new[]
                {
                    "Make the lower half of the table look like a reflection of the upper half. Tap a gold arrow to turn the four places around it.",
                    "The two rows in the middle must be the same, and the top row and the bottom row must be the same. Each half needs two rings and two cubes. Only the arrow in the middle moves pieces from one half to the other.",
                },
                Next = NextKnot,
            },
            new PuzzleDefinition
            {
                Id = Double, Title = "The Other Walker", Requires = new[] { Knots },
                Initial = { ["you"] = new[] { Entry }, ["twin"] = new[] { Entry } },
                IsSatisfied = p => p.Get("you") == Meeting && p.Get("twin") == Meeting,
                Hints = new[]
                {
                    "Meet the other walker: both of you must stand on the gold stones in the middle at the same time. It walks when you walk.",
                    "Go left and it goes left too. Go forward and it comes toward you. Where it has no stone to step on, it stays where it is: that is how you get level with it. The map stone on the shore shows both of you.",
                },
                Next = NextStep,
            },
            new PuzzleDefinition
            {
                Id = Lanterns, Title = "Four Lamps", Optional = true,
                Initial = { ["lamps"] = new int[Lamps.Length] },
                Solution = { ["lamps"] = Enumerable.Repeat(1, Lamps.Length).ToArray() },
                Hints = new[]
                {
                    "Find four lamps that hang only in the reflection, and tap them there. Look down into the water, not up.",
                    "Compare the two rows of columns with their picture in the water. Where the water shows a lamp and the hall above shows none, tap the lamp in the water.",
                },
                Next = p => Advice.Places(p, "lamps", new[] { 1, 1, 1, 1 }, 2, (lamp, _) => $"Look into the water on the {(Lamps[lamp].side < 0 ? "left" : "right")}, just behind the {Words.Nth(Lamps[lamp].after - 1)} column. Tap the lamp that you see there."),
            },
        });

        // --- The next move

        static List<int[]> halves;

        static Advice NextHalf(Puzzle p)
        {
            var now = p.GetList("stones");
            var answer = Advice.Nearest(halves ??= AllHalves(), now);
            return Advice.Places(p, "stones", answer, 4, (part, taps) => part % 2 == 0
                ? $"Tap the {Words.Nth(part / 2)} stone from the left {Words.Times(taps)}, to turn it."
                : $"Tap the wheel above the {Words.Nth(part / 2)} stone from the left {Words.Times(taps)}. That stone makes the {Figures[FigureOf(part / 2, answer[part - 1], answer[part])].name}.");
        }

        static Advice NextKnot(Puzzle p)
        {
            var places = p.GetList("places");
            var turns = SolveKnots(places);
            var (knot, times) = turns[0];
            for (var i = 0; i < times; i++) places = Turn(places, knot);
            return new Advice($"Tap the {KnotNames[knot]} arrow {Words.Times(times)}.", turns.Count - 1, "places", places);
        }

        static Advice NextStep(Puzzle p)
        {
            var steps = new[] { FieldWide, 1, -1, -FieldWide };
            var way = StateSearch.Grouped(new[] { p.Get("you"), p.Get("twin") }, s => s[0] == Meeting && s[1] == Meeting, steps.Length, FieldLong, (s, kind) =>
            {
                var to = s[0] + steps[kind];
                return HasNear(to) && AreBeside(s[0], to) ? new[] { to, Answer(s[1], s[0], to) } : null;
            });
            var (direction, count, after) = way[0];
            return new Advice($"Look at the other side. Walk {Words.Of(count, "stone")} {new[] { "forward", "to the right", "to the left", "back" }[direction]}.", way.Count - 1, ("you", new[] { after[0] }), ("twin", new[] { after[1] }));
        }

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
