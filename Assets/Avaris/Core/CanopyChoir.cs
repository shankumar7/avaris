using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Avaris.Core
{
    /// <summary>
    /// Rules and layout of level 2-5: leaves that let light through together, birds that have to pull alike on every
    /// beam, and five songs that fill sixteen beats without ever meeting.
    /// </summary>
    public static class CanopyChoir
    {
        public const string LevelId = "2-5";
        public const string Leaves = "leaves", Hanging = "hanging", Round = "round", Echo = "echo";

        // --- 1. Five leaves of five by five cells. Light arrives where all of them have a hole.

        public const int LeafSide = 5;
        /// <summary>Rows from the top. A ring is a hole.</summary>
        static readonly string[] Carved =
        {
            ".o.o. o..oo oooo. o.o.o oo..o",
            "....o ..... ..ooo o.ooo ooooo",
            "oo..o ...oo oooo. ..ooo o..o.",
            "oo... ..ooo .oo.. .oooo oooo.",
            "o.ooo o.ooo ooooo ..o.o .o...",
        };
        public static int LeafCount => Carved.Length;
        public static readonly int[] LeavesStart = { 0, 0, 0, 0, 0 };
        /// <summary>The cells with a gold mark, counted along the rows from the top left.</summary>
        public static readonly int[] Marked = { 12, 15, 24 };

        /// <summary>Is there a hole in this cell of a leaf that has been turned with the clock by some quarters?</summary>
        public static bool Hole(int leaf, int turn, int cell)
        {
            int row = cell / LeafSide, column = cell % LeafSide;
            for (var i = 0; i < turn; i++) (row, column) = (LeafSide - 1 - column, row);
            return Carved[leaf].Replace(" ", "")[row * LeafSide + column] == 'o';
        }

        public static bool[] Light(int[] turns) => Enumerable.Range(0, LeafSide * LeafSide)
            .Select(cell => Enumerable.Range(0, LeafCount).All(leaf => Hole(leaf, turns[leaf], cell))).ToArray();

        public static bool FallsRight(int[] turns)
        {
            var light = Light(turns);
            return Enumerable.Range(0, light.Length).All(cell => light[cell] == Marked.Contains(cell));
        }

        public static List<int[]> AllTurns() => Enumerable.Range(0, 1 << LeafCount * 2)
            .Select(n => Enumerable.Range(0, LeafCount).Select(i => n >> i * 2 & 3).ToArray()).Where(FallsRight).ToList();

        // --- 2. Six beams and seven birds, which weigh one to seven measures.

        /// <summary>A beam hangs from its pivot. At the end of each arm hangs another beam, or a perch.</summary>
        public readonly struct Beam
        {
            public readonly int Left, Right;
            /// <summary>The beam below that end, or -1 minus the number of the perch.</summary>
            public readonly int LeftEnd, RightEnd;
            public Beam(int left, int right, int leftEnd, int rightEnd) => (Left, Right, LeftEnd, RightEnd) = (left, right, leftEnd, rightEnd);
            public static int Perch(int index) => -1 - index;
        }

        public const int PerchCount = 7;
        /// <summary>From the top. Perches are counted from the left.</summary>
        public static readonly Beam[] Beams =
        {
            new Beam(3, 9, 1, Beam.Perch(6)),
            new Beam(4, 3, 2, 3),
            new Beam(1, 2, Beam.Perch(0), Beam.Perch(1)),
            new Beam(2, 2, 4, 5),
            new Beam(2, 1, Beam.Perch(2), Beam.Perch(3)),
            new Beam(1, 5, Beam.Perch(4), Beam.Perch(5)),
        };
        /// <summary>The weight of the bird on each perch.</summary>
        public static readonly int[] BirdsStart = { 1, 5, 7, 2, 6, 3, 4 };

        public static int Weight(int end, int[] birds) => end < 0 ? birds[-1 - end] : Weight(Beams[end].LeftEnd, birds) + Weight(Beams[end].RightEnd, birds);

        /// <summary>How much more a beam is pulled down on its right than on its left.</summary>
        public static int Pull(int beam, int[] birds) => Weight(Beams[beam].RightEnd, birds) * Beams[beam].Right - Weight(Beams[beam].LeftEnd, birds) * Beams[beam].Left;

        public static bool IsLevel(int[] birds) => Enumerable.Range(0, Beams.Length).All(beam => Pull(beam, birds) == 0);

        /// <summary>Every way to hang the birds so that all beams are level.</summary>
        public static List<int[]> AllHangings()
        {
            var found = new List<int[]>();
            void Fill(List<int> birds)
            {
                if (birds.Count == PerchCount)
                {
                    if (IsLevel(birds.ToArray())) found.Add(birds.ToArray());
                    return;
                }
                for (var bird = 1; bird <= PerchCount; bird++)
                    if (!birds.Contains(bird)) Fill(new List<int>(birds) { bird });
            }
            Fill(new List<int>());
            return found;
        }

        // --- 3. Sixteen beats and five songs. A ring that is turned by n sings n beats later. The first does not turn.

        public const int Beats = 16;
        public static readonly int[][] Songs = { new[] { 0, 3, 6, 9 }, new[] { 0, 3, 8 }, new[] { 0, 3, 6 }, new[] { 0, 8, 13 }, new[] { 0, 7, 13 } };
        /// <summary>At first they all begin together, which is what is wrong.</summary>
        public static readonly int[] RoundStart = { 0, 0, 0, 0, 0 };

        /// <summary>How many of them sing at each beat.</summary>
        public static int[] Voices(int[] turns)
        {
            var voices = new int[Beats];
            for (var song = 0; song < Songs.Length; song++)
                foreach (var note in Songs[song]) voices[(note + turns[song]) % Beats]++;
            return voices;
        }

        public static bool IsRound(int[] turns) => turns[0] == 0 && Voices(turns).All(v => v == 1);

        public static List<int[]> AllRounds()
        {
            var found = new List<int[]>();
            void Turn(int[] turns, int song)
            {
                if (song == Songs.Length)
                {
                    if (IsRound(turns)) found.Add((int[])turns.Clone());
                    return;
                }
                for (turns[song] = 0; turns[song] < Beats; turns[song]++) Turn(turns, song + 1);
                turns[song] = 0;
            }
            Turn(new int[Songs.Length], 1);
            return found;
        }

        // --- Optional: nine birds. Each sings when exactly one of its neighbours sang the beat before.

        public const int EchoBirds = 9, EchoBeats = 4;
        public static readonly (int a, int b)[] Twigs = { (0, 1), (0, 2), (1, 6), (2, 3), (2, 5), (3, 4), (3, 5), (6, 7), (6, 8), (7, 8) };

        public static int[] Answer(int[] singing) => Enumerable.Range(0, EchoBirds)
            .Select(bird => Twigs.Sum(t => t.a == bird ? singing[t.b] : t.b == bird ? singing[t.a] : 0) == 1 ? 1 : 0).ToArray();

        public static bool AllAnswer(int[] first)
        {
            for (var beat = 0; beat < EchoBeats; beat++) first = Answer(first);
            return first.All(b => b == 1);
        }

        public static List<int[]> AllBeginnings() => Enumerable.Range(0, 1 << EchoBirds)
            .Select(n => Enumerable.Range(0, EchoBirds).Select(i => n >> i & 1).ToArray()).Where(AllAnswer).ToList();

        // --- Puzzles

        public static readonly LevelRules Rules = new LevelRules
        {
            Id = LevelId, CreatePuzzles = CreatePuzzles, CreateWaypoints = CreateWaypoints,
            OptionalAt = { [Echo] = "echo" },
            Farewell = "They go on singing after you have gone, each one leaving room for the others. It is what the songs were for.",
        };

        public static PuzzleSet CreatePuzzles() => new PuzzleSet(new[]
        {
            new PuzzleDefinition
            {
                Id = Leaves, Title = "Light Through Five Leaves",
                Initial = { ["turns"] = LeavesStart },
                IsSatisfied = p => FallsRight(p.GetList("turns")),
                Hints = new[]
                {
                    "Turn the five leaves until light falls only on the three circles of the big screen. Tap a leaf to turn it.",
                    "Light comes through only where all five leaves have a hole in the same place. Take one leaf at a time, and turn it until it has a hole at all three circles.",
                },
                Next = NextLeaf,
            },
            new PuzzleDefinition
            {
                Id = Hanging, Title = "The Hanging Choir", Requires = new[] { Leaves },
                Initial = { ["birds"] = BirdsStart },
                IsSatisfied = p => IsLevel(p.GetList("birds")),
                Hints = new[]
                {
                    "Make every beam hang straight. Tap two birds, and they change places. The dots show how heavy a bird is.",
                    "A bird pulls harder when it hangs further out. Count the marks on the arm and multiply them by the dots: both sides must give the same number. The heaviest bird, with 7 dots, belongs on the far right.",
                },
                Next = NextBirds,
            },
            new PuzzleDefinition
            {
                Id = Round, Title = "The Round", Requires = new[] { Hanging },
                Initial = { ["turns"] = RoundStart },
                IsSatisfied = p => IsRound(p.GetList("turns")),
                Hints = new[]
                {
                    "Turn the four inner rings until each of the 16 places at the edge has exactly one gold note. Tap a ring to turn it one step.",
                    "Look at the edge: a light means one note, and that is right. A cross means too many notes, and dark means none. The outer ring does not turn. The gold bell lets you hear the song.",
                },
                Next = NextSong,
            },
            new PuzzleDefinition
            {
                Id = Echo, Title = "Answering", Optional = true,
                Initial = { ["first"] = new int[EchoBirds], ["answered"] = new[] { 0 } },
                Solution = { ["answered"] = new[] { 1 } },
                Hints = new[]
                {
                    "Choose which birds sing first, so that all nine sing together on the fourth beat. Tap the birds, then pull the cord.",
                    "A bird sings when exactly one of its neighbours sang just before. With two or more it stays quiet. Neighbours are joined by a twig. Pull the cord and watch what happens, then change one bird.",
                },
                Next = NextSinger,
            },
        });

        // --- The next move. All answers are looked for once, when somebody asks.

        static List<int[]> leafTurns, hangings, rounds, beginnings;

        static Advice NextLeaf(Puzzle p) => Advice.Places(p, "turns", Advice.Nearest(leafTurns ??= AllTurns(), p.GetList("turns")), 4,
            (leaf, taps) => $"Tap the {Words.Nth(leaf)} leaf from the left {Words.Times(taps)}.");

        static Advice NextBirds(Puzzle p)
        {
            var birds = p.GetList("birds");
            var answer = Advice.Nearest(hangings ??= AllHangings(), birds);
            var moves = new List<(string, string, int[])>();
            for (var perch = PerchCount - 1; perch >= 0; perch--)
            {
                if (birds[perch] == answer[perch]) continue;
                var (here, wanted) = (birds[perch], answer[perch]);
                birds = birds.Select(b => b == here ? wanted : b == wanted ? here : b).ToArray();
                moves.Add(($"Tap the bird with {Words.Of(wanted, "dot")}, then the bird with {Words.Of(here, "dot")}. They change places.", "birds", birds));
            }
            return Advice.First(moves);
        }

        static Advice NextSong(Puzzle p) => Advice.Places(p, "turns", Advice.Nearest(rounds ??= AllRounds(), p.GetList("turns")), Beats,
            (song, by) => Words.Ring($"the {new[] { "outer", "second", "third", "fourth", "inner" }[song]} ring{(song < 4 ? " from outside" : "")}", by, Beats, true));

        /// <summary>What to call the nine birds in words.</summary>
        static readonly string[] EchoNames =
        {
            "the bird at the very top", "the left bird in the second row", "the right bird in the second row", "the middle bird in the third row", "the right bird in the bottom row",
            "the right bird in the third row", "the left bird in the third row", "the left bird in the bottom row", "the middle bird in the bottom row",
        };

        static Advice NextSinger(Puzzle p)
        {
            var first = p.GetList("first");
            return Advice.First(Advice.PlaceMoves(first, "first", Advice.Nearest(beginnings ??= AllBeginnings(), first), 2,
                    (bird, _) => $"Tap {EchoNames[bird]}. It {(first[bird] == 0 ? "must sing first" : "must not sing first")}.")
                .Append(("The right birds are chosen. Pull the cord.", "answered", new[] { 1 })).ToList());
        }

        // --- Places. Everything stands on platforms between the trees, high above the ground.

        public const float ForestFloor = -7.5f;

        public static readonly string[] OnTheSecond = { "bridge_1", "hall", "hanging", "echo_bridge", "echo", "rail", "hall_east", "hall_north" }, OnTheThird = { "bridge_2", "round_south", "round", "round_west", "round_east", "round_north", "bridge_3", "porch" };

        /// <summary>The platforms: the middle, and how far they reach.</summary>
        public static readonly (string id, float x, float z, float radius)[] Decks =
        {
            ("start", 0f, -29f, 4f), ("leaves", 0f, -17f, 5.4f), ("nest", 9.6f, -20.5f, 2.6f), ("hall", 0f, -1f, 6.2f), ("echo", -12.4f, 0.6f, 4.2f), ("round", 0f, 16f, 6.4f), ("porch", 0f, 29f, 4.4f),
        };

        /// <summary>The bridges between them, from edge to edge. A name means that it is missing until that puzzle is solved.</summary>
        public static readonly (Vector3 from, Vector3 to, string opens)[] Spans =
        {
            (new Vector3(0f, 0f, -25.4f), new Vector3(0f, 0f, -22f), null), (new Vector3(4.7f, 0f, -18.7f), new Vector3(7.5f, 0f, -19.7f), null),
            (new Vector3(0f, 0f, -12f), new Vector3(0f, 0f, -6.8f), Leaves), (new Vector3(-5.8f, 0f, -0.2f), new Vector3(-8.4f, 0f, 0.1f), null),
            (new Vector3(0f, 0f, 4.8f), new Vector3(0f, 0f, 10f), Hanging), (new Vector3(0f, 0f, 22f), new Vector3(0f, 0f, 25f), Round),
        };

        public static WaypointGraph CreateWaypoints()
        {
            var graph = new WaypointGraph();
            Vector3 P(float x, float z, float y = 0f) => new Vector3(x, y, z);
            graph.Add("start", P(0f, -29.6f)).Face = P(0f, -17f, 1.8f);
            graph.Add("landing", P(0f, -20.8f), "start").Face = P(-3.4f, -14.4f, 1.8f);
            graph.Add("leaves", P(-1.2f, -17.2f), "landing").Face = P(-3.6f, -14f, 1.9f);
            graph.Add("nest_bridge", P(4.1f, -18.5f), "landing", "leaves").Face = P(10.8f, -21f, 0.5f);
            graph.Add("nest", P(8.7f, -20.1f), "nest_bridge").Face = P(10.8f, -21f, 0.5f);
            graph.Add("bridge_1", P(0f, -9.4f), "leaves", "landing").Face = P(0f, 0f, 2f);
            graph.Add("hall", P(0f, -5f), "bridge_1").Face = P(0f, 3f, 2.2f);
            graph.Add("hanging", P(0f, -2.6f), "hall").Face = P(0f, 3.4f, 2.4f);
            graph.Add("rail", P(4.2f, -2.4f), "hall", "hanging").Face = P(8f, -2f, 1.2f);
            graph.Add("echo_bridge", P(-4.8f, -0.6f), "hall", "hanging").Face = P(-12f, 0.6f, 1.6f);
            graph.Add("echo", P(-11.2f, 0.3f), "echo_bridge").Face = P(-15f, 0.9f, 1.7f);
            graph.Add("bridge_2", P(0f, 7.4f)).Face = P(0f, 16f, 1.6f);
            graph.Add("round_south", P(0f, 11.2f), "bridge_2").Face = P(0f, 16f, 0.6f);
            graph.Add("round_east", P(4.8f, 14.6f), "round_south").Face = P(7f, 13.6f, 1.2f);
            graph.Add("round_west", P(-4.8f, 14.6f), "round_south").Face = P(-7f, 13.6f, 1.2f);
            graph.Add("round", P(0f, 12.6f), "round_south").Face = P(0f, 16f, 0.6f);
            graph.Add("round_north", P(4f, 19.4f), "round_east").Face = P(0f, 29f, 2f);
            graph.Add("bridge_3", P(0f, 21.4f), "round_north").Face = P(0f, 31f, 2f);
            graph.Add("porch", P(0f, 26.2f), "bridge_3").Face = P(0f, 31f, 2f);
            graph.Add("portal", P(0f, 28.6f), "porch");
            // From the hall one walks around the frame of the hanging choir, on either side.
            graph.Add("hall_east", P(3.95f, 2.9f), "rail").Face = P(0f, 16f, 1.6f);
            graph.Add("hall_north", P(0f, 4.6f), "hall_east", "bridge_2").Face = P(0f, 16f, 1.6f);
            foreach (var id in OnTheSecond.Concat(OnTheThird).Append("portal")) graph[id].Open = false;
            return graph;
        }
    }
}
