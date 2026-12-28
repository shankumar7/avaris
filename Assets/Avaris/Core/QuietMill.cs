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
        public static readonly string[] Ways = { "up", "to the right", "down", "to the left" };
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
                    "Fill the five boxes at the bottom with water, exactly up to their gold marks. Tap a round gate to change where its water goes: all to the left, half to each side, or all to the right.",
                    "At the top, 16 parts of water come in. The boxes need 2, 5, 4, 3 and 2 parts. The lights on a gate show how much water it has. Begin at the bottom and think upwards.",
                },
                Next = NextWeir,
            },
            new PuzzleDefinition
            {
                Id = Wheels, Title = "Idle Wheels", Requires = new[] { Weirs },
                Initial = { ["wheels"] = new int[Pegs.Length] },
                IsSatisfied = p => Drives(p.GetList("wheels")),
                Hints = new[]
                {
                    "Hang wheels on the pegs so that all three gold wheels turn. The turquoise wheel on the right turns already and has to drive them. Tap a peg to hang a wheel on it, or to take it off.",
                    "The arrow on a gold wheel shows which way it must turn. Two wheels that touch turn in opposite directions. Three wheels that all touch each other block everything. You have seven spare wheels.",
                },
                Next = NextWheel,
            },
            new PuzzleDefinition
            {
                Id = Drum, Title = "The Drum", Requires = new[] { Wheels },
                Initial = { ["pegs"] = DrumStart, ["home"] = new[] { 0 } },
                Solution = { ["home"] = new[] { 1 } },
                Hints = new[]
                {
                    "Bring the cart home to the gold square. Tap the five arrows to set them, then pull the lever. The cart follows the arrows again and again.",
                    "When a wall is in the way, the cart just stands still for that step. That is useful: it can make the cart go another way the next time round. Up means away from you.",
                },
                Next = NextArrow,
            },
            new PuzzleDefinition
            {
                Id = Count, Title = "The Long Count", Optional = true,
                Initial = { ["count"] = CountStart },
                IsSatisfied = p => InLine(p.GetList("count")),
                Hints = new[]
                {
                    "Turn the three wheels until all three gold marks point up. Tap the crank to turn the wheels by one tooth. Tap a wheel to lift it out: then it stands still.",
                    "The wheels have 5, 6 and 7 teeth. Count how many teeth each one still needs. A wheel that needs fewer can wait, lifted out, while the others go on.",
                },
                Next = NextCount,
            },
        });

        // --- The next move. All answers are looked for once, when somebody asks.

        static readonly string[] WeirRowNames = { "Top row", "Second row", "Third row", "Bottom row" };
        static readonly string[] PegRowNames = { "Bottom row", "Row 2 from the bottom", "Middle row", "Row 2 from the top", "Top row" };
        static List<int[]> shares, trains, drums;

        static Advice NextWeir(Puzzle p)
        {
            var answer = Advice.Nearest(shares ??= AllShares(), p.GetList("weirs"));
            return Advice.Places(p, "weirs", answer, 3, (weir, taps) =>
            {
                var row = 0;
                while (weir >= Weir(row + 1, 0)) row++;
                var which = row == 0 ? "The gate at the top" : $"{WeirRowNames[row]}, gate {weir - Weir(row, 0) + 1} from the left";
                return $"{which}: tap it {Words.Times(taps)}. It must send {new[] { "all its water to the left", "half of its water to each side", "all its water to the right" }[answer[weir]]}.";
            });
        }

        static Advice NextWheel(Puzzle p)
        {
            var now = p.GetList("wheels");
            var answer = Advice.Nearest(trains ??= AllTrains(), now);
            string Where(int peg) => $"{PegRowNames[Pegs[peg].row]}, peg {Pegs[peg].place + 1} from the left";
            // First off, then on: there are only so many wheels.
            var bare = now.Select((wheel, peg) => wheel & answer[peg]).ToArray();
            return Advice.First(Advice.PlaceMoves(now, "wheels", bare, 2, (peg, _) => $"{Where(peg)}: tap the wheel there, to take it off. Count broken pegs too.")
                .Concat(Advice.PlaceMoves(bare, "wheels", answer, 2, (peg, _) => $"{Where(peg)}: tap it, to hang a wheel there. Count broken pegs too.")).ToList());
        }

        static Advice NextArrow(Puzzle p)
        {
            var answer = Advice.Nearest(drums ??= AllDrums(), p.GetList("pegs"));
            return Advice.First(Advice.PlaceMoves(p.GetList("pegs"), "pegs", answer, 4, (peg, taps) => $"Tap the {Words.Nth(peg)} arrow from the left {Words.Times(taps)}. It must point {Ways[answer[peg]]}.")
                .Append(("All five arrows are right. Pull the lever.", "home", new[] { 1 })).ToList());
        }

        static Advice NextCount(Puzzle p)
        {
            var names = new[] { "left wheel (5 teeth)", "middle wheel (6 teeth)", "right wheel (7 teeth)" };
            var lifted = p.GetList("count")[3];
            return Advice.First(StateSearch.Grouped(p.GetList("count"), InLine, 4, 7, (count, kind) => kind < 3 ? Lift(count, kind) : Crank(count)), "count",
                (kind, times) => kind == 3 ? $"Tap the crank {Words.Times(times)}." : lifted == kind ? $"Tap the {names[kind]} to put it back." : $"Tap the {names[kind]} to lift it out.");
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
