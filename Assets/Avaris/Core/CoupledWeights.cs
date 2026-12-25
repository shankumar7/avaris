using System.Collections.Generic;
using System.Linq;

namespace Avaris.Core
{
    /// <summary>Levers that each raise a set of weights one notch. A weight past the top drops to the bottom.</summary>
    public sealed class CoupledWeights
    {
        public readonly int Notches;
        public readonly int[][] Levers;

        public CoupledWeights(int notches, params int[][] levers)
        {
            Notches = notches;
            Levers = levers;
        }

        public int[] Pull(int[] heights, int lever)
        {
            var result = (int[])heights.Clone();
            foreach (var weight in Levers[lever]) result[weight] = (result[weight] + 1) % Notches;
            return result;
        }

        /// <summary>The shortest list of pulls between two states, or null when there is none.</summary>
        public List<int> Solve(int[] from, int[] to) => StateSearch.Shortest(from, to.SequenceEqual,
            heights => Enumerable.Range(0, Levers.Length).Select(lever => (lever, Pull(heights, lever))));
    }
}
