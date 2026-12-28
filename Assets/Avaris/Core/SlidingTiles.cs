using System;
using System.Collections.Generic;
using System.Linq;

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

        /// <summary>
        /// The places to touch, as few as possible, or null when there is no way. Looks first where the tiles have the least
        /// way left to go, because there are far too many arrangements to look at all of them while somebody waits.
        /// </summary>
        public List<int> Solve(int[] from)
        {
            int Key(int[] tiles) => tiles.Aggregate(0, (sum, tile) => sum * tiles.Length + tile);
            int Away(int[] tiles) => Enumerable.Range(0, tiles.Length).Where(i => tiles[i] != Gap)
                .Sum(i => Math.Abs(i % Size - tiles[i] % Size) + Math.Abs(i / Size - tiles[i] / Size));
            var known = new Dictionary<int, (int before, int place, int steps)> { [Key(from)] = (-1, -1, 0) };
            var done = new HashSet<int>();
            var open = new SortedDictionary<int, Stack<int[]>>();
            void Add(int[] tiles, int steps)
            {
                var length = steps + Away(tiles);
                if (!open.TryGetValue(length, out var stack)) open[length] = stack = new Stack<int[]>();
                stack.Push(tiles);
            }
            Add(from, 0);
            while (open.Count > 0)
            {
                var nearest = open.First();
                var tiles = nearest.Value.Pop();
                if (nearest.Value.Count == 0) open.Remove(nearest.Key);
                var key = Key(tiles);
                if (!done.Add(key)) continue;
                var steps = known[key].steps;
                if (Away(tiles) == 0)
                {
                    var path = new List<int>();
                    for (var at = known[key]; at.place >= 0; at = known[at.before]) path.Add(at.place);
                    path.Reverse();
                    return path;
                }
                for (var place = 0; place < tiles.Length; place++)
                {
                    var next = Slide(tiles, place);
                    if (next == null) continue;
                    var reached = Key(next);
                    if (known.TryGetValue(reached, out var old) && old.steps <= steps + 1) continue;
                    known[reached] = (key, place, steps + 1);
                    Add(next, steps + 1);
                }
            }
            return null;
        }
    }
}
