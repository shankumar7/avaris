using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Avaris.Core;
using UnityEngine;
using Root = Avaris.Core.RootAndLintel;

namespace Avaris
{
    /// <summary>Level 2-1: a forest that was closed down in good order, and the machines that closed it.</summary>
    public sealed class RootLevel : LevelScene
    {
        public override string Id => Root.LevelId;
        public override Track Music => Track.Root;

        const float StreamZ = 7.5f, HighWater = -0.6f, LowWater = -2.6f;
        Transform stream;
        readonly Transform[] flaps = new Transform[7];
        readonly float[] lean = new float[7];
        readonly Transform[] stumps = new Transform[Root.Side * Root.Side];
        readonly float[] grown = new float[Root.Side * Root.Side];
        readonly Interactable[] stumpParts = new Interactable[Root.Side * Root.Side];
        readonly Transform[] walkers = new Transform[6];
        readonly int[] seats = new int[6];
        readonly Transform[] blades = new Transform[Root.Gates.Length];

        static float Height(float x, float z)
        {
            var bed = 1f - Mathf.SmoothStep(0f, 1f, (Mathf.Abs(z - StreamZ) - 1.2f) / 1.7f);
            return Mathf.Lerp(Forest.Height(x, z), -2.2f, bed);
        }

        bool IsOpen(float x, float z)
        {
            float Near(float cx, float cz) => new Vector2(x - cx, z - cz).magnitude;
            return Mathf.Abs(x) < 3.6f && z > -36f || Mathf.Abs(z - StreamZ) < 4.4f && Mathf.Abs(x) < 18f || Mathf.Abs(z + 5f) < 2.2f && Mathf.Abs(x) < 16f || z > 13f && z < 34f && Mathf.Abs(x) < 9.4f
                || Near(-10.4f, -14f) < 5.4f || Near(9.6f, 0.6f) < 4.4f || Near(-9.4f, -0.4f) < 5f || Near(11f, -17f) < 3f || Graph.All.Any(p => Near(p.Position.X, p.Position.Z) < 3.6f);
        }

        protected override void Build()
        {
            Desert.Ground(transform, Surface.Moss, Height);
            Forest.Light(transform, new Vector3(-0.62f, -0.66f, 0.5f), new Color(1f, 0.90f, 0.66f), 1.75f);
            Forest.Build(transform, 2101, IsOpen, Height);
            stream = Forest.Water(transform, new Vector3(0f, HighWater, StreamZ), new Vector2(130f, 6.4f), Height);
            Player.WaterLine = HighWater - 0.05f;
            BuildRuins();
            BuildForks();
            BuildSluices();
            BuildCourt();
            BuildLog();
            BuildNiche(Root.Log, "last_gate", new Vector3(-10.2f, 0f, -3f), new Vector3(0.8f, 0f, 0.6f), "log");
            BuildPortal(new Vector3(0f, 2.15f, 31.6f));

            AddTablet("forest_edge", new Vector3(3.3f, 1.25f, -17.4f), new Vector3(-0.78f, 0f, -0.62f), "path", new[] { "seed" }, 0, true);
            AddTablet("seed_rule", new Vector3(-7.5f, 1.25f, -17.4f), new Vector3(0.5f, 0f, 0.86f), "seeds", new[] { "twin" }, 0, true);
            AddTablet("seed_marks", new Vector3(-7.5f, 1.25f, -10.6f), new Vector3(0.5f, 0f, -0.86f), "seeds", new[] { "seed" }, 0, true);
            AddTablet("sluice_rule", new Vector3(7.8f, 1.25f, -3.9f), new Vector3(-0.46f, 0f, 0.89f), "sluices", new[] { "water", "gate" }, 0, true);
            AddTablet("log_rule", new Vector3(-7.2f, 1.25f, 2.9f), new Vector3(0.22f, 0f, -0.97f), "log", new[] { "twin" }, 0, true);
            AddTablet("court_rule", new Vector3(-7.6f, 1.25f, 19.6f), new Vector3(0.82f, 0f, -0.57f), "court_west", new[] { "ring" }, 4, true);
            AddTablet("court_sight", new Vector3(7.6f, 1.25f, 19.6f), new Vector3(-0.82f, 0f, -0.57f), "court_east", new[] { "eye" }, 2, true);

            // A fallen trunk, open at one end, with something in it.
            new MeshBuilder().At(new Vector3(12.6f, 0.55f, -16.2f), Quaternion.Euler(0f, 24f, 90f)).Of(Surface.Bark).Lathe(Vector3.zero, 12, new Vector2(0.5f, 1.2f), new Vector2(0.72f, 1.2f), new Vector2(0.8f, -3.6f), new Vector2(0f, -3.6f))
                .Of(Surface.Moss).Block(new Vector3(0.6f, -1.6f, 0f), new Vector3(0.36f, 3f, 1f), 0.16f).Create("Hollow trunk", transform, true);
            var twig = new MeshBuilder();
            foreach (var side in new[] { -1f, 1f })
                twig.At(new Vector3(side * 0.05f, 0f, 0f), Quaternion.Euler(0f, 0f, side * -9f)).Of(Surface.Bark).Lathe(Vector3.zero, 6, new Vector2(0.05f, 0f), new Vector2(0.03f, 0.6f), new Vector2(0f, 0.62f));
            twig.At(Vector3.zero).Of(Surface.Gold).Lathe(new Vector3(0f, 0.16f, 0f), 10, new Vector2(0.12f, 0f), new Vector2(0.12f, 0.1f));
            AddArtifact("tied_twig", new Vector3(10.9f, Forest.Height(10.9f, -17.2f) + 0.01f, -17.2f), twig, "hollow");
        }

        void BuildRuins()
        {
            var random = new System.Random(2102);
            var paving = new MeshBuilder();
            Vector3 P(float x, float z) => new Vector3(x, 0f, z);
            Forest.Path(paving, random, P(0f, -31f), P(0f, 3.4f));
            Forest.Path(paving, random, P(-1.6f, -14f), P(-7.6f, -14f), 1.9f);
            Forest.Path(paving, random, P(1.6f, -0.6f), P(7f, -0.2f), 1.9f);
            Forest.Path(paving, random, P(-1.6f, -0.6f), P(-7.6f, -0.4f), 1.9f);
            Forest.Path(paving, random, P(0f, 11.8f), P(0f, 14.4f));
            Forest.Path(paving, random, P(0f, 22.4f), P(0f, 32f));
            paving.Create("Paving", transform, true);

            var walls = new MeshBuilder();
            foreach (var side in new[] { -1f, 1f })
            {
                walls.At(Vector3.zero).Of(Surface.Stone).Masonry(new Vector3(side * 5.2f, -0.2f, -5f), new Vector3(6f, 4.2f, 1.1f), 0.85f, 1.6f, random);
                walls.Masonry(new Vector3(side * 11f, -0.2f, -5f), new Vector3(5.6f, 2.5f, 1f), 0.85f, 1.6f, random);
                walls.Of(Surface.Moss).Block(new Vector3(side * 11f, 2.32f, -5f), new Vector3(5.5f, 0.16f, 1.2f), 0.07f).Block(new Vector3(side * 6.4f, 4.02f, -5f), new Vector3(3f, 0.16f, 1.3f), 0.07f);
                walls.Of(Surface.Stone).Masonry(new Vector3(side * 6.2f, -0.2f, 26f), new Vector3(8f, 5f, 1.2f), 0.95f, 1.8f, random);
                walls.Of(Surface.Moss).Block(new Vector3(side * 7f, 4.84f, 26f), new Vector3(5f, 0.18f, 1.4f), 0.08f);
                // Quays, and the posts that the long stone hangs from.
                foreach (var bank in new[] { 4.2f, 10.8f })
                {
                    walls.Of(Surface.Stone).Block(new Vector3(side * 4f, -0.62f, bank), new Vector3(5.2f, 1.3f, 0.9f), 0.06f);
                    walls.Of(Surface.Bark).Block(new Vector3(side * 1.75f, 2.4f, bank), new Vector3(0.42f, 5.4f, 0.42f), 0.08f);
                }
            }
            foreach (var bank in new[] { 4.2f, 10.8f })
            {
                walls.Of(Surface.Stone).Block(new Vector3(0f, -0.72f, bank), new Vector3(3f, 1f, 0.9f), 0.06f);
                walls.Of(Surface.Bark).Block(new Vector3(0f, 5.1f, bank), new Vector3(4.6f, 0.44f, 0.5f), 0.08f);
                walls.Of(Surface.Glaze).Block(new Vector3(0f, 5.4f, bank), new Vector3(3.4f, 0.16f, 0.3f), 0.04f);
            }
            walls.Of(Surface.Pale).Block(new Vector3(0f, 4.4f, -5f), new Vector3(5.4f, 0.8f, 1.4f), 0.08f).Block(new Vector3(0f, 5.2f, 26f), new Vector3(5.8f, 0.95f, 1.5f), 0.08f);
            walls.Of(Surface.Glaze).Block(new Vector3(0f, 5.2f, 25.22f), new Vector3(4.6f, 0.24f, 0.08f), 0.02f);
            walls.Create("Walls", transform, true);

            // Roots grown through the first gate. They let go.
            var roots = new MeshBuilder();
            for (var i = 0; i < 13; i++)
            {
                var x = (i - 6) * 0.36f;
                roots.At(new Vector3(x, 0f, (i % 3 - 1) * 0.16f), Quaternion.Euler((i % 4 - 1.5f) * 2.5f, i * 40f, (i % 5 - 2) * 3.4f)).Of(i % 4 == 2 ? Surface.Moss : Surface.Bark)
                    .Lathe(Vector3.zero, 7, new Vector2(0.26f, -0.3f), new Vector2(0.17f, 1.2f), new Vector2(0.2f, 2.4f), new Vector2(0.12f, 4.1f));
            }
            AddDoor(Root.Forks, roots.Create("Roots", transform, true, new Vector3(0f, 0f, -5f)).transform, Vector3.down * 4.6f, 5f, Root.BehindCurtain);

            // The long stone. With the water gone its float sinks, and the stone comes down across the bed.
            var lintel = new MeshBuilder().Of(Surface.Pale).Block(Vector3.zero, new Vector3(2.5f, 0.42f, 7.4f), 0.06f).Of(Surface.Gold);
            foreach (var z in new[] { -3.3f, 3.3f }) lintel.Block(new Vector3(0f, 0.2f, z), new Vector3(2.52f, 0.06f, 0.16f), 0.02f);
            lintel.Of(Surface.Dark);
            foreach (var x in new[] { -1.1f, 1.1f })
                foreach (var z in new[] { -3.3f, 3.3f }) lintel.Block(new Vector3(x, 1f, z), new Vector3(0.07f, 1.7f, 0.07f), 0.01f);
            AddDoor(Root.Sluices, lintel.Create("Long stone", transform, true, new Vector3(0f, 3.1f, StreamZ)).transform, Vector3.down * 3.28f, 6f, Root.AcrossStream);

            var door = new MeshBuilder().Of(Surface.Pale).Block(Vector3.zero, new Vector3(4.3f, 5f, 0.5f), 0.06f).Of(Surface.Dark).Glyph("seed", new Vector3(0f, 0.4f, -0.26f), 0.9f)
                .Of(Surface.Gold).Block(new Vector3(0f, -1.2f, -0.27f), new Vector3(2.6f, 0.08f, 0.05f), 0.01f);
            AddDoor(Root.Court, door.Create("Lintel door", transform, true, new Vector3(0f, 2.3f, 26f)).transform, Vector3.down * 5f, 6f);
        }

        // --- 1. The Fair Forks

        const float ForkWide = 0.92f;
        static readonly Spot ForkWall = new Spot(new Vector3(-9f, 2.1f, -14f), Vector3.right);
        /// <summary>Places on the wall by row: 0 the mouths, 1 the upper forks, 2 the lower forks, 3 the outlets.</summary>
        static Vector2 ForkPlace(int row, int index) => new Vector2((index - (row < 2 ? 1f : row == 2 ? 1.5f : 2f)) * ForkWide, new[] { 1.25f, 0.72f, -0.18f, -1.08f }[row]);
        static float LeanOf(float value) => (value * 2f - 1f) * 27f;

        void BuildForks()
        {
            var puzzle = Puzzles[Root.Forks];
            // A dead tree, as wide as a room, flat on one side.
            new MeshBuilder().At(new Vector3(-11.9f, -0.3f, -14f)).Of(Surface.Bark).Lathe(Vector3.zero, 14, new Vector2(2.9f, 0f), new Vector2(2.4f, 1f), new Vector2(2.1f, 4.4f), new Vector2(2.3f, 6.2f), new Vector2(1.7f, 6.6f), new Vector2(1.5f, 5.4f), new Vector2(0f, 5.2f))
                .Of(Surface.Moss).Lathe(Vector3.zero, 14, new Vector2(2.32f, 6.1f), new Vector2(2.36f, 6.3f), new Vector2(1.7f, 6.72f)).Create("Dead tree", transform, true);
            var station = AddStation("Fair Forks", ForkWall, new Vector2(4.6f, 3.6f), 4.5f, "seeds", 48f);
            var wall = new MeshBuilder().At(ForkWall.Centre, ForkWall.Facing).Of(Surface.Pale).Block(new Vector3(0f, 0f, 0.2f), new Vector3(4.7f, 3.5f, 0.4f), 0.06f)
                .Of(Surface.Stone).Block(new Vector3(0f, -1.95f, 0.1f), new Vector3(5f, 0.6f, 0.9f), 0.06f).Block(new Vector3(0f, 1.82f, 0.1f), new Vector3(5f, 0.26f, 0.8f), 0.06f);
            void Groove(Vector2 a, Vector2 b)
            {
                var middle = (a + b) * 0.5f;
                wall.At(ForkWall.At(middle.x, middle.y, -0.005f), ForkWall.Facing * Quaternion.AngleAxis(Mathf.Atan2(a.x - b.x, b.y - a.y) * Mathf.Rad2Deg, Vector3.forward)).Of(Surface.Dark).Block(Vector3.zero, new Vector3(0.24f, (b - a).magnitude + 0.1f, 0.03f), 0.01f);
            }
            for (var i = 0; i < Root.Mouths; i++) Groove(ForkPlace(0, i), ForkPlace(1, i));
            for (var fork = 0; fork < 7; fork++)
            {
                var row = fork < Root.Mouths ? 1 : 2;
                var index = row == 1 ? fork : fork - Root.Mouths;
                var at = ForkPlace(row, index);
                Groove(at, ForkPlace(row + 1, index));
                Groove(at, ForkPlace(row + 1, index + 1));
                // The stud shows the way it should lean in the end.
                var stud = MeshBuilder.Clock(180f - LeanOf(Root.ForksGoal[fork]) * 1.9f) * 0.42f;
                wall.At(ForkWall.At(at.x + stud.x, at.y + stud.y, -0.02f), ForkWall.Facing).Of(Surface.Gold).Disc(new Vector3(0f, 0f, -0.05f), 0.065f, 14).Ring(Vector3.zero, 0.05f, 0.075f, 0.08f, 14);
                flaps[fork] = new MeshBuilder().Of(Surface.Glaze).Block(new Vector3(0f, -0.2f, 0f), new Vector3(0.1f, 0.5f, 0.09f), 0.03f).Of(Surface.Gold).Disc(new Vector3(0f, 0f, -0.075f), 0.07f, 14).Of(Surface.Glaze).Ring(Vector3.zero, 0.06f, 0.11f, 0.14f, 16)
                    .Create($"Fork {fork + 1}", transform, false, ForkWall.At(at.x, at.y, -0.07f)).transform;
            }
            for (var i = 0; i < 5; i++)
                wall.At(ForkWall.At(ForkPlace(3, i).x, ForkPlace(3, i).y - 0.14f, -0.12f), ForkWall.Facing).Of(Surface.Stone).Block(Vector3.zero, new Vector3(0.44f, 0.16f, 0.3f), 0.05f);
            for (var i = 0; i < Root.Mouths; i++)
            {
                var mouth = i;
                var at = ForkWall.At(ForkPlace(0, i).x, ForkPlace(0, i).y + 0.12f, -0.12f);
                wall.At(at, ForkWall.Facing).Of(Surface.Gold).Lathe(new Vector3(0f, -0.14f, 0f), 14, new Vector2(0.1f, 0f), new Vector2(0.24f, 0.26f), new Vector2(0.2f, 0.26f), new Vector2(0.06f, 0.06f), new Vector2(0f, 0.06f));
                var part = Interactable.Create<Interactable>($"Mouth {i + 1}", transform, at, new Vector3(0.5f, 0.62f, 0.86f));
                part.Station = station;
                part.Used += () =>
                {
                    var (forks, way) = Root.Drop(puzzle.GetList("forks"), mouth);
                    StartCoroutine(Fall(way));
                    puzzle.Set("forks", forks);
                };
                LockWith(puzzle, part);
            }
            wall.Create("Fork wall", transform, true);
            AddReset(puzzle, station, ForkWall.At(1.95f, 1.35f, -0.08f), ForkWall.Facing);
            puzzle.Restored += () =>
            {
                for (var i = 0; i < 7; i++) lean[i] = puzzle.GetList("forks")[i];
                ShowForks();
            };
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "forks", "Tap a golden mouth to drop a seed.");
            };
        }

        void ShowForks()
        {
            for (var i = 0; i < 7; i++) flaps[i].localRotation = ForkWall.Facing * Quaternion.AngleAxis(LeanOf(lean[i]), Vector3.forward);
        }

        IEnumerator Fall(int[] way)
        {
            var seed = new MeshBuilder().Of(Surface.Light).Lathe(new Vector3(0f, -0.09f, 0f), 8, new Vector2(0f, 0f), new Vector2(0.08f, 0.05f), new Vector2(0.08f, 0.11f), new Vector2(0f, 0.18f)).Create("Seed", transform).transform;
            var places = new[] { ForkPlace(0, way[0]), ForkPlace(1, way[0]), ForkPlace(2, way[1]), ForkPlace(3, way[2]) };
            for (var leg = 0; leg < 3; leg++)
            {
                for (var t = 0f; t < 1f; t += Time.deltaTime * 4f)
                {
                    var at = Vector2.Lerp(places[leg], places[leg + 1], t * (0.5f + 0.5f * t));
                    seed.localPosition = ForkWall.At(at.x, at.y, -0.12f);
                    yield return null;
                }
                Sounds.Play(leg == 2 ? Sound.Settle : Sound.Tick, seed.position);
            }
            yield return new WaitForSeconds(0.4f);
            Destroy(seed.gameObject);
        }

        // --- 2. From the Spring Down

        const float Cell = 0.45f;
        static readonly Spot Table = new Spot(new Vector3(9.3f, 1.15f, 0.2f), new Vector3(-0.6f, 0.8f, 0f));
        static Vector2 OnTable(float x, float y) => new Vector2((x - 4.5f) * Cell, (y - 2.5f) * Cell);

        void BuildSluices()
        {
            var puzzle = Puzzles[Root.Sluices];
            var station = AddStation("Sluices", Table, new Vector2(5f, 3.3f), 3.9f, "sluices", 50f);
            var table = new MeshBuilder().At(Table.Centre, Table.Facing).Of(Surface.Stone).Block(new Vector3(0f, 0f, 0.2f), new Vector3(4.9f, 3.1f, 0.4f), 0.06f);
            table.At(new Vector3(Table.Centre.x + 0.5f, 0.05f, Table.Centre.z)).Of(Surface.Dark).Block(Vector3.zero, new Vector3(1.4f, 1.1f, 4.2f), 0.08f);
            table.At(Table.Centre, Table.Facing);

            // The water in the channel, in pieces that end at each gate.
            var depth = Root.SluiceOrder.Select(g => Root.Along(Root.Gates[g])).ToArray();
            var pieces = Enumerable.Range(0, depth.Length + 1).Select(_ => new MeshBuilder().At(Table.Centre, Table.Facing).Of(Surface.Glow)).ToArray();
            var before = 0f;
            for (var i = 0; i < Root.Channel.Length - 1; i++)
            {
                var (a, b) = (new Vector2(Root.Channel[i].x, Root.Channel[i].y), new Vector2(Root.Channel[i + 1].x, Root.Channel[i + 1].y));
                var along = (b - a).normalized;
                var length = (b - a).magnitude;
                void Strip(MeshBuilder into, float from, float to, float wide, float raise)
                {
                    Vector2 p = a + along * from, q = a + along * to;
                    var middle = OnTable((p.x + q.x) * 0.5f, (p.y + q.y) * 0.5f);
                    var size = (to - from) * Cell + wide;
                    into.Block(new Vector3(middle.x, middle.y, raise), along.x != 0f ? new Vector3(size, wide, 0.02f) : new Vector3(wide, size, 0.02f), 0.004f);
                }
                void Fill(float from, float to, float raise)
                {
                    for (var piece = 0; piece < pieces.Length; piece++)
                    {
                        var low = Mathf.Max(from, (piece == 0 ? 0f : depth[piece - 1]) - before);
                        var high = Mathf.Min(to, (piece == depth.Length ? 999f : depth[piece]) - before);
                        if (high > low + 0.01f) Strip(pieces[piece], low, high, 0.09f, raise);
                    }
                }
                Strip(table.Of(Surface.Dark), 0f, length, 0.19f, -0.004f);
                Fill(0f, length, -0.014f);
                // Where it meets an earlier stretch it passes over on a small bridge.
                for (var j = 0; j < i - 1; j++)
                {
                    var (c, d) = (new Vector2(Root.Channel[j].x, Root.Channel[j].y), new Vector2(Root.Channel[j + 1].x, Root.Channel[j + 1].y));
                    if (c.x == d.x == (a.x == b.x)) continue;
                    var cross = a.x == b.x ? new Vector2(a.x, c.y) : new Vector2(c.x, a.y);
                    var at = Vector2.Dot(cross - a, along);
                    var there = Vector2.Dot(cross - c, (d - c).normalized);
                    if (at <= 0f || at >= length || there <= 0f || there >= (d - c).magnitude) continue;
                    Strip(table.Of(Surface.Pale), at - 0.25f, at + 0.25f, 0.27f, -0.05f);
                    Strip(table, at - 0.2f, at + 0.2f, 0.25f, -0.03f);
                    Strip(table.Of(Surface.Dark), at - 0.38f, at + 0.38f, 0.17f, -0.058f);
                    Fill(at - 0.42f, at + 0.42f, -0.066f);
                }
                before += length;
            }
            var spring = OnTable(Root.Channel[0].x, Root.Channel[0].y);
            table.Of(Surface.Gold).Ring(new Vector3(spring.x - 0.06f, spring.y, -0.03f), 0.13f, 0.2f, 0.1f, 24);
            var mouth = OnTable(Root.Channel[Root.Channel.Length - 1].x, Root.Channel[Root.Channel.Length - 1].y);
            table.Of(Surface.Dark).Block(new Vector3(mouth.x - 0.14f, mouth.y, -0.03f), new Vector3(0.18f, 0.34f, 0.1f), 0.03f);
            var water = pieces.Select((p, i) => p.Create($"Channel water {i + 1}", transform)).ToArray();

            for (var i = 0; i < Root.Gates.Length; i++)
            {
                var gate = i;
                var at = OnTable(Root.Gates[i].x, Root.Gates[i].y);
                var stretch = Enumerable.Range(0, Root.Channel.Length - 1).First(s => Runs(Root.Channel[s], Root.Channel[s + 1], Root.Gates[gate]));
                var turned = Table.Facing * Quaternion.AngleAxis(Root.Channel[stretch].x == Root.Channel[stretch + 1].x ? 90f : 0f, Vector3.forward);
                table.At(Table.At(at.x, at.y), turned).Of(Surface.Gold);
                foreach (var side in new[] { -1f, 1f }) table.Block(new Vector3(0f, side * 0.155f, -0.1f), new Vector3(0.1f, 0.07f, 0.24f), 0.015f);
                blades[i] = new MeshBuilder().At(Vector3.zero, turned).Of(Surface.Pale).Block(Vector3.zero, new Vector3(0.05f, 0.25f, 0.2f), 0.012f).Of(Surface.Gold).Block(new Vector3(0f, 0f, -0.12f), new Vector3(0.09f, 0.3f, 0.05f), 0.012f)
                    .Create($"Blade {i + 1}", transform, false, Table.At(at.x, at.y, -0.22f)).transform;
                var part = Interactable.Create<Interactable>($"Gate {i + 1}", transform, Table.At(at.x, at.y, -0.12f), new Vector3(0.44f, 0.44f, 0.36f));
                part.transform.localRotation = Table.Facing;
                part.Station = station;
                part.Used += () =>
                {
                    var closed = puzzle.GetList("closed");
                    if (closed.Contains(gate)) return;
                    var next = SequenceTracker.Push(Root.SluiceOrder, closed, gate);
                    Sounds.Play(next.Length > closed.Length ? Sound.Settle : Sound.Pour, part.transform.position);
                    puzzle.Set("closed", next);
                    // A gate closed out of turn is pushed open again by the water behind it.
                    if (!next.Contains(gate)) StartCoroutine(Rebound(gate));
                };
                LockWith(puzzle, part);
            }
            table.Create("Sluice table", transform, true);
            void Show()
            {
                // Below a closed gate the channel runs dry as far as the next one.
                for (var i = 0; i < water.Length; i++) water[i].SetActive(i == 0 || i > puzzle.GetList("closed").Length);
            }
            puzzle.Changed += _ => Show();
            puzzle.Restored += () =>
            {
                Show();
                for (var i = 0; i < blades.Length; i++) PlaceBlade(i, puzzle.GetList("closed").Contains(i) ? 1f : 0f);
            };
            AddReset(puzzle, station, Table.At(2.2f, 1.3f, -0.06f), Table.Facing);
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "sluices", "Tap a gate to close it.");
            };
        }

        static bool Runs((int x, int y) a, (int x, int y) b, (float x, float y) p) =>
            Mathf.Abs(Mathf.Abs(a.x - p.x) + Mathf.Abs(a.y - p.y) + Mathf.Abs(b.x - p.x) + Mathf.Abs(b.y - p.y) - Mathf.Abs(a.x - b.x) - Mathf.Abs(a.y - b.y)) < 0.001f;

        readonly float[] down = new float[Root.Gates.Length];
        readonly bool[] rebounding = new bool[Root.Gates.Length];

        void PlaceBlade(int gate, float value)
        {
            down[gate] = value;
            var at = OnTable(Root.Gates[gate].x, Root.Gates[gate].y);
            blades[gate].localPosition = Table.At(at.x, at.y, Mathf.Lerp(-0.28f, -0.11f, value));
        }

        IEnumerator Rebound(int gate)
        {
            rebounding[gate] = true;
            for (var t = 0f; t < 1f; t += Time.deltaTime * 3f)
            {
                PlaceBlade(gate, Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            rebounding[gate] = false;
        }

        // --- 3. The Root Court

        const float Spacing = 1.22f, StumpTall = 0.3f;
        static readonly Vector3 CourtCentre = new Vector3(0f, 0f, 18.2f);
        static readonly Quaternion Upward = Quaternion.Euler(90f, 0f, 0f);
        static Vector3 StumpPlace(int stump) => CourtCentre + new Vector3((stump % Root.Side - 1.5f) * Spacing, 0f, (1.5f - stump / Root.Side) * Spacing);

        void BuildCourt()
        {
            var puzzle = Puzzles[Root.Court];
            var station = AddStation("Root Court", CourtCentre + Vector3.up * 0.6f, new Vector3(6.4f, 1.4f, 6.4f), CourtCentre + new Vector3(0f, 7f, -3.5f), CourtCentre + new Vector3(0f, 0.4f, -0.1f), "court", 50f);
            new MeshBuilder().At(CourtCentre).Of(Surface.Pale).Block(new Vector3(0f, -0.06f, 0f), new Vector3(6.9f, 0.2f, 6.9f), 0.05f).Of(Surface.Dark).Block(new Vector3(0f, 0.02f, 0f), new Vector3(5.1f, 0.1f, 5.1f), 0.02f)
                .Create("Court floor", transform, true);
            var rings = new GameObject[stumps.Length, 4];
            for (var i = 0; i < stumps.Length; i++)
            {
                var stump = i;
                stumps[i] = new MeshBuilder().Of(Surface.Bark).Lathe(Vector3.zero, 12, new Vector2(0.54f, 0f), new Vector2(0.47f, 0.25f), new Vector2(0.46f, 1f)).Of(Surface.Pale).Lathe(Vector3.zero, 12, new Vector2(0.46f, 1f), new Vector2(0f, 1.001f))
                    .Create($"Stump {i + 1}", transform, false, StumpPlace(i) + Vector3.up * 0.05f).transform;
                for (var age = 1; age <= 4; age++)
                {
                    // Flat discs, dark and pale by turns, each a hair above the last.
                    var years = new MeshBuilder().At(new Vector3(0f, 1.005f, 0f), Upward);
                    for (var ring = 0; ring < age; ring++)
                    {
                        var wide = 0.1f + (age - 1 - ring) * 0.105f;
                        years.Of(Surface.Dark).Disc(new Vector3(0f, 0f, -0.01f * (2 * ring + 1)), wide, 18).Of(Surface.Pale).Disc(new Vector3(0f, 0f, -0.01f * (2 * ring + 2)), wide - 0.045f, 18);
                    }
                    rings[i, age - 1] = years.Create("Years", stumps[i]);
                }
                var part = stumpParts[i] = Interactable.Create<Interactable>($"Grow {i + 1}", transform, StumpPlace(i), new Vector3(1f, 0.3f, 1f));
                part.Station = station;
                part.Used += () =>
                {
                    var ages = puzzle.GetList("ages");
                    ages[stump] = ages[stump] % 4 + 1;
                    Sounds.Play(ages[stump] == 1 ? Sound.Thud : Sound.Settle, part.transform.position, 0.7f);
                    puzzle.Set("ages", ages);
                };
                LockWith(puzzle, part);
            }

            // The stones around the court. A stone lights up while it sees as many stumps as it has notches.
            const float Edge = 1.5f * Spacing + 1.06f;
            var stones = new MeshBuilder();
            var content = new List<(GameObject light, int place, int sees)>();
            foreach (var (place, sees) in Root.Watchers)
            {
                var along = (place % Root.Side - 1.5f) * Spacing;
                var at = CourtCentre + (place / Root.Side == 0 ? new Vector3(along, 0f, Edge) : place / Root.Side == 1 ? new Vector3(Edge, 0f, -along) : place / Root.Side == 2 ? new Vector3(along, 0f, -Edge) : new Vector3(-Edge, 0f, -along));
                var facing = Quaternion.LookRotation(CourtCentre + (place / Root.Side % 2 == 0 ? new Vector3(along, 0f, 0f) : new Vector3(0f, 0f, -along)) - at);
                stones.At(at, facing).Of(Surface.Stone).Block(new Vector3(0f, 0.2f, -0.06f), new Vector3(0.78f, 0.6f, 0.5f), 0.07f).Of(Surface.Glaze).Block(new Vector3(0f, 0.3f, 0.2f), new Vector3(0.34f, 0.2f, 0.06f), 0.03f);
                stones.Of(Surface.Dark);
                for (var n = 0; n < sees; n++) stones.Block(new Vector3((n - (sees - 1) * 0.5f) * 0.2f, 0.5f, -0.1f), new Vector3(0.09f, 0.04f, 0.3f), 0.01f);
                content.Add((new MeshBuilder().At(at, facing).Of(Surface.Light).Block(new Vector3(0f, 0.5f, 0.12f), new Vector3(0.6f, 0.05f, 0.07f), 0.015f).Create("Seen", transform), place, sees));
            }
            stones.Create("Watching stones", transform, true);

            void Show()
            {
                var ages = puzzle.GetList("ages");
                for (var i = 0; i < stumps.Length; i++)
                    for (var age = 1; age <= 4; age++) rings[i, age - 1].SetActive(ages[i] == age);
                foreach (var (light, place, sees) in content) light.SetActive(puzzle.Available && Root.Visible(ages, place) == sees);
            }
            puzzle.Changed += _ => Show();
            puzzle.AvailabilityChanged += Show;
            puzzle.Restored += () =>
            {
                Show();
                for (var i = 0; i < stumps.Length; i++) GrowTo(i, puzzle.GetList("ages")[i]);
            };
            AddReset(puzzle, station, CourtCentre + new Vector3(2.95f, 0.1f, 2.95f), Upward);
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "court", "Tap a stump to let it grow. After four it starts again.");
            };
        }

        void GrowTo(int stump, float age)
        {
            grown[stump] = age;
            stumps[stump].localScale = new Vector3(1f, age * StumpTall, 1f);
            stumpParts[stump].transform.localPosition = StumpPlace(stump) + Vector3.up * (age * StumpTall);
        }

        // --- Optional: The Narrow Log

        static readonly Spot LogTop = new Spot(new Vector3(-9.5f, 0.95f, 0.5f), new Vector3(0.8f, 0.6f, -0.1f));
        static float Hollow(int index) => (index - 3) * 0.56f;

        void BuildLog()
        {
            var puzzle = Puzzles[Root.Log];
            var station = AddStation("Narrow Log", LogTop, new Vector2(4.6f, 1.6f), 3.5f, "log", 48f);
            var log = new MeshBuilder().At(LogTop.At(0f, 0f, 0.42f), LogTop.Facing * Quaternion.Euler(0f, 0f, -90f)).Of(Surface.Bark).Lathe(Vector3.zero, 12, new Vector2(0f, -2.5f), new Vector2(0.4f, -2.5f), new Vector2(0.43f, 0f), new Vector2(0.4f, 2.5f), new Vector2(0f, 2.5f));
            log.At(LogTop.Centre, LogTop.Facing);
            for (var i = 0; i < 7; i++) log.Of(Surface.Pale).Ring(new Vector3(Hollow(i), 0f, 0.005f), 0.17f, 0.21f, 0.05f, 20).Of(Surface.Dark).Disc(new Vector3(Hollow(i), 0f, 0f), 0.18f, 20);
            foreach (var x in new[] { -1.7f, 1.7f }) log.At(LogTop.At(x, 0f, 0.4f) + Vector3.down * 0.6f).Of(Surface.Stone).Block(Vector3.zero, new Vector3(0.7f, 1f, 0.6f), 0.08f);
            log.Create("Narrow log", transform, true);
            for (var i = 0; i < 6; i++)
            {
                // Snails: a shell, and a neck that points where the family wants to go.
                var first = i < 3;
                walkers[i] = new MeshBuilder().At(Vector3.zero, Quaternion.Euler(-90f, 0f, 0f)).Of(first ? Surface.Pale : Surface.Glaze).Lathe(Vector3.zero, 12, new Vector2(0.17f, 0f), new Vector2(0.19f, 0.08f), new Vector2(0.13f, 0.2f), new Vector2(0.05f, 0.27f), new Vector2(0f, 0.28f))
                    .At(Vector3.zero).Of(Surface.Gold).Block(new Vector3(first ? 0.2f : -0.2f, 0f, -0.07f), new Vector3(0.16f, 0.09f, 0.1f), 0.03f).Create($"Snail {i + 1}", transform).transform;
                walkers[i].localRotation = LogTop.Facing;
            }
            for (var i = 0; i < 7; i++)
            {
                var hollow = i;
                var part = Interactable.Create<Interactable>($"Hollow {i + 1}", transform, LogTop.At(Hollow(i), 0f, -0.1f), new Vector3(0.54f, 0.6f, 0.5f));
                part.transform.localRotation = LogTop.Facing;
                part.Station = station;
                part.Used += () =>
                {
                    var state = puzzle.GetList("log");
                    var next = Root.Step(state, hollow);
                    if (next == null)
                    {
                        Sounds.Play(Sound.Knock, part.transform.position, 0.5f);
                        return;
                    }
                    seats[System.Array.IndexOf(seats, hollow)] = System.Array.IndexOf(state, 0);
                    Sounds.Play(Sound.Tick, part.transform.position);
                    puzzle.Set("log", next);
                };
                LockWith(puzzle, part);
            }
            AddReset(puzzle, station, LogTop.At(2.1f, 0.62f, 0f), LogTop.Facing);
            puzzle.Restored += () =>
            {
                var state = puzzle.GetList("log");
                int first = 0, second = 3;
                for (var i = 0; i < 7; i++)
                {
                    if (state[i] == 1) seats[first++] = i;
                    else if (state[i] == 2) seats[second++] = i;
                }
                for (var i = 0; i < 6; i++) walkers[i].localPosition = LogTop.At(Hollow(seats[i]), 0f, -0.02f);
            };
        }

        // --- What happens

        protected override void Animate()
        {
            var forks = Puzzles[Root.Forks].GetList("forks");
            for (var i = 0; i < 7; i++) lean[i] = Ease(lean[i], forks[i], i < Root.Mouths ? 5f : 3.4f);
            ShowForks();
            var closed = Puzzles[Root.Sluices].GetList("closed");
            for (var i = 0; i < blades.Length; i++)
                if (!rebounding[i]) PlaceBlade(i, Ease(down[i], closed.Contains(i) ? 1f : 0f, 8f));
            var ages = Puzzles[Root.Court].GetList("ages");
            for (var i = 0; i < stumps.Length; i++)
                if (grown[i] != ages[i]) GrowTo(i, Mathf.Abs(grown[i] - ages[i]) < 0.01f ? ages[i] : Ease(grown[i], ages[i], 7f));
            for (var i = 0; i < 6; i++)
            {
                var goal = LogTop.At(Hollow(seats[i]), 0f, -0.02f);
                var left = Vector3.Distance(walkers[i].localPosition, goal);
                if (left > 0.005f) walkers[i].localPosition = Vector3.MoveTowards(walkers[i].localPosition, goal, Time.deltaTime * Mathf.Max(0.3f, left * 6f));
            }
        }

        protected override IEnumerator Introduction()
        {
            yield return Player.Play(new PlayerRig.Shot { From = new Vector3(3f, 7.5f, -38f), To = new Vector3(0.8f, 2.6f, -32f), LookFrom = new Vector3(-1f, 9f, -10f), LookTo = new Vector3(0f, 2f, -6f), Seconds = 6.5f, Fov = 56f });
            Hud.Caption("After the sand, shade. Every path here has been swept, and nobody has walked on it since.", 5.5f);
        }

        protected override void ShowRestoredWorld()
        {
            if (Puzzles.IsSolved(Root.Sluices)) SetWater(LowWater);
            LightPortal(Puzzles.IsSolved(Root.Court));
        }

        void SetWater(float height)
        {
            stream.localPosition = new Vector3(0f, height, StreamZ);
            if (height <= LowWater) Player.WaterLine = float.NegativeInfinity;
        }

        protected override IEnumerator Consequence(string id)
        {
            switch (id)
            {
                case Root.Forks:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(-1.6f, 2.4f, -12.4f), new Vector3(0f, 2f, -5f), 5f, new Vector3(1.2f, 0f, 1f), 54f);
                    break;
                case Root.Sluices:
                    StartCoroutine(Drain());
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(4.6f, 3f, 0.4f), new Vector3(0f, 0.6f, 7.5f), 6.4f, new Vector3(-1.4f, 0.4f, 0f), 56f);
                    break;
                case Root.Court:
                    LightPortal(true);
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(0f, 2.7f, 21.4f), new Vector3(0f, 2.2f, 30f), 6.4f, new Vector3(0f, -0.3f, 2.2f), 56f);
                    break;
                case Root.Log:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(-6.6f, 1.9f, -0.8f), new Vector3(-10.2f, 1.4f, -3f), 3.2f, new Vector3(-0.5f, 0f, -0.3f));
                    break;
            }
        }

        IEnumerator Drain()
        {
            Sounds.Play(Sound.Pour, new Vector3(0f, 0f, StreamZ));
            for (var t = 0f; t < 1f; t += Time.deltaTime / 6f)
            {
                SetWater(Mathf.Lerp(HighWater, LowWater + 0.01f, Mathf.SmoothStep(0f, 1f, t)));
                yield return null;
            }
            SetWater(LowWater);
        }
    }
}
