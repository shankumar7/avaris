using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;

namespace Avaris.Core.Tests
{
    public class ChapterOneTests
    {
        static IEnumerable<int[]> Permutations(int n) => n == 0 ? new[] { new int[0] }
            : Permutations(n - 1).SelectMany(p => Enumerable.Range(0, n).Select(at => p.Take(at).Append(n - 1).Concat(p.Skip(at)).ToArray()));

        // --- Every level

        [TestCaseSource(typeof(LevelRules), nameof(LevelRules.All))]
        public void Levels_are_well_formed(LevelRules level)
        {
            var set = level.CreatePuzzles();
            Assert.IsTrue(set.All.All(p => !p.Solved && p.Definition.Hints.All(h => h.Length > 10)));
            Assert.IsNotNull(set.Current);
            Assert.IsNotEmpty(level.Farewell);
            var graph = level.CreateWaypoints();
            foreach (var point in graph.All)
                Assert.AreEqual(point.Open, graph.Route(graph["start"], point).Count > 0, point.Id);
            foreach (var point in graph.All) point.Open = true;
            foreach (var point in graph.All) Assert.IsNotEmpty(graph.Route(graph["start"], point), point.Id);
            foreach (var optional in level.OptionalAt)
            {
                Assert.IsTrue(set[optional.Key].Definition.Optional);
                Assert.IsNotNull(graph[optional.Value]);
            }
        }

        [Test]
        public void Puzzle_names_are_unique_across_levels()
        {
            // Hints that were read are stored by puzzle name alone.
            var ids = LevelRules.All.SelectMany(l => l.CreatePuzzles().All.Select(p => p.Id)).ToList();
            Assert.AreEqual(ids.Count, ids.Distinct().Count());
        }

        // --- 1-2

        [Test]
        public void The_bolt_comes_free_and_takes_planning()
        {
            var moves = WeighingHall.Frame.Solve(WeighingHall.Frame.Start);
            Assert.That(moves.Count, Is.InRange(7, 12));
            var puzzle = WeighingHall.CreatePuzzles()[WeighingHall.Bolt];
            var state = puzzle.GetList("blocks");
            foreach (var (block, to) in moves)
            {
                Assert.IsFalse(puzzle.Solved);
                state[block] = to;
                puzzle.Set("blocks", state);
            }
            Assert.IsTrue(puzzle.Solved);
        }

        [Test]
        public void Blocks_never_overlap_at_the_start()
        {
            foreach (var board in new[] { WeighingHall.Frame, GranaryOfHours.Stack })
            {
                var cells = Enumerable.Range(0, board.Blocks.Length).SelectMany(b => board.Cells(board.Start, b)).ToList();
                Assert.AreEqual(cells.Count, cells.Distinct().Count());
                Assert.IsTrue(cells.All(c => c.x >= 0 && c.y >= 0 && c.x < board.Size && c.y < board.Size));
            }
        }

        [Test]
        public void The_scales_balance_in_exactly_one_way()
        {
            var level = Enumerable.Range(0, 64).Select(bits => Enumerable.Range(0, 6).Select(i => 1 + (bits >> i & 1)).ToArray())
                .Where(WeighingHall.Scales.IsLevel).ToList();
            Assert.AreEqual(1, level.Count);
            Assert.AreEqual(new[] { "mountain", "star", "seed" }, Enumerable.Range(0, 6).Where(i => level[0][i] == BalanceScale.West).Select(i => WeighingHall.Signs[i]));
        }

        [Test]
        public void The_tablet_about_the_gate_tells_the_truth()
        {
            int Weight(string sign) => WeighingHall.Scales.Weights[System.Array.IndexOf(WeighingHall.Signs, sign)];
            Assert.AreEqual(Weight("gate"), Weight("eye") + Weight("water"));
            Assert.AreEqual(6, WeighingHall.Scales.Fixed);
        }

        [Test]
        public void The_ledger_follows_the_scales()
        {
            Assert.AreEqual(new[] { "eye", "star", "water", "mountain", "gate" }, WeighingHall.LedgerAnswer.Select(i => WeighingHall.Signs[i]));
        }

        // --- 1-3

        [Test]
        public void Lamps_can_be_lit_from_every_state_and_start_far_from_done()
        {
            for (var bits = 0; bits < 64; bits++)
                Assert.IsNotNull(StreetOfShadows.Grooves.Solve(Enumerable.Range(0, 6).Select(i => bits >> i & 1).ToArray()));
            Assert.AreEqual(5, StreetOfShadows.Grooves.Solve(StreetOfShadows.LampsStart).Count);
            for (var a = 0; a < 6; a++)
                foreach (var b in StreetOfShadows.Grooves.Links[a]) Assert.Contains(a, StreetOfShadows.Grooves.Links[b], "grooves work both ways");
        }

        [Test]
        public void Only_one_hour_brings_all_three_shadows_home()
        {
            var working = new List<(int hour, int a, int b, int c)>();
            for (var hour = 0; hour < StreetOfShadows.Hours; hour++)
            {
                var fits = Enumerable.Range(0, 3).Select(o => Enumerable.Range(0, StreetOfShadows.Notches).Where(n => StreetOfShadows.Touches(o, n, hour)).ToList()).ToList();
                foreach (var a in fits[0]) foreach (var b in fits[1]) foreach (var c in fits[2]) working.Add((hour, a, b, c));
            }
            Assert.AreEqual(new[] { (StreetOfShadows.HourSolution, 3, 1, 4) }, working);
        }

        [Test]
        public void Another_hour_tempts_one_obelisk()
        {
            Assert.IsTrue(Enumerable.Range(0, StreetOfShadows.Hours).Any(h => h != StreetOfShadows.HourSolution
                && Enumerable.Range(0, 3).Any(o => Enumerable.Range(0, 6).Any(n => StreetOfShadows.Touches(o, n, h)))));
        }

        [Test]
        public void Sunlight_moves_smoothly_and_always_shines_down()
        {
            for (var hour = 0f; hour < 8f; hour += 0.05f)
            {
                Assert.Less(StreetOfShadows.Sunlight(hour).Y, -0.3f);
                Assert.AreEqual(1f, StreetOfShadows.Sunlight(hour).Length(), 1e-4);
                Assert.Less(Vector3.Distance(StreetOfShadows.Sunlight(hour), StreetOfShadows.Sunlight(hour + 0.05f)), 0.16f);
            }
            Assert.Less(Vector3.Distance(StreetOfShadows.Sunlight(-1), StreetOfShadows.Sunlight(7)), 1e-4f);
        }

        [Test]
        public void The_tablets_name_exactly_one_order()
        {
            var orders = Permutations(5).Select(p => p.Select(i => StreetOfShadows.Families[i]).ToArray()).Where(StreetOfShadows.AgreesWithTablets).ToList();
            Assert.AreEqual(120, Permutations(5).Count());
            Assert.AreEqual(1, orders.Count);
            Assert.AreEqual(StreetOfShadows.NamesAnswer, orders[0]);
        }

        [Test]
        public void The_knocking_game_accepts_its_song()
        {
            var entered = new int[0];
            foreach (var door in new[] { 3, 0, 2 }.Concat(StreetOfShadows.KnockOrder)) entered = SequenceTracker.Push(StreetOfShadows.KnockOrder, entered, door);
            Assert.AreEqual(StreetOfShadows.KnockOrder, entered);
        }

        // --- 1-4

        [Test]
        public void The_sand_can_be_halved()
        {
            var moves = GranaryOfHours.Measures.Solve(GranaryOfHours.SandStart, GranaryOfHours.SandGoal);
            Assert.AreEqual(11, moves.Count);
            var levels = GranaryOfHours.SandStart;
            foreach (var (from, to) in moves)
            {
                levels = GranaryOfHours.Measures.Pour(levels, from, to);
                Assert.AreEqual(12, levels.Sum(), "no sand is lost");
            }
            Assert.AreEqual(GranaryOfHours.SandGoal, levels);
        }

        [Test]
        public void The_channels_deliver_when_every_tile_is_set_right_and_not_before()
        {
            var right = new int[GranaryOfHours.TileEnds.Length];
            Assert.IsTrue(GranaryOfHours.Outlets.All(o => GranaryOfHours.Delivers(right, o)));
            Assert.IsTrue(GranaryOfHours.Carrying(right).All(c => c));
            Assert.IsFalse(GranaryOfHours.Outlets.Any(o => GranaryOfHours.Delivers(GranaryOfHours.TileTurns, o)));
        }

        [Test]
        public void The_builder_really_wasted_nothing()
        {
            // The tablet promises that no channel ends in bare stone.
            var wall = new EnergyNetwork();
            for (var i = 0; i < 20; i++) wall.Place(i % 5, i / 5, GranaryOfHours.TileEnds[i]);
            for (var y = 0; y < 4; y++)
                for (var x = 0; x < 5; x++)
                {
                    var ends = wall.EndsAt(x, y);
                    if ((ends & EnergyNetwork.East) != 0) Assert.AreNotEqual(0, wall.EndsAt(x + 1, y) & EnergyNetwork.West);
                    if ((ends & EnergyNetwork.West) != 0) Assert.AreNotEqual(0, wall.EndsAt(x - 1, y) & EnergyNetwork.East);
                    if ((ends & EnergyNetwork.South) != 0) Assert.IsTrue(y == 3 ? GranaryOfHours.Outlets.Contains(x) : (wall.EndsAt(x, y + 1) & EnergyNetwork.North) != 0);
                    if ((ends & EnergyNetwork.North) != 0) Assert.IsTrue(y == 0 ? x == GranaryOfHours.Inlet : (wall.EndsAt(x, y - 1) & EnergyNetwork.South) != 0);
                }
        }

        [Test]
        public void The_leaning_rings_reach_the_riddles()
        {
            foreach (var ring in GranaryOfHours.RingOrder) Assert.AreEqual(Enumerable.Range(0, 8), ring.OrderBy(i => i));
            var moves = GranaryOfHours.Gears.Solve(GranaryOfHours.RingsStart, GranaryOfHours.RingsGoal);
            Assert.IsNotNull(moves, "the start and the goal must be connected");
            Assert.That(moves.Count, Is.InRange(6, 14));
            Assert.AreEqual(GranaryOfHours.RiddleAnswers, Enumerable.Range(0, 4).Select(r => GranaryOfHours.RingShows(r, GranaryOfHours.RingsGoal[r])));
        }

        [Test]
        public void The_jars_are_the_hardest_frame()
        {
            var moves = GranaryOfHours.Stack.Solve(GranaryOfHours.Stack.Start);
            Assert.Greater(moves.Count, 2 * WeighingHall.Frame.Solve(WeighingHall.Frame.Start).Count);
        }

        [Test]
        public void Levels_ask_for_more_steps_as_they_go_on()
        {
            var hall = WeighingHall.Frame.Solve(WeighingHall.Frame.Start).Count;
            var gate = GateOfAwakening.Shrine.Solve(GateOfAwakening.WeightsStart, GateOfAwakening.WeightsGoal).Count;
            var granary = GranaryOfHours.Measures.Solve(GranaryOfHours.SandStart, GranaryOfHours.SandGoal).Count;
            Assert.Less(gate, hall);
            Assert.Less(hall, granary);
        }
    }
}
