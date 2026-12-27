using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Bridge = Avaris.Core.TurningBridge;
using Root = Avaris.Core.RootAndLintel;

namespace Avaris.Core.Tests
{
    public class ForestTests
    {
        [Test]
        public void A_seed_goes_where_the_fork_leans_and_the_fork_changes_sides()
        {
            var (forks, way) = Root.Drop(Root.ForksStart, 1);
            Assert.AreEqual(new[] { 1, 1, 1 }, way);
            Assert.AreEqual(new[] { 0, 1, 0, 0, 1, 0, 0 }, forks);
            Assert.AreEqual(new[] { 1, 2, 2 }, Root.Drop(forks, 1).way);
        }

        [Test]
        public void The_order_of_the_seeds_does_not_matter()
        {
            int[] After(params int[] mouths) => mouths.Aggregate(Root.ForksStart, (forks, mouth) => Root.Drop(forks, mouth).forks);
            Assert.AreEqual(Root.ForksGoal, After(0, 0, 0, 1, 1, 2, 2, 2));
            Assert.AreEqual(Root.ForksGoal, After(2, 0, 1, 2, 0, 1, 0, 2));
            StringAssert.Contains("3 in the left mouth, 2 in the middle mouth, 3 in the right", Hint(Root.Rules, Root.Forks));
        }

        [Test]
        public void The_channel_reaches_the_gates_in_the_order_that_solves_it()
        {
            var depth = Root.Gates.Select(Root.Along).ToArray();
            Assert.IsTrue(depth.All(d => d > 0f));
            Assert.AreEqual(Enumerable.Range(0, depth.Length).OrderBy(i => depth[i]), Root.SluiceOrder);
            Assert.AreEqual(Root.Gates.OrderBy(g => g.x), Root.Gates, "the hint counts them from left to right");
            Assert.AreEqual(Root.Gates.Length, Root.Gates.Select(g => g.x).Distinct().Count());
        }

        [Test]
        public void The_channel_only_ever_crosses_itself_straight()
        {
            var visits = new Dictionary<(int, int), List<int>>();
            for (var i = 0; i < Root.Channel.Length - 1; i++)
            {
                var (a, b) = (Root.Channel[i], Root.Channel[i + 1]);
                Assert.IsTrue(a.x == b.x ^ a.y == b.y);
                var steps = Math.Abs(a.x - b.x) + Math.Abs(a.y - b.y);
                for (var s = 0; s < steps; s++)
                {
                    var cell = (a.x + (b.x - a.x) * s / steps, a.y + (b.y - a.y) * s / steps);
                    if (!visits.TryGetValue(cell, out var list)) visits[cell] = list = new List<int>();
                    list.Add(s == 0 ? -1 : a.x == b.x ? 1 : 0);
                }
            }
            foreach (var pair in visits.Where(v => v.Value.Count > 1))
            {
                Assert.AreEqual(new[] { 0, 1 }, pair.Value.OrderBy(v => v), $"at {pair.Key} one channel passes over the other");
                Assert.IsFalse(Root.Gates.Any(g => Math.Abs(g.x - pair.Key.Item1) + Math.Abs(g.y - pair.Key.Item2) < 0.9f), "gates keep clear of crossings");
            }
            Assert.AreEqual(6, visits.Count(v => v.Value.Count > 1));
        }

        [Test]
        public void The_root_court_has_one_answer_and_needs_every_stone()
        {
            var rows = Permutations(new[] { 1, 2, 3, 4 }).ToList();
            var squares = new List<int[]>();
            void Fill(int[] ages)
            {
                if (ages.Length == 16) squares.Add(ages);
                else
                    foreach (var row in rows)
                        if (Enumerable.Range(0, ages.Length).All(i => ages[i] != row[i % 4])) Fill(ages.Concat(row).ToArray());
            }
            Fill(new int[0]);
            Assert.AreEqual(576, squares.Count);
            Assert.AreEqual(Root.CourtAnswer, squares.Single(Root.CourtAgrees));
            foreach (var spare in Root.Watchers)
                Assert.Greater(squares.Count(s => Root.Watchers.Where(w => w.place != spare.place).All(w => Root.Visible(s, w.place) == w.sees)), 1);
            Assert.IsFalse(Root.CourtAgrees(Root.CourtStart));
        }

        [Test]
        public void The_log_takes_fifteen_steps_and_can_always_be_finished()
        {
            Assert.IsNull(Root.Step(Root.LogStart, 0));
            Assert.IsNull(Root.Step(Root.LogStart, 3));
            Assert.AreEqual(new[] { 1, 0, 1, 1, 2, 2, 2 }, Root.Step(Root.LogStart, 1));
            StringAssert.Contains("from the left: ", Hint(Root.Rules, Root.Log));
            Assert.AreEqual(15, Hint(Root.Rules, Root.Log).Split(':').Last().Split(',').Length);
        }

        [Test]
        public void There_is_one_walk_over_the_pond()
        {
            var walk = Bridge.AllWalks().Single();
            Assert.AreEqual(27, walk.Length);
            var made = new int[0];
            foreach (var stone in walk) made = Bridge.Walk(made, stone);
            Assert.IsTrue(Bridge.CrossesAll(made));
            Assert.IsNull(Bridge.Walk(new int[0], Bridge.LastStone), "it begins on the gold stone");
            Assert.IsNull(Bridge.Walk(new[] { Bridge.FirstStone }, Bridge.LastStone));
            Assert.AreEqual(walk.Take(5), Bridge.Walk(walk.Take(9).ToArray(), walk[4]), "touching an earlier stone goes back to it");
            Assert.IsNull(Bridge.Walk(new[] { Bridge.Stone(5, 0) }, Bridge.Stone(0, 1)), "the end of a row is not beside the next");
        }

        [Test]
        public void The_deck_can_be_laid_in_one_way_and_that_way_upside_down()
        {
            var decks = Bridge.AllDecks();
            Assert.AreEqual(2, decks.Count);
            Assert.AreEqual(Bridge.Covered(decks[0]).Reverse(), Bridge.Covered(decks[1]));
            Assert.IsTrue(decks.All(Bridge.IsWhole));
            Assert.IsFalse(Bridge.Fits(decks[0], 0, 5, 4, 0));
            for (var plank = 0; plank < 6; plank++)
                Assert.IsTrue(Bridge.Fits(decks[0], plank, decks[0][plank * 3], decks[0][plank * 3 + 1], decks[0][plank * 3 + 2]), "a plank is not in its own way");
        }

        [Test]
        public void Nobody_is_ever_cut_off_on_the_islands()
        {
            // Every arrangement that can come up, with everything that follows from it.
            string Key(int[] turns, int at) => string.Join("", turns) + "@" + Bridge.Reachable(turns, at).Min();
            var after = new Dictionary<string, List<string>>();
            var arrived = new HashSet<string>();
            void Visit(int[] turns, int at)
            {
                var key = Key(turns, at);
                if (after.ContainsKey(key)) return;
                after[key] = new List<string>();
                var near = Bridge.Reachable(turns, at);
                if (near.Contains(Bridge.LastIsland)) arrived.Add(key);
                foreach (var island in near.Where(i => Bridge.Levers[i].Length > 0))
                {
                    var next = Bridge.Pull(turns, island);
                    after[key].Add(Key(next, island));
                    Visit(next, island);
                }
            }
            Visit(Bridge.BridgesStart, Bridge.FirstIsland);
            Assert.IsNotEmpty(arrived);
            for (var before = 0; before != arrived.Count;)
            {
                before = arrived.Count;
                arrived.UnionWith(after.Where(p => p.Value.Any(arrived.Contains)).Select(p => p.Key).ToList());
            }
            Assert.AreEqual(after.Count, arrived.Count);
        }

        [Test]
        public void The_bridges_take_nine_pulls_and_the_way_on_foot_agrees()
        {
            var pulls = Bridge.SolveBridges(Bridge.BridgesStart, Bridge.FirstIsland);
            Assert.AreEqual(9, pulls.Count);
            var graph = Bridge.CreateWaypoints();
            foreach (var point in graph.All) point.Open = true;
            var turns = Bridge.BridgesStart;
            var at = Bridge.FirstIsland;
            foreach (var island in pulls.Append(Bridge.LastIsland))
            {
                Bridge.Connect(graph, turns);
                for (var i = 0; i < Bridge.Islands.Length; i++)
                    Assert.AreEqual(Bridge.Reachable(turns, at).Contains(i), graph.Route(graph[Bridge.IslandPoint(at)], graph[Bridge.IslandPoint(i)]).Count > 0);
                Assert.Contains(island, Bridge.Reachable(turns, at).ToList());
                at = island;
                turns = Bridge.Pull(turns, island);
            }
        }

        [Test]
        public void The_lamp_lasts_only_when_the_slow_ones_cross_together()
        {
            var plan = Bridge.SolveNight();
            var night = Bridge.LampStart;
            foreach (var party in plan) night = Bridge.Cross(night, party);
            Assert.IsTrue(Bridge.AllAcross(night));
            Assert.AreEqual(Bridge.Oil, night[5]);
            Assert.Contains("2,3", plan.Select(p => string.Join(",", p)).ToList());
            Assert.IsNull(Bridge.Cross(Bridge.LampStart, 0, 1, 2));
            Assert.IsNull(Bridge.Cross(Bridge.LampStart, 1, 1));
            Assert.IsNull(Bridge.Cross(Bridge.Cross(Bridge.LampStart, 0, 1), 2), "nobody walks without the lamp");
        }

        static string Hint(LevelRules rules, string puzzle) => rules.CreatePuzzles()[puzzle].Definition.Hints[2];

        static IEnumerable<int[]> Permutations(int[] items) => items.Length == 1 ? new[] { items }
            : items.SelectMany(i => Permutations(items.Where(j => j != i).ToArray()).Select(p => p.Prepend(i).ToArray()));
    }
}
