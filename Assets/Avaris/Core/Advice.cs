using System;
using System.Collections.Generic;
using System.Linq;

namespace Avaris.Core
{
    /// <summary>
    /// The next thing to do in a puzzle, worked out from where it stands now and not from how it began. So it stays true
    /// whatever the player has tried before asking.
    /// </summary>
    public sealed class Advice
    {
        /// <summary>One move, in words that need nothing explained.</summary>
        public readonly string Text;
        /// <summary>How many moves are still to be made after this one.</summary>
        public readonly int Left;
        /// <summary>The state that the move leads to. A test follows it to the end.</summary>
        public readonly (string key, int[] value)[] Leads;
        /// <summary>There is no way on from here: the puzzle has to be begun again.</summary>
        public bool StartsAgain;
        /// <summary>For moves that are made somewhere in particular, see <see cref="Puzzle.Here"/>.</summary>
        public int At = -1;

        public Advice(string text, int left, params (string key, int[] value)[] leads)
        {
            Text = text;
            Left = left;
            Leads = leads;
        }

        public Advice(string text, int left, string key, params int[] value) : this(text, left, (key, value)) { }

        /// <summary>The whole clue.</summary>
        public string Say() => $"{Text} {(Left == 0 ? "That is the last move." : $"After that, {Words.Of(Left, "more move")}.")}";

        /// <summary>The first of all the moves that are left.</summary>
        public static Advice First(IReadOnlyList<(string text, string key, int[] value)> moves) =>
            moves.Count == 0 ? new Advice("Everything is in its place here.", 0) : new Advice(moves[0].text, moves.Count - 1, moves[0].key, moves[0].value);

        /// <summary>The first of the moves that <see cref="StateSearch.Grouped"/> found.</summary>
        /// <param name="say">Gets what is to be done, and how often.</param>
        public static Advice First(List<(int kind, int times, int[] after)> way, string key, Func<int, int, string> say) => new Advice(say(way[0].kind, way[0].times), way.Count - 1, key, way[0].after);

        /// <summary>For parts that do not touch each other: sets them right one by one.</summary>
        /// <param name="steps">After how many steps a part is back where it was.</param>
        /// <param name="say">Gets the part and the steps it needs.</param>
        public static Advice Places(Puzzle puzzle, string key, int[] goal, int steps, Func<int, int, string> say) => First(PlaceMoves(puzzle.GetList(key), key, goal, steps, say));

        public static List<(string text, string key, int[] value)> PlaceMoves(int[] now, string key, int[] goal, int steps, Func<int, int, string> say)
        {
            var moves = new List<(string, string, int[])>();
            for (var i = 0; i < goal.Length; i++)
            {
                if (now[i] == goal[i]) continue;
                var by = ((goal[i] - now[i]) % steps + steps) % steps;
                now = (int[])now.Clone();
                now[i] = goal[i];
                moves.Add((say(i, by), key, now));
            }
            return moves;
        }

        /// <summary>For things to be touched in one order.</summary>
        public static Advice InOrder(Puzzle puzzle, string key, int[] order, Func<int, string> say)
        {
            var done = puzzle.GetList(key);
            return new Advice(say(order[done.Length]), order.Length - done.Length - 1, key, order.Take(done.Length + 1).ToArray());
        }

        /// <summary>The answer that asks for the fewest changes.</summary>
        public static int[] Nearest(IEnumerable<int[]> answers, int[] now) => answers.OrderBy(a => a.Where((value, i) => value != now[i]).Count()).First();
    }

    /// <summary>The few phrases that clues are made of, so that the same thing is called the same everywhere.</summary>
    public static class Words
    {
        static readonly string[] Order = { "first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth" };

        /// <summary>Counted from 0.</summary>
        public static string Nth(int index) => Order[index];
        public static string Times(int count) => count == 1 ? "once" : count == 2 ? "twice" : $"{count} times";
        public static string Of(int count, string thing) => count == 1 ? $"1 {thing}" : $"{count} {thing}s";
        public static string Slide(string what, int by) => $"Slide {what} {Of(Math.Abs(by), "place")} to the {(by > 0 ? "right" : "left")}.";

        /// <summary>A ring that lies flat on a wall or table. One tap is one step, always the same way round.</summary>
        public static string Ring(string what, int by, int steps, bool tapsWithTheClock = false)
        {
            by = (by % steps + steps) % steps;
            return by * 2 <= steps ? $"Tap {what} {Times(by)}." : $"Drag {what} {Of(steps - by, "step")} {(tapsWithTheClock ? "counterclockwise" : "clockwise")}.";
        }

        /// <summary>Something that stands and turns on its foot, with many small steps. Each one can be heard.</summary>
        public static string Drum(string what, int by, int steps) => by * 2 <= steps
            ? $"Turn {what}: drag it to the left for {Of(by, "click")}, or tap it {Times(by)}."
            : $"Turn {what}: drag it to the right for {Of(steps - by, "click")}.";

        static readonly Dictionary<string, string> Signs = new Dictionary<string, string>
        {
            ["eye"] = "the eye", ["water"] = "the water (two waves)", ["gate"] = "the gate (an arch)", ["mountain"] = "the mountain (two triangles)",
            ["star"] = "the star", ["spiral"] = "the spiral", ["twin"] = "the twins (two circles)", ["seed"] = "the seed (a drop with a dot)", ["lamp"] = "the lamp",
            ["dawn"] = "the rising sun (half a sun above a line)", ["zenith"] = "the full sun (a circle)", ["dusk"] = "the setting sun (half a sun below a line)", ["night"] = "the night (three dots)",
        };

        /// <summary>What a carved sign is called, and what it looks like.</summary>
        public static string Sign(string glyph) => Signs[glyph];
    }
}
