using System.Collections.Generic;
using System.Linq;

namespace Avaris.Core
{
    /// <summary>Rings on hidden gears: turning one also turns others, the same way or the opposite way.</summary>
    public sealed class CoupledRings
    {
        public readonly int Steps;
        /// <summary>Gears[a][b] is how far ring b moves when ring a moves one step.</summary>
        public readonly int[][] Gears;

        public CoupledRings(int steps, params int[][] gears)
        {
            Steps = steps;
            Gears = gears;
        }

        public int[] Turn(int[] rings, int ring, int by) =>
            rings.Select((step, i) => ((step + Gears[ring][i] * by) % Steps + Steps) % Steps).ToArray();

        public List<(int ring, int by)> Solve(int[] from, int[] to) => StateSearch.Shortest(from, to.SequenceEqual,
            rings => from ring in Enumerable.Range(0, Gears.Length)
                     from way in new[] { 1, -1 }
                     select ((ring, way), Turn(rings, ring, way)));
    }
}
