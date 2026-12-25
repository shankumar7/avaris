using System.Collections.Generic;
using System.Linq;

namespace Avaris.Core
{
    /// <summary>
    /// A row of parts that hold each other. The first moves freely. Any other moves only while the one before it is
    /// closed (1) and all those before that are open (0). There are never more than two moves, one of them back.
    /// </summary>
    public static class LockedFingers
    {
        public static bool CanMove(int[] closed, int finger) =>
            finger == 0 || closed[finger - 1] == 1 && closed.Take(finger - 1).All(c => c == 0);

        public static int[] Move(int[] closed, int finger)
        {
            var next = (int[])closed.Clone();
            if (CanMove(closed, finger)) next[finger] = 1 - next[finger];
            return next;
        }

        public static List<int> Solve(int[] from) => StateSearch.Shortest(from, s => s.All(c => c == 0),
            s => Enumerable.Range(0, s.Length).Where(f => CanMove(s, f)).Select(f => (f, Move(s, f))));
    }
}
