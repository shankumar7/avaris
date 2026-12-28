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
                    "Light all six lamps in the street. When you tap a lamp, the lamps that are joined to it by gold lines change too.",
                    "A burning lamp goes out and a dark one lights up. No lamp needs more than one tap, and the order does not matter.",
                },
                Next = NextLamp,
            },
            new PuzzleDefinition
            {
                Id = Shadows, Title = "The Hour of Long Shadows", Requires = new[] { Lamps },
                Initial = { ["hour"] = new[] { 1 }, ["notches"] = new[] { 0, 2, 5 } },
                IsSatisfied = p => Enumerable.Range(0, 3).All(i => Touches(i, p.GetList("notches")[i], p.Get("hour"))),
                Hints = new[]
                {
                    "Make the shadows of the three tall stones touch the three gold circles on the ground. Turn the bronze disc in the middle to move the sun, and slide the stones along their grooves.",
                    "Set the sun first: each shadow must be long enough to reach its circle. Then slide the stones. A circle lights up when its shadow is right, and all three must be lit together.",
                },
                Next = NextShadow,
            },
            new PuzzleDefinition
            {
                Id = Names, Title = "Five Families", Requires = new[] { Shadows },
                Initial = { ["seats"] = new[] { 0, 1, 2, 3, 4 } },
                Solution = { ["seats"] = NamesAnswer.Select(n => Array.IndexOf(Families, n)).ToArray() },
                Hints = new[]
                {
                    "Turn the five drums until the five families stand in the order in which they lived. Four tablets in the street and in the court tell you who lived beside whom.",
                    "The star lived between the seed and the eye. The spiral lived two houses from the seed, and further left than the eye. You can read the tablets again: pause, then Notes.",
                },
                Next = NextFamily,
            },
            new PuzzleDefinition
            {
                Id = Knocks, Title = "The Knocking Game", Optional = true,
                Initial = { ["entered"] = Array.Empty<int>() },
                Solution = { ["entered"] = KnockOrder },
                Hints = new[]
                {
                    "Knock on the four doors of the street in the right order. The order is scratched low on a wall on the right, near the last lamps.",
                    "There are five knocks, so you need one door twice. Look at the sign above each door. After a mistake just begin again.",
                },
                Next = p => Advice.InOrder(p, "entered", KnockOrder, door => $"Knock on the door with {Words.Sign(DoorSigns[door])}: {DoorPlaces[door]}."),
            },
        });

        // --- The next move

        static readonly string[] LampNames = { "first lamp on the left", "first lamp on the right", "second lamp on the right", "second lamp on the left", "third lamp on the right", "third lamp on the left" };
        static readonly string[] DoorPlaces = { "the first one on the left", "the first one on the right", "the second one on the right", "the second one on the left" };

        static Advice NextLamp(Puzzle p)
        {
            var lit = p.GetList("lit");
            var lamps = Grooves.Solve(lit).OrderBy(l => l).ToList();
            return new Advice($"Tap the {LampNames[lamps[0]]} of the street.", lamps.Count - 1, "lit", Grooves.Touch(lit, lamps[0]));
        }

        static Advice NextShadow(Puzzle p) => Advice.First(Advice.PlaceMoves(p.GetList("hour"), "hour", new[] { HourSolution }, Hours, (_, taps) => $"Tap the bronze disc in the middle of the court {Words.Times(taps)}.")
            .Concat(Advice.PlaceMoves(p.GetList("notches"), "notches", NotchSolution, 2 * Notches,
                (i, by) => Words.Slide($"the {new[] { "left", "middle", "right" }[i]} tall stone", by < Notches ? by : by - 2 * Notches))).ToList());

        static Advice NextFamily(Puzzle p) => Advice.Places(p, "seats", p.Definition.Solution["seats"], Families.Length,
            (seat, taps) => $"Tap the {Words.Nth(seat)} drum from the left {Words.Times(taps)}. It must show {Words.Sign(NamesAnswer[seat])}.");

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
