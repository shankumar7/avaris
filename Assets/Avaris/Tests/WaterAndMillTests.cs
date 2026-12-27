using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Mill = Avaris.Core.QuietMill;
using Water = Avaris.Core.StillWater;

namespace Avaris.Core.Tests
{
    public class WaterAndMillTests
    {
        // --- 2-3 Still Water

        [Test]
        public void The_four_figures_fit_the_stones_in_one_way_only()
        {
            var answer = Water.AllHalves().Single();
            Assert.IsTrue(Water.ShowsAll(answer));
            var shows = Enumerable.Range(0, 4).Select(stone => (from turns in Enumerable.Range(0, 4) from sunk in Enumerable.Range(0, Water.Depths)
                let figure = Water.FigureOf(stone, turns, sunk) where figure >= 0 select Water.Figures[figure].name).OrderBy(n => n).ToArray()).ToArray();
            // Three can show the eye. One of them can show nothing else, which decides the other two.
            Assert.AreEqual(new[] { "eye", "hourglass" }, shows[0]);
            Assert.AreEqual(new[] { "eye" }, shows[1]);
            Assert.AreEqual(new[] { "eye", "moth" }, shows[2]);
            Assert.AreEqual(new[] { "leaf" }, shows[3]);
        }

        [Test]
        public void No_stone_shows_a_figure_at_first()
        {
            for (var stone = 0; stone < 4; stone++) Assert.AreEqual(-1, Water.FigureOf(stone, Water.HalvesStart[stone * 2], Water.HalvesStart[stone * 2 + 1]));
        }

        [Test]
        public void A_stone_turns_with_the_clock()
        {
            // The full upper edge of the first stone goes to its right side.
            Assert.IsTrue(Enumerable.Range(0, 5).All(i => Water.HasPlate(0, 0, 0, i)));
            Assert.IsTrue(Enumerable.Range(0, 5).All(i => Water.HasPlate(0, 1, i, 4)));
            Assert.IsTrue(Enumerable.Range(0, 5).All(i => Water.HasPlate(0, 2, 4, i)));
            Assert.IsTrue(Enumerable.Range(0, 5).All(i => Water.HasPlate(0, 3, i, 0)));
        }

        [Test]
        public void Doing_what_the_hint_for_the_half_figures_says_solves_it()
        {
            var state = (int[])Water.HalvesStart.Clone();
            var stones = Hint(Water.Rules, Water.Halves).Split(':')[1].Split(';');
            Assert.AreEqual(4, stones.Length);
            for (var i = 0; i < 4; i++)
                foreach (var (what, at, of) in new[] { ("tap the stone ", i * 2, 4), ("its wheel ", i * 2 + 1, Water.Depths) })
                {
                    var from = stones[i].IndexOf(what);
                    if (from < 0) continue;
                    var times = stones[i].Substring(from + what.Length);
                    state[at] = (state[at] + (times.StartsWith("once") ? 1 : times.StartsWith("twice") ? 2 : 3)) % of;
                }
            Assert.IsTrue(Water.ShowsAll(state));
        }

        [Test]
        public void The_knots_take_seven_turns_and_the_kept_answer_is_as_short_as_any()
        {
            var places = Water.KnotsStart;
            Assert.IsFalse(Water.IsStill(places));
            foreach (var knot in Water.KnotsAnswer) places = Water.Turn(places, knot);
            Assert.IsTrue(Water.IsStill(places));
            Assert.AreEqual(7, Water.KnotsAnswer.Length);
            Assert.AreEqual(7, Water.SolveKnots(Water.KnotsStart).Count);
        }

        [Test]
        public void Four_turns_of_a_knot_change_nothing_and_no_stone_is_ever_lost()
        {
            for (var knot = 0; knot < Water.KnotAt.Length; knot++)
            {
                var places = Water.KnotsStart;
                for (var i = 0; i < 4; i++)
                {
                    places = Water.Turn(places, knot);
                    Assert.AreEqual(Water.KnotsStart.OrderBy(p => p), places.OrderBy(p => p));
                    if (i < 3) Assert.AreEqual(4, Water.Carries(knot).Length);
                }
                Assert.AreEqual(Water.KnotsStart, places);
            }
            // Every place is carried by some knot, and only the middle one crosses the line.
            Assert.AreEqual(Enumerable.Range(0, 16), Enumerable.Range(0, 5).SelectMany(Water.Carries).Distinct().OrderBy(p => p));
            Assert.AreEqual(new[] { 2 }, Enumerable.Range(0, 5).Where(k => Water.Carries(k).Any(p => p < 8) && Water.Carries(k).Any(p => p >= 8)));
        }

        [Test]
        public void The_two_walkers_can_meet_from_anywhere()
        {
            var worst = 0;
            for (var you = 0; you < 25; you++)
                for (var twin = 0; twin < 25; twin++)
                {
                    if (!Water.HasNear(you) || !Water.HasFar(twin)) continue;
                    var way = Water.SolveDouble(you, twin);
                    Assert.IsNotNull(way, $"from {you} and {twin}");
                    worst = System.Math.Max(worst, way.Count);
                }
            Assert.AreEqual(18, Water.SolveDouble(Water.Entry, Water.Entry).Count);
            Assert.AreEqual(18, worst, "walking wrong never makes it longer than at the beginning");
        }

        [Test]
        public void The_other_walker_keeps_to_its_own_stones()
        {
            Assert.AreEqual(Water.Cell(1, 0), Water.Answer(Water.Entry, Water.Entry, Water.Cell(1, 0)), "the same way to the side");
            Assert.AreEqual(Water.Cell(2, 1), Water.Answer(Water.Entry, Water.Entry, Water.Cell(2, 1)), "toward the line together");
            Assert.AreEqual(Water.Cell(4, 1), Water.Answer(Water.Cell(4, 1), Water.Cell(3, 1), Water.Cell(4, 1)), "not over the edge onto the next row");
            Assert.AreEqual(Water.Cell(2, 0), Water.Answer(Water.Cell(2, 0), Water.Cell(3, 2), Water.Cell(4, 2)), "it waits where it has no stone");
            Assert.AreEqual(Water.Entry, Water.Answer(Water.Entry, Water.Cell(0, 0), Water.Cell(4, 4)), "only a step is answered");
        }

        [Test]
        public void The_way_over_the_stones_is_the_way_of_the_rules()
        {
            var graph = Water.CreateWaypoints();
            foreach (var point in graph.All) point.Open = true;
            for (var a = 0; a < 25; a++)
                for (var b = 0; b < 25; b++)
                    if (Water.HasNear(a) && Water.HasNear(b))
                        Assert.AreEqual(Water.AreBeside(a, b), graph[Water.StonePoint(a)].Links.Contains(graph[Water.StonePoint(b)]));
            Assert.AreEqual(Water.NearPlace(Water.Meeting).X, Water.FarPlace(Water.Meeting).X);
            Assert.AreEqual(Water.Line, (Water.NearPlace(Water.Meeting).Z + Water.FarPlace(Water.Meeting).Z) * 0.5f, 1e-4f);
        }

        // --- 2-4 The Quiet Mill

        [Test]
        public void The_stream_is_never_lost_and_one_setting_shares_it_rightly()
        {
            Assert.AreEqual(Mill.Stream, Mill.Owed.Sum());
            Assert.AreEqual(1, Mill.AllShares().Count);
            var random = new System.Random(4);
            for (var i = 0; i < 200; i++)
            {
                var flow = Mill.Flow(Enumerable.Range(0, Mill.WeirCount).Select(_ => random.Next(3)).ToArray());
                Assert.AreEqual(Mill.Stream, flow.Skip(Mill.WeirCount).Sum());
            }
            Assert.IsFalse(Mill.IsShared(Mill.WeirsStart));
        }

        [Test]
        public void Every_weir_matters_in_the_answer()
        {
            var answer = Mill.AllShares()[0];
            Assert.IsTrue(Mill.Flow(answer).All(w => w > 0));
            StringAssert.EndsWith("half, half, half, half.", Hint(Mill.Rules, Mill.Weirs));
        }

        [Test]
        public void Seven_wheels_drive_the_mill_in_one_way()
        {
            var train = Mill.AllTrains().Single();
            Assert.AreEqual(Mill.SpareWheels, train.Sum());
            var turning = Mill.Turning(train);
            foreach (var a in Enumerable.Range(0, Mill.Pegs.Length))
                foreach (var b in Enumerable.Range(0, Mill.Pegs.Length))
                    if (Mill.Touch(a, b) && turning[a] != 0 && turning[b] != 0) Assert.AreEqual(-turning[a], turning[b]);
        }

        [Test]
        public void Three_wheels_that_all_touch_block_each_other()
        {
            var wheels = new int[Mill.Pegs.Length];
            wheels[Mill.Peg(3, 3)] = 1;
            Assert.AreEqual(-1, Mill.Turning(wheels)[Mill.Peg(3, 3)]);
            wheels[Mill.Peg(3, 4)] = 1;
            Assert.IsEmpty(Mill.Turning(wheels));
            Assert.IsFalse(Mill.Drives(wheels));
        }

        [Test]
        public void A_wheel_hangs_only_on_a_free_peg_and_there_are_seven()
        {
            var wheels = new int[Mill.Pegs.Length];
            Assert.IsNull(Mill.Place(wheels, Mill.Shaft));
            Assert.IsNull(Mill.Place(wheels, Mill.Broken[0]));
            var free = Enumerable.Range(0, Mill.Pegs.Length).Where(Mill.IsFree).ToArray();
            foreach (var peg in free.Take(7)) wheels = Mill.Place(wheels, peg);
            Assert.IsNull(Mill.Place(wheels, free[7]));
            Assert.AreEqual(6, Mill.Place(wheels, free[0]).Sum(), "taking one off is always possible");
        }

        [Test]
        public void One_drum_brings_the_cart_home_and_every_run_ends()
        {
            var pegs = Mill.AllDrums().Single();
            Assert.AreEqual(21, Mill.Run(pegs).Count, "twenty steps");
            Assert.IsFalse(Mill.ComesHome(Mill.DrumStart));
            for (var n = 0; n < 1024; n++)
            {
                var way = Mill.Run(Enumerable.Range(0, 5).Select(i => n >> i * 2 & 3).ToArray());
                Assert.Less(way.Count, 60);
                Assert.IsTrue(way.All(p => !Mill.IsWall(p.x, p.y)));
                for (var i = 1; i < way.Count; i++) Assert.LessOrEqual(System.Math.Abs(way[i].x - way[i - 1].x) + System.Math.Abs(way[i].y - way[i - 1].y), 1);
            }
        }

        [Test]
        public void The_long_count_can_be_finished_from_anywhere()
        {
            Assert.AreEqual(10, Mill.SolveCount(Mill.CountStart).Count);
            for (var a = 0; a < 5; a++)
                for (var b = 0; b < 6; b++)
                    for (var c = 0; c < 7; c++) Assert.LessOrEqual(Mill.SolveCount(new[] { a, b, c, 3 }).Count, 10);
            Assert.AreEqual(new[] { 2, 5, 6, 1 }, Mill.Crank(new[] { 1, 5, 5, 1 }));
            Assert.AreEqual(new[] { 1, 5, 5, 2 }, Mill.Lift(new[] { 1, 5, 5, 1 }, 2));
            Assert.AreEqual(new[] { 1, 5, 5, 3 }, Mill.Lift(new[] { 1, 5, 5, 1 }, 1));
        }

        static string Hint(LevelRules rules, string puzzle) => rules.CreatePuzzles()[puzzle].Definition.Hints[2];

        [Test]
        public void The_last_hints_read_as_sentences()
        {
            foreach (var rules in new[] { Water.Rules, Mill.Rules })
                foreach (var puzzle in rules.CreatePuzzles().All)
                {
                    TestContext.WriteLine($"{puzzle.Id}: {puzzle.Definition.Hints[2]}");
                    Assert.IsTrue(puzzle.Definition.Hints.All(h => h.EndsWith(".") && !h.Contains("  ") && h.Length < 330), puzzle.Id);
                }
        }
    }
}
