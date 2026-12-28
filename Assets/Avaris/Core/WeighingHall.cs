using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Avaris.Core
{
    /// <summary>
    /// Rules and layout of level 1-2: free the bolt of the first door, balance the great scales, then write down
    /// what the scales taught. The last puzzle can only be answered by someone who measured.
    /// </summary>
    public static class WeighingHall
    {
        public const string LevelId = "1-2";
        public const string Bolt = "bolt", Balance = "balance", Ledger = "ledger", Seeds = "seeds";

        // --- 1. The Bolt

        public static readonly SlidingBlocks Frame = new SlidingBlocks(5,
            (false, 2, 2, 1), (false, 0, 2, 3), (false, 3, 3, 2), (true, 3, 2, 1), (false, 4, 2, 0), (true, 0, 2, 1), (false, 4, 2, 2), (true, 2, 2, 0));

        // --- 2. The Great Scales. An eye and a water weigh as much as a gate, as a tablet says.

        public static readonly string[] Signs = { "eye", "water", "gate", "mountain", "star", "seed" };
        public static readonly BalanceScale Scales = new BalanceScale(6, 3, 8, 11, 9, 6, 1);

        // --- 3. The Ledger: five seats, lightest in the west. The hollow seed is left out.

        public static readonly int[] LedgerAnswer = Enumerable.Range(0, Signs.Length).Where(i => Signs[i] != "seed").OrderBy(i => Scales.Weights[i]).ToArray();
        public static readonly int[] LedgerStart = { 2, 0, 5, 1, 3 };

        // --- Optional: four seeds hidden in the hall.

        public static readonly Vector3[] HiddenSeeds =
        {
            new Vector3(-8.94f, 1f, -25.2f), new Vector3(5.5f, 1.1f, -20.96f), new Vector3(0f, 0.55f, 2.42f), new Vector3(8.94f, 0.7f, 15.4f),
        };

        public static readonly LevelRules Rules = new LevelRules
        {
            Id = LevelId, CreatePuzzles = CreatePuzzles, CreateWaypoints = CreateWaypoints,
            OptionalAt = { [Seeds] = "niche" },
            Farewell = "The ledger is closed. Whoever kept it walked out into the evening and left the lamps to someone else.",
        };

        public static PuzzleSet CreatePuzzles() => new PuzzleSet(new[]
        {
            new PuzzleDefinition
            {
                Id = Bolt, Title = "The Bolt",
                Initial = { ["blocks"] = Frame.Start },
                IsSatisfied = p => Frame.IsFree(p.GetList("blocks")),
                Hints = new[]
                {
                    "Slide the blocks out of the way, so that the golden bolt can slide out to the right. Drag a block to move it.",
                    "A lying block moves only left and right, a standing one only up and down. Look what is in front of the golden bolt, and make room for that first. The open gold ring beside it starts the puzzle again.",
                },
                Next = p => Frame.Next(p, "blocks", "block", "the golden bolt"),
            },
            new PuzzleDefinition
            {
                Id = Balance, Title = "The Great Scales", Requires = new[] { Bolt },
                Initial = { ["places"] = new int[6] },
                IsSatisfied = p => Scales.IsLevel(p.GetList("places")),
                Hints = new[]
                {
                    "Lay all six stones on the scales so that both sides are equally heavy. Tap a stone to move it: first to the left pan, then to the right pan, then back.",
                    "The needle shows how much heavier one side is: one mark is 1. The gold weight on the left is 6 and always stays there. Try one stone alone and you will know its weight.",
                },
                Next = NextStone,
            },
            new PuzzleDefinition
            {
                Id = Ledger, Title = "The Ledger", Requires = new[] { Balance },
                Initial = { ["seats"] = LedgerStart },
                Solution = { ["seats"] = LedgerAnswer },
                Hints = new[]
                {
                    "Turn the five drums until the stones stand in order of weight. The lightest is on the left and the heaviest on the right.",
                    "There are six signs but only five places: leave out the seed, because that stone is hollow. If you forgot a weight, go back to the scales. They still move.",
                },
                Next = p => Advice.Places(p, "seats", LedgerAnswer, Signs.Length, (seat, taps) => $"Tap the {Words.Nth(seat)} drum from the left {Words.Times(taps)}. It must show {Words.Sign(Signs[LedgerAnswer[seat]])}."),
            },
            new PuzzleDefinition
            {
                Id = Seeds, Title = "Four Seeds", Optional = true,
                Initial = { ["found"] = new int[4] },
                Solution = { ["found"] = new[] { 1, 1, 1, 1 } },
                Hints = new[]
                {
                    "Find four small seeds that are carved into the stone, and touch each one. A seed looks like a drop with a dot.",
                    "Two are in the first room, one is behind the big scales and one is in the last room. They are all near the floor, on the sides that you do not see when you walk in.",
                },
                Next = p => Advice.Places(p, "found", new[] { 1, 1, 1, 1 }, 2, (seed, _) => SeedPlaces[seed] + " Touch the small seed there."),
            },
        });

        // --- The next move

        /// <summary>The first three stones belong in the east, the others with the gold in the west.</summary>
        static readonly int[] BalanceAnswer = { 2, 2, 2, 1, 1, 1 };

        static Advice NextStone(Puzzle p) => Advice.Places(p, "places", BalanceAnswer, 3,
            (stone, taps) => $"Tap the stone with {Words.Sign(Signs[stone])} {Words.Times(taps)}. It must lie in the {(BalanceAnswer[stone] == 1 ? "left" : "right")} pan.");

        static readonly string[] SeedPlaces =
        {
            "Go back to where you came in and look at the left wall of the first room, low down.", "Walk past the first column on the right in the first room, turn round and look at its back.",
            "Walk round the big scales and look at the back of their stone foot, low down.", "Look at the right wall of the last room, low down, near the light.",
        };

        /// <summary>Places that can be reached once the first and the second door are open.</summary>
        public static readonly string[] BeyondBolt = { "hall", "hall_west", "hall_east", "behind", "alcove" };
        public static readonly string[] BeyondBalance = { "archive", "ledger", "order", "niche" };

        public static WaypointGraph CreateWaypoints()
        {
            var graph = new WaypointGraph();
            Vector3 P(float x, float z, float y = 0f) => new Vector3(x, y, z);
            graph.Add("start", P(0f, -24f)).Face = P(0f, -9f, 2f);
            graph.Add("entry", P(0f, -17f), "start").Face = P(0f, -9f, 2f);
            graph.Add("corner", P(-6.6f, -24.4f), "start").Face = P(-9f, -25.2f, 1f);
            graph.Add("column", P(4.7f, -18f), "entry").Face = P(5.5f, -21f, 1f);
            graph.Add("welcome", P(-4f, -13f), "entry").Face = P(-4f, -9.6f, 1.2f);
            graph.Add("bolt", P(4.6f, -13f), "entry").Face = P(4.6f, -9f, 1.9f);
            graph.Add("hall", P(0f, -5.4f), "entry").Face = P(0f, 0f, 2.4f);
            graph.Add("hall_west", P(-6f, -2f), "hall").Face = P(-9f, -2f, 1.4f);
            graph.Add("hall_east", P(6f, -2f), "hall").Face = P(9f, -2f, 1.4f);
            graph.Add("behind", P(0f, 4.6f), "hall_west", "hall_east").Face = P(0f, 2.4f, 0.8f);
            graph.Add("alcove", P(5.6f, 3.6f), "hall_east", "behind").Face = P(5.4f, 6f, 1.2f);
            graph.Add("archive", P(0f, 9.4f), "behind").Face = P(0f, 16f, 2.2f);
            graph.Add("ledger", P(-5f, 11.6f), "archive").Face = P(-5.7f, 16.6f, 1.6f);
            graph.Add("order", P(5.2f, 10f), "archive").Face = P(9f, 10f, 1.4f);
            graph.Add("niche", P(5.6f, 13.6f), "order", "archive").Face = P(8.9f, 15.4f, 0.9f);
            graph.Add("portal", P(0f, 13.2f), "archive").Open = false;
            foreach (var id in BeyondBolt.Concat(BeyondBalance)) graph[id].Open = false;
            return graph;
        }
    }
}
