using System;
using System.Collections.Generic;
using System.Linq;

namespace Avaris.Core
{
    /// <summary>Vessels that can only be poured until one is empty or the other is full.</summary>
    public sealed class Vessels
    {
        public readonly int[] Capacity;

        public Vessels(params int[] capacity) => Capacity = capacity;

        public int[] Pour(int[] levels, int from, int to)
        {
            var result = (int[])levels.Clone();
            if (from == to) return result;
            var amount = Math.Min(levels[from], Capacity[to] - levels[to]);
            result[from] -= amount;
            result[to] += amount;
            return result;
        }

        public List<(int from, int to)> Solve(int[] start, int[] goal) => StateSearch.Shortest(start, goal.SequenceEqual,
            levels => from a in Enumerable.Range(0, Capacity.Length)
                      from b in Enumerable.Range(0, Capacity.Length)
                      where a != b
                      select ((a, b), Pour(levels, a, b)));
    }
}
