using System.Collections.Generic;
using System.Linq;

namespace Avaris.Core
{
    /// <summary>
    /// Accepts inputs one at a time and keeps the longest correct tail, so someone who starts over in the middle
    /// of a wrong attempt is never held back by an invisible "wrong" state.
    /// </summary>
    public static class SequenceTracker
    {
        public static int[] Push(int[] order, int[] entered, int value)
        {
            var run = new List<int>(entered) { value };
            while (run.Count > 0 && !run.SequenceEqual(order.Take(run.Count))) run.RemoveAt(0);
            return run.ToArray();
        }
    }
}
