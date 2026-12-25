using System.Collections.Generic;

namespace Avaris.Core
{
    /// <summary>
    /// A grid of conduits turned in quarter steps. Energy floods from the sources through every pair of facing
    /// ends. For circuit puzzles in later chapters.
    /// </summary>
    public sealed class EnergyNetwork
    {
        public const int North = 1, East = 2, South = 4, West = 8;

        static readonly (int end, int dx, int dy, int opposite)[] Directions =
        {
            (North, 0, -1, South), (East, 1, 0, West), (South, 0, 1, North), (West, -1, 0, East),
        };

        readonly Dictionary<(int x, int y), int> ends = new Dictionary<(int, int), int>();
        readonly Dictionary<(int x, int y), int> turns = new Dictionary<(int, int), int>();
        readonly List<(int x, int y)> sources = new List<(int, int)>();

        public void Place(int x, int y, int openEnds, int quarterTurns = 0, bool source = false)
        {
            ends[(x, y)] = openEnds;
            turns[(x, y)] = ((quarterTurns % 4) + 4) % 4;
            if (source) sources.Add((x, y));
        }

        public void Turn(int x, int y) => turns[(x, y)] = (turns[(x, y)] + 1) % 4;

        public int EndsAt(int x, int y)
        {
            if (!ends.TryGetValue((x, y), out var mask)) return 0;
            for (var i = 0; i < turns[(x, y)]; i++) mask = ((mask << 1) | (mask >> 3)) & 15;
            return mask;
        }

        public HashSet<(int x, int y)> Powered()
        {
            var lit = new HashSet<(int, int)>(sources);
            var open = new Stack<(int x, int y)>(sources);
            while (open.Count > 0)
            {
                var (x, y) = open.Pop();
                foreach (var d in Directions)
                {
                    var next = (x + d.dx, y + d.dy);
                    if ((EndsAt(x, y) & d.end) != 0 && (EndsAt(next.Item1, next.Item2) & d.opposite) != 0 && lit.Add(next))
                        open.Push(next);
                }
            }
            return lit;
        }
    }
}
