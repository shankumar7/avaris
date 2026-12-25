using System.Linq;

namespace Avaris.Core
{
    /// <summary>
    /// Four pegs in a row for toothed wheels: the first drives the second, a rod joins the second to the third, and
    /// the third drives the fourth. Pegs hold the index of a wheel plus one, or 0 when empty.
    /// </summary>
    public sealed class GearTrain
    {
        /// <summary>The number on each wheel: its size and its count of teeth.</summary>
        public readonly int[] Wheels;
        /// <summary>What the numbers of the first pair and of the second pair add up to when they just touch.</summary>
        public readonly int[] Reach;

        public GearTrain(int[] wheels, int first, int second)
        {
            Wheels = wheels;
            Reach = new[] { first, second };
        }

        int Number(int[] pegs, int peg) => pegs[peg] == 0 ? 0 : Wheels[pegs[peg] - 1];

        /// <summary>Whether a wheel can go on a peg beside what is there already. A gap is allowed; a clash is not.</summary>
        public bool Fits(int[] pegs, int peg, int wheel) =>
            pegs[peg] == 0 && !pegs.Contains(wheel + 1) && Wheels[wheel] + Number(pegs, peg ^ 1) <= Reach[peg / 2];

        public bool Meshes(int[] pegs, int pair) =>
            pegs[pair * 2] != 0 && pegs[pair * 2 + 1] != 0 && Number(pegs, pair * 2) + Number(pegs, pair * 2 + 1) == Reach[pair];

        /// <summary>Turns of a peg for one turn of the first, or 0 when it stands still.</summary>
        public float Turns(int[] pegs, int peg)
        {
            if (pegs[0] == 0) return 0f;
            if (peg == 0) return 1f;
            if (!Meshes(pegs, 0)) return 0f;
            var second = -(float)Number(pegs, 0) / Number(pegs, 1);
            if (peg < 3) return second;
            return Meshes(pegs, 1) ? -second * Number(pegs, 2) / Number(pegs, 3) : 0f;
        }
    }
}
