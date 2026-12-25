using System.Collections.Generic;
using System.Linq;

namespace Avaris.Core
{
    /// <summary>Lamps joined by grooves. Touching one changes it and every lamp it is joined to.</summary>
    public sealed class ToggleGraph
    {
        public readonly int[][] Links;

        public ToggleGraph(params int[][] links) => Links = links;

        public int[] Touch(int[] lit, int lamp)
        {
            var result = (int[])lit.Clone();
            result[lamp] ^= 1;
            foreach (var other in Links[lamp]) result[other] ^= 1;
            return result;
        }

        public List<int> Solve(int[] from) => StateSearch.Shortest(from, lit => lit.All(l => l == 1),
            lit => Enumerable.Range(0, Links.Length).Select(lamp => (lamp, Touch(lit, lamp))));
    }
}
