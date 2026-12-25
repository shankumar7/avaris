using System;
using System.Collections.Generic;
using System.Linq;

namespace Avaris.Core
{
    /// <summary>Rings of stones that share some of their places, so a stone can pass from one ring to the other.</summary>
    public sealed class CrossingRings
    {
        /// <summary>The places of each ring, clockwise.</summary>
        public readonly int[][] Rings;

        public CrossingRings(params int[][] rings) => Rings = rings;

        /// <summary>Turns one ring clockwise by a number of places.</summary>
        public int[] Turn(int[] stones, int ring, int by)
        {
            var next = (int[])stones.Clone();
            var places = Rings[ring];
            for (var i = 0; i < places.Length; i++)
                next[places[((i + by) % places.Length + places.Length) % places.Length]] = stones[places[i]];
            return next;
        }

        public List<(int ring, int by)> Solve(int[] from, Func<int[], bool> isGoal) => StateSearch.Shortest(from, isGoal,
            s => from ring in Enumerable.Range(0, Rings.Length)
                 from way in new[] { 1, -1 }
                 select ((ring, way), Turn(s, ring, way)));
    }
}
