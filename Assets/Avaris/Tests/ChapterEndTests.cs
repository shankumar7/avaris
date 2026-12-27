using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;

namespace Avaris.Core.Tests
{
    /// <summary>Levels 1-5 and 1-6.</summary>
    public class ChapterEndTests
    {
        static readonly int[] Five = Enumerable.Range(0, 5).ToArray();

        // --- 1-5

        [Test]
        public void The_fist_opens_from_every_position()
        {
            Assert.AreEqual(21, LockedFingers.Solve(BuriedColossus.FistStart).Count);
            for (var bits = 0; bits < 32; bits++)
            {
                var state = Five.Select(i => bits >> i & 1).ToArray();
                Assert.IsNotNull(LockedFingers.Solve(state));
                Assert.That(Five.Count(f => LockedFingers.CanMove(state, f)), Is.InRange(1, 2), "as the hint says");
            }
        }

        [Test]
        public void Each_stone_is_seen_from_one_position_of_the_eyes_only()
        {
            for (var stone = 0; stone < BuriedColossus.StonePlaces.Length; stone++)
            {
                var place = BuriedColossus.StonePlaces[stone];
                Assert.That(place.Z, Is.InRange(-14f, 2f));
                Assert.Less(System.Math.Abs(place.X), 8f);
                for (var w = 0; w < BuriedColossus.EyeNotches; w++)
                    for (var e = 0; e < BuriedColossus.EyeNotches; e++)
                        if (BuriedColossus.Crossing(w, e) is Vector3 at && BuriedColossus.StoneSeen(new[] { w, e }) != stone)
                            Assert.Greater(Vector3.Distance(at, place), 0.9f, "a near miss must look like a miss");
            }
        }

        [Test]
        public void The_eyes_accept_the_three_looks_in_order()
        {
            Assert.IsNull(BuriedColossus.Crossing(BuriedColossus.EyesStart[0], BuriedColossus.EyesStart[1]), "she starts out looking at nothing");
            Assert.AreEqual(BuriedColossus.GazeOrder, BuriedColossus.GazeAnswer.Select(i => BuriedColossus.StoneSigns[i]));
            var set = BuriedColossus.CreatePuzzles();
            set[BuriedColossus.Fist].Set("closed", new int[5]);
            var gaze = set[BuriedColossus.Gaze];
            foreach (var stone in new[] { 1, 0 }.Concat(BuriedColossus.GazeAnswer))
            {
                Assert.IsFalse(gaze.Solved);
                var (west, east) = BuriedColossus.StoneNotches[stone];
                gaze.Set("eyes", west, east);
                gaze.Set("seen", SequenceTracker.Push(BuriedColossus.GazeAnswer, gaze.GetList("seen"), BuriedColossus.StoneSeen(gaze.GetList("eyes"))));
            }
            Assert.IsTrue(gaze.Solved);
        }

        [Test]
        public void The_heart_can_be_sorted_from_every_state_and_starts_far_from_it()
        {
            Assert.AreEqual(8, BuriedColossus.Chambers.Solve(BuriedColossus.HeartStart, s => s.SequenceEqual(BuriedColossus.HeartGoal)).Count);
            // Turning is reversible, so reaching a state from the goal proves the way back.
            var seen = new HashSet<string>();
            BuriedColossus.Chambers.Solve(BuriedColossus.HeartGoal, s => seen.Add(string.Join(",", s)) && false);
            Assert.AreEqual(560, seen.Count, "all arrangements of three, two and three stones");
            Assert.AreEqual(BuriedColossus.HeartStart, BuriedColossus.Chambers.Turn(BuriedColossus.Chambers.Turn(BuriedColossus.HeartStart, 1, 2), 1, -2));
        }

        [Test]
        public void Only_one_way_to_hold_the_hand_shows_the_number_of_figures()
        {
            var fits = Enumerable.Range(0, 32).Select(bits => Five.Select(i => bits >> i & 1).ToArray()).Where(c => BuriedColossus.Shown(c) == 19).ToList();
            Assert.AreEqual(19, BuriedColossus.Figures.Sum());
            Assert.AreEqual(new[] { 0, 0, 1, 1, 0 }, fits.Single());
            StringAssert.StartsWith("There are 7, 4 and 8 figures, 19 in all.", BuriedColossus.Rules.CreatePuzzles()[BuriedColossus.Count].Definition.Hints[2]);
        }

        // --- 1-6

        [Test]
        public void One_set_of_wheels_keeps_time()
        {
            var found = new List<int[]>();
            for (var n = 0; n < 7 * 7 * 7 * 7; n++)
            {
                var pegs = new[] { n % 7, n / 7 % 7, n / 49 % 7, n / 343 };
                var used = pegs.Where(p => p > 0).ToList();
                if (used.Count == used.Distinct().Count() && Meridian.KeepsTime(pegs)) found.Add(pegs);
            }
            Assert.AreEqual(new[] { 12, 3, 8, 4 }, found.Single().Select(p => Meridian.Train.Wheels[p - 1]));
        }

        [Test]
        public void Wheels_clash_leave_gaps_or_turn()
        {
            int Wheel(int number) => System.Array.IndexOf(Meridian.Train.Wheels, number);
            var pegs = new[] { Wheel(12) + 1, 0, 0, 0 };
            Assert.IsFalse(Meridian.Train.Fits(pegs, 1, Wheel(4)), "sixteen clash");
            Assert.IsTrue(Meridian.Train.Fits(pegs, 1, Wheel(3)));
            Assert.IsFalse(Meridian.Train.Fits(pegs, 2, Wheel(12)), "already in use");
            Assert.AreEqual(0f, Meridian.Train.Turns(new[] { Wheel(8) + 1, Wheel(3) + 1, 0, 0 }, 1), "eleven leave a gap");
            Assert.AreEqual(-4f, Meridian.Train.Turns(new[] { Wheel(12) + 1, Wheel(3) + 1, 0, 0 }, 1));
        }

        [Test]
        public void The_tablets_name_exactly_one_row_of_watches()
        {
            var rows = Enumerable.Range(0, 1 << 16).Select(n => Enumerable.Range(0, 8).Select(i => n >> 2 * i & 3).ToArray()).Where(Meridian.AgreesWithTablets).ToList();
            Assert.AreEqual(Meridian.WatchesAnswer, rows.Single());
            Assert.IsTrue(Enumerable.Range(0, 8).All(i => Meridian.WatchesStart[i] != Meridian.WatchesAnswer[i]));
        }

        /// <summary>Follows every way the light can go by trying all notches of each mirror it strikes.</summary>
        static void Explore(float[] notches, HashSet<int> set, List<(float[] notches, LightPath path)> arrived)
        {
            var path = Meridian.TraceLight(notches);
            var next = path.Hits.Where(h => h != "crystal").Select(h => h[6] - '0').Cast<int?>().FirstOrDefault(m => !set.Contains(m.Value));
            if (next == null)
            {
                if (path.Reaches("crystal")) arrived.Add(((float[])notches.Clone(), path));
                return;
            }
            var turned = (float[])notches.Clone();
            for (var n = 0; n < Meridian.TurnSteps; n++)
            {
                turned[next.Value] = n;
                Explore(turned, new HashSet<int>(set) { next.Value }, arrived);
            }
        }

        [Test]
        public void Light_has_one_long_way_and_some_tempting_short_ones()
        {
            var arrived = new List<(float[] notches, LightPath path)>();
            Explore(Meridian.MirrorsStart.Select(n => (float)n).ToArray(), new HashSet<int>(), arrived);
            var whole = arrived.Where(a => Meridian.GoesTheLongWay(a.path)).ToList();
            Assert.AreEqual(Meridian.MirrorsAnswer, whole.Single().notches.Select(n => (int)n));
            Assert.AreEqual(new[] { "mirror0", "mirror1", "mirror2", "mirror3", "mirror4", "crystal" }, whole[0].path.Hits, "around the square, as the hint says");
            Assert.That(arrived.Count - whole.Count, Is.InRange(1, 8));
            Assert.IsFalse(Meridian.TraceLight(Meridian.MirrorsStart.Select(n => (float)n).ToArray()).Reaches("crystal"));
        }

        [Test]
        public void The_broken_picture_can_be_mended_as_the_hint_says()
        {
            var tiles = Meridian.TilesStart;
            foreach (var dots in Meridian.TilesSolution)
            {
                Assert.AreNotEqual(Enumerable.Range(0, 9), tiles);
                tiles = Meridian.Tiles.Slide(tiles, System.Array.IndexOf(tiles, dots - 1));
                Assert.IsNotNull(tiles, "every named tile lies beside the gap");
            }
            Assert.AreEqual(Enumerable.Range(0, 9), tiles);
            Assert.IsNull(Meridian.Tiles.Slide(tiles, 0));
            Assert.IsNull(Meridian.Tiles.Slide(tiles, 6), "the end of a row is not beside the start of the next");
        }
    }
}
