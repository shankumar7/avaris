using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;

namespace Avaris.Core.Tests
{
    /// <summary>Plays every puzzle of every level by doing nothing but what the third clue says, and reads all clues.</summary>
    public class AdviceTests
    {
        static IEnumerable<TestCaseData> Everything => LevelRules.All.SelectMany(l => l.CreatePuzzles().All.Select(p => new TestCaseData(l, p.Id).SetName($"{{m}}({l.Id} {p.Id})")));

        /// <summary>The puzzle by itself, so that nothing has to be solved before it.</summary>
        static Puzzle Alone(LevelRules level, string id)
        {
            var definition = level.CreatePuzzles()[id].Definition;
            definition.Requires = Array.Empty<string>();
            return new PuzzleSet(new[] { definition })[id];
        }

        static void AssertReadable(string text)
        {
            Assert.IsTrue((char.IsUpper(text[0]) || char.IsDigit(text[0])) && text.EndsWith("."), text);
            Assert.IsFalse(text.Contains("  ") || text.Contains("..") || text.Contains("the the") || text.Contains(" ."), text);
            Assert.Less(text.Length, 300, text);
        }

        /// <summary>Does what the clue says until the puzzle is solved.</summary>
        static void Follow(Puzzle puzzle)
        {
            if (puzzle.Solved) return;
            var left = -1;
            var clock = new Stopwatch();
            while (!puzzle.Solved)
            {
                clock.Restart();
                var advice = puzzle.Definition.Next(puzzle);
                Assert.Less(clock.ElapsedMilliseconds, 1500, $"{puzzle.Id}: nobody waits that long");
                AssertReadable(advice.Say());
                Assert.IsTrue(left < 0 || advice.Left == left - 1, $"{puzzle.Id}: {left} moves were left, and now {advice.Left}: {advice.Text}");
                Assert.IsTrue(advice.Left >= 0 && (advice.StartsAgain || advice.Leads.Length > 0));
                left = advice.Left;
                if (puzzle.Id == TurningBridge.Bridges && advice.At >= 0)
                {
                    Assert.Contains(advice.At, TurningBridge.Reachable(puzzle.GetList("turns"), puzzle.Here).ToList(), "nobody can walk there");
                    puzzle.Here = advice.At;
                }
                if (advice.StartsAgain) puzzle.Reset();
                else foreach (var (key, value) in advice.Leads) puzzle.Set(key, value);
                if (puzzle.Id == GateOfAwakening.Sun) GateOfAwakening.UpdateSun(puzzle);
            }
            Assert.AreEqual(0, left, $"{puzzle.Id} was solved before the clues said so");
        }

        [TestCaseSource(nameof(Everything))]
        public void The_clues_can_be_read(LevelRules level, string id)
        {
            var puzzle = Alone(level, id);
            for (var stage = 1; stage <= Puzzle.Clues; stage++)
            {
                TestContext.WriteLine($"{level.Id} {puzzle.Definition.Title} {stage}: {puzzle.Clue(stage)}");
                AssertReadable(puzzle.Clue(stage));
            }
        }

        [TestCaseSource(nameof(Everything))]
        public void Following_the_clues_from_the_beginning_solves_it(LevelRules level, string id) => Follow(Alone(level, id));

        [TestCaseSource(nameof(Everything))]
        public void Following_the_clues_solves_it_after_any_other_moves(LevelRules level, string id)
        {
            for (var seed = 0; seed < 25; seed++)
            {
                var random = new Random(seed);
                var puzzle = Alone(level, id);
                var moves = 1 + random.Next(30);
                for (var i = 0; i < moves && !puzzle.Solved; i++)
                {
                    if (!(Play(puzzle, random) is var (key, value) && value != null)) continue;
                    puzzle.Set(key, value);
                    if (id == GateOfAwakening.Sun) GateOfAwakening.UpdateSun(puzzle);
                }
                Follow(puzzle);
            }
        }

        /// <summary>Something that a player could do now, or no value where nothing would move.</summary>
        static (string key, int[] value) Play(Puzzle puzzle, Random random)
        {
            int[] With(string list, int at, int value)
            {
                var next = puzzle.GetList(list);
                next[at] = value;
                return next;
            }
            // One part of many, set to anything it can show.
            (string, int[]) Any(string list, int values) => (list, With(list, random.Next(puzzle.GetList(list).Length), random.Next(values)));
            (string, int[]) Blocks(SlidingBlocks frame)
            {
                var now = puzzle.GetList("blocks");
                var block = random.Next(now.Length);
                var (low, high) = frame.Range(now, block);
                return ("blocks", With("blocks", block, random.Next(low, high + 1)));
            }

            switch (puzzle.Id)
            {
                case GateOfAwakening.Hours: return Any("pillars", 4);
                case GateOfAwakening.Weights: return ("heights", GateOfAwakening.Shrine.Pull(puzzle.GetList("heights"), random.Next(3)));
                case GateOfAwakening.Sun: return random.Next(6) == 0 ? ("lens", new[] { 1 }) : Any(new[] { "heliostat", "west", "east" }[random.Next(3)], GateOfAwakening.TurnSteps);
                case GateOfAwakening.Dial: return Any("rings", 8);
                case GateOfAwakening.Stones: return ("entered", SequenceTracker.Push(GateOfAwakening.Song, puzzle.GetList("entered"), random.Next(5)));
                case WeighingHall.Bolt: return Blocks(WeighingHall.Frame);
                case WeighingHall.Balance: return Any("places", 3);
                case WeighingHall.Ledger: return Any("seats", 6);
                case WeighingHall.Seeds: return ("found", With("found", random.Next(4), 1));
                case StreetOfShadows.Lamps: return ("lit", StreetOfShadows.Grooves.Touch(puzzle.GetList("lit"), random.Next(6)));
                case StreetOfShadows.Shadows: return random.Next(3) == 0 ? Any("hour", StreetOfShadows.Hours) : Any("notches", StreetOfShadows.Notches);
                case StreetOfShadows.Names: return Any("seats", 5);
                case StreetOfShadows.Knocks: return ("entered", SequenceTracker.Push(StreetOfShadows.KnockOrder, puzzle.GetList("entered"), random.Next(4)));
                case GranaryOfHours.Hoppers: return ("sand", GranaryOfHours.Measures.Pour(puzzle.GetList("sand"), random.Next(3), random.Next(3)));
                case GranaryOfHours.Channels: return Any("tiles", 4);
                case GranaryOfHours.Rings: return ("rings", GranaryOfHours.Gears.Turn(puzzle.GetList("rings"), random.Next(4), random.Next(2) * 2 - 1));
                case GranaryOfHours.Jars: return Blocks(GranaryOfHours.Stack);
                case BuriedColossus.Fist: return ("closed", LockedFingers.Move(puzzle.GetList("closed"), random.Next(5)));
                case BuriedColossus.Gaze:
                    var seen = puzzle.GetList("seen");
                    return random.Next(12) == 0 && seen.Length < 2 ? ("seen", BuriedColossus.GazeAnswer.Take(seen.Length + 1).ToArray()) : Any("eyes", BuriedColossus.EyeNotches);
                case BuriedColossus.Heart: return ("stones", BuriedColossus.Chambers.Turn(puzzle.GetList("stones"), random.Next(2), random.Next(2) * 2 - 1));
                case BuriedColossus.Count: return Any("fingers", 2);
                case Meridian.Wheels:
                    var pegs = puzzle.GetList("pegs");
                    var (peg, wheel) = (random.Next(4), random.Next(7));
                    return ("pegs", wheel == 0 || !pegs.Contains(wheel) && pegs[peg] == 0 && Meridian.Train.Fits(pegs, peg, wheel - 1) ? With("pegs", peg, wheel) : null);
                case Meridian.Watches: return Any("row", 4);
                case Meridian.Light: return Any("mirrors", Meridian.TurnSteps);
                case Meridian.Picture: return ("tiles", Meridian.Tiles.Slide(puzzle.GetList("tiles"), random.Next(9)));
                case RootAndLintel.Forks: return ("forks", RootAndLintel.Drop(puzzle.GetList("forks"), random.Next(3)).forks);
                case RootAndLintel.Sluices: return ("closed", SequenceTracker.Push(RootAndLintel.SluiceOrder, puzzle.GetList("closed"), random.Next(7)));
                case RootAndLintel.Court: return ("ages", With("ages", random.Next(16), random.Next(1, 5)));
                case RootAndLintel.Log: return ("log", RootAndLintel.Step(puzzle.GetList("log"), random.Next(7)));
                case TurningBridge.Pond: return ("walk", TurningBridge.Walk(puzzle.GetList("walk"), random.Next(30)));
                case TurningBridge.Deck:
                    var plank = random.Next(6);
                    var (column, row, turns) = random.Next(3) == 0 ? (-1, -1, random.Next(4)) : (random.Next(-1, 5), random.Next(-1, 6), random.Next(4));
                    if (column >= 0 && !TurningBridge.Fits(puzzle.GetList("deck"), plank, column, row, turns)) return default;
                    if (column < 0) row = -1;
                    var deck = puzzle.GetList("deck");
                    (deck[plank * 3], deck[plank * 3 + 1], deck[plank * 3 + 2]) = (column, row, turns);
                    return ("deck", deck);
                case TurningBridge.Bridges:
                    var near = TurningBridge.Reachable(puzzle.GetList("turns"), puzzle.Here).Where(i => i != TurningBridge.LastIsland).ToList();
                    puzzle.Here = near[random.Next(near.Count)];
                    return ("turns", TurningBridge.Pull(puzzle.GetList("turns"), puzzle.Here));
                case TurningBridge.Lamp: return ("night", TurningBridge.Cross(puzzle.GetList("night"), Enumerable.Range(0, 4).OrderBy(_ => random.Next()).Take(random.Next(1, 3)).ToArray()));
                case StillWater.Halves: return Any("stones", 4);
                case StillWater.Knots: return ("places", StillWater.Turn(puzzle.GetList("places"), random.Next(5)));
                case StillWater.Double:
                    var you = puzzle.Get("you");
                    var steps = Enumerable.Range(0, 60).Where(c => StillWater.HasNear(c) && StillWater.AreBeside(you, c)).ToList();
                    if (steps.Count == 0) return default;
                    var to = steps[random.Next(steps.Count)];
                    var twin = StillWater.Answer(puzzle.Get("twin"), you, to);
                    if (to == StillWater.Meeting && twin == StillWater.Meeting) return default;
                    puzzle.Set("twin", twin);
                    return ("you", new[] { to });
                case StillWater.Lanterns: return ("lamps", With("lamps", random.Next(4), 1));
                case QuietMill.Weirs: return Any("weirs", 3);
                case QuietMill.Wheels: return ("wheels", QuietMill.Place(puzzle.GetList("wheels"), random.Next(QuietMill.Pegs.Length)));
                case QuietMill.Drum: return Any("pegs", 4);
                case QuietMill.Count: return ("count", random.Next(2) == 0 ? QuietMill.Crank(puzzle.GetList("count")) : QuietMill.Lift(puzzle.GetList("count"), random.Next(3)));
                case CanopyChoir.Leaves: return Any("turns", 4);
                case CanopyChoir.Hanging:
                    var birds = puzzle.GetList("birds");
                    var (one, other) = (random.Next(7), random.Next(7));
                    (birds[one], birds[other]) = (birds[other], birds[one]);
                    return ("birds", birds);
                case CanopyChoir.Round: return ("turns", With("turns", random.Next(1, 5), random.Next(CanopyChoir.Beats)));
                case CanopyChoir.Echo: return Any("first", 2);
                case LastSluice.Hearths: return ("yard", LastSluice.Mark(puzzle.GetList("yard"), random.Next(49)));
                case LastSluice.Gates: return ("gates", LastSluice.Move(puzzle.GetList("gates"), random.Next(8)));
                case LastSluice.Bridges: return ("planks", LastSluice.Lay(puzzle.GetList("planks"), random.Next(LastSluice.Spans.Length)));
                case LastSluice.Embers: return ("jumps", Enumerable.Range(0, 324).OrderBy(_ => random.Next()).Select(j => LastSluice.Jump(puzzle.GetList("jumps"), j / 18, j % 18)).FirstOrDefault(j => j != null));
                default: throw new ArgumentException($"Nobody has said how {puzzle.Id} is played");
            }
        }

        [Test]
        public void Rings_that_were_turned_the_wrong_way_need_no_new_beginning()
        {
            // Where a player stood and asked for help: only the outer ring was wrong.
            var puzzle = Alone(GranaryOfHours.Rules, GranaryOfHours.Rings);
            puzzle.Set("rings", 5, 5, 2, 6);
            Assert.AreEqual("Drag the outer ring 1 step clockwise. After that, 3 more moves.", puzzle.Clue(3));
            Follow(puzzle);
        }

        [Test]
        public void An_open_clue_can_tell_that_it_is_out_of_date()
        {
            var puzzle = Alone(GranaryOfHours.Rules, GranaryOfHours.Rings);
            var (version, clue) = (puzzle.Version, puzzle.Clue(3));
            puzzle.Set("rings", puzzle.GetList("rings"));
            Assert.AreEqual(version, puzzle.Version);
            puzzle.Set("rings", GranaryOfHours.Gears.Turn(puzzle.GetList("rings"), 0, 1));
            Assert.AreNotEqual(version, puzzle.Version);
            Assert.AreNotEqual(clue, puzzle.Clue(3));
        }
    }
}
