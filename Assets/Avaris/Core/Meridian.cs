using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Avaris.Core
{
    /// <summary>
    /// Rules and layout of level 1-6, the end of the first chapter: set the wheels of a clock as large as a square,
    /// put its eight watches in order, then lead light past five mirrors without letting it take a shorter way.
    /// </summary>
    public static class Meridian
    {
        public const string LevelId = "1-6";
        public const string Wheels = "wheels", Watches = "watches", Light = "light", Picture = "picture";

        // --- 1. The wheels

        public static readonly GearTrain Train = new GearTrain(new[] { 6, 3, 9, 4, 12, 8 }, 15, 12);
        /// <summary>How often the last wheel goes round while the first does so once: the watches in a day.</summary>
        public const int WatchesInADay = 8;

        public static bool KeepsTime(int[] pegs) => Math.Abs(Train.Turns(pegs, 3) - WatchesInADay) < 0.001f;

        // --- 2. Eight pillars in a bow, the first in the east. Each shows one of the four hours of Glyphs.Hours.

        public static readonly int[] WatchesAnswer = { 3, 0, 2, 0, 1, 3, 2, 1 };
        public static readonly int[] WatchesStart = { 0, 1, 1, 2, 3, 2, 0, 3 };

        /// <summary>What the tablets say, as rules, so that a test can prove there is exactly one answer.</summary>
        public static bool AgreesWithTablets(int[] row)
        {
            if (row[0] != 3) return false;
            for (var hour = 0; hour < 4; hour++)
            {
                var at = Enumerable.Range(0, 8).Where(i => row[i] == hour).ToArray();
                if (at.Length != 2 || at[1] - at[0] - 1 != hour + 1) return false;
            }
            return true;
        }

        public static readonly Vector3 Centre = new Vector3(0f, 0f, -3f);

        /// <summary>The direction of a pillar from the centre of the square, in degrees clockwise from north.</summary>
        public static float PillarBearing(int pillar) => 78f - 22f * pillar - (pillar >= 4 ? 2f : 0f);

        public static Vector3 Around(float bearing, float distance)
        {
            var angle = bearing * Math.PI / 180.0;
            return Centre + new Vector3((float)Math.Sin(angle), 0f, (float)Math.Cos(angle)) * distance;
        }

        // --- 3. The long way round

        public const int TurnSteps = 24;
        public const float BeamHeight = 2f, GnomonRadius = 2f;
        public static readonly Vector3 Source = new Vector3(0f, BeamHeight, -17f);
        public static readonly Vector3 Crystal = new Vector3(0f, BeamHeight, 15f);
        public static readonly Vector3[] Mirrors =
        {
            new Vector3(7f, BeamHeight, -4.2f), new Vector3(3.1f, BeamHeight, 5.8f), new Vector3(-4.2f, BeamHeight, 5.1f),
            new Vector3(-9.5f, BeamHeight, -2.3f), new Vector3(-6.5f, BeamHeight, -10.1f),
        };
        public static readonly int[] MirrorsAnswer = { 7, 15, 3, 20, 11 };
        public static readonly int[] MirrorsStart = { 14, 4, 18, 9, 1 };

        /// <summary>The level direction a mirror faces, also between two notches.</summary>
        public static Vector3 Facing(int mirror, float notch)
        {
            var before = mirror == 0 ? Source : Mirrors[mirror - 1];
            var after = mirror == Mirrors.Length - 1 ? Crystal : Mirrors[mirror + 1];
            return LightTracer.Turn(LightTracer.NormalBetween(before, Mirrors[mirror], after), (notch - MirrorsAnswer[mirror]) * (float)(2.0 * Math.PI / TurnSteps));
        }

        /// <param name="obstacle">Anything else that stops light, for drawing.</param>
        public static LightPath TraceLight(float[] notches, Func<Vector3, Vector3, Vector3?> obstacle = null)
        {
            var elements = Mirrors.Select((m, i) => new LightElement { Id = "mirror" + i, Position = m, Radius = 0.95f, IsMirror = true, Normal = Facing(i, notches[i]) })
                .Append(new LightElement { Id = "crystal", Position = Crystal, Radius = 0.95f }).ToArray();
            return LightTracer.Trace(Source, Mirrors[0] - Source, elements, (from, to) => StopAtGnomon(from, to) ?? obstacle?.Invoke(from, to));
        }

        public static bool GoesTheLongWay(LightPath path) => path.Reaches("crystal") && path.Hits.Distinct().Count() == Mirrors.Length + 1;

        static Vector3? StopAtGnomon(Vector3 from, Vector3 to)
        {
            var way = to - from;
            var offset = new Vector3(from.X - Centre.X, 0f, from.Z - Centre.Z);
            float a = way.X * way.X + way.Z * way.Z, b = way.X * offset.X + way.Z * offset.Z;
            var root = b * b - a * (offset.LengthSquared() - GnomonRadius * GnomonRadius);
            if (root < 0f) return null;
            var t = (-b - (float)Math.Sqrt(root)) / a;
            return t > 0f && t < 1f ? from + way * t : (Vector3?)null;
        }

        // --- Optional: the broken picture

        public static readonly SlidingTiles Tiles = new SlidingTiles(3);
        public static readonly int[] TilesStart = { 2, 3, 0, 6, 1, 7, 5, 4, 8 };
        /// <summary>The wheels with twelve, three, eight and four dots.</summary>
        static readonly int[] WheelsAnswer = { 5, 2, 6, 4 };

        static Advice NextWheel(Puzzle p)
        {
            var pegs = p.GetList("pegs");
            var moves = new List<(string, string, int[])>();
            // What hangs wrong comes off first: it may be in the way, or be needed somewhere else.
            foreach (var peg in Enumerable.Range(0, 4).Where(i => pegs[i] != 0 && pegs[i] != WheelsAnswer[i]).ToArray())
            {
                pegs = (int[])pegs.Clone();
                pegs[peg] = 0;
                moves.Add(($"Tap the wheel on the {Words.Nth(peg)} peg from the left, to take it off.", "pegs", pegs));
            }
            moves.AddRange(Advice.PlaceMoves(pegs, "pegs", WheelsAnswer, 7, (peg, _) => $"Tap the wheel with {Train.Wheels[WheelsAnswer[peg] - 1]} dots, then tap the {Words.Nth(peg)} peg from the left."));
            return Advice.First(moves);
        }

        static Advice NextTile(Puzzle p)
        {
            var tiles = p.GetList("tiles");
            var places = Tiles.Solve(tiles);
            return new Advice($"Tap the tile with {Words.Of(tiles[places[0]] + 1, "dot")}.", places.Count - 1, "tiles", Tiles.Slide(tiles, places[0]));
        }

        public static readonly LevelRules Rules = new LevelRules
        {
            Id = LevelId, CreatePuzzles = CreatePuzzles, CreateWaypoints = CreateWaypoints,
            OptionalAt = { [Picture] = "picture" },
            Farewell = "The first temple is awake. Everything in it was built to measure one thing, and that one thing is running out.\nBeyond the light you can hear leaves.",
        };

        public static PuzzleSet CreatePuzzles() => new PuzzleSet(new[]
        {
            new PuzzleDefinition
            {
                Id = Wheels, Title = "The First Wheel",
                Initial = { ["pegs"] = new int[4] },
                IsSatisfied = p => KeepsTime(p.GetList("pegs")),
                Hints = new[]
                {
                    "Hang four of the six wheels on the four pegs. The last wheel must turn 8 times while the first one turns once. Tap a wheel, then a peg.",
                    "Count the dots on the wheels. Two wheels turn each other only when they touch: the pair on the left needs 15 dots together, the pair on the right 12. A big wheel makes a small one turn faster.",
                },
                Next = NextWheel,
            },
            new PuzzleDefinition
            {
                Id = Watches, Title = "Eight Watches", Requires = new[] { Wheels },
                Initial = { ["row"] = WatchesStart },
                Solution = { ["row"] = WatchesAnswer },
                Hints = new[]
                {
                    "Turn the eight pillars until their signs are in the right order. Tap a pillar to turn it. Three tablets tell you the order.",
                    "Count from the right, where the pillar has a round gold mark: it shows night. Between the two rising suns stands 1 pillar, between the two full suns 2, between the two setting suns 3, and between the two nights 4.",
                },
                Next = p => Advice.Places(p, "row", WatchesAnswer, 4, (pillar, taps) => $"Tap the {Words.Nth(pillar)} pillar from the right {Words.Times(taps)}. It must show {Words.Sign(Glyphs.Hours[WatchesAnswer[pillar]])}."),
            },
            new PuzzleDefinition
            {
                Id = Light, Title = "The Long Way Round", Requires = new[] { Watches },
                Initial = { ["mirrors"] = MirrorsStart },
                IsSatisfied = p => GoesTheLongWay(TraceLight(p.GetList("mirrors").Select(n => (float)n).ToArray())),
                Hints = new[]
                {
                    "Send the light from mirror to mirror, all the way round, until it reaches the crystal in the gate. Drag a mirror to turn it.",
                    "Count the marks at the foot of each mirror: 1 to 5. The light must visit them in that order. There are shorter ways to the crystal, but they do not open the gate.",
                },
                Next = p => Advice.Places(p, "mirrors", MirrorsAnswer, TurnSteps, (mirror, by) => $"{Words.Drum($"the mirror with {Words.Of(mirror + 1, "mark")} at its foot", by, TurnSteps)} The light must hit {(mirror == 4 ? "the crystal in the gate" : $"the mirror with {mirror + 2} marks")}."),
            },
            new PuzzleDefinition
            {
                Id = Picture, Title = "The Broken Sun", Optional = true,
                Initial = { ["tiles"] = TilesStart },
                Solution = { ["tiles"] = Enumerable.Range(0, 9).ToArray() },
                Hints = new[]
                {
                    "Put the picture of the sun together again. Tap a tile beside the gap to slide it into the gap.",
                    "The dots are numbers. Tiles 1, 2 and 3 belong in the top row, 4, 5 and 6 in the middle row, 7 and 8 in the bottom row, and the gap at the bottom right.",
                },
                Next = NextTile,
            },
        });

        public static WaypointGraph CreateWaypoints()
        {
            var graph = new WaypointGraph();
            Vector3 P(float x, float z, float y = 0f) => new Vector3(x, y, z);
            graph.Add("start", P(0f, -29f)).Face = P(0f, 10f, 3f);
            graph.Add("south", P(0f, -21f), "start").Face = P(0f, -17f, 2f);
            graph.Add("plaza", P(2.8f, -13.4f), "south").Face = P(0f, -3f, 4f);
            graph.Add("east", P(3.8f, -7f), "plaza").Face = Mirrors[0];
            graph.Add("north_east", P(4.3f, 2.4f), "east").Face = Mirrors[1];
            graph.Add("north_west", P(-4.2f, 1.6f), "north_east").Face = Mirrors[2];
            graph.Add("west", P(-6.4f, -2.4f), "north_west").Face = Mirrors[3];
            graph.Add("south_west", P(-3.4f, -9.6f), "west", "plaza").Face = Mirrors[4];
            graph.Add("engine", P(-10.6f, -7.2f), "west").Face = P(-17f, -7.2f, 2.4f);
            graph.Add("picture", P(10.8f, -9.4f), "east", "plaza").Face = P(16f, -9.4f, 2f);
            var pillars = new List<string>();
            for (var i = 0; i < 8; i++)
            {
                var id = $"watch{i + 1}";
                graph.Add(id, Around(PillarBearing(i), 10.7f), pillars.Skip(i - 1).ToArray()).Face = Around(PillarBearing(i), 13f) + Vector3.UnitY * 1.3f;
                pillars.Add(id);
            }
            void Link(string a, string b)
            {
                graph[a].Links.Add(graph[b]);
                graph[b].Links.Add(graph[a]);
            }
            Link("watch1", "picture");
            Link("watch3", "north_east");
            Link("south_west", "engine");
            Link("watch6", "north_west");
            graph.Add("gate", P(0f, 10.8f), "watch4", "watch5").Face = P(0f, 15f, 2.2f);
            graph.Add("portal", P(0f, 17.4f), "gate").Open = false;
            return graph;
        }
    }
}
