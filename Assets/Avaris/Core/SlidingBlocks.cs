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
