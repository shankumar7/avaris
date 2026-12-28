using System;
using System.Collections.Generic;
using System.Linq;

namespace Avaris.Core
{
    /// <summary>
    /// Blocks in a square frame. Each slides only along its own length. The first one has to reach the east side.
    /// State: how far each block stands from the west side, or from the bottom when it is upright.
    /// </summary>
    public sealed class SlidingBlocks
    {
        public struct Block
        {
            public bool Upright;
            /// <summary>The row of a lying block, counted from the bottom, or the column of an upright one.</summary>
            public int Line;
            public int Length;
        }

        public readonly int Size;
        public readonly Block[] Blocks;
        public readonly int[] Start;

        /// <param name="blocks">Upright, line, length and start of each block.</param>
        public SlidingBlocks(int size, params (bool upright, int line, int length, int start)[] blocks)
        {
            Size = size;
            Blocks = blocks.Select(b => new Block { Upright = b.upright, Line = b.line, Length = b.length }).ToArray();
            Start = blocks.Select(b => b.start).ToArray();
        }

        public bool IsFree(int[] state) => state[0] == Size - Blocks[0].Length;

        public IEnumerable<(int x, int y)> Cells(int[] state, int block)
        {
            var b = Blocks[block];
            for (var i = 0; i < b.Length; i++) yield return b.Upright ? (b.Line, state[block] + i) : (state[block] + i, b.Line);
        }

        /// <summary>The lowest and highest place a block can slide to now.</summary>
        public (int low, int high) Range(int[] state, int block)
        {
            var taken = new HashSet<(int, int)>(Enumerable.Range(0, Blocks.Length).Where(i => i != block).SelectMany(i => Cells(state, i)));
            var b = Blocks[block];
            bool Free(int along) => along >= 0 && along < Size && !taken.Contains(b.Upright ? (b.Line, along) : (along, b.Line));
            int low = state[block], high = low;
            while (Free(low - 1)) low--;
            while (Free(high + b.Length)) high++;
            return (low, high);
        }

        public List<(int block, int to)> Solve(int[] from) => StateSearch.Shortest(from, IsFree, Moves);

        /// <param name="block">What a block is called, and what the golden one is called.</param>
        public Advice Next(Puzzle puzzle, string key, string block, string golden)
        {
            var now = puzzle.GetList(key);
            var moves = Solve(now);
            var (moved, to) = moves[0];
            var by = to - now[moved];
            var after = (int[])now.Clone();
            after[moved] = to;
            var way = Blocks[moved].Upright ? by > 0 ? "up" : "down" : by > 0 ? "to the right" : "to the left";
            var text = IsFree(after) ? $"The way is free. Slide {golden} all the way to the right."
                : moved == 0 ? $"Slide {golden} {Words.Of(Math.Abs(by), "place")} {way}."
                : $"{Name(now, moved, block)} {Words.Of(Math.Abs(by), "place")} {way}.";
            return new Advice(text, moves.Count - 1, key, after);
        }

        /// <summary>Blocks carry no signs, so one is named by where it is now. First where to look, then what to do.</summary>
        string Name(int[] state, int block, string thing)
        {
            var b = Blocks[block];
            var beside = Enumerable.Range(0, Blocks.Length).Where(i => Blocks[i].Upright == b.Upright && Blocks[i].Line == b.Line).OrderBy(i => b.Upright ? -state[i] : state[i]).ToList();
            var at = beside.IndexOf(block);
            var which = beside.Count == 1 ? "" : at == 0 ? b.Upright ? "upper " : "left " : at == beside.Count - 1 ? b.Upright ? "lower " : "right " : "middle ";
            return b.Upright ? $"Column {b.Line + 1} from the left: slide the {which}standing {thing}" : $"Row {Size - b.Line} from the top: slide the {which}lying {thing}";
        }

        IEnumerable<((int, int), int[])> Moves(int[] state)
        {
            for (var block = 0; block < Blocks.Length; block++)
            {
                var (low, high) = Range(state, block);
                for (var to = low; to <= high; to++)
                {
                    if (to == state[block]) continue;
                    var next = (int[])state.Clone();
                    next[block] = to;
                    yield return ((block, to), next);
                }
            }
        }
    }
}
