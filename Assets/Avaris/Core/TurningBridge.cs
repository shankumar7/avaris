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

        /// <summary>The only walk there is, found by trying. Used for the clues and by the tests.</summary>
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

        /// <summary>Who goes with the lamp each time, or null when the oil does not last any more.</summary>
        public static List<int[]> SolveNight(int[] from) =>
            StateSearch.Shortest(from, AllAcross, s => Parties().Select(p => (p, Cross(s, p))).Where(m => m.Item2 != null));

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
                    "Walk over every stone in the pond exactly once. Begin at the gold stone and end at the light one. Tap the stones one after another.",
                    "To go back, tap a stone that you have already crossed. Look for stones with only two neighbours: you must come in from one of them and leave to the other. The open gold ring starts the puzzle again.",
                },
                Next = NextStone,
            },
            new PuzzleDefinition
            {
                Id = Deck, Title = "The Deck", Requires = new[] { Pond },
                Initial = { ["deck"] = DeckStart },
                IsSatisfied = p => IsWhole(p.GetList("deck")),
                Hints = new[]
                {
                    "Cover the whole frame with the six wooden pieces. Drag a piece onto the frame. Tap it to turn it.",
                    "Every piece covers 5 squares, so never leave a gap that is smaller than that. Fill the corners first. The open gold ring starts the puzzle again.",
                },
                Next = NextPlank,
            },
            new PuzzleDefinition
            {
                // Whoever has arrived may have to go back for something, and the last two islands have no wheel.
                Id = Bridges, Title = "The Turning Bridge", Requires = new[] { Deck }, StaysOpen = true,
                Initial = { ["turns"] = BridgesStart, ["arrived"] = new[] { 0 } },
                Solution = { ["arrived"] = new[] { 1 } },
                Hints = new[]
                {
                    "Get to the last island, the one at the top of the map. Every island has a wheel that turns some of the bridges. Tap the wheel, then walk on.",
                    "The two signs beside a wheel show which bridges it turns. The map shows how the bridges lie now, and the gold dot on it is your island. You cannot get stuck: turn a wheel four times and everything is as before.",
                },
                Next = NextWheel,
            },
            new PuzzleDefinition
            {
                Id = Lamp, Title = "The Night Crossing", Optional = true,
                Initial = { ["night"] = LampStart },
                IsSatisfied = p => AllAcross(p.GetList("night")),
                Hints = new[]
                {
                    "Bring all four walkers across the bridge before the oil runs out. Choose one or two of them, then tap the lamp. They can walk only with the lamp, so somebody has to bring it back.",
                    "The marks on a walker show how much oil the way costs: 1, 2, 5 or 8. Two together cost as much as the slower one. You have 15. Let the two slowest go together, and let the fast ones bring the lamp back.",
                },
                Next = NextCrossing,
            },
        });

        // --- The next move

        static int[] onlyWalk, firstDeck;
        /// <summary>Looked for once, when somebody asks.</summary>
        static int[] OnlyWalk => onlyWalk ??= AllWalks()[0];
        static int[] FirstDeck => firstDeck ??= AllDecks()[0];

        static Advice NextStone(Puzzle p)
        {
            var walk = p.GetList("walk");
            var right = 0;
            while (right < walk.Length && walk[right] == OnlyWalk[right]) right++;
            var moves = new List<(string, string, int[])>();
            if (right == 0) moves.Add(("Tap the gold stone. The way begins there.", "walk", new[] { FirstStone }));
            else if (right < walk.Length)
                moves.Add(($"The last {Words.Of(walk.Length - right, "step")} went the wrong way. Go back along your line and tap the stone where you were {Words.Of(walk.Length - right, "step")} ago.", "walk", OnlyWalk.Take(right).ToArray()));
            for (var i = Math.Max(right, 1); i < OnlyWalk.Length;)
            {
                var step = OnlyWalk[i] - OnlyWalk[i - 1];
                var count = 0;
                for (; i < OnlyWalk.Length && OnlyWalk[i] - OnlyWalk[i - 1] == step; i++) count++;
                moves.Add(($"From the end of your line, go {Words.Of(count, "stone")} {(step == 1 ? "to the right" : step == -1 ? "to the left" : step > 0 ? "up" : "down")}. Tap them one after another.", "walk", OnlyWalk.Take(i).ToArray()));
            }
            return Advice.First(moves);
        }

        static readonly string[] PlankNames = { "light", "brown", "dark blue", "turquoise", "green", "gold" };

        static Advice NextPlank(Puzzle p)
        {
            var deck = p.GetList("deck");
            var goal = Covered(FirstDeck);
            var moves = new List<(string, string, int[])>();
            void Move(string text, int plank, int column, int row, int turns)
            {
                deck = (int[])deck.Clone();
                (deck[plank * 3], deck[plank * 3 + 1], deck[plank * 3 + 2]) = (column, row, turns);
                moves.Add((text, "deck", deck));
            }
            // Where a plank has to hang, so that it covers its squares when it is turned like this. A cross looks the same every way.
            (int column, int row)? Fit(int plank, int turns)
            {
                var squares = Enumerable.Range(0, goal.Length).Where(i => goal[i] == plank).Select(i => (x: i % DeckWide, y: i / DeckWide)).ToList();
                var shape = SquaresOf(plank, turns).ToList();
                var (column, row) = (squares.Min(s => s.x) - shape.Min(s => s.x), squares.Min(s => s.y) - shape.Min(s => s.y));
                return shape.All(s => squares.Contains((column + s.x, row + s.y))) ? (column, row) : ((int, int)?)null;
            }
            for (var plank = 0; plank < Planks.Length; plank++)
                if (deck[plank * 3] >= 0 && Fit(plank, deck[plank * 3 + 2]) != (deck[plank * 3], deck[plank * 3 + 1]))
                    Move($"The {PlankNames[plank]} piece is in the wrong place. Drag it off the frame.", plank, -1, -1, deck[plank * 3 + 2]);
            // From the top left corner on, as one reads.
            foreach (var plank in Enumerable.Range(0, DeckLong).Reverse().SelectMany(y => Enumerable.Range(0, DeckWide).Select(x => goal[y * DeckWide + x])).Distinct())
            {
                if (deck[plank * 3] >= 0) continue;
                var taps = 0;
                while (Fit(plank, deck[plank * 3 + 2] + taps & 3) == null) taps++;
                var turns = deck[plank * 3 + 2] + taps & 3;
                if (taps > 0) Move($"Tap the {PlankNames[plank]} piece {Words.Times(taps)}, to turn it.", plank, -1, -1, turns);
                var (column, row) = Fit(plank, turns).Value;
                Move($"Drag the {PlankNames[plank]} piece onto the frame: {SquaresInWords(goal, plank)}. Rows count from the top.", plank, column, row, turns);
            }
            return Advice.First(moves);
        }

        static string SquaresInWords(int[] goal, int plank) => string.Join("; ", Enumerable.Range(0, DeckLong)
            .Select(line => (line, squares: Enumerable.Range(0, DeckWide).Where(x => goal[(DeckLong - 1 - line) * DeckWide + x] == plank).Select(x => (x + 1).ToString()).ToArray()))
            .Where(l => l.squares.Length > 0).Select(l => $"row {l.line + 1}, square {string.Join(" and ", l.squares)}"));

        /// <summary>Islands are called by where they lie on the map, which has north at the top.</summary>
        static readonly string[] IslandNames = { "the first island, at the bottom of the map", "the lower left island", "the lower right island", "the island in the middle", "the island on the far right", "the upper left island", "the upper right island", "the last island, at the top of the map" };

        static Advice NextWheel(Puzzle p)
        {
            var turns = p.GetList("turns");
            var wheels = SolveBridges(turns, p.Here);
            if (wheels.Count == 0) return new Advice($"The way is open now. Walk to {IslandNames[LastIsland]}.", 0, "arrived", 1) { At = LastIsland };
            // Turning a wheel once more is not another walk.
            var visits = Enumerable.Range(0, wheels.Count).Count(i => i == 0 || wheels[i] != wheels[i - 1]);
            var count = wheels.TakeWhile(w => w == wheels[0]).Count();
            for (var i = 0; i < count; i++) turns = Pull(turns, wheels[0]);
            var times = count == 1 ? "" : " " + Words.Times(count);
            return new Advice(wheels[0] == p.Here ? $"Tap the wheel on this island{times}." : $"Walk to {IslandNames[wheels[0]]}. Tap the wheel there{times}.", visits, "turns", turns) { At = wheels[0] };
        }

        static Advice NextCrossing(Puzzle p)
        {
            var night = p.GetList("night");
            var way = SolveNight(night);
            if (way == null) return new Advice("There is not enough oil left for everybody. Tap the open gold ring to start again.", SolveNight(LampStart).Count) { StartsAgain = true };
            var party = way[0];
            return new Advice($"Choose the {(party.Length == 1 ? "walker" : "walkers")} with {string.Join(" and ", party.Select(w => Paces[w]))} {(party.Length == 1 && Paces[party[0]] == 1 ? "mark" : "marks")}, then tap the lamp to take it {(night[4] == 0 ? "across" : "back")}.",
                way.Count - 1, "night", Cross(night, party));
        }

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
