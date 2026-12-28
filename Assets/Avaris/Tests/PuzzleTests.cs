using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;

namespace Avaris.Core.Tests
{
    public class PuzzleTests
    {
        static PuzzleDefinition Define(string id, params string[] requires) => new PuzzleDefinition
        {
            Id = id, Requires = requires, Hints = new[] { "a", "b" }, Next = p => new Advice("c", 0),
            Initial = { ["v"] = new[] { 0 } }, Solution = { ["v"] = new[] { 2 } },
        };

        [Test]
        public void Solving_unlocks_dependents_and_locks_itself()
        {
            var set = new PuzzleSet(new[] { Define("first"), Define("second", "first") });
            Assert.IsFalse(set["second"].Set("v", 2), "locked puzzles ignore input");
            Assert.AreEqual("first", set.Current.Id);
            var solved = 0;
            set["first"].SolvedNow += () => solved++;
            Assert.IsTrue(set["first"].Set("v", 1));
            Assert.IsTrue(set["first"].Set("v", 2));
            Assert.AreEqual(1, solved);
            Assert.IsFalse(set["first"].Set("v", 0), "solved puzzles ignore input");
            Assert.IsTrue(set["second"].Available);
            Assert.AreEqual("second", set.Current.Id);
        }

        [Test]
        public void Reset_returns_to_the_start_but_never_undoes_a_solution()
        {
            var set = new PuzzleSet(new[] { Define("only") });
            set["only"].Set("v", 1);
            set["only"].Reset();
            Assert.AreEqual(0, set["only"].Get("v"));
            set["only"].Set("v", 2);
            set["only"].Reset();
            Assert.IsTrue(set["only"].Solved);
            Assert.AreEqual(2, set["only"].Get("v"));
        }

        [Test]
        public void Restore_survives_missing_unknown_and_damaged_entries()
        {
            var set = new PuzzleSet(new[] { Define("first"), Define("second", "first") });
            var saved = set.Capture();
            saved["first"].Solved = true;
            saved["first"].State["v"] = new[] { 2, 9, 9 }; // Wrong length: keep the initial value.
            saved["first"].State["gone"] = new[] { 1 };
            saved.Remove("second");
            set.Restore(saved);
            Assert.IsTrue(set.IsSolved("first"));
            Assert.AreEqual(0, set["first"].Get("v"));
            Assert.IsTrue(set["second"].AcceptsInput);
            set.Restore(null);
            Assert.IsFalse(set.IsSolved("first"));
            Assert.IsFalse(set["second"].Available, "availability follows the restored state");
        }

        [Test]
        public void A_definition_needs_its_hints_and_real_dependencies()
        {
            var unhinted = Define("x");
            unhinted.Hints = new[] { "only one" };
            Assert.Throws<ArgumentException>(() => new PuzzleSet(new[] { unhinted }));
            Assert.Throws<ArgumentException>(() => new PuzzleSet(new[] { Define("x", "missing") }));
        }

        [Test]
        public void Sequence_keeps_the_longest_correct_tail()
        {
            var order = new[] { 1, 1, 2 };
            var entered = Array.Empty<int>();
            foreach (var value in new[] { 1, 1, 1 }) entered = SequenceTracker.Push(order, entered, value);
            Assert.AreEqual(new[] { 1, 1 }, entered);
            Assert.AreEqual(order, SequenceTracker.Push(order, entered, 2));
            Assert.IsEmpty(SequenceTracker.Push(order, entered, 7));
        }

        [Test]
        public void Energy_flows_only_through_facing_ends()
        {
            var net = new EnergyNetwork();
            net.Place(0, 0, EnergyNetwork.East, source: true);
            net.Place(1, 0, EnergyNetwork.North | EnergyNetwork.South);
            net.Place(2, 0, EnergyNetwork.West);
            Assert.IsFalse(net.Powered().Contains((2, 0)));
            net.Turn(1, 0);
            Assert.IsTrue(net.Powered().Contains((2, 0)));
        }

        [Test]
        public void Light_ignores_the_back_of_a_mirror_and_stops_at_obstacles()
        {
            var mirror = new LightElement { Id = "m", Position = new Vector3(0, 0, 5), Radius = 0.5f, IsMirror = true,
                Normal = Vector3.Normalize(new Vector3(1, 0, -1)) };
            var target = new LightElement { Id = "t", Position = new Vector3(5, 0, 5), Radius = 0.5f };
            Assert.IsTrue(LightTracer.Trace(Vector3.Zero, Vector3.UnitZ, new[] { mirror, target }).Reaches("t"));
            var blocked = LightTracer.Trace(Vector3.Zero, Vector3.UnitZ, new[] { mirror, target }, (a, b) => new Vector3(0, 0, 2));
            Assert.IsEmpty(blocked.Hits);
            Assert.AreEqual(2, blocked.Points.Count);
            mirror.Normal = -mirror.Normal;
            Assert.IsFalse(LightTracer.Trace(Vector3.Zero, Vector3.UnitZ, new[] { mirror, target }).Reaches("t"));
        }

        [Test]
        public void Facing_mirrors_do_not_trace_forever()
        {
            LightElement Mirror(string id, float z, float facing) => new LightElement
                { Id = id, Position = new Vector3(0, 0, z), Radius = 1, IsMirror = true, Normal = new Vector3(0, 0, facing) };
            var path = LightTracer.Trace(Vector3.Zero, Vector3.UnitZ, new[] { Mirror("a", 5, -1), Mirror("b", -5, 1) });
            Assert.LessOrEqual(path.Points.Count, 10);
        }

        [Test]
        public void Every_glyph_parses_and_no_two_are_alike()
        {
            string Shape(string id) => string.Join("|", Glyphs.Strokes(id).Select(s =>
                s.DotRadius + ":" + string.Join(",", s.Points.Select(p => $"{p.X:F2} {p.Y:F2}"))));
            var shapes = Glyphs.All.Select(Shape).ToList();
            Assert.AreEqual(shapes.Count, shapes.Distinct().Count());
            foreach (var id in Glyphs.Hours.Concat(Glyphs.GateWords))
                foreach (var point in Glyphs.Strokes(id).SelectMany(s => s.Points))
                    Assert.LessOrEqual(Math.Max(Math.Abs(point.X), Math.Abs(point.Y)), 1f, id);
        }
    }
}
