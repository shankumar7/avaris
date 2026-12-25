using System;
using System.Collections.Generic;
using System.Linq;

namespace Avaris.Core
{
    /// <summary>Finds shortest solutions. Used to write hints and to prove in tests that every puzzle can be solved.</summary>
    public static class StateSearch
    {
        /// <returns>The moves, or null when no goal can be reached.</returns>
        public static List<TMove> Shortest<TMove>(int[] start, Func<int[], bool> isGoal,
            Func<int[], IEnumerable<(TMove move, int[] state)>> next)
        {
            string Key(int[] state) => string.Join(",", state);
            var paths = new Dictionary<string, List<TMove>> { [Key(start)] = new List<TMove>() };
            var queue = new Queue<int[]>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                var path = paths[Key(current)];
                if (isGoal(current)) return path;
                foreach (var (move, state) in next(current))
                {
                    if (paths.ContainsKey(Key(state))) continue;
                    paths[Key(state)] = new List<TMove>(path) { move };
                    queue.Enqueue(state);
                }
            }
            return null;
        }
    }
}
