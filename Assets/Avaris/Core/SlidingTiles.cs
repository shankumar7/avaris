using System;

namespace Avaris.Core
{
    /// <summary>Numbered tiles in a square frame with one gap. Row 0 is the top. The gap carries the highest number.</summary>
    public sealed class SlidingTiles
    {
        public readonly int Size;

        public SlidingTiles(int size) => Size = size;

        public int Gap => Size * Size - 1;

        /// <summary>Slides the tile at a place into the gap, or returns null when it is not beside it.</summary>
        public int[] Slide(int[] tiles, int place)
        {
            var gap = Array.IndexOf(tiles, Gap);
            if (Math.Abs(gap % Size - place % Size) + Math.Abs(gap / Size - place / Size) != 1) return null;
            var next = (int[])tiles.Clone();
            (next[gap], next[place]) = (next[place], next[gap]);
            return next;
        }
    }
}
