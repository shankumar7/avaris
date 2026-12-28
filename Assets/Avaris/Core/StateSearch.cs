using System;
using System.Collections.Generic;

namespace Avaris.Core
{
    /// <summary>Finds shortest solutions. Used to give the next move and to prove in tests that every puzzle can be solved.</summary>
    public static class StateSearch
    {
        /// <summary>Short and quick to compare. The numbers of a state are small, and never less than -1.</summary>
        static string Key(int[] state)
        {
            var key = new char[state.Length];
            for (var i = 0; i < key.Length; i++) key[i] = (char)(state[i] + 1);
            return new string(key);
        }

        /// <returns>The moves, or null when no goal can be reached.</returns>
        public static List<TMove> Shortest<TMove>(int[] start, Func<int[], bool> isGoal,
            Func<int[], IEnumerable<(TMove move, int[] state)>> next)
        {
            var from = new Dictionary<string, (string before, TMove move)> { [Key(start)] = (null, default) };
            var queue = new Queue<(string key, int[] state)>();
            queue.Enqueue((Key(start), start));
            while (queue.Count > 0)
            {
                var (key, current) = queue.Dequeue();
                if (isGoal(current))
                {
                    var path = new List<TMove>();
                    for (var step = from[key]; step.before != null; step = from[step.before]) path.Add(step.move);
                    path.Reverse();
                    return path;
                }
                foreach (var (move, state) in next(current))
                {
                    var reached = Key(state);
                    if (from.ContainsKey(reached)) continue;
                    from[reached] = (key, move);
                    queue.Enqueue((reached, state));
                }
            }
            return null;
        }

        /// <summary>
        /// For puzzles where the same thing is often done several times in a row: the fewest touches, and among those the
        /// way with the fewest different things to do. Whoever does the first of them has exactly one less before them.
        /// </summary>
        /// <param name="kinds">How many different things can be done.</param>
        /// <param name="most">How often one of them is worth doing in a row.</param>
        /// <param name="once">What a state becomes, or null when that cannot be done now.</param>
        public static List<(int kind, int times, int[] after)> Grouped(int[] start, Func<int[], bool> isGoal, int kinds, int most, Func<int[], int, int[]> once)
        {
            const int Touch = 1000;
            var known = new Dictionary<string, (string before, int kind, int times, int[] state, int cost)> { [Key(start)] = (null, 0, 0, start, 0) };
            var open = new SortedDictionary<int, Queue<string>> { [0] = new Queue<string>(new[] { Key(start) }) };
            while (open.Count > 0)
            {
                using var first = open.GetEnumerator();
                first.MoveNext();
                var (cost, queue) = (first.Current.Key, first.Current.Value);
                if (queue.Count == 0)
                {
                    open.Remove(cost);
                    continue;
                }
                var key = queue.Dequeue();
                var current = known[key];
                if (current.cost < cost) continue;
                if (isGoal(current.state))
                {
                    var path = new List<(int, int, int[])>();
                    for (var step = current; step.before != null; step = known[step.before]) path.Add((step.kind, step.times, step.state));
                    path.Reverse();
                    return path;
                }
                for (var kind = 0; kind < kinds; kind++)
                {
                    var state = current.state;
                    for (var times = 1; times <= most && (state = once(state, kind)) != null; times++)
                    {
                        var (reached, total) = (Key(state), cost + times * Touch + 1);
                        if (known.TryGetValue(reached, out var old) && old.cost <= total) continue;
                        known[reached] = (key, kind, times, state, total);
                        if (!open.TryGetValue(total, out var later)) open[total] = later = new Queue<string>();
                        later.Enqueue(reached);
                    }
                }
            }
            return null;
        }
    }
}
