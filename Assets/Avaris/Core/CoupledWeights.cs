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
        public List<int> Solve(int[] from, int[] to)
        {
            string Key(int[] h) => string.Join(",", h);
            var paths = new Dictionary<string, List<int>> { [Key(from)] = new List<int>() };
            var queue = new Queue<int[]>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                var path = paths[Key(current)];
                if (current.SequenceEqual(to)) return path;
                for (var lever = 0; lever < Levers.Length; lever++)
                {
                    var next = Pull(current, lever);
                    if (paths.ContainsKey(Key(next))) continue;
                    paths[Key(next)] = new List<int>(path) { lever };
                    queue.Enqueue(next);
                }
            }
            return null;
        }
    }
}
