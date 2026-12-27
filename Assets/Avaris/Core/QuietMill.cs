using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Avaris.Core
{
    /// <summary>
    /// Rules and layout of level 2-4: a stream that has to be shared out, wheels that must not block each other, and
    /// a drum that repeats the same few steps until a cart is home.
    /// </summary>
    public static class QuietMill
    {
        public const string LevelId = "2-4";
        public const string Weirs = "weirs", Wheels = "idle_wheels", Drum = "drum", Count = "long_count";

        // --- 1. Ten weirs in four rows. Each sends its water left (0), half each way (1) or right (2).

        public const int WeirRows = 4, WeirCount = WeirRows * (WeirRows + 1) / 2, Stream = 16;
        public static readonly int[] Owed = { 2, 5, 4, 3, 2 };
        public static readonly int[] WeirsStart = { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 };

        public static int Weir(int row, int place) => row * (row + 1) / 2 + place;

        /// <summary>The water that reaches each weir, and after them the five troughs.</summary>
        public static int[] Flow(int[] weirs)
        {
            var water = new int[WeirCount + WeirRows + 1];
            water[0] = Stream;
            for (var row = 0; row < WeirRows; row++)
                for (var place = 0; place <= row; place++)
                {
                    var here = Weir(row, place);
                    var left = weirs[here] == 0 ? water[here] : weirs[here] == 1 ? water[here] / 2 : 0;
                    water[Weir(row + 1, place)] += left;
                    water[Weir(row + 1, place) + 1] += water[here] - left;
                }
            return water;
        }

        public static bool IsShared(int[] weirs) => Flow(weirs).Skip(WeirCount).SequenceEqual(Owed);

        /// <summary>Every setting that gives each trough its share.</summary>
        public static List<int[]> AllShares()
        {
            var found = new List<int[]>();
            var weirs = new int[WeirCount];
            for (var n = 0; n < 59049; n++)
            {
                for (int i = 0, rest = n; i < WeirCount; i++, rest /= 3) weirs[i] = rest % 3;
                if (IsShared(weirs)) found.Add((int[])weirs.Clone());
            }
            return found;
        }

        // --- 2. Pegs in rows of four and five, so that three neighbours can all touch. Rows from the bottom.

        public static readonly int[] PegRows = { 4, 5, 4, 5, 4 };
        public static readonly (int row, int place)[] Pegs = PegRows.SelectMany((n, row) => Enumerable.Range(0, n).Select(i => (row, i))).ToArray();
        public static int Peg(int row, int place) => Array.IndexOf(Pegs, (row, place));

        /// <summary>The shaft from the water wheel. It always turns with the clock.</summary>
        public static readonly int Shaft = Peg(2, 3);
        /// <summary>What has to be driven, and whether with the clock.</summary>
        public static readonly (int peg, bool clock)[] Driven = { (Peg(0, 1), false), (Peg(0, 3), true), (Peg(1, 0), true) };
        public static readonly int[] Broken = { Peg(0, 0), Peg(2, 2) };
        public const int SpareWheels = 7;

        /// <summary>Right from the middle and up, in widths of a wheel.</summary>
        public static Vector2 PegPlace(int peg)
        {
            var (row, place) = Pegs[peg];
            return new Vector2(place - (PegRows[row] - 1) * 0.5f, (row - 2) * 0.8660254f);
        }

        public static bool Touch(int a, int b) => a != b && Math.Abs(Vector2.Distance(PegPlace(a), PegPlace(b)) - 1f) < 0.01f;
        public static bool IsFixed(int peg) => peg == Shaft || Driven.Any(d => d.peg == peg);
        public static bool IsFree(int peg) => !IsFixed(peg) && !Broken.Contains(peg);

        /// <summary>
        /// How each wheel turns: 1 with the clock, -1 against it, 0 not at all. Empty when the wheels that the shaft
        /// reaches block each other, because a ring of an odd number of them touches.
        /// </summary>
        public static int[] Turning(int[] wheels)
        {
            var turning = new int[Pegs.Length];
            turning[Shaft] = 1;
            var next = new Stack<int>(new[] { Shaft });
            while (next.Count > 0)
            {
                var at = next.Pop();
                for (var other = 0; other < Pegs.Length; other++)
                {
                    if (!Touch(at, other) || !IsFixed(other) && wheels[other] == 0) continue;
                    if (turning[other] == turning[at]) return Array.Empty<int>();
                    if (turning[other] != 0) continue;
                    turning[other] = -turning[at];
                    next.Push(other);
                }
            }
            return turning;
        }

        public static bool Drives(int[] wheels) => Turning(wheels) is var turning && turning.Length > 0 && Driven.All(d => turning[d.peg] == (d.clock ? 1 : -1));

        /// <summary>Puts a wheel on a peg or takes it off. Null when that is not possible.</summary>
        public static int[] Place(int[] wheels, int peg)
        {
            if (!IsFree(peg) || wheels[peg] == 0 && wheels.Sum() >= SpareWheels) return null;
            var next = (int[])wheels.Clone();
            next[peg] ^= 1;
            return next;
        }

        /// <summary>Every way to drive the mill with the wheels there are.</summary>
        public static List<int[]> AllTrains()
        {
            var found = new List<int[]>();
            var free = Enumerable.Range(0, Pegs.Length).Where(IsFree).ToArray();
            for (var set = 0; set < 1 << free.Length; set++)
            {
                var wheels = new int[Pegs.Length];
                for (var i = 0; i < free.Length; i++) wheels[free[i]] = set >> i & 1;
                if (wheels.Sum() <= SpareWheels && Drives(wheels)) found.Add(wheels);
            }
            return found;
        }

        // --- 3. The drum. Five pegs, each one step of the cart: 0 away, 1 right, 2 toward the drum, 3 left.

        public const int Floor = 6, DrumPegs = 5;
        static readonly string[] FloorPlan =
        {
            "......",
            "......",
            "...#.G",
            ".S..#.",
            "....##",
            "###.#.",
        };
        public static readonly string[] Ways = { "away", "right", "back", "left" };
        public static readonly int[] DrumStart = { 0, 0, 0, 0, 0 };

        static char Plan(int x, int y) => FloorPlan[Floor - 1 - y][x];
        static (int x, int y) FindOnPlan(char sign) =>
            (from x in Enumerable.Range(0, Floor) from y in Enumerable.Range(0, Floor) where Plan(x, y) == sign select (x, y)).First();
        public static readonly (int x, int y) CartStart = FindOnPlan('S'), Home = FindOnPlan('G');
        public static bool IsWall(int x, int y) => x < 0 || y < 0 || x >= Floor || y >= Floor || Plan(x, y) == '#';

        /// <summary>
        /// Every place of the cart, one for each peg that strikes, beginning where it stands. It ends at home, or
        /// where a turn of the drum begins as an earlier one did.
        /// </summary>
        public static List<(int x, int y)> Run(int[] pegs)
        {
            var at = CartStart;
            var way = new List<(int x, int y)> { at };
            var begun = new HashSet<(int, int)>();
            while (begun.Add(at))
                foreach (var peg in pegs)
                {
                    var next = (x: at.x + (peg == 1 ? 1 : peg == 3 ? -1 : 0), y: at.y + (peg == 0 ? 1 : peg == 2 ? -1 : 0));
                    if (!IsWall(next.x, next.y)) at = next;
                    way.Add(at);
                    if (at == Home) return way;
                }
            return way;
        }

        public static bool ComesHome(int[] pegs) => Run(pegs) is var way && way[way.Count - 1] == Home;

        public static List<int[]> AllDrums()
        {
            var found = new List<int[]>();
            for (var n = 0; n < 1 << DrumPegs * 2; n++)
            {
                var pegs = Enumerable.Range(0, DrumPegs).Select(i => n >> i * 2 & 3).ToArray();
                if (ComesHome(pegs)) found.Add(pegs);
            }
            return found;
        }

        // --- Optional: three wheels on one crank, of which one at a time can be lifted out. State: how many teeth each
        // --- wheel is past its mark, and which one is lifted, or 3.

        public static readonly int[] Teeth = { 5, 6, 7 };
        public static readonly int[] CountStart = { 4, 2, 6, 3 };

        public static int[] Crank(int[] count) =>
            Enumerable.Range(0, 3).Select(i => count[3] == i ? count[i] : (count[i] + 1) % Teeth[i]).Append(count[3]).ToArray();

        /// <summary>Lifts a wheel, setting down any other, or sets it down again.</summary>
        public static int[] Lift(int[] count, int wheel) => count.Take(3).Append(count[3] == wheel ? 3 : wheel).ToArray();

        public static bool InLine(int[] count) => count.Take(3).All(c => c == 0);

        /// <summary>The wheels to touch, or 3 for the crank.</summary>
        public static List<int> SolveCount(int[] from) => StateSearch.Shortest(from, InLine,
            s => Enumerable.Range(0, 3).Select(w => (w, Lift(s, w))).Append((3, Crank(s))));

        public static readonly LevelRules Rules = new LevelRules
        {
            Id = LevelId, CreatePuzzles = CreatePuzzles, CreateWaypoints = CreateWaypoints,
            OptionalAt = { [Count] = "count" },
            Farewell = "Behind you the wheel goes on turning. It grinds nothing. For the first time in a very long while, somebody can hear it.",
        };

        public static PuzzleSet CreatePuzzles() => new PuzzleSet(new[]
        {
            new PuzzleDefinition
            {
                Id = Weirs, Title = "Shares of the Stream",
                Initial = { ["weirs"] = WeirsStart },
                IsSatisfied = p => IsShared(p.GetList("weirs")),
                Hints = new[]
                {
                    "Sixteen measures come in at the top. Each weir sends its water left, right, or half each way. Every trough has to be filled exactly to its gold mark. Tap a weir to change it.",
                    "Work from the bottom up. The two outer troughs have only one weir each that can fill them. A trough that is owed an odd number needs a weir above it that halves something small.",
                    HintForWeirs(),
                },
            },
            new PuzzleDefinition
            {
                Id = Wheels, Title = "Idle Wheels", Requires = new[] { Weirs },
                Initial = { ["wheels"] = new int[Pegs.Length] },
                IsSatisfied = p => Drives(p.GetList("wheels")),
                Hints = new[]
                {
                    "Tap a peg to hang a wheel on it. The shaft on the right already turns. All three gold wheels have to turn the way their arrows point.",
                    "Two wheels that touch turn against each other, and three that all touch block everything. Count the steps from the shaft: an even number turns with it, an odd number against it.",
                    HintForWheels(),
                },
            },
            new PuzzleDefinition
            {
                Id = Drum, Title = "The Drum", Requires = new[] { Wheels },
                Initial = { ["pegs"] = DrumStart, ["home"] = new[] { 0 } },
                Solution = { ["home"] = new[] { 1 } },
                Hints = new[]
                {
                    "Five pegs, five steps, and then the same five again until the cart is home or walks in a circle. Tap a peg to point it another way and pull the lever to let the drum run.",
                    "A wall only holds the cart back for one step, and that is useful. Two steps away and two back come to nothing in the open, but not when a wall takes one of them.",
                    HintForDrum(),
                },
            },
            new PuzzleDefinition
            {
                Id = Count, Title = "The Long Count", Optional = true,
                Initial = { ["count"] = CountStart },
                IsSatisfied = p => InLine(p.GetList("count")),
                Hints = new[]
                {
                    "Tap a wheel to lift it out, and again to set it down. The crank turns the wheels that are not lifted by one tooth. All three marks have to stand at the top.",
                    "Count how many teeth each wheel still needs. A wheel that needs fewer than the others can wait, lifted, while they catch up.",
                    HintForCount(),
                },
            },
        });

        static string HintForWeirs()
        {
            var answer = AllShares()[0];
            var words = new[] { "left", "half", "right" };
            return "Row by row from the top: " + string.Join(" / ", Enumerable.Range(0, WeirRows).Select(row =>
                string.Join(", ", Enumerable.Range(0, row + 1).Select(place => words[answer[Weir(row, place)]])))) + ".";
        }

        static string HintForWheels()
        {
            var train = AllTrains()[0];
            var rows = new[] { "bottom row", "second row", "third row", "fourth row", "top row" };
            return "Pegs counted from the left, all of them, also those that are taken or broken: " + string.Join("; ", Enumerable.Range(0, PegRows.Length)
                .Select(row => (row, on: Enumerable.Range(0, PegRows[row]).Where(i => train[Peg(row, i)] == 1).Select(i => (i + 1).ToString()).ToList()))
                .Where(r => r.on.Count > 0).Select(r => $"{rows[r.row]} {string.Join(" and ", r.on)}")) + ".";
        }

        static string HintForDrum() => "The five pegs from the left: " + string.Join(", ", AllDrums()[0].Select(p => Ways[p])) + ". Then pull the lever.";

        static string HintForCount()
        {
            var names = new[] { "wheel of five", "wheel of six", "wheel of seven" };
            var text = new List<string>();
            var moves = SolveCount(CountStart);
            var lifted = 3;
            for (var i = 0; i < moves.Count;)
            {
                if (moves[i] < 3)
                {
                    text.Add(moves[i] == lifted ? $"set down the {names[lifted]}" : $"lift the {names[moves[i]]}");
                    lifted = moves[i] == lifted ? 3 : moves[i];
                    i++;
                    continue;
                }
                var turns = 0;
                for (; i < moves.Count && moves[i] == 3; i++) turns++;
                text.Add($"turn the crank {turns}×");
            }
            return "From the first arrangement: " + string.Join(", ", text) + ".";
        }

        // --- Places

        public const float FloorStep = 1.05f;
        public static readonly Vector3 FloorCentre = new Vector3(0f, 0f, 14.6f);

        public static Vector3 OnFloor(int x, int y) => FloorCentre + new Vector3((x - 2.5f) * FloorStep, 0f, (y - 2.5f) * FloorStep);

        public static readonly string[] InTheMill = { "threshold", "millstone", "wheels", "count", "shelf" },
            InTheYard = { "back_door", "drum", "yard_west", "yard_east", "west_walk", "east_walk", "far_gate" };

        public static WaypointGraph CreateWaypoints()
        {
            var graph = new WaypointGraph();
            Vector3 P(float x, float z, float y = 0f) => new Vector3(x, y, z);
            graph.Add("start", P(0f, -29f)).Face = P(-2f, -8f, 2.4f);
            graph.Add("path", P(0f, -21.4f), "start").Face = P(0f, -9f, 2f);
            graph.Add("weirs", P(-5.2f, -18.6f), "path").Face = P(-9.6f, -18.2f, 1.6f);
            graph.Add("race", P(-5.6f, -13f), "weirs", "path").Face = P(-9f, -4f, 1.4f);
            graph.Add("glade", P(8.2f, -16.7f), "path").Face = P(10f, -15.6f, 0.5f);
            graph.Add("gate", P(0f, -13f), "path", "race").Face = P(0f, -9f, 1.8f);
            graph.Add("threshold", P(0f, -6.6f), "gate").Face = P(0f, 2f, 1.4f);
            graph.Add("millstone", P(0f, -3.4f), "threshold").Face = P(0f, 0.6f, 0.7f);
            graph.Add("wheels", P(-2.9f, -3f), "millstone", "threshold").Face = P(-6f, -3f, 1.9f);
            graph.Add("count", P(3f, -4.4f), "millstone", "threshold").Face = P(6f, -4.4f, 1.8f);
            graph.Add("shelf", P(3.2f, 1.4f), "count").Face = P(5.9f, 1.4f, 1.3f);
            graph.Add("back_door", P(-3f, 3f), "wheels").Face = P(-3f, 12f, 1f);
            graph.Add("drum", P(-1.2f, 7.8f), "back_door").Face = P(0f, 14f, 0f);
            graph.Add("yard_east", P(4.9f, 8f), "drum").Face = P(4.9f, 18f, 1f);
            graph.Add("yard_west", P(-4.9f, 8f), "drum").Face = P(-4.9f, 18f, 1f);
            graph.Add("far_gate", P(0f, 19.6f)).Face = P(0f, 26f, 2f);
            graph.Add("west_walk", P(-4.9f, 19.4f), "yard_west", "far_gate").Face = P(0f, 22f, 1.6f);
            graph.Add("east_walk", P(4.9f, 19.4f), "yard_east", "far_gate").Face = P(0f, 22f, 1.6f);
            graph.Add("portal", P(0f, 24.4f), "far_gate");
            foreach (var id in InTheMill.Concat(InTheYard).Append("portal")) graph[id].Open = false;
            return graph;
        }
    }
}
