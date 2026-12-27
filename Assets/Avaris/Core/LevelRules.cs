using System;
using System.Collections.Generic;
using System.Linq;

namespace Avaris.Core
{
    /// <summary>What the game needs to know about a level before its scene exists.</summary>
    public sealed class LevelRules
    {
        public string Id;
        public Func<PuzzleSet> CreatePuzzles;
        public Func<WaypointGraph> CreateWaypoints;
        /// <summary>Waypoint next to each optional puzzle. Asking for a hint there is asking about that puzzle.</summary>
        public Dictionary<string, string> OptionalAt = new Dictionary<string, string>();
        /// <summary>Shown when the level is finished.</summary>
        public string Farewell = "";

        static LevelRules[] all;

        /// <summary>
        /// Made when first asked for, and never as an initial value of this class. The levels create objects of this class
        /// while they are being set up themselves: on a phone that would run the initial values first, and find the level
        /// that is still being set up empty.
        /// </summary>
        public static LevelRules[] All => all ??= new[] { GateOfAwakening.Rules, WeighingHall.Rules, StreetOfShadows.Rules, GranaryOfHours.Rules, BuriedColossus.Rules,
            Meridian.Rules, RootAndLintel.Rules, TurningBridge.Rules, StillWater.Rules, QuietMill.Rules, CanopyChoir.Rules, LastSluice.Rules };

        public static LevelRules Find(string id) => All.First(l => l.Id == id);
    }
}
