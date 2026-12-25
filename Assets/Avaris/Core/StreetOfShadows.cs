using System;
using System.Linq;
using System.Numerics;

namespace Avaris.Core
{
    /// <summary>
    /// Rules and layout of level 1-3: light a street of linked lamps, turn the sun itself until three shadows
    /// reach their marks at once, then name five families from what the walls say about them.
    /// </summary>
    public static class StreetOfShadows
    {
        public const string LevelId = "1-3";
        public const string Lamps = "lamps", Shadows = "shadows", Names = "names", Knocks = "knocks";

        // --- 1. Six lamps

        public static readonly ToggleGraph Grooves = new ToggleGraph(new[] { 1, 3 }, new[] { 0, 2 }, new[] { 1, 3, 4 }, new[] { 0, 2 }, new[] { 2, 5 }, new[] { 4 });
        public static readonly int[] LampsStart = { 0, 0, 1, 0, 1, 0 };
        public static readonly Vector3[] LampPlaces =
        {
            new Vector3(-2.7f, 0f, -25f), new Vector3(2.7f, 0f, -25f), new Vector3(2.7f, 0f, -18f),
            new Vector3(-2.7f, 0f, -18f), new Vector3(2.7f, 0f, -11f), new Vector3(-2.7f, 0f, -11f),
        };

        // --- 2. The sun and three obelisks. The scene uses this same direction for its light, so the shadows the
        //        player sees are the shadows that count.

        public const int Hours = 8, Notches = 6;
        public const int HourSolution = 5;
        public static readonly int[] NotchSolution = { 3, 1, 4 };
        public static readonly float[] ObeliskHeights = { 3f, 2.2f, 3.6f };
        public static readonly Vector3[] TrackStarts = { new Vector3(-10f, 0f, 4f), new Vector3(-2.5f, 0f, 4f), new Vector3(5f, 0f, 4f) };
        const float Touching = 0.45f;

        /// <summary>The way sunlight travels at an hour. Between the last hour and the first the sun swings back.</summary>
        public static Vector3 Sunlight(float hour)
        {
            hour = (hour % Hours + Hours) % Hours;
            var along = hour <= Hours - 1 ? hour / (Hours - 1) : Hours - hour;
            var bearing = (100.0 + 160.0 * along) * Math.PI / 180.0;
            var height = (26.0 + 8.0 * Math.Sin(Math.PI * along)) * Math.PI / 180.0;
            return new Vector3((float)(-Math.Sin(bearing) * Math.Cos(height)), (float)-Math.Sin(height), (float)(-Math.Cos(bearing) * Math.Cos(height)));
        }

        public static Vector3 ShadowTip(int obelisk, float notch, float hour)
        {
            var light = Sunlight(hour);
            var foot = TrackStarts[obelisk] + Vector3.UnitX * notch;
            return foot + new Vector3(light.X, 0f, light.Z) * (ObeliskHeights[obelisk] / -light.Y);
        }

        public static readonly Vector3[] Marks = Enumerable.Range(0, 3).Select(i => ShadowTip(i, NotchSolution[i], HourSolution)).ToArray();

        public static bool Touches(int obelisk, float notch, float hour) => Vector3.Distance(ShadowTip(obelisk, notch, hour), Marks[obelisk]) < Touching;

        // --- 3. Five families, west to east. Four tablets describe them.

        public static readonly string[] Families = { "eye", "star", "spiral", "twin", "seed" };
        public static readonly string[] NamesAnswer = { "spiral", "twin", "seed", "star", "eye" };

        /// <summary>What the tablets say, as rules, so that a test can prove there is exactly one answer.</summary>
        public static bool AgreesWithTablets(string[] order)
        {
            int At(string family) => Array.IndexOf(order, family);
            return Math.Abs(At("spiral") - At("seed")) == 2 && Math.Abs(At("star") - At("seed")) == 1
                && Math.Abs(At("eye") - At("star")) == 1 && At("spiral") < At("eye")
                && At("twin") > 0 && At("twin") < order.Length - 1;
        }

        // --- Optional: the children's knocking game

        public static readonly string[] DoorSigns = { "water", "mountain", "gate", "lamp" };
        public static readonly int[] KnockOrder = { 0, 2, 1, 2, 3 };

        public static readonly LevelRules Rules = new LevelRules
        {
            Id = LevelId, CreatePuzzles = CreatePuzzles, CreateWaypoints = CreateWaypoints,
            OptionalAt = { [Knocks] = "lamps_north" },
            Farewell = "The footprints lead out of the portal, never in. You are walking against them.",
        };

        public static PuzzleSet CreatePuzzles() => new PuzzleSet(new[]
        {
            new PuzzleDefinition
            {
                Id = Lamps, Title = "The Lamplighter",
                Initial = { ["lit"] = LampsStart },
                IsSatisfied = p => p.GetList("lit").All(l => l == 1),
                Hints = new[]
                {
                    "Golden grooves run from lamp to lamp under your feet.",
                    "Touching a lamp changes it, and changes every lamp its grooves lead to. Touching one twice undoes it, so each lamp needs at most one touch and the order does not matter.",
                    HintForLamps(),
                },
            },
            new PuzzleDefinition
            {
                Id = Shadows, Title = "The Hour of Long Shadows", Requires = new[] { Lamps },
                Initial = { ["hour"] = new[] { 1 }, ["notches"] = new[] { 0, 2, 5 } },
                IsSatisfied = p => Enumerable.Range(0, 3).All(i => Touches(i, p.GetList("notches")[i], p.Get("hour"))),
                Hints = new[]
                {
                    "The bronze disc in the court turns more than itself. Watch the ground while you move it.",
                    "The tip of each obelisk's shadow belongs on the golden mark beyond it. First find the hour at which all three shadows are long enough to reach. An hour that suits only one of them is the wrong hour.",
                    $"The disc stands at its {Ordinal(HourSolution)} notch. The western obelisk on its {Ordinal(NotchSolution[0])} notch from the left, the middle one on its {Ordinal(NotchSolution[1])}, the eastern one on its {Ordinal(NotchSolution[2])}.",
                },
            },
            new PuzzleDefinition
            {
                Id = Names, Title = "Five Families", Requires = new[] { Shadows },
                Initial = { ["seats"] = new[] { 0, 1, 2, 3, 4 } },
                Solution = { ["seats"] = NamesAnswer.Select(n => Array.IndexOf(Families, n)).ToArray() },
                Hints = new[]
                {
                    "Four tablets in the street and the court speak about the families. What you have read is kept under Notes in the pause menu.",
                    "Seed, star and eye have to stand in a row, with the star between the other two. The spiral stands two places from the seed. Only one direction leaves the spiral west of the eye.",
                    "From left to right: spiral, twins, seed, star, eye.",
                },
            },
            new PuzzleDefinition
            {
                Id = Knocks, Title = "The Knocking Game", Optional = true,
                Initial = { ["entered"] = Array.Empty<int>() },
                Solution = { ["entered"] = KnockOrder },
                Hints = new[]
                {
                    "Someone small has scratched a row of signs low on an eastern wall.",
                    "Four doors in the street carry the same signs above them. Knock in the order of the scratches.",
                    "Water, gate, mountain, gate, lamp.",
                },
            },
        });

        static string Ordinal(int zeroBased) => new[] { "first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth" }[zeroBased];

        static string HintForLamps()
        {
            var names = new[] { "first on the left", "first on the right", "second on the right", "second on the left", "third on the right", "third on the left" };
            return "From the first arrangement, touch each of these once: " + string.Join(", ", Grooves.Solve(LampsStart).Select(i => names[i])) + ".";
        }

        public static WaypointGraph CreateWaypoints()
        {
            var graph = new WaypointGraph();
            Vector3 P(float x, float z, float y = 0f) => new Vector3(x, y, z);
            graph.Add("start", P(0f, -29f)).Face = P(0f, 0f, 1.6f);
            graph.Add("lamps_south", P(0f, -25f), "start");
            graph.Add("lamps_middle", P(0f, -18f), "lamps_south");
            graph.Add("lamps_north", P(0f, -11f), "lamps_middle");
            graph.Add("court", P(0f, -5.6f), "lamps_north").Face = P(0f, 14f, 1.8f);
            graph.Add("sundial", P(0f, -2.2f), "court").Face = P(0f, 0f, 1f);
            graph.Add("obelisk_west", P(-7.5f, 1f), "sundial", "court").Face = P(-7.5f, 4f, 1.4f);
            graph.Add("obelisk_middle", P(2.6f, 1.4f), "sundial").Face = P(0f, 4f, 1.2f);
            graph.Add("obelisk_east", P(7.5f, 1f), "obelisk_middle", "court").Face = P(7.5f, 4f, 1.4f);
            graph.Add("garden", P(-11f, -2.6f), "obelisk_west", "court").Face = P(-14f, -2.6f, 1.2f);
            graph.Add("east_wall", P(12f, -2f), "obelisk_east", "court").Face = P(15f, -2f, 1.2f);
            graph.Add("names", P(-4.4f, 9.2f), "obelisk_west").Face = P(-6.6f, 13f, 1.6f);
            graph.Add("west_wall", P(-11.6f, 8f), "names", "obelisk_west").Face = P(-15f, 8f, 1.2f);
            graph.Add("gate", P(0f, 10.6f), "names").Face = P(0f, 14f, 1.8f);
            graph.Add("portal", P(0f, 16.4f), "gate").Open = false;
            return graph;
        }
    }
}
