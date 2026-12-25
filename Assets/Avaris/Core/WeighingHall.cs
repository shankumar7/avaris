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
                    "The door is held by the golden bolt in the frame beside it. The frame is open on one side.",
                    "Every block slides only along its own length. The bolt has to leave to the right, so work backwards: what stands in its row, and what stops that from moving?",
                    "From the first arrangement: " + DescribeBolt() + ". The turned stone puts everything back.",
                },
            },
            new PuzzleDefinition
            {
                Id = Balance, Title = "The Great Scales", Requires = new[] { Bolt },
                Initial = { ["places"] = new int[6] },
                IsSatisfied = p => Scales.IsLevel(p.GetList("places")),
                Hints = new[]
                {
                    "All six stones belong on the scales. The gold weight is already there and cannot be moved.",
                    "The needle counts: each mark is one measure. Lay the stones on one at a time and you will know what each of them weighs.",
                    "West, with the gold: the mountain, the star and the seed. East: the eye, the water and the gate.",
                },
            },
            new PuzzleDefinition
            {
                Id = Ledger, Title = "The Ledger", Requires = new[] { Balance },
                Initial = { ["seats"] = LedgerStart },
                Solution = { ["seats"] = LedgerAnswer },
                Hints = new[]
                {
                    "Five seats, six signs. The hall itself says how to write them, and which one was never worth writing.",
                    "The lightest stands in the west. The scales still move: use them to measure each stone against the gold, which weighs six. Leave out the hollow one.",
                    "From left to right: eye, star, water, mountain, gate.",
                },
            },
            new PuzzleDefinition
            {
                Id = Seeds, Title = "Four Seeds", Optional = true,
                Initial = { ["found"] = new int[4] },
                Solution = { ["found"] = new[] { 1, 1, 1, 1 } },
                Hints = new[]
                {
                    "Four small seeds are carved where nobody would stop to weigh them.",
                    "Two are in the first room, one is behind the scales, one is in the last room. All are low, and none faces the way you came.",
                    "On the west wall behind where you entered. On the back of the first eastern column. On the far side of the foot of the scales. On the east wall beside the portal.",
                },
            },
        });

        static string DescribeBolt()
        {
            // Names a block by its place, because the blocks carry no signs.
            string Name(int block) => block == 0 ? "the bolt" : (Frame.Blocks[block].Upright ? "the upright block in column " : "the lying block in row ") + (Frame.Blocks[block].Line + 1);
            var state = (int[])Frame.Start.Clone();
            var steps = new List<string>();
            foreach (var (block, to) in Frame.Solve(Frame.Start))
            {
                var by = to - state[block];
                var direction = Frame.Blocks[block].Upright ? (by > 0 ? "up" : "down") : (by > 0 ? "right" : "left");
                var twins = Enumerable.Range(0, Frame.Blocks.Length)
                    .Where(i => Frame.Blocks[i].Upright == Frame.Blocks[block].Upright && Frame.Blocks[i].Line == Frame.Blocks[block].Line).OrderBy(i => state[i]).ToList();
                var which = twins.Count < 2 ? "" : Frame.Blocks[block].Upright ? (twins[0] == block ? " (lower)" : " (upper)") : (twins[0] == block ? " (left)" : " (right)");
                steps.Add($"{Name(block)}{which} {direction} {System.Math.Abs(by)}");
                state[block] = to;
            }
            return string.Join("; ", steps) + ". Rows count from the bottom, columns from the left";
        }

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
