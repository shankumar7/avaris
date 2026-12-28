using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Avaris.Core
{
    /// <summary>
    /// Rules and layout of level 2-2: one walk over every stone of a pond, a deck laid from six odd planks, and
    /// islands whose wheels turn the bridges between them.
    /// </summary>
    public static class TurningBridge
    {
        public const string LevelId = "2-2";
        public const string Pond = "pond", Deck = "deck", Bridges = "bridges", Lamp = "lamp";

        // --- 1. Stepping stones. Columns from the west, rows from the south.

        public const int PondWide = 6, PondLong = 5;
        public static readonly (int x, int y)[] Missing = { (0, 1), (0, 2), (3, 0) };
        public static readonly int FirstStone = Stone(0, 0), LastStone = Stone(2, 4);

        public static int Stone(int x, int y) => y * PondWide + x;
        public static bool HasStone(int stone) => stone >= 0 && stone < PondWide * PondLong && !Missing.Contains((stone % PondWide, stone / PondWide));
        public static int StoneCount => PondWide * PondLong - Missing.Length;

        public static bool AreNeighbours(int a, int b) =>
            Math.Abs(a % PondWide - b % PondWide) + Math.Abs(a / PondWide - b / PondWide) == 1;

        /// <summary>
        /// The walk after touching a stone: one step further, or back to a stone it has already crossed. Null when
        /// neither is possible.
        /// </summary>
        public static int[] Walk(int[] walk, int stone)
        {
            if (!HasStone(stone)) return null;
            if (walk.Length == 0) return stone == FirstStone ? new[] { stone } : null;
            var before = Array.IndexOf(walk, stone);
            if (before == walk.Length - 1) return null;
            if (before >= 0) return walk.Take(before + 1).ToArray();
            return AreNeighbours(walk[walk.Length - 1], stone) ? walk.Append(stone).ToArray() : null;
        }

        public static bool CrossesAll(int[] walk) => walk.Length == StoneCount && walk[walk.Length - 1] == LastStone;

        /// <summary>The only walk there is, found by trying. Used for the last hint and by the tests.</summary>
        public static List<int[]> AllWalks()
        {
            var found = new List<int[]>();
            void Try(int[] walk)
            {
                if (CrossesAll(walk)) found.Add(walk);
                var at = walk[walk.Length - 1];
                if (at == LastStone) return;
                foreach (var next in new[] { at + 1, at - 1, at + PondWide, at - PondWide })
                    if (!walk.Contains(next) && HasStone(next) && AreNeighbours(at, next)) Try(walk.Append(next).ToArray());
            }
            Try(new[] { FirstStone });
            return found;
        }

        // --- 2. The deck. Six planks of five squares cover six by five. A plank lies as (x, y, quarter turns).

        public const int DeckWide = 6, DeckLong = 5;
        /// <summary>The squares of each plank as it is stored. The first one is the peg it hangs by.</summary>
        public static readonly (int x, int y)[][] Planks =
        {
            new[] { (0, 0), (0, 1), (1, 1), (1, 2), (1, 3) },
            new[] { (0, 0), (0, 1), (0, 2), (1, 2), (2, 2) },
            new[] { (0, 0), (0, 1), (0, 2), (-1, 0), (1, 1) },
            new[] { (0, 0), (0, 1), (0, 2), (-1, 1), (1, 1) },
            new[] { (0, 0), (0, 1), (1, 0), (1, 1), (-1, 0) },
            new[] { (0, 0), (0, 1), (0, 2), (-1, 0), (-1, 2) },
        };
        /// <summary>For each plank its column, row and turns, or -1, -1 and its turns while it is in the rack.</summary>
        public static readonly int[] DeckStart = { -1, -1, 1, -1, -1, 2, -1, -1, 1, -1, -1, 0, -1, -1, 3, -1, -1, 0 };

        public static IEnumerable<(int x, int y)> SquaresOf(int plank, int turns)
        {
            foreach (var (x, y) in Planks[plank])
            {
                var p = (x, y);
                for (var i = 0; i < (turns & 3); i++) p = (p.y, -p.x); // With the clock.
                yield return p;
            }
        }

        /// <summary>The plank on each square of the deck, or -1.</summary>
        public static int[] Covered(int[] deck, int except = -1)
        {
            var squares = Enumerable.Repeat(-1, DeckWide * DeckLong).ToArray();
            for (var plank = 0; plank < Planks.Length; plank++)
            {
                if (plank == except || deck[plank * 3] < 0) continue;
                foreach (var (x, y) in SquaresOf(plank, deck[plank * 3 + 2])) squares[(deck[plank * 3 + 1] + y) * DeckWide + deck[plank * 3] + x] = plank;
            }
            return squares;
        }

        public static bool Fits(int[] deck, int plank, int column, int row, int turns)
        {
            var squares = Covered(deck, plank);
            return SquaresOf(plank, turns).All(s =>
            {
                int x = column + s.x, y = row + s.y;
                return x >= 0 && y >= 0 && x < DeckWide && y < DeckLong && squares[y * DeckWide + x] < 0;
            });
        }

        public static bool IsWhole(int[] deck) => Covered(deck).All(p => p >= 0);

        /// <summary>Every way to lay the deck.</summary>
        public static List<int[]> AllDecks()
        {
            var found = new List<int[]>();
            void Lay(int[] deck)
            {
                var gap = Array.IndexOf(Covered(deck), -1);
                if (gap < 0)
                {
                    found.Add((int[])deck.Clone());
                    return;
                }
                for (var plank = 0; plank < Planks.Length; plank++)
                {
                    if (deck[plank * 3] >= 0) continue;
                    for (var turns = 0; turns < 4; turns++)
                        foreach (var (x, y) in SquaresOf(plank, turns))
                        {
                            int column = gap % DeckWide - x, row = gap / DeckWide - y;
                            if (column < 0 || row < 0 || !Fits(deck, plank, column, row, turns)) continue;
                            var next = (int[])deck.Clone();
                            (next[plank * 3], next[plank * 3 + 1], next[plank * 3 + 2]) = (column, row, turns);
                            Lay(next);
                        }
                }
            }
            Lay(DeckStart);
            // A plank that looks the same after a turn would be found more than once.
            return found.GroupBy(d => string.Join(",", Covered(d))).Select(g => g.First()).ToList();
        }

        // --- 3. The turning bridges. Eight islands around four posts. Each bridge joins two of the four sides of its post.

        public static readonly (string id, float x, float z)[] Islands =
        {
            ("south", 0f, -6f), ("west", -6f, 0f), ("east", 6f, 0f), ("middle", 0f, 6f),
            ("far_east", 12f, 6f), ("north_west", -6f, 12f), ("north_east", 6f, 12f), ("north", 0f, 18f),
        };
        public static readonly (float x, float z)[] Posts = { (0f, 0f), (6f, 6f), (-6f, 6f), (0f, 12f) };
        /// <summary>The island at the north, east, south and west of each post, or -1.</summary>
        public static readonly int[][] Around = { new[] { 3, 2, 0, 1 }, new[] { 6, 4, 2, 3 }, new[] { 5, 3, 1, -1 }, new[] { 7, 6, 3, 5 } };
        /// <summary>The third bridge is straight. The others are bent, with their second arm a quarter turn with the clock.</summary>
        public static readonly bool[] Straight = { false, false, true, false };
        /// <summary>The posts that the lever on each island turns, by a quarter with the clock.</summary>
        public static readonly int[][] Levers = { new[] { 0, 2 }, new[] { 0, 3 }, new[] { 0, 3 }, new[] { 0, 2 }, new[] { 0, 1 }, new[] { 0, 3 }, new int[0], new int[0] };
        /// <summary>The sign that each post wears on its roof.</summary>
        public static readonly string[] PostSigns = { "eye", "star", "spiral", "mountain" };
        public static readonly int[] BridgesStart = { 2, 0, 1, 2 };
        public const int FirstIsland = 0, LastIsland = 7;

        /// <summary>The two islands that a bridge reaches now. Either can be -1.</summary>
        public static (int, int) Ends(int post, int turns) => (Around[post][turns & 3], Around[post][(turns + (Straight[post] ? 2 : 1)) & 3]);

        public static int[] Pull(int[] turns, int island)
        {
            var next = (int[])turns.Clone();
            foreach (var post in Levers[island]) next[post] = (next[post] + 1) & 3;
            return next;
        }

        /// <summary>All islands that can be walked to from one of them without touching a lever.</summary>
        public static HashSet<int> Reachable(int[] turns, int from)
        {
            var reached = new HashSet<int> { from };
            for (var before = 0; before != reached.Count;)
            {
                before = reached.Count;
                for (var post = 0; post < Posts.Length; post++)
                {
                    var (a, b) = Ends(post, turns[post]);
                    if (a < 0 || b < 0) continue;
                    if (reached.Contains(a)) reached.Add(b);
                    else if (reached.Contains(b)) reached.Add(a);
                }
            }
            return reached;
        }

        /// <summary>The islands whose levers to pull, in order. The last entry of a state is an island the player can reach.</summary>
        public static List<int> SolveBridges(int[] turns, int from)
        {
            int[] State(int[] t, int island) => t.Append(Reachable(t, island).Min()).ToArray();
            return StateSearch.Shortest(State(turns, from), s => Reachable(s.Take(4).ToArray(), s[4]).Contains(LastIsland),
                s =>
                {
                    var now = s.Take(4).ToArray();
                    return Reachable(now, s[4]).Where(i => Levers[i].Length > 0).OrderBy(i => i).Select(i => (i, State(Pull(now, i), i)));
                });
        }

        // --- Optional: four walkers, one lamp. The state is where each of them is, where the lamp is, and the oil burned.

        public static readonly int[] Paces = { 1, 2, 5, 8 };
        public const int Oil = 15;
        public static readonly int[] LampStart = { 0, 0, 0, 0, 0, 0 };

        /// <summary>One or two walkers take the lamp across. Null when they may not, or when the oil would not last.</summary>
        public static int[] Cross(int[] night, params int[] walkers)
        {
            if (walkers.Length < 1 || walkers.Length > 2 || walkers.Distinct().Count() < walkers.Length || walkers.Any(w => night[w] != night[4])) return null;
            var next = (int[])night.Clone();
            foreach (var walker in walkers) next[walker] ^= 1;
            next[4] ^= 1;
            next[5] += walkers.Max(w => Paces[w]);
            return next[5] > Oil ? null : next;
        }

        public static bool AllAcross(int[] night) => night.Take(4).All(side => side == 1);

        static IEnumerable<int[]> Parties()
        {
            for (var a = 0; a < Paces.Length; a++)
            {
                yield return new[] { a };
                for (var b = a + 1; b < Paces.Length; b++) yield return new[] { a, b };
            }
        }

        public static List<int[]> SolveNight() =>
            StateSearch.Shortest(LampStart, AllAcross, s => Parties().Select(p => (p, Cross(s, p))).Where(m => m.Item2 != null));

        public static readonly LevelRules Rules = new LevelRules
        {
            Id = LevelId, CreatePuzzles = CreatePuzzles, CreateWaypoints = CreateWaypoints,
            OptionalAt = { [Lamp] = "lamp" },
            Farewell = "The last bridge turns back behind you by itself. It was left so on purpose, for one crossing.",
        };

        public static PuzzleSet CreatePuzzles() => new PuzzleSet(new[]
        {
            new PuzzleDefinition
            {
                Id = Pond, Title = "Stepping Stones",
                Initial = { ["walk"] = Array.Empty<int>() },
                IsSatisfied = p => p.GetList("walk") is var walk && walk.Length > 0 && CrossesAll(walk),
                Hints = new[]
                {
                    "One walk, from the gold stone to the pale one, that treads on every stone once. Touch an earlier stone to go back to it.",
                    "Look at stones with only two neighbours: the walk has to come in by one and leave by the other. The corners and the stones beside a gap decide almost everything.",
                    HintForStones(),
                },
            },
            new PuzzleDefinition
            {
                Id = Deck, Title = "The Deck", Requires = new[] { Pond },
                Initial = { ["deck"] = DeckStart },
                IsSatisfied = p => IsWhole(p.GetList("deck")),
                Hints = new[]
                {
                    "Six planks of five squares, thirty squares to cover. Drag a plank onto the frame. Tap it to turn it.",
                    "One plank has a notch a single square wide. Only a plank with an arm can fill it, so find that pair first. Then check that every gap you leave can still hold five squares.",
                    HintForDeck(),
                },
            },
            new PuzzleDefinition
            {
                // Whoever has arrived may have to go back for something, and the last two islands have no wheel.
                Id = Bridges, Title = "The Turning Bridge", Requires = new[] { Deck }, StaysOpen = true,
                Initial = { ["turns"] = BridgesStart, ["arrived"] = new[] { 0 } },
                Solution = { ["arrived"] = new[] { 1 } },
                Hints = new[]
                {
                    "Each island has a map with a wheel below it. The signs beside the wheel are those of the bridges that it turns, each by a quarter, with the clock. You can never be cut off for good.",
                    "Work backwards. The last bridge has to join the north island to one you can reach. Ask which wheel turns it last, and what else that wheel moves.",
                    HintForBridges(),
                },
            },
            new PuzzleDefinition
            {
                Id = Lamp, Title = "The Night Crossing", Optional = true,
                Initial = { ["night"] = LampStart },
                IsSatisfied = p => AllAcross(p.GetList("night")),
                Hints = new[]
                {
                    "Four walkers, one lamp, fifteen measures of oil. Two can cross together, at the pace of the slower one, and somebody has to bring the lamp back.",
                    "The two slowest have to cross together, or each of them costs a whole crossing. But then neither of them should have to come back.",
                    HintForLamp(),
                },
            },
        });

        static string HintForStones()
        {
            var walk = AllWalks()[0];
            var text = new List<string>();
            for (var i = 1; i < walk.Length;)
            {
                var step = walk[i] - walk[i - 1];
                var count = 0;
                for (; i < walk.Length && walk[i] - walk[i - 1] == step; i++) count++;
                text.Add($"{(step == 1 ? "right" : step == -1 ? "left" : step > 0 ? "up" : "down")} {count}");
            }
            return "From the gold stone: " + string.Join(", ", text) + ".";
        }

        static string HintForDeck()
        {
            var squares = Covered(AllDecks()[0]);
            var rows = Enumerable.Range(0, DeckLong).Reverse().Select(y => string.Join(" ", Enumerable.Range(0, DeckWide).Select(x => squares[y * DeckWide + x] + 1)));
            return "Number the planks in the rack 1 to 3 down the left side and 4 to 6 down the right. The deck, row by row from the top: " + string.Join(" / ", rows) + ".";
        }

        public static readonly string[] IslandNames = { "south", "west", "east", "middle", "far east", "north west", "north east", "north" };

        static string HintForBridges() => "From the first arrangement, which the gold mark on the south island brings back, turn once on each of these islands: "
            + string.Join(", ", SolveBridges(BridgesStart, FirstIsland).Select(i => IslandNames[i])) + ". Then walk to the north island.";

        static string HintForLamp() => "From the first arrangement: "
            + string.Join(", then ", SolveNight().Select(p => string.Join(" and ", p.Select(w => Paces[w])))) + ".";

        /// <summary>Where the southern island lies in the world.</summary>
        public static readonly Vector3 Lake = new Vector3(0f, 0f, 9f);

        public static string IslandPoint(int island) => "island_" + Islands[island].id;

        /// <summary>The places that the first and the second puzzle make reachable.</summary>
        public static readonly string[] BehindGate = { "yard", "deck", "willow", "shore" },
            OnTheLake = Enumerable.Range(0, Islands.Length).Select(IslandPoint).Concat(Enumerable.Range(0, Posts.Length).Select(i => "post_" + i)).ToArray();

        public static WaypointGraph CreateWaypoints()
        {
            var graph = new WaypointGraph();
            Vector3 P(float x, float z, float y = 0f) => new Vector3(x, y, z);
            graph.Add("start", P(0f, -29f)).Face = P(0f, -12f, 1.6f);
            graph.Add("path", P(0f, -22f), "start").Face = P(0f, -12f, 1.4f);
            graph.Add("pond", P(-5.4f, -17.6f), "path").Face = P(-9f, -16f, 0.6f);
            graph.Add("lamp", P(7.4f, -18.4f), "path").Face = P(10.6f, -17.4f, 1f);
            graph.Add("gate", P(0f, -14.6f), "path", "pond").Face = P(0f, -10f, 1.8f);
            graph.Add("yard", P(0f, -7.4f), "gate").Face = P(0f, 6f, 1.2f);
            graph.Add("deck", P(5.4f, -6.4f), "yard").Face = P(9.4f, -5f, 1.4f);
            graph.Add("willow", P(-7f, -6.6f), "yard").Face = P(-10.4f, -5.4f, 1f);
            graph.Add("shore", P(0f, -3.2f), "yard").Face = P(0f, 9f, 1.4f);
            for (var i = 0; i < Islands.Length; i++)
            {
                var at = new Vector3(Islands[i].x, 0f, Islands[i].z) + Lake;
                if (i == FirstIsland) graph.Add(IslandPoint(i), at, "shore");
                else graph.Add(IslandPoint(i), at);
                // On arrival the map is in view, and the lake behind it. The last two islands have none.
                graph[IslandPoint(i)].Face = i == LastIsland ? P(0f, 35f, 2.1f) : at + new Vector3(0.95f, 1.15f, 1.6f);
            }
            // All that a bridge can ever reach. Connect leaves only what it reaches at the time.
            for (var i = 0; i < Posts.Length; i++)
                graph.Add("post_" + i, new Vector3(Posts[i].x, 0f, Posts[i].z) + Lake, Around[i].Where(a => a >= 0).Select(IslandPoint).ToArray());
            graph.Add("portal", P(0f, 32.2f), IslandPoint(LastIsland));
            foreach (var id in BehindGate.Concat(OnTheLake).Append("portal")) graph[id].Open = false;
            return graph;
        }

        /// <summary>Links the places on the water to match the bridges.</summary>
        public static void Connect(WaypointGraph graph, int[] turns)
        {
            for (var post = 0; post < Posts.Length; post++)
            {
                var middle = graph["post_" + post];
                foreach (var other in middle.Links) other.Links.Remove(middle);
                middle.Links.Clear();
                var (a, b) = Ends(post, turns[post]);
                foreach (var end in new[] { a, b })
                {
                    if (end < 0) continue;
                    var island = graph[IslandPoint(end)];
                    middle.Links.Add(island);
                    island.Links.Add(middle);
                }
            }
        }
    }
}
