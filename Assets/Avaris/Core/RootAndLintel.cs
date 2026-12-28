using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Avaris.Core
{
    /// <summary>
    /// Rules and layout of level 2-1: drop seeds through forks that change sides, close a stream from its spring
    /// down, then grow sixteen stumps to the ages that the stones around them can see.
    /// </summary>
    public static class RootAndLintel
    {
        public const string LevelId = "2-1";
        public const string Forks = "forks", Sluices = "sluices", Court = "court", Log = "log";

        // --- 1. Forked seeds. Three forks above, four below. A fork leaning left is 0, right is 1.

        public const int Mouths = 3;
        public static readonly int[] ForksStart = new int[7];
        public static readonly int[] ForksGoal = { 1, 0, 1, 0, 0, 1, 1 };

        /// <summary>
        /// A seed goes the way each fork leans, and the fork then leans the other way. Way holds the place in each
        /// row: the upper fork, the lower fork, and the outlet.
        /// </summary>
        public static (int[] forks, int[] way) Drop(int[] forks, int mouth)
        {
            var next = (int[])forks.Clone();
            var lower = mouth + next[mouth];
            next[mouth] ^= 1;
            var outlet = lower + next[Mouths + lower];
            next[Mouths + lower] ^= 1;
            return (next, new[] { mouth, lower, outlet });
        }

        // --- 2. From the spring down. One channel, drawn as the corners it runs through, which passes over itself.

        public static readonly (int x, int y)[] Channel =
            { (0, 5), (3, 5), (3, 1), (7, 1), (7, 4), (1, 4), (1, 2), (9, 2), (9, 5), (5, 5), (5, 0), (0, 0) };
        /// <summary>Where the gates stand, listed from left to right, which says nothing about their order.</summary>
        public static readonly (float x, float y)[] Gates =
            { (1.5f, 5f), (2f, 4f), (2.5f, 0f), (3f, 3f), (6f, 1f), (7f, 5f), (8f, 2f) };
        /// <summary>The gates in the order in which the water reaches them.</summary>
        public static readonly int[] SluiceOrder = { 0, 3, 4, 1, 6, 5, 2 };

        /// <summary>How far down the channel a point on it lies, or -1.</summary>
        public static float Along((float x, float y) point)
        {
            var before = 0f;
            for (var i = 0; i < Channel.Length - 1; i++)
            {
                Vector2 a = new Vector2(Channel[i].x, Channel[i].y), b = new Vector2(Channel[i + 1].x, Channel[i + 1].y), p = new Vector2(point.x, point.y);
                var length = Vector2.Distance(a, b);
                if (Vector2.Distance(a, p) + Vector2.Distance(p, b) < length + 0.001f) return before + Vector2.Distance(a, p);
                before += length;
            }
            return -1f;
        }

        // --- 3. The Root Court. Row by row from the north, west to east. An age is 1 to 4.

        public const int Side = 4;
        public static readonly int[] CourtStart = Enumerable.Repeat(1, Side * Side).ToArray();
        public static readonly int[] CourtAnswer = { 3, 4, 1, 2, 2, 1, 4, 3, 1, 2, 3, 4, 4, 3, 2, 1 };
        /// <summary>Stones at the edge: 0-3 north side, 4-7 east, 8-11 south, 12-15 west, each from the north west on.</summary>
        public static readonly (int place, int sees)[] Watchers = { (0, 2), (1, 1), (4, 2), (9, 2), (13, 2), (15, 1) };

        /// <summary>The stumps in the line a stone looks along, nearest first.</summary>
        public static IEnumerable<int> LineOf(int place)
        {
            var i = place % Side;
            for (var step = 0; step < Side; step++)
                switch (place / Side)
                {
                    case 0: yield return step * Side + i; break;
                    case 1: yield return i * Side + Side - 1 - step; break;
                    case 2: yield return (Side - 1 - step) * Side + i; break;
                    default: yield return i * Side + step; break;
                }
        }

        public static int Visible(int[] ages, int place)
        {
            int tallest = 0, count = 0;
            foreach (var stump in LineOf(place))
            {
                if (ages[stump] <= tallest) continue;
                tallest = ages[stump];
                count++;
            }
            return count;
        }

        public static bool CourtAgrees(int[] ages)
        {
            for (var line = 0; line < Side; line++)
                if (LineOf(line).Select(i => ages[i]).Distinct().Count() < Side || LineOf(2 * Side - 1 - line).Select(i => ages[i]).Distinct().Count() < Side) return false;
            return Watchers.All(w => Visible(ages, w.place) == w.sees);
        }

        // --- Optional: the narrow log. Seven hollows, two families of three, and 0 for the free hollow.

        public static readonly int[] LogStart = { 1, 1, 1, 0, 2, 2, 2 };
        public static readonly int[] LogGoal = { 2, 2, 2, 0, 1, 1, 1 };

        /// <summary>Moves whoever sits there to the free hollow beside it or beyond one neighbour. Null when it cannot.</summary>
        public static int[] Step(int[] log, int from)
        {
            var free = Array.IndexOf(log, 0);
            if (from == free || Math.Abs(from - free) > 2) return null;
            var next = (int[])log.Clone();
            (next[free], next[from]) = (next[from], 0);
            return next;
        }

        public static readonly LevelRules Rules = new LevelRules
        {
            Id = LevelId, CreatePuzzles = CreatePuzzles, CreateWaypoints = CreateWaypoints,
            OptionalAt = { [Log] = "log" },
            Farewell = "Nobody fled from this forest. They closed it, one gate at a time, the way you would close a house.",
        };

        public static PuzzleSet CreatePuzzles() => new PuzzleSet(new[]
        {
            new PuzzleDefinition
            {
                Id = Forks, Title = "The Fair Forks",
                Initial = { ["forks"] = ForksStart },
                Solution = { ["forks"] = ForksGoal },
                Hints = new[]
                {
                    "Drop seeds into the three gold cups at the top until all seven pointers point to their gold dots. Tap a cup to drop a seed.",
                    "A pointer swings to the other side each time a seed passes it. The order does not matter, only how many seeds you drop into each cup. The open gold ring starts the puzzle again.",
                },
                Next = NextSeed,
            },
            new PuzzleDefinition
            {
                Id = Sluices, Title = "From the Spring Down", Requires = new[] { Forks },
                Initial = { ["closed"] = Array.Empty<int>() },
                Solution = { ["closed"] = SluiceOrder },
                Hints = new[]
                {
                    "Close all seven gates in the order in which the water reaches them. Begin where the water comes in, at the gold ring on the left.",
                    "Follow the channel with your eyes from the gold ring. Where it crosses itself, the water goes straight on. If you close a wrong gate, the water pushes it open again.",
                },
                Next = p => Advice.InOrder(p, "closed", SluiceOrder, gate => $"Close the {Words.Nth(gate)} gate from the left."),
            },
            new PuzzleDefinition
            {
                Id = Court, Title = "The Root Court", Requires = new[] { Sluices },
                Initial = { ["ages"] = CourtStart },
                IsSatisfied = p => CourtAgrees(p.GetList("ages")),
                Hints = new[]
                {
                    "Give all sixteen tree stumps the right height, from 1 to 4. Tap a stump to make it taller: the rings on top show its height. Every row and every column needs each height once.",
                    "The marks on the stones around the square are numbers: so many stumps can be seen from there, because a tall stump hides the lower ones behind it. In front of a stone with 1 mark stands the tallest stump.",
                },
                Next = p => Advice.Places(p, "ages", CourtAnswer, 4, (stump, taps) => $"{CourtRows[stump / Side]}, stump {stump % Side + 1} from the left: tap it {Words.Times(taps)}. It must have {Words.Of(CourtAnswer[stump], "ring")}."),
            },
            new PuzzleDefinition
            {
                Id = Log, Title = "The Narrow Log", Optional = true,
                Initial = { ["log"] = LogStart },
                Solution = { ["log"] = LogGoal },
                Hints = new[]
                {
                    "Let the two families of snails change sides. Tap a snail beside the empty hole to move it there. It can also climb over one other snail.",
                    "Let them take turns: move one snail one step, then let the other family climb over as often as it can. Do not put two of the same colour side by side in the middle too early.",
                },
                Next = NextSnail,
            },
        });

        // --- The next move

        static readonly string[] CourtRows = { "The row at the back", "Row 2 from the back", "Row 3 from the back", "The row at the front" };

        static Advice NextSeed(Puzzle p) => Advice.First(StateSearch.Grouped(p.GetList("forks"), ForksGoal.SequenceEqual, Mouths, 7, (forks, mouth) => Drop(forks, mouth).forks), "forks",
            (mouth, seeds) => $"Drop {Words.Of(seeds, "seed")} into the {new[] { "left", "middle", "right" }[mouth]} cup.");

        static Advice NextSnail(Puzzle p)
        {
            var log = p.GetList("log");
            var steps = SolveLog(log);
            return new Advice($"Tap the snail in the {Words.Nth(steps[0])} hole from the left.", steps.Count - 1, "log", Step(log, steps[0]));
        }

        /// <summary>The hollows to touch, one after another.</summary>
        public static List<int> SolveLog(int[] from) =>
            StateSearch.Shortest(from, s => s.SequenceEqual(LogGoal), s => Enumerable.Range(0, s.Length).Where(i => Step(s, i) != null).Select(i => (i, Step(s, i))));

        /// <summary>The places that the first and the second puzzle make reachable.</summary>
        public static readonly string[] BehindCurtain = { "glade", "sluices", "log", "bank" }, AcrossStream = { "far_bank", "court", "west_corner", "east_corner", "court_west", "court_east", "north_west_corner", "north_east_corner", "lintel" };

        public static WaypointGraph CreateWaypoints()
        {
            var graph = new WaypointGraph();
            Vector3 P(float x, float z, float y = 0f) => new Vector3(x, y, z);
            graph.Add("start", P(0f, -29f)).Face = P(0f, -6f, 2.4f);
            graph.Add("path", P(0f, -20f), "start").Face = P(0f, -6f, 2f);
            graph.Add("seeds", P(-5.6f, -14f), "path").Face = P(-10f, -14f, 2f);
            graph.Add("hollow", P(8.6f, -17.6f), "path").Face = P(12.4f, -16.6f, 1f);
            graph.Add("curtain", P(0f, -9.6f), "path", "seeds").Face = P(0f, -5f, 1.8f);
            graph.Add("glade", P(0f, -1.4f), "curtain").Face = P(0f, 8f, 1.6f);
            graph.Add("sluices", P(6f, -0.4f), "glade").Face = P(9f, 1f, 1.2f);
            graph.Add("log", P(-6.4f, -0.6f), "glade").Face = P(-9.4f, 0.4f, 0.8f);
            graph.Add("bank", P(0f, 3f), "glade").Face = P(0f, 8f, 1.6f);
            graph.Add("far_bank", P(0f, 12f), "bank").Face = P(0f, 18f, 1f);
            graph.Add("court", P(0f, 14.4f), "far_bank").Face = P(0f, 18f, 0.4f);
            // Around the court, never across it.
            graph.Add("west_corner", P(-4.6f, 13.8f), "far_bank", "court");
            graph.Add("east_corner", P(4.6f, 13.8f), "far_bank", "court");
            graph.Add("court_west", P(-4.8f, 18f), "west_corner");
            graph.Add("court_east", P(4.8f, 18f), "east_corner");
            graph.Add("north_west_corner", P(-4.6f, 22.8f), "court_west");
            graph.Add("north_east_corner", P(4.6f, 22.8f), "court_east");
            graph.Add("lintel", P(0f, 23.2f), "north_west_corner", "north_east_corner").Face = P(0f, 26f, 2f);
            graph.Add("portal", P(0f, 28.4f), "lintel");
            foreach (var id in BehindCurtain.Concat(AcrossStream).Append("portal")) graph[id].Open = false;
            return graph;
        }
    }
}
