using System;
using System.Collections.Generic;
using System.Numerics;

namespace Avaris.Core
{
    /// <summary>
    /// Rules and layout of level 1-1. The scene builds itself from this and the tests solve it from this, so the
    /// level that is tested is the level that ships.
    /// Metres. X is east, Y up, Z north: the player starts in the south and the temple gate faces them.
    /// </summary>
    public static class GateOfAwakening
    {
        public const string LevelId = "1-1";

        // Puzzle ids
        public const string Hours = "hours", Weights = "weights", Sun = "sun", Dial = "dial", Stones = "stones";

        // --- 1. The Four Hours: pillar n (1..4 notches) must show Glyphs.Hours[n] to the path.

        public static readonly Vector3[] Pillars =
        {
            new Vector3(4.6f, 0f, -21f), new Vector3(4.6f, 0f, -13f), new Vector3(-4.6f, 0f, -21f), new Vector3(-4.6f, 0f, -13f),
        };

        /// <summary>The glyph a pillar turned by `step` quarter turns shows to the path.</summary>
        public static string PillarShows(int step) => Glyphs.Hours[step];

        // --- 2. The Three Weights

        public static readonly CoupledWeights Shrine = new CoupledWeights(4, new[] { 0, 1 }, new[] { 1, 2 }, new[] { 0, 1, 2 });
        public static readonly int[] WeightsStart = { 0, 2, 1 };
        public static readonly int[] WeightsGoal = { 3, 3, 1 };

        // --- 3. The Borrowed Sun: a level beam from the heliostat, two mirrors, then the crystal.

        public const int TurnSteps = 24;
        public static readonly Vector3 Heliostat = new Vector3(11.5f, 2.2f, -6f);
        public static readonly Vector3 WestMirror = new Vector3(-10.5f, 2.2f, 6.5f);
        public static readonly Vector3 EastMirror = new Vector3(10.5f, 2.2f, 5.5f);
        public static readonly Vector3 Crystal = new Vector3(0f, 10.5f, 14.5f);
        /// <summary>A broken wall that keeps the heliostat from reaching the east mirror directly.</summary>
        public static readonly Vector3 WallCentre = new Vector3(11f, 1.8f, 0f);
        public static readonly Vector3 WallSize = new Vector3(4.2f, 3.6f, 1.2f);

        static readonly Dictionary<string, int[]> SunStart = new Dictionary<string, int[]>
        {
            ["lens"] = new[] { 0 }, ["heliostat"] = new[] { 5 }, ["west"] = new[] { 20 }, ["east"] = new[] { 17 }, ["lit"] = new[] { 0 },
        };
        static readonly Dictionary<string, int> SunSolution = new Dictionary<string, int>
        {
            ["heliostat"] = 16, ["west"] = 4, ["east"] = 9,
        };

        /// <summary>
        /// The direction a device faces at a (possibly fractional) step. The zero of each device is chosen so that
        /// its solution lies exactly on a notch.
        /// </summary>
        public static Vector3 Facing(string device, float step)
        {
            Vector3 solved;
            switch (device)
            {
                case "heliostat": solved = LightTracer.LevelDirection(Heliostat, WestMirror); break;
                case "west": solved = LightTracer.NormalBetween(Heliostat, WestMirror, EastMirror); break;
                case "east": solved = LightTracer.NormalBetween(WestMirror, EastMirror, Crystal); break;
                default: throw new ArgumentException(device);
            }
            return LightTracer.Turn(solved, (step - SunSolution[device]) * 2f * (float)Math.PI / TurnSteps);
        }

        public static LightPath TraceSun(float heliostat, float west, float east, Func<Vector3, Vector3, Vector3?> obstacle = null)
        {
            var rise = Crystal - EastMirror;
            var elements = new[]
            {
                new LightElement { Id = "west", Position = WestMirror, Radius = 0.75f, IsMirror = true, Normal = Facing("west", west) },
                new LightElement { Id = "east", Position = EastMirror, Radius = 0.75f, IsMirror = true, Normal = Facing("east", east),
                    Lift = rise.Y / new Vector2(rise.X, rise.Z).Length() },
                new LightElement { Id = "crystal", Position = Crystal, Radius = 0.9f },
            };
            return LightTracer.Trace(Heliostat, Facing("heliostat", heliostat), elements, (from, to) =>
            {
                var wall = SegmentHitsBox(from, to, WallCentre, WallSize);
                return wall ?? obstacle?.Invoke(from, to);
            });
        }

        // --- 4. The Dial: rings from outer to inner. A ring at step s shows the glyph RingOrder[ring][s] at the top.

        public static readonly int[][] RingOrder =
        {
            new[] { 0, 3, 5, 1, 7, 2, 6, 4 }, new[] { 6, 1, 4, 0, 2, 5, 3, 7 }, new[] { 2, 7, 0, 6, 1, 3, 4, 5 },
        };
        /// <summary>What the crystal writes on the floor: large, medium, small.</summary>
        public static readonly string[] Revealed = { "gate", "eye", "spiral" };

        public static string RingShows(int ring, int step) => Glyphs.GateWords[RingOrder[ring][step]];

        static int StepShowing(int ring, string glyph) =>
            Array.FindIndex(RingOrder[ring], index => Glyphs.GateWords[index] == glyph);

        // --- Optional: The Singing Stones, numbered from west to east.

        public static readonly int[] Song = { 2, 0, 3, 1, 4 };

        public static readonly LevelRules Rules = new LevelRules
        {
            Id = LevelId, CreatePuzzles = CreatePuzzles, CreateWaypoints = CreateWaypoints,
            OptionalAt = { [Stones] = "stones" },
            Farewell = "Behind the gate a stair goes down, not up.",
        };

        // --- Puzzles

        public static PuzzleSet CreatePuzzles() => new PuzzleSet(new[]
        {
            new PuzzleDefinition
            {
                Id = Hours, Title = "The Four Hours",
                Initial = { ["pillars"] = new[] { 2, 0, 3, 1 } },
                Solution = { ["pillars"] = new[] { 0, 1, 2, 3 } },
                Hints = new[]
                {
                    "Someone carved these four pillars twice: once in stone here, and once on the fallen slab by the path.",
                    "Each pillar has notches at its foot, one to four. The slab shows the sun above pillars with the same notches. Turn each drum until the matching sign faces the path.",
                    "One notch: the sun rising over a line. Two notches: the full sun, high. Three notches: the sun hanging below a line. Four notches: three stars.",
                },
            },
            new PuzzleDefinition
            {
                Id = Weights, Title = "The Three Weights", Requires = new[] { Hours },
                Initial = { ["heights"] = WeightsStart },
                Solution = { ["heights"] = WeightsGoal },
                Hints = new[]
                {
                    "The three stones in the wall want to hang somewhere in particular. Look beside their shafts.",
                    "Gold marks show where each stone belongs. The dots on a lever show which stones it lifts. A stone lifted past the top falls to the bottom, so nothing here can be spoiled.",
                    HintForWeights(),
                },
            },
            new PuzzleDefinition
            {
                Id = Sun, Title = "The Borrowed Sun", Requires = new[] { Weights },
                Initial = SunStart,
                Solution = { ["lit"] = new[] { 1 } },
                Hints = new[]
                {
                    "The tall bronze eye east of the square is missing its lens. The square has just offered you one.",
                    "With the lens in place the eye throws a beam. Send it to the mirror in the west, from there to the mirror in the east, and that one will lift it to the crystal above the gate.",
                    "Turn the bronze eye until its beam strikes the west mirror. Turn the west mirror until the beam crosses in front of the steps to the east mirror. Turn the east mirror until the beam climbs into the ring above the gate.",
                },
            },
            new PuzzleDefinition
            {
                Id = Dial, Title = "The Dial", Requires = new[] { Sun },
                Initial = { ["rings"] = new[] { 0, 1, 2 } },
                Solution = { ["rings"] = new[] { StepShowing(0, Revealed[0]), StepShowing(1, Revealed[1]), StepShowing(2, Revealed[2]) } },
                Hints = new[]
                {
                    "The crystal is not only shining. It is writing. Look at the floor in front of the steps.",
                    "Three signs on the floor: large, middle and small. Three rings on the gate: large, middle and small. Bring each sign to the mark at the top.",
                    "Outer ring: the arch with a line through its middle. Middle ring: the eye. Inner ring: the spiral.",
                },
            },
            new PuzzleDefinition
            {
                Id = Stones, Title = "The Singing Stones", Optional = true,
                Initial = { ["entered"] = Array.Empty<int>() },
                Solution = { ["entered"] = Song },
                Hints = new[]
                {
                    "When the wind rises, the five stones in the east do not all answer at once.",
                    "They ring one after another, and each one glows as it sounds. Touch them in the same order.",
                    "Counting from the left: third, first, fourth, second, fifth.",
                },
            },
        });

        /// <summary>Called by the heliostat and mirrors whenever one of them comes to rest, and by the lens.</summary>
        public static LightPath UpdateSun(Puzzle sun, Func<Vector3, Vector3, Vector3?> obstacle = null)
        {
            if (sun.Get("lens") == 0) return null;
            var path = TraceSun(sun.Get("heliostat"), sun.Get("west"), sun.Get("east"), obstacle);
            if (path.Reaches("crystal")) sun.Set("lit", 1);
            return path;
        }

        static string HintForWeights()
        {
            var names = new[] { "left", "middle", "right" };
            var counts = new int[3];
            foreach (var lever in Shrine.Solve(WeightsStart, WeightsGoal)) counts[lever]++;
            var parts = new List<string>();
            for (var i = 0; i < 3; i++)
                if (counts[i] > 0) parts.Add($"{names[i]} lever {counts[i]} {(counts[i] == 1 ? "time" : "times")}");
            return $"From where the stones first hung, in any order: {string.Join(", ", parts)}. The turned stone beside the door puts them back.";
        }

        static Vector3? SegmentHitsBox(Vector3 from, Vector3 to, Vector3 centre, Vector3 size)
        {
            var low = centre - size * 0.5f;
            var high = centre + size * 0.5f;
            var d = to - from;
            float enter = 0f, exit = 1f;
            foreach (var (start, delta, min, max) in new[]
                { (from.X, d.X, low.X, high.X), (from.Y, d.Y, low.Y, high.Y), (from.Z, d.Z, low.Z, high.Z) })
            {
                if (Math.Abs(delta) < 1e-6f)
                {
                    if (start < min || start > max) return null;
                    continue;
                }
                var a = (min - start) / delta;
                var b = (max - start) / delta;
                enter = Math.Max(enter, Math.Min(a, b));
                exit = Math.Min(exit, Math.Max(a, b));
            }
            return enter <= exit ? from + d * enter : (Vector3?)null;
        }

        // --- Where the player can stand

        public static WaypointGraph CreateWaypoints()
        {
            var graph = new WaypointGraph();
            Vector3 P(float x, float z, float y = 0f) => new Vector3(x, y, z);
            graph.Add("start", P(0f, -40f, 1.6f)).Face = P(0f, 0f, 4f);
            graph.Add("stela", P(-1.6f, -31f), "start").Face = P(-4f, -30f, 1f);
            graph.Add("pillars_south", P(0f, -21f), "stela");
            graph.Add("pillars_north", P(0f, -13f), "pillars_south");
            graph.Add("square_south", P(0f, -7.2f), "pillars_north").Face = P(0f, 14f, 4f);
            graph.Add("square_west", P(-4.4f, -3f), "square_south");
            graph.Add("square_east", P(4.4f, -3f), "square_south");
            graph.Add("floor", P(0f, 1.4f), "square_west", "square_east").Face = P(0f, 4.4f);
            graph.Add("shrine_door", P(-9f, -1f), "square_west").Face = P(-14f, -1f, 1.6f);
            graph.Add("shrine", P(-12.8f, -1f), "shrine_door").Open = false;
            graph.Add("west_mirror", P(-8.6f, 5f), "square_west", "floor").Face = WestMirror;
            graph.Add("heliostat", P(9.6f, -7.2f), "square_east", "square_south").Face = Heliostat;
            graph.Add("east_mirror", P(8.4f, 4f), "square_east", "floor").Face = EastMirror;
            graph.Add("steps", P(0f, 7.4f), "floor", "west_mirror", "east_mirror").Face = P(0f, 14f, 3.8f);
            graph.Add("landing", P(0f, 11.8f, 1.2f), "steps").Face = P(0f, 14f, 3.8f);
            graph.Add("stones", P(16f, -12.4f), "heliostat").Face = P(19f, -14f, 1f);
            graph.Add("colossus", P(-12.4f, -17.4f), "pillars_south", "pillars_north").Face = P(-17f, -19f, 2.5f);
            graph.Add("behind_colossus", P(-19.5f, -13.6f), "colossus").Face = P(-20.5f, -16.5f, 0.5f);
            graph.Add("sanctum", P(0f, 17f, 1.2f), "landing").Open = false;
            graph.Add("portal", P(0f, 21f, 1.2f), "sanctum").Open = false;
            return graph;
        }
    }
}
