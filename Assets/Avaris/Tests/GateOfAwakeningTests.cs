using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Gate = Avaris.Core.GateOfAwakening;

namespace Avaris.Core.Tests
{
    public class GateOfAwakeningTests
    {
        static PuzzleSet SolvedUpTo(string id)
        {
            var set = Gate.CreatePuzzles();
            if (id == Gate.Hours) return set;
            set[Gate.Hours].Set("pillars", 0, 1, 2, 3);
            if (id == Gate.Weights) return set;
            var weights = set[Gate.Weights];
            foreach (var lever in Gate.Shrine.Solve(Gate.WeightsStart, Gate.WeightsGoal))
                weights.Set("heights", Gate.Shrine.Pull(weights.GetList("heights"), lever));
            if (id == Gate.Sun) return set;
            var sun = set[Gate.Sun];
            sun.Set("lens", 1);
            sun.Set("heliostat", 16);
            sun.Set("west", 4);
            sun.Set("east", 9);
            Gate.UpdateSun(sun);
            return set;
        }

        [Test]
        public void The_level_can_be_completed_in_order()
        {
            var set = SolvedUpTo(Gate.Dial);
            Assert.AreEqual(Gate.Dial, set.Current.Id);
            var rings = Enumerable.Range(0, 3)
                .Select(ring => Enumerable.Range(0, 8).Single(step => Gate.RingShows(ring, step) == Gate.Revealed[ring])).ToArray();
            Assert.IsTrue(set[Gate.Dial].Set("rings", rings));
            Assert.IsTrue(set.IsSolved(Gate.Dial));
            Assert.IsNull(set.Current, "nothing on the main path remains, although the singing stones are untouched");
            Assert.IsFalse(set.IsSolved(Gate.Stones));
        }

        [Test]
        public void Nothing_starts_solved_and_later_mechanisms_start_locked()
        {
            var set = Gate.CreatePuzzles();
            Assert.IsTrue(set.All.All(p => !p.Solved));
            Assert.AreEqual(new[] { Gate.Hours, Gate.Stones }, set.All.Where(p => p.Available).Select(p => p.Id));
        }

        [Test]
        public void Weights_can_be_solved_from_every_position()
        {
            for (var i = 0; i < 64; i++)
                Assert.IsNotNull(Gate.Shrine.Solve(new[] { i & 3, (i >> 2) & 3, i >> 4 }, Gate.WeightsGoal));
        }

        [Test]
        public void Weights_take_some_thought_and_need_every_lever()
        {
            var pulls = Gate.Shrine.Solve(Gate.WeightsStart, Gate.WeightsGoal);
            Assert.That(pulls.Count, Is.InRange(4, 7));
            Assert.AreEqual(3, pulls.Distinct().Count());
        }

        [Test]
        public void The_light_must_use_both_mirrors_and_exactly_one_setting_works()
        {
            var working = 0;
            for (var h = 0; h < Gate.TurnSteps; h++)
                for (var w = 0; w < Gate.TurnSteps; w++)
                    for (var e = 0; e < Gate.TurnSteps; e++)
                    {
                        var path = Gate.TraceSun(h, w, e);
                        if (!path.Reaches("crystal")) continue;
                        working++;
                        Assert.AreEqual(new[] { "west", "east", "crystal" }, path.Hits);
                    }
            Assert.AreEqual(1, working);
        }

        [Test]
        public void A_beam_passes_clear_of_the_shrine_and_the_pylons()
        {
            // Matches the masses built in the scene: shrine front at x -11.5, pylons from |x| 4.2 at z 12.5.
            foreach (var point in Segment(Gate.EastMirror, Gate.Crystal))
                if (point.Z > 12.4f) Assert.Less(System.Math.Abs(point.X), 4f);
            Assert.Greater(Gate.WestMirror.X, -11.5f);
        }

        static System.Collections.Generic.IEnumerable<Vector3> Segment(Vector3 a, Vector3 b) =>
            Enumerable.Range(0, 101).Select(i => Vector3.Lerp(a, b, i / 100f));

        [Test]
        public void The_lens_is_needed_before_light_counts()
        {
            var sun = SolvedUpTo(Gate.Sun)[Gate.Sun];
            sun.Set("heliostat", 16);
            sun.Set("west", 4);
            sun.Set("east", 9);
            Assert.IsNull(Gate.UpdateSun(sun));
            Assert.IsFalse(sun.Solved);
            sun.Set("lens", 1);
            Gate.UpdateSun(sun);
            Assert.IsTrue(sun.Solved);
        }

        [Test]
        public void Each_ring_carries_every_word_once()
        {
            foreach (var ring in Gate.RingOrder) Assert.AreEqual(Enumerable.Range(0, 8), ring.OrderBy(i => i));
        }

        [Test]
        public void Progress_survives_a_save_in_the_middle_of_each_puzzle()
        {
            foreach (var id in new[] { Gate.Hours, Gate.Weights, Gate.Sun, Gate.Dial })
            {
                var data = new SaveData();
                data.Levels["1-1"] = new LevelSave { Puzzles = SolvedUpTo(id).Capture() };
                Assert.AreEqual(LoadStatus.Ok, SaveCodec.Decode(SaveCodec.Encode(data), out var loaded));
                var set = Gate.CreatePuzzles();
                set.Restore(loaded.Levels["1-1"].Puzzles);
                Assert.AreEqual(id, set.Current.Id);
            }
        }

        [Test]
        public void Doors_really_divide_the_level()
        {
            var graph = Gate.CreateWaypoints();
            var start = graph["start"];
            foreach (var point in graph.All)
                Assert.AreEqual(point.Open, graph.Route(start, point).Count > 0, point.Id);
            foreach (var id in new[] { "shrine", "sanctum", "portal" }) graph[id].Open = true;
            foreach (var point in graph.All) Assert.IsNotEmpty(graph.Route(start, point), point.Id);
        }

        [Test]
        public void Nearest_prefers_the_same_floor()
        {
            var graph = Gate.CreateWaypoints();
            Assert.AreEqual("landing", graph.Nearest(new Vector3(0, 1.2f, 10.5f)).Id);
            Assert.IsNull(graph.Nearest(new Vector3(300, 0, 0), 6f));
        }
    }
}
