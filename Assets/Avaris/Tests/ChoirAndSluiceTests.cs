using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Choir = Avaris.Core.CanopyChoir;
using Sluice = Avaris.Core.LastSluice;

namespace Avaris.Core.Tests
{
    public class ChoirAndSluiceTests
    {
        // --- 2-5 Canopy Choir

        [Test]
        public void One_way_to_turn_the_leaves_lights_the_marks_and_nothing_else()
        {
            var turns = Choir.AllTurns().Single();
            Assert.IsFalse(Choir.FallsRight(Choir.LeavesStart));
            Assert.IsTrue(turns.All(t => t != 0), "every leaf has to be touched");
            for (var left = 0; left < Choir.LeafCount; left++)
                Assert.IsTrue(Enumerable.Range(0, 25).Any(cell => !Choir.Marked.Contains(cell) && Enumerable.Range(0, Choir.LeafCount).All(l => l == left || Choir.Hole(l, turns[l], cell))), "each leaf holds back some light");
        }

        [Test]
        public void Four_quarters_bring_a_leaf_back_and_one_turns_it_with_the_clock()
        {
            for (var leaf = 0; leaf < Choir.LeafCount; leaf++)
                for (var row = 0; row < 5; row++)
                    for (var column = 0; column < 5; column++)
                    {
                        Assert.AreEqual(Choir.Hole(leaf, 0, row * 5 + column), Choir.Hole(leaf, 4, row * 5 + column));
                        Assert.AreEqual(Choir.Hole(leaf, 0, row * 5 + column), Choir.Hole(leaf, 1, column * 5 + 4 - row), "the top goes to the right");
                    }
        }

        [Test]
        public void One_way_to_hang_the_birds_is_level()
        {
            var birds = Choir.AllHangings().Single();
            CollectionAssert.AreEquivalent(Enumerable.Range(1, 7), birds);
            CollectionAssert.AreEquivalent(Enumerable.Range(1, 7), Choir.BirdsStart);
            Assert.IsTrue(birds.Zip(Choir.BirdsStart, (a, b) => a != b).All(d => d), "no bird hangs rightly by chance");
            Assert.AreEqual(7, birds[6], "what the second hint promises about the topmost beam");
            var perches = Choir.Beams.SelectMany(b => new[] { b.LeftEnd, b.RightEnd }).Where(e => e < 0).Select(e => -1 - e);
            CollectionAssert.AreEquivalent(Enumerable.Range(0, 7), perches);
        }

        [Test]
        public void Five_songs_fill_sixteen_beats_in_one_way()
        {
            Assert.AreEqual(Choir.Beats, Choir.Songs.Sum(s => s.Length));
            var turns = Choir.AllRounds().Single();
            Assert.IsTrue(Choir.Voices(turns).All(v => v == 1));
            Assert.AreEqual(5, Choir.Voices(Choir.RoundStart)[0], "at first all begin together");
            Assert.IsTrue(turns.Skip(1).All(t => t != 0));
        }

        [Test]
        public void One_beginning_makes_all_nine_birds_answer()
        {
            var first = Choir.AllBeginnings().Single();
            Assert.IsFalse(Choir.AllAnswer(new int[Choir.EchoBirds]));
            Assert.AreEqual(4, first.Sum());
            // Going backwards leaves no choice at any beat.
            var all = Enumerable.Range(0, 512).Select(n => Enumerable.Range(0, 9).Select(i => n >> i & 1).ToArray()).ToArray();
            var goal = Enumerable.Repeat(1, 9).ToArray();
            for (var beat = 0; beat < Choir.EchoBeats; beat++) goal = all.Single(a => Choir.Answer(a).SequenceEqual(goal));
            Assert.AreEqual(first, goal);
        }

        // --- 2-6 The Last Sluice

        [Test]
        public void Ten_hearths_fit_in_one_way()
        {
            var yard = Sluice.AllHearths().Single();
            Assert.AreEqual(10, yard.Sum());
            Assert.IsTrue(Enumerable.Range(0, 49).All(c => yard[c] == 0 || !Sluice.IsHouse(c)));
            Assert.IsFalse(Sluice.AreHearths(new int[49]));
            Assert.IsTrue(Sluice.AreHearths(yard.Select(c => c == 1 ? 1 : 2).ToArray()), "swept places do not matter");
            Assert.IsNull(Sluice.Mark(new int[49], 6), "nothing is set on a house");
            for (var row = 0; row < 7; row++) Assert.AreEqual(Sluice.InRow[row], yard.Skip(row * 7).Take(7).Sum());
            for (var column = 0; column < 7; column++) Assert.AreEqual(Sluice.InColumn[column], Enumerable.Range(0, 7).Sum(r => yard[r * 7 + column]));
        }

        [Test]
        public void The_last_gate_can_be_shut_alone_from_everywhere()
        {
            var start = new int[Sluice.GateCount];
            Assert.AreEqual(25, Sluice.SolveGates(start).Count);
            var seen = new HashSet<string>();
            var queue = new Queue<int[]>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var gates = queue.Dequeue();
                if (!seen.Add(string.Concat(gates))) continue;
                Assert.LessOrEqual(gates.Sum(), Sluice.Wedges);
                foreach (var next in Enumerable.Range(0, Sluice.GateCount).Select(g => Sluice.Move(gates, g)).Where(n => n != null)) queue.Enqueue(next);
            }
            Assert.AreEqual(98, seen.Count);
            foreach (var state in seen.Where((_, i) => i % 7 == 0)) Assert.IsNotNull(Sluice.SolveGates(state.Select(c => c - '0').ToArray()));
        }

        [Test]
        public void A_gate_moves_only_in_still_water_and_with_a_wedge()
        {
            Assert.IsNull(Sluice.Move(new int[8], 1));
            Assert.AreEqual(new[] { 1, 1, 0, 0, 0, 0, 0, 0 }, Sluice.Move(new[] { 1, 0, 0, 0, 0, 0, 0, 0 }, 1));
            Assert.IsNull(Sluice.Move(new[] { 1, 1, 1, 1, 0, 0, 0, 0 }, 4), "no fifth wedge");
            Assert.IsNull(Sluice.Move(new[] { 0, 1, 0, 0, 0, 0, 0, 0 }, 1), "nor opened against the water");
        }

        [Test]
        public void One_way_to_lay_the_planks_joins_all_posts()
        {
            var planks = Sluice.AllBridges().Single();
            Assert.IsTrue(Sluice.IsOneWay(planks));
            for (var a = 0; a < planks.Length; a++)
                for (var b = 0; b < planks.Length; b++)
                {
                    Assert.AreEqual(Sluice.Cross(a, b), Sluice.Cross(b, a));
                    if (Sluice.Cross(a, b)) Assert.IsTrue(planks[a] == 0 || planks[b] == 0);
                }
            // The list of spans is exactly every pair of posts in one line with none between.
            var pairs = new List<(int, int)>();
            for (var a = 0; a < Sluice.Posts.Length; a++)
                for (var b = a + 1; b < Sluice.Posts.Length; b++)
                {
                    var (p, q) = (Sluice.Posts[a], Sluice.Posts[b]);
                    bool Within(int v, int m, int n) => System.Math.Min(m, n) <= v && v <= System.Math.Max(m, n);
                    if ((p.x == q.x || p.y == q.y) && Sluice.Posts.Count(r => Within(r.x, p.x, q.x) && Within(r.y, p.y, q.y)) == 2) pairs.Add((a, b));
                }
            CollectionAssert.AreEquivalent(pairs, Sluice.Spans);
        }

        [Test]
        public void Planks_do_not_go_across_others()
        {
            var one = Enumerable.Range(0, Sluice.Spans.Length).First(s => Enumerable.Range(0, Sluice.Spans.Length).Any(o => Sluice.Cross(s, o)));
            var other = Enumerable.Range(0, Sluice.Spans.Length).First(o => Sluice.Cross(one, o));
            var planks = Sluice.Lay(new int[Sluice.Spans.Length], one);
            Assert.IsNull(Sluice.Lay(planks, other));
            Assert.AreEqual(0, Sluice.Lay(Sluice.Lay(planks, one), one)[one], "a third touch takes both away");
        }

        [Test]
        public void One_ember_can_be_left()
        {
            Assert.AreEqual(18, Sluice.Hollows.Length);
            var way = Sluice.SolveEmbers();
            Assert.AreEqual(16, way.Count);
            var jumps = new int[0];
            foreach (var jump in way) jumps = Sluice.Jump(jumps, jump / 18, jump % 18);
            Assert.AreEqual(1, Sluice.Glowing(jumps).Count(e => e));
            Assert.IsNull(Sluice.Jump(new int[0], 0, 1));
        }

        // --- Both

        static readonly LevelRules[] Both = { Choir.Rules, Sluice.Rules };

        [Test]
        public void Nothing_is_solved_at_first_and_answers_are_kept()
        {
            foreach (var rules in Both)
            {
                var puzzles = rules.CreatePuzzles();
                Assert.IsTrue(puzzles.All.All(p => !p.Solved && !(p.Definition.IsSatisfied?.Invoke(p) ?? false)));
                foreach (var optional in rules.OptionalAt) Assert.IsNotNull(rules.CreateWaypoints()[optional.Value]);
            }
            var choir = Choir.Rules.CreatePuzzles();
            choir[Choir.Leaves].Set("turns", Choir.AllTurns()[0]);
            choir[Choir.Hanging].Set("birds", Choir.AllHangings()[0]);
            choir[Choir.Round].Set("turns", 0, 1, 2, 3, 4);
            choir[Choir.Echo].Set("first", Choir.AllBeginnings()[0]);
            var again = Choir.Rules.CreatePuzzles();
            again.Restore(choir.Capture());
            Assert.IsTrue(again.IsSolved(Choir.Leaves) && again.IsSolved(Choir.Hanging) && !again.IsSolved(Choir.Round) && !again.IsSolved(Choir.Echo));
            Assert.AreEqual(new[] { 0, 1, 2, 3, 4 }, again[Choir.Round].GetList("turns"));
            again[Choir.Round].Set("turns", Choir.AllRounds()[0]);
            Assert.IsNull(again.Current);

            var sluice = Sluice.Rules.CreatePuzzles();
            sluice[Sluice.Hearths].Set("yard", Sluice.AllHearths()[0]);
            sluice[Sluice.Embers].Set("jumps", Sluice.SolveEmbers().Take(5).ToArray());
            var later = Sluice.Rules.CreatePuzzles();
            later.Restore(sluice.Capture());
            Assert.AreEqual(5, later[Sluice.Embers].GetList("jumps").Length);
            later[Sluice.Embers].Reset();
            Assert.IsEmpty(later[Sluice.Embers].GetList("jumps"));
            later[Sluice.Gates].Set("gates", 0, 0, 0, 0, 0, 0, 0, 1);
            later[Sluice.Bridges].Set("planks", Sluice.AllBridges()[0]);
            Assert.IsNull(later.Current);
        }

        [Test]
        public void The_last_hints_read_as_sentences()
        {
            foreach (var rules in Both)
                foreach (var puzzle in rules.CreatePuzzles().All)
                {
                    TestContext.WriteLine($"{puzzle.Id}: {puzzle.Definition.Hints[2]}");
                    Assert.IsTrue(puzzle.Definition.Hints.All(h => h.EndsWith(".") && !h.Contains("  ") && h.Length < 330), puzzle.Id);
                }
        }

        [Test]
        public void The_far_places_are_closed_at_first_and_the_near_ones_are_not()
        {
            foreach (var rules in Both)
            {
                var graph = rules.CreateWaypoints();
                Assert.IsFalse(graph["portal"].Open);
                foreach (var point in graph.All.Where(p => p.Open)) Assert.IsNotEmpty(graph.Route(graph["start"], point), point.Id);
                foreach (var point in graph.All) point.Open = true;
                foreach (var point in graph.All) Assert.IsNotEmpty(graph.Route(graph["start"], point), point.Id);
            }
        }
    }
}
