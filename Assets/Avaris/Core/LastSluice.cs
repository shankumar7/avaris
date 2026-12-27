using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Avaris.Core
{
    /// <summary>
    /// Rules and layout of level 2-6, the end of the forest: where the hearths of a village burned, eight gates that four
    /// wedges have to shut, and the last bridges. The order is the one the forest itself was put to rest in.
    /// </summary>
    public static class LastSluice
    {
        public const string LevelId = "2-6";
        public const string Hearths = "hearths", Gates = "gates", Bridges = "spans", Embers = "embers";

        // --- 1. Ten houses in a yard of seven by seven, each with a fire at one of its walls. No two fires touch.

        public const int Yard = 7;
        public static readonly (int row, int column)[] Houses = { (0, 6), (1, 1), (1, 2), (2, 3), (2, 5), (3, 5), (4, 4), (4, 6), (5, 1), (6, 5) };
        public static readonly int[] InRow = { 2, 1, 2, 1, 1, 1, 2 }, InColumn = { 1, 1, 2, 1, 2, 1, 2 };

        public static bool IsHouse(int cell) => Array.IndexOf(Houses, (cell / Yard, cell % Yard)) >= 0;

        /// <summary>A free place is bare (0), has a hearth (1) or is known to be swept clean (2).</summary>
        public static int[] Mark(int[] yard, int cell)
        {
            if (IsHouse(cell)) return null;
            var next = (int[])yard.Clone();
            next[cell] = (next[cell] + 1) % 3;
            return next;
        }

        public static bool AreHearths(int[] yard) => AllHearths()[0].Zip(yard, (a, b) => a == (b == 1 ? 1 : 0)).All(same => same);

        static List<int[]> hearths;

        /// <summary>Every way to give each house its own fire that agrees with the stones at the edge.</summary>
        public static List<int[]> AllHearths()
        {
            if (hearths != null) return hearths;
            var found = new Dictionary<string, int[]>();
            var yard = new int[Yard * Yard];
            int[] row = (int[])InRow.Clone(), column = (int[])InColumn.Clone();
            void Light(int house)
            {
                if (house == Houses.Length)
                {
                    if (row.Concat(column).All(left => left == 0)) found[string.Join("", yard)] = (int[])yard.Clone();
                    return;
                }
                foreach (var (down, right) in new[] { (0, 1), (1, 0), (0, -1), (-1, 0) })
                {
                    int r = Houses[house].row + down, c = Houses[house].column + right;
                    if (r < 0 || c < 0 || r >= Yard || c >= Yard || IsHouse(r * Yard + c) || row[r] == 0 || column[c] == 0) continue;
                    var touches = false;
                    for (var y = Math.Max(0, r - 1); y <= Math.Min(Yard - 1, r + 1); y++)
                        for (var x = Math.Max(0, c - 1); x <= Math.Min(Yard - 1, c + 1); x++) touches |= yard[y * Yard + x] == 1;
                    if (touches) continue;
                    yard[r * Yard + c] = 1;
                    row[r]--;
                    column[c]--;
                    Light(house + 1);
                    yard[r * Yard + c] = 0;
                    row[r]++;
                    column[c]++;
                }
            }
            Light(0);
            return hearths = found.Values.ToList();
        }

        // --- 2. Eight gates. One moves only while every gate that feeds it is shut, and a shut gate needs a wedge.

        public const int Wedges = 4;
        public static readonly int[][] Feeds = { new int[0], new[] { 0 }, new[] { 1 }, new[] { 1, 2 }, new[] { 3 }, new[] { 4 }, new[] { 3, 5 }, new[] { 5, 6 } };
        public static int GateCount => Feeds.Length;
        public static int Last => Feeds.Length - 1;

        public static bool IsStill(int[] gates, int gate) => Feeds[gate].All(g => gates[g] == 1);

        /// <returns>The gates afterwards, or null when that one cannot be moved now.</returns>
        public static int[] Move(int[] gates, int gate)
        {
            if (!IsStill(gates, gate) || gates[gate] == 0 && gates.Sum() == Wedges) return null;
            var next = (int[])gates.Clone();
            next[gate] = 1 - next[gate];
            return next;
        }

        /// <summary>Only the last gate is shut, and three wedges are back on their hooks.</summary>
        public static bool IsClosed(int[] gates) => gates[Last] == 1 && gates.Sum() == 1;

        public static List<int> SolveGates(int[] from) => StateSearch.Shortest<int>(from, IsClosed,
            gates => Enumerable.Range(0, GateCount).Select(g => (g, Move(gates, g))).Where(m => m.Item2 != null));

        // --- 3. Fourteen posts in the water. Planks lead from post to post, one or two side by side.

        public static readonly (int x, int y, int planks)[] Posts =
        {
            (0, 0, 4), (3, 0, 6), (5, 0, 3), (2, 1, 1), (4, 1, 2), (6, 1, 1), (0, 3, 3), (6, 3, 3), (3, 5, 2), (5, 5, 1), (0, 6, 2), (2, 6, 3), (4, 6, 5), (6, 6, 4),
        };
        /// <summary>Every pair of posts that see each other. Rows are counted from the top.</summary>
        public static readonly (int a, int b)[] Spans =
        {
            (0, 1), (0, 6), (1, 2), (1, 8), (2, 9), (3, 4), (3, 11), (4, 5), (4, 12), (5, 7), (6, 7), (6, 10), (7, 13), (8, 9), (10, 11), (11, 12), (12, 13),
        };

        public static bool Cross(int one, int other)
        {
            var (a, b) = (Posts[Spans[one].a], Posts[Spans[one].b]);
            var (c, d) = (Posts[Spans[other].a], Posts[Spans[other].b]);
            if (a.y == b.y == (c.y == d.y)) return false;
            if (a.y != b.y) (a, b, c, d) = (c, d, a, b); // Now the first lies along a row and the second along a column.
            return Math.Min(a.x, b.x) < c.x && c.x < Math.Max(a.x, b.x) && Math.Min(c.y, d.y) < a.y && a.y < Math.Max(c.y, d.y);
        }

        /// <summary>None, one or two planks, and none again.</summary>
        /// <returns>The planks afterwards, or null when others lie across.</returns>
        public static int[] Lay(int[] planks, int span)
        {
            if (planks[span] == 0 && Enumerable.Range(0, Spans.Length).Any(s => planks[s] > 0 && Cross(s, span))) return null;
            var next = (int[])planks.Clone();
            next[span] = (next[span] + 1) % 3;
            return next;
        }

        public static int[] Ends(int[] planks) => Enumerable.Range(0, Posts.Length)
            .Select(post => Enumerable.Range(0, Spans.Length).Sum(s => Spans[s].a == post || Spans[s].b == post ? planks[s] : 0)).ToArray();

        public static bool IsOneWay(int[] planks)
        {
            var reached = new HashSet<int> { 0 };
            for (var before = 0; before != reached.Count;)
            {
                before = reached.Count;
                for (var s = 0; s < Spans.Length; s++)
                    if (planks[s] > 0 && (reached.Contains(Spans[s].a) || reached.Contains(Spans[s].b)))
                    {
                        reached.Add(Spans[s].a);
                        reached.Add(Spans[s].b);
                    }
            }
            return reached.Count == Posts.Length;
        }

        public static bool AreBridges(int[] planks) => Ends(planks).Zip(Posts, (n, post) => n == post.planks).All(same => same) && IsOneWay(planks);

        /// <summary>Every way to lay the planks that gives each post its number and joins them all.</summary>
        public static List<int[]> AllBridges()
        {
            var found = new List<int[]>();
            var planks = new int[Spans.Length];
            void Try(int span)
            {
                if (span == Spans.Length)
                {
                    if (AreBridges(planks)) found.Add((int[])planks.Clone());
                    return;
                }
                for (var n = 0; n < 3; n++)
                {
                    if (n > 0 && Enumerable.Range(0, span).Any(s => planks[s] > 0 && Cross(s, span))) break;
                    planks[span] = n;
                    var ends = Ends(planks);
                    var fits = true;
                    foreach (var post in new[] { Spans[span].a, Spans[span].b })
                    {
                        var open = Enumerable.Range(span + 1, Spans.Length - span - 1).Count(s => Spans[s].a == post || Spans[s].b == post);
                        fits &= ends[post] <= Posts[post].planks && ends[post] + open * 2 >= Posts[post].planks;
                    }
                    if (fits) Try(span + 1);
                }
                planks[span] = 0;
            }
            Try(0);
            return found;
        }

        // --- Optional: eighteen hollows, seventeen embers. State: the jumps so far, each as from * 18 + to.

        public static readonly (int row, int column)[] Hollows = new[] { "..##..", ".####.", "######", ".####.", "..##.." }
            .SelectMany((line, row) => line.Select((sign, column) => (sign, row, column))).Where(h => h.sign == '#').Select(h => (h.row, h.column)).ToArray();
        public const int EmptyAtFirst = 8;

        /// <summary>The hollow between two that are a jump apart, or -1.</summary>
        public static int Between(int from, int to)
        {
            var (a, b) = (Hollows[from], Hollows[to]);
            var (down, right) = (b.row - a.row, b.column - a.column);
            if (Math.Abs(down) + Math.Abs(right) != 2 || down * right != 0) return -1;
            return Array.IndexOf(Hollows, (a.row + down / 2, a.column + right / 2));
        }

        public static bool[] Glowing(IEnumerable<int> jumps)
        {
            var embers = Enumerable.Range(0, Hollows.Length).Select(i => i != EmptyAtFirst).ToArray();
            foreach (var jump in jumps)
            {
                int from = jump / Hollows.Length, to = jump % Hollows.Length;
                embers[from] = embers[Between(from, to)] = false;
                embers[to] = true;
            }
            return embers;
        }

        public static bool CanJump(bool[] embers, int from, int to) => embers[from] && !embers[to] && Between(from, to) is int over && over >= 0 && embers[over];

        public static int[] Jump(int[] jumps, int from, int to) => CanJump(Glowing(jumps), from, to) ? jumps.Append(from * Hollows.Length + to).ToArray() : null;

        /// <summary>One way to end with a single ember.</summary>
        public static List<int> SolveEmbers()
        {
            var way = new List<int>();
            var tried = new HashSet<string>();
            bool Go()
            {
                var embers = Glowing(way);
                if (embers.Count(e => e) == 1) return true;
                if (!tried.Add(string.Concat(embers.Select(e => e ? '1' : '0')))) return false;
                for (var from = 0; from < embers.Length; from++)
                    for (var to = 0; to < embers.Length; to++)
                    {
                        if (!CanJump(embers, from, to)) continue;
                        way.Add(from * Hollows.Length + to);
                        if (Go()) return true;
                        way.RemoveAt(way.Count - 1);
                    }
                return false;
            }
            return Go() ? way : null;
        }

        // --- Puzzles

        public static readonly LevelRules Rules = new LevelRules
        {
            Id = LevelId, CreatePuzzles = CreatePuzzles, CreateWaypoints = CreateWaypoints,
            OptionalAt = { [Embers] = "embers" },
            Farewell = "Nobody fled from this forest. They put it to rest, one thing after another, in the order that was written down. Then they went on ahead, into the cold.",
        };

        public static PuzzleSet CreatePuzzles() => new PuzzleSet(new[]
        {
            new PuzzleDefinition
            {
                Id = Hearths, Title = "Ten Hearths",
                Initial = { ["yard"] = new int[Yard * Yard] },
                IsSatisfied = p => AreHearths(p.GetList("yard")),
                Hints = new[]
                {
                    "Tap a bare place to set a hearth there, again to mark it as swept clean, and again to clear it. Each house has one hearth of its own at one of its four walls. The notches count the hearths of each row and column.",
                    "No two hearths touch, not even at a corner, so each one sweeps everything around it clean. Places without a house at one of their sides are clean from the start. Begin with the houses that have the fewest bare places beside them.",
                    HintForHearths(),
                },
            },
            new PuzzleDefinition
            {
                Id = Gates, Title = "Eight Gates, Four Wedges", Requires = new[] { Hearths },
                Initial = { ["gates"] = new int[Feeds.Length] },
                IsSatisfied = p => IsClosed(p.GetList("gates")),
                Hints = new[]
                {
                    "A gate can be shut or opened only while all gates that lead water to it are shut. Every shut gate holds one of the four wedges. In the end the last gate alone has to be shut.",
                    "To win a wedge back from a gate, its own feeders have to be shut again. So leave wedges in the gates that lie far ahead, and go back for the ones near the spring. It takes longer than it looks, and nothing you do is lost.",
                    HintForGates(),
                },
            },
            new PuzzleDefinition
            {
                Id = Bridges, Title = "The Bridges Last", Requires = new[] { Gates },
                Initial = { ["planks"] = new int[Spans.Length] },
                IsSatisfied = p => AreBridges(p.GetList("planks")),
                Hints = new[]
                {
                    "Tap between two posts to lay one plank, a second one beside it, and none again. Each post wears a notch for every plank that has to end at it. Planks never cross, and in the end every post can be reached from every other.",
                    "Start where there is no choice. The post at the top left needs four and has only two neighbours. The one with six has three. The one at the bottom right needs four from two.",
                    HintForBridges(),
                },
            },
            new PuzzleDefinition
            {
                Id = Embers, Title = "The Last Ember", Optional = true,
                Initial = { ["jumps"] = new int[0] },
                IsSatisfied = p => Glowing(p.GetList("jumps")).Count(e => e) == 1,
                Hints = new[]
                {
                    "Tap an ember and then an empty hollow two places away. It leaps over the one between, and that one goes out. Go on until a single ember is left. The half ring takes back one leap.",
                    "Do not leave embers behind at the edge. They need a neighbour to leap over, and the middle runs out of neighbours first.",
                    HintForEmbers(),
                },
            },
        });

        static readonly string[] Lines = { "top row", "second row", "third row", "fourth row", "fifth row", "sixth row", "bottom row" };

        static string HintForHearths()
        {
            var yard = AllHearths()[0];
            return "Places counted from the left: " + string.Join("; ", Enumerable.Range(0, Yard).Select(row =>
                $"{Lines[row]} {string.Join(" and ", Enumerable.Range(0, Yard).Where(c => yard[row * Yard + c] == 1).Select(c => c + 1))}")) + ".";
        }

        static string HintForGates() => "The gates are numbered from the spring, one to eight, by the notches on their posts. From the first arrangement tap: "
            + string.Join(", ", SolveGates(new int[Feeds.Length]).Select(g => g + 1)) + ".";

        static string HintForBridges()
        {
            var planks = AllBridges()[0];
            string Across(int y) => string.Join(", ", Enumerable.Range(0, Spans.Length).Where(s => Posts[Spans[s].a].y == y && Posts[Spans[s].b].y == y).Select(s => planks[s]));
            string Down(int x) => string.Join(", ", Enumerable.Range(0, Spans.Length).Where(s => Posts[Spans[s].a].x == x && Posts[Spans[s].b].x == x).Select(s => planks[s]));
            string List(IEnumerable<string> parts) => string.Join(" / ", parts.Where(p => p != ""));
            return $"Planks between neighbours. Along the rows, from the top: {List(Enumerable.Range(0, Yard).Select(Across))}. Along the columns, from the left: {List(Enumerable.Range(0, Yard).Select(Down))}.";
        }

        static string HintForEmbers() => "Hollows counted row by row from the top left, from the first arrangement: "
            + string.Join(", ", SolveEmbers().Select(j => $"{j / Hollows.Length + 1} to {j % Hollows.Length + 1}")) + ".";

        // --- Places

        public const float CanalZ = 2.6f, RavineZ = 19.4f;
        public static readonly string[] InTheWorks = { "gatehouse", "works", "gates", "bank" }, AcrossTheCanal = { "ford", "court", "map", "court_east", "edge" }, AcrossTheRavine = { "span", "far_side" };

        public static WaypointGraph CreateWaypoints()
        {
            var graph = new WaypointGraph();
            Vector3 P(float x, float z, float y = 0f) => new Vector3(x, y, z);
            graph.Add("start", P(0f, -30f)).Face = P(0f, -9f, 2.4f);
            graph.Add("road", P(0f, -23f), "start").Face = P(0f, -9f, 2.2f);
            graph.Add("hearths", P(-3.9f, -17.6f), "road").Face = P(-7.4f, -17.6f, 1f);
            graph.Add("embers", P(4.6f, -17.8f), "road").Face = P(7.6f, -17.8f, 0.9f);
            graph.Add("well", P(6.6f, -24.2f), "road").Face = P(8.8f, -25f, 0.6f);
            graph.Add("square", P(0f, -14f), "road", "hearths", "embers").Face = P(0f, -9f, 2f);
            graph.Add("gatehouse", P(0f, -7.4f), "square").Face = P(0f, 6f, 2f);
            graph.Add("works", P(0f, -4.2f), "gatehouse").Face = P(0f, 12f, 3f);
            graph.Add("gates", P(-3.7f, -3.4f), "works", "gatehouse").Face = P(-7.4f, -3f, 1.1f);
            graph.Add("bank", P(0f, -1.4f), "works", "gates").Face = P(0f, 12f, 1f);
            graph.Add("ford", P(0f, CanalZ), "bank").Face = P(0f, 12f, 1.4f);
            graph.Add("court", P(0f, 8.2f), "ford").Face = P(0f, 24f, 2f);
            graph.Add("map", P(-3.6f, 10f), "court").Face = P(-7.4f, 10.4f, 1f);
            graph.Add("court_east", P(3.8f, 10f), "court").Face = P(7f, 11f, 1.2f);
            graph.Add("edge", P(0f, 13.4f), "court", "map", "court_east").Face = P(0f, 28f, 2f);
            graph.Add("span", P(0f, RavineZ), "edge").Face = P(0f, 32f, 2f);
            graph.Add("far_side", P(0f, 26f), "span").Face = P(0f, 32f, 2.1f);
            graph.Add("portal", P(0f, 29.6f), "far_side");
            foreach (var id in InTheWorks.Concat(AcrossTheCanal).Concat(AcrossTheRavine).Append("portal")) graph[id].Open = false;
            return graph;
        }
    }
}
