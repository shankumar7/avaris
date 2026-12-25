using System.Linq;

namespace Avaris.Core
{
    /// <summary>
    /// A pair of scales with one fixed weight on the west pan. Every other stone lies on the shelf (0), the west
    /// pan (1) or the east pan (2).
    /// </summary>
    public sealed class BalanceScale
    {
        public const int Shelf = 0, West = 1, East = 2;

        public readonly int[] Weights;
        public readonly int Fixed;

        public BalanceScale(int fixedWeight, params int[] weights)
        {
            Fixed = fixedWeight;
            Weights = weights;
        }

        /// <summary>How much heavier the west pan is. Negative when the east pan is heavier.</summary>
        public int Difference(int[] places) =>
            Fixed + places.Select((place, i) => place == West ? Weights[i] : place == East ? -Weights[i] : 0).Sum();

        /// <summary>Solved when every stone is on a pan and the beam is level.</summary>
        public bool IsLevel(int[] places) => places.All(p => p != Shelf) && Difference(places) == 0;
    }
}
