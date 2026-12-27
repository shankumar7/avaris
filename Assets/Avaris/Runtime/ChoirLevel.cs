using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Avaris.Core;
using UnityEngine;
using Choir = Avaris.Core.CanopyChoir;

namespace Avaris
{
    /// <summary>Level 2-5: platforms high between the trees, where birds of wood and stone were taught to sing by themselves.</summary>
    public sealed class ChoirLevel : LevelScene
    {
        public override string Id => Choir.LevelId;
        public override Track Music => Track.Choir;

        static float Height(float x, float z) => Forest.Height(x, z) * 0.7f + Choir.ForestFloor;

        static bool IsOpen(float x, float z)
        {
            foreach (var deck in Choir.Decks)
                if (new Vector2(x - deck.x, z - deck.z).magnitude < deck.radius + 3.4f) return true;
            return Mathf.Abs(x) < 4f && z > -36f && z < 40f || Mathf.Abs(z) < 4f && x > -12f && x < 0f;
        }

        protected override void Build()
        {
            Desert.Ground(transform, Surface.Moss, Height);
            Forest.Light(transform, new Vector3(0.66f, -0.50f, 0.42f), new Color(1f, 0.80f, 0.56f), 1.8f);
            RenderSettings.fogColor = new Color(0.70f, 0.66f, 0.50f);
            Forest.Build(transform, 2505, IsOpen, Height);
            BuildDecks();
            BuildLeaves();
            BuildHanging();
            BuildEcho();
            BuildRound();
            BuildNiche(Choir.Echo, "last_verse", new Vector3(-13.2f, 0f, 3.2f), new Vector3(0.45f, 0f, -0.89f), "echo");
            BuildPortal(new Vector3(0f, 2.15f, 31.2f));

            AddTablet("choir_order", new Vector3(2.5f, 1.25f, -27.4f), new Vector3(-0.72f, 0f, -0.69f), "start", new[] { "night" }, 9, true);
            AddTablet("leaf_rule", new Vector3(-3.7f, 1.25f, -19.4f), new Vector3(0.93f, 0f, -0.36f), "landing", new[] { "zenith", "seed" }, 5, true);
            AddTablet("hang_rule", new Vector3(3.9f, 1.25f, -4.9f), new Vector3(-0.99f, 0f, 0.1f), "hall", new[] { "twin" }, 7, true);
            AddTablet("echo_rule", new Vector3(-10.3f, 1.25f, -2.4f), new Vector3(-0.32f, 0f, 0.95f), "echo", new[] { "eye", "twin" }, 4, true);
            AddTablet("round_rule", new Vector3(3.9f, 1.25f, 11.5f), new Vector3(-0.99f, 0f, -0.08f), "round_south", new[] { "spiral" }, 5, true);
            AddTablet("round_note", new Vector3(-4.9f, 1.25f, 18.8f), new Vector3(0.03f, 0f, -1f), "round_west", new[] { "night", "seed" }, 0, true);

            // An empty nest, and what was left in it.
            var nest = new MeshBuilder();
            for (var i = 0; i < 22; i++)
            {
                var angle = i * 360f / 11f + (i > 10 ? 14f : 0f);
                nest.At(new Vector3(10.7f, 0.1f + i / 11 * 0.12f, -21f) + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 0.56f, Quaternion.Euler(0f, angle + 78f, i % 3 * 9f - 9f)).Of(i % 4 == 0 ? Surface.Moss : Surface.Bark)
                    .Block(Vector3.zero, new Vector3(0.09f, 0.09f, 0.62f), 0.02f);
            }
            nest.At(new Vector3(10.7f, 0.03f, -21f)).Of(Surface.Moss).Lathe(Vector3.zero, 12, new Vector2(0.56f, 0f), new Vector2(0.5f, 0.08f), new Vector2(0f, 0.05f)).Create("Nest", transform, true);
            var feather = new MeshBuilder().At(Vector3.zero, Quaternion.Euler(0f, 24f, 14f)).Of(Surface.Pale);
            for (var i = 0; i < 7; i++)
                foreach (var side in new[] { -1f, 1f }) feather.Triangle(new Vector3(0f, 0.02f, i * 0.055f), new Vector3(0f, 0.02f, i * 0.055f + 0.07f), new Vector3(side * 0.075f * Mathf.Sin((i + 1) * 0.42f), 0.03f, i * 0.055f + 0.1f), Vector3.up);
            feather.Of(Surface.Dark).Block(new Vector3(0f, 0.015f, 0.16f), new Vector3(0.012f, 0.012f, 0.56f), 0.002f).Of(Surface.Gold).Block(new Vector3(0.05f, 0.02f, -0.12f), new Vector3(0.12f, 0.012f, 0.07f), 0.002f);
            AddArtifact("labelled_feather", new Vector3(10.7f, 0.12f, -21f), feather, "nest");
        }

        // --- The platforms

        void BuildDecks()
        {
            var random = new System.Random(2506);
            foreach (var (id, x, z, radius) in Choir.Decks)
            {
                var middle = new Vector3(x, 0f, z);
                var deck = new MeshBuilder().At(middle).Of(Surface.Bark).Lathe(Vector3.zero, 28, new Vector2(0f, -0.62f), new Vector2(radius - 0.5f, -0.5f), new Vector2(radius - 0.1f, -0.16f), new Vector2(radius - 0.1f, -0.09f), new Vector2(0f, -0.09f));
                // Planks from side to side, cut to the round.
                var rows = Mathf.RoundToInt(radius * 2f / 0.56f);
                for (var i = 0; i < rows; i++)
                {
                    var across = (i + 0.5f) / rows * 2f * radius - radius;
                    var edge = Mathf.Max(Mathf.Abs(across) - radius / rows, 0f);
                    var length = 2f * Mathf.Sqrt(radius * radius - edge * edge) - 0.1f;
                    deck.At(middle + new Vector3(across, -0.055f + (float)random.NextDouble() * 0.012f, 0f)).Of(random.Next(11) == 0 ? Surface.Stone : Surface.Bark)
                        .Block(Vector3.zero, new Vector3(2f * radius / rows - 0.03f, 0.1f, length), 0.02f);
                }
                // The tree below, cut off where the platform rests on it, and the struts that spread the load.
                var floor = Height(x, z) - 0.4f;
                var thick = Mathf.Lerp(1.1f, 2.1f, (radius - 2.6f) / 4f);
                deck.At(new Vector3(x, 0f, z)).Of(Surface.Bark).Lathe(Vector3.zero, 12, new Vector2(thick * 1.9f, floor), new Vector2(thick * 1.2f, floor + 1.6f), new Vector2(thick, floor * 0.5f), new Vector2(thick * 1.15f, -0.5f));
                for (var i = 0; i < 6; i++)
                {
                    var turn = Quaternion.Euler(0f, i * 60f + 30f, 0f);
                    Vector3 low = middle + turn * new Vector3(0f, -2.6f, thick * 0.9f), high = middle + turn * new Vector3(0f, -0.45f, radius * 0.82f);
                    deck.At((low + high) * 0.5f, Quaternion.LookRotation(high - low)).Block(Vector3.zero, new Vector3(0.24f, 0.24f, (high - low).magnitude), 0.04f);
                }
                deck.Create($"Deck {id}", transform, true);
                BuildRail(middle, radius);
            }

            for (var i = 0; i < Choir.Spans.Length; i++)
            {
                var (from, to, opens) = (Choir.Spans[i].from.ToUnity(), Choir.Spans[i].to.ToUnity(), Choir.Spans[i].opens);
                var along = to - from;
                var middle = (from + to) * 0.5f;
                var facing = Quaternion.LookRotation(along);
                var bridge = new MeshBuilder();
                var planks = Mathf.CeilToInt((along.magnitude + 0.5f) / 0.4f);
                for (var p = 0; p < planks; p++)
                    bridge.At(facing * new Vector3(0f, -0.07f, ((p + 0.5f) / planks - 0.5f) * (along.magnitude + 0.5f)), facing * Quaternion.Euler(0f, (float)random.NextDouble() * 3f - 1.5f, 0f)).Of(random.Next(6) == 0 ? Surface.Pale : Surface.Bark)
                        .Block(Vector3.zero, new Vector3(1.9f, 0.1f, 0.36f), 0.02f);
                bridge.At(Vector3.zero, facing).Of(Surface.Dark).Block(new Vector3(0f, -0.15f, 0f), new Vector3(1.7f, 0.05f, along.magnitude + 0.5f), 0.01f); // No holes between the planks.
                foreach (var side in new[] { -1f, 1f })
                {
                    bridge.Of(Surface.Bark).Block(new Vector3(side * 0.84f, -0.2f, 0f), new Vector3(0.14f, 0.18f, along.magnitude + 0.7f), 0.03f);
                    // Ropes that hang a little between the ends.
                    const int Pieces = 6;
                    Vector3 Rope(int n) => new Vector3(side * 0.94f, 0.94f - 0.26f * Mathf.Sin(Mathf.PI * n / Pieces), (n / (float)Pieces - 0.5f) * along.magnitude);
                    for (var n = 0; n < Pieces; n++)
                    {
                        var (a, b) = (Rope(n), Rope(n + 1));
                        bridge.At(facing * ((a + b) * 0.5f), facing * Quaternion.LookRotation(b - a)).Of(Surface.Pale).Block(Vector3.zero, new Vector3(0.05f, 0.05f, (b - a).magnitude + 0.03f), 0.01f);
                        if (n > 0) bridge.At(facing * new Vector3(a.x, a.y * 0.5f - 0.05f, a.z), facing).Block(Vector3.zero, new Vector3(0.03f, a.y + 0.1f, 0.03f), 0.005f);
                    }
                    bridge.At(Vector3.zero, facing);
                }
                var drop = opens == null ? 0f : 6f;
                var made = bridge.Create($"Bridge {i + 1}", transform, true, middle + Vector3.down * drop).transform;
                if (opens != null) AddDoor(opens, made, Vector3.up * drop, 5f, opens == Choir.Leaves ? Choir.OnTheSecond : opens == Choir.Hanging ? Choir.OnTheThird : new string[0]);
            }

            // Trees that go on above the platforms. Nobody had the heart to cut these.
            var trees = new MeshBuilder();
            var crowns = new MeshBuilder();
            foreach (var (x, z, wide) in new[] { (-5.4f, -30.6f, 0.9f), (6.4f, -13.2f, 1.1f), (-7f, -19.6f, 0.9f), (12.6f, -19f, 0.7f), (8f, 1.6f, 1.2f), (-7.4f, 6.4f, 1f), (-16.8f, -3f, 1f), (8f, 19.4f, 1.1f), (-8.2f, 14f, 1f), (-5.6f, 31f, 1f), (6.2f, 30.4f, 0.9f) })
            {
                var floor = Height(x, z) - 0.4f;
                var tall = 9f + wide * 2.5f;
                trees.At(new Vector3(x, 0f, z), Quaternion.Euler(0f, x * 37f, 0f)).Of(Surface.Bark).Lathe(Vector3.zero, 11, new Vector2(wide * 1.9f, floor), new Vector2(wide * 1.2f, floor + 1.7f), new Vector2(wide, -1f), new Vector2(wide * 0.86f, 4f), new Vector2(wide * 0.6f, tall));
                trees.Of(Surface.Moss).Lathe(Vector3.zero, 11, new Vector2(wide * 1.95f, floor + 0.1f), new Vector2(wide * 1.32f, floor + 1.6f), new Vector2(wide * 1.16f, floor + 2.6f));
                for (var i = 0; i < 5; i++)
                {
                    var away = Quaternion.Euler(0f, i * 72f + x * 11f, 0f) * Vector3.forward * (i == 0 ? 0f : 2.7f);
                    var size = 2.7f + (float)random.NextDouble() * 0.9f;
                    crowns.At(new Vector3(x, tall + (i == 0 ? 1.4f : -0.6f), z) + away, Quaternion.Euler((float)random.NextDouble() * 16f - 8f, i * 50f, 0f)).Of(i % 3 == 1 ? Surface.Moss : Surface.Leaf)
                        .Lathe(Vector3.zero, 8, new Vector2(0f, -size * 0.4f), new Vector2(size * 0.8f, -size * 0.26f), new Vector2(size, size * 0.06f), new Vector2(size * 0.66f, size * 0.4f), new Vector2(0f, size * 0.56f));
                }
            }
            trees.Create("Standing trees", transform, true);
            crowns.Create("High crowns", transform);
        }

        /// <summary>Posts and a hand rail all around, open where a bridge begins.</summary>
        void BuildRail(Vector3 middle, float radius)
        {
            var count = Mathf.RoundToInt(radius * 2f * Mathf.PI / 0.85f);
            var rim = radius - 0.16f;
            Vector3 Place(int i) => middle + Quaternion.Euler(0f, i * 360f / count, 0f) * Vector3.forward * rim;
            bool Free(Vector3 at) => Choir.Spans.All(s => (s.from.ToUnity() - at).Flat().magnitude > 1.45f && (s.to.ToUnity() - at).Flat().magnitude > 1.45f);
            var rail = new MeshBuilder();
            for (var i = 0; i < count; i++)
            {
                Vector3 a = Place(i), b = Place(i + 1);
                if (Free(a)) rail.At(a, Quaternion.LookRotation(middle - a)).Of(Surface.Bark).Block(new Vector3(0f, 0.42f, 0f), new Vector3(0.11f, 1f, 0.11f), 0.02f);
                if (!Free(a) || !Free(b)) continue;
                foreach (var high in new[] { 0.46f, 0.9f })
                    rail.At((a + b) * 0.5f + Vector3.up * high, Quaternion.LookRotation(b - a)).Of(high > 0.5f ? Surface.Bark : Surface.Pale).Block(Vector3.zero, new Vector3(high > 0.5f ? 0.1f : 0.04f, high > 0.5f ? 0.07f : 0.04f, (b - a).magnitude + 0.04f), 0.012f);
            }
            rail.Create("Rail", transform, true);
        }

        /// <summary>A small bird that looks out of the front of whatever it is put on. It stands on the origin.</summary>
        static MeshBuilder Bird(MeshBuilder into, Vector3 at, Quaternion facing, float size, Surface body, Surface wings)
        {
            into.At(at, facing * Quaternion.Euler(0f, 0f, 0f)).Of(body).Lathe(new Vector3(0f, 0f, 0f), 9, new Vector2(0f, 0f), new Vector2(size * 0.24f, size * 0.12f), new Vector2(size * 0.32f, size * 0.42f), new Vector2(size * 0.2f, size * 0.74f), new Vector2(0.001f, size * 0.8f));
            into.Lathe(new Vector3(0f, size * 0.68f, -size * 0.05f), 8, new Vector2(0f, 0f), new Vector2(size * 0.17f, size * 0.1f), new Vector2(size * 0.17f, size * 0.22f), new Vector2(0f, size * 0.34f));
            into.Of(wings);
            foreach (var side in new[] { -1f, 1f })
                into.At(at + facing * new Vector3(side * size * 0.29f, size * 0.42f, size * 0.06f), facing * Quaternion.Euler(-16f, 0f, side * 12f)).Block(Vector3.zero, new Vector3(size * 0.09f, size * 0.52f, size * 0.36f), size * 0.03f);
            into.At(at + facing * new Vector3(0f, size * 0.2f, size * 0.4f), facing * Quaternion.Euler(-50f, 0f, 0f)).Block(Vector3.zero, new Vector3(size * 0.22f, size * 0.06f, size * 0.44f), size * 0.02f);
            into.At(at + facing * new Vector3(0f, size * 0.85f, -size * 0.26f), facing).Of(Surface.Gold).Block(Vector3.zero, new Vector3(size * 0.07f, size * 0.07f, size * 0.18f), size * 0.02f);
            return into;
        }

        // --- 1. Light Through Five Leaves

        const float LeafCell = 0.118f, ScreenCell = 0.2f;
        static readonly Spot Screens = new Spot(new Vector3(-3.35f, 1.72f, -14.1f), new Vector3(0.55f, 0f, -0.835f));
        readonly Transform[] leaves = new Transform[Choir.LeafCount];
        readonly float[] leafTurn = new float[Choir.LeafCount];
        readonly GameObject[] lights = new GameObject[Choir.LeafSide * Choir.LeafSide];

        static Vector2 ScreenPlace(int cell) => new Vector2((cell % Choir.LeafSide - 2) * ScreenCell, 0.46f + (2 - cell / Choir.LeafSide) * ScreenCell);
        static Vector2 LeafPlace(int leaf) => new Vector2((leaf - 2) * 0.76f, -0.72f);

        void BuildLeaves()
        {
            var puzzle = Puzzles[Choir.Leaves];
            var station = AddStation("Leaves", Screens, new Vector2(4.2f, 2.6f), 3.5f, "leaves", 46f);
            var frame = new MeshBuilder().At(Screens.Centre, Screens.Facing).Of(Surface.Bark).Block(new Vector3(0f, 0.46f, 0.12f), new Vector3(1.3f, 1.3f, 0.16f), 0.05f).Of(Surface.Bark).Block(new Vector3(0f, 0.46f, 0.035f), new Vector3(1.06f, 1.06f, 0.03f), 0.01f).Block(new Vector3(1.02f, 0.86f, 0.12f), new Vector3(1.04f, 0.42f, 0.1f), 0.03f)
                .Of(Surface.Bark).Block(new Vector3(0f, -0.72f, 0.14f), new Vector3(4f, 0.92f, 0.12f), 0.04f).Block(new Vector3(0f, -1.24f, 0.1f), new Vector3(4.1f, 0.12f, 0.34f), 0.03f);
            foreach (var side in new[] { -1f, 1f }) frame.Block(new Vector3(side * 1.9f, -0.9f, 0.2f), new Vector3(0.18f, 1.8f, 0.2f), 0.04f).Block(new Vector3(side * 0.74f, 0.2f, 0.2f), new Vector3(0.14f, 2f, 0.14f), 0.03f);
            for (var cell = 0; cell < lights.Length; cell++)
            {
                var at = ScreenPlace(cell);
                frame.At(Screens.At(at.x, at.y, 0.012f), Screens.Facing).Of(Surface.Dark).Block(Vector3.zero, new Vector3(ScreenCell - 0.02f, ScreenCell - 0.02f, 0.02f), 0.004f);
                if (Choir.Marked.Contains(cell)) frame.Of(Surface.Pale).Ring(new Vector3(0f, 0f, -0.02f), 0.07f, 0.094f, 0.05f, 20);
                lights[cell] = new MeshBuilder().At(Vector3.zero, Screens.Facing).Of(Surface.Light).Disc(new Vector3(0f, 0f, -0.012f), 0.068f, 18).Create($"Light {cell + 1}", transform, false, Screens.At(at.x, at.y));
            }
            for (var i = 0; i < leaves.Length; i++)
            {
                var leaf = i;
                var at = LeafPlace(i);
                // A lit ground, so that holes are bright and what is left of the leaf is dark.
                frame.At(Screens.At(at.x, at.y, 0.05f), Screens.Facing).Of(Surface.Light).Block(Vector3.zero, new Vector3(LeafCell * 5f, LeafCell * 5f, 0.02f), 0.002f);
                var shape = new MeshBuilder().Of(Surface.Leaf);
                for (var cell = 0; cell < lights.Length; cell++)
                    if (!Choir.Hole(i, 0, cell)) shape.Block(new Vector3((cell % 5 - 2) * LeafCell, (2 - cell / 5) * LeafCell, 0f), new Vector3(LeafCell + 0.002f, LeafCell + 0.002f, 0.035f), 0f);
                shape.Of(Surface.Moss);
                foreach (var side in new[] { -1f, 1f }) shape.Block(new Vector3(side * LeafCell * 2.56f, 0f, 0f), new Vector3(0.024f, LeafCell * 5.3f, 0.05f), 0.006f).Block(new Vector3(0f, side * LeafCell * 2.56f, 0f), new Vector3(LeafCell * 5.3f, 0.024f, 0.05f), 0.006f);
                shape.Of(Surface.Bark).Block(new Vector3(0f, -LeafCell * 2.56f - 0.05f, 0f), new Vector3(0.045f, 0.1f, 0.05f), 0.01f); // The stalk, to see how far it has been turned.
                leaves[i] = shape.Create($"Leaf {i + 1} shape", transform, false, Screens.At(at.x, at.y, 0.01f)).transform;
                var part = Interactable.Create<Interactable>($"Leaf {i + 1}", transform, Screens.At(at.x, at.y, -0.06f), new Vector3(0.72f, 0.76f, 0.2f));
                part.transform.localRotation = Screens.Facing;
                part.Station = station;
                part.Used += () =>
                {
                    var turns = puzzle.GetList("turns");
                    turns[leaf] = (turns[leaf] + 1) % 4;
                    Sounds.Play(Sound.Settle, part.transform.position, 0.6f);
                    puzzle.Set("turns", turns);
                };
                LockWith(puzzle, part);
            }
            frame.Create("Leaf frame", transform, true);
            AddReset(puzzle, station, Screens.At(1.32f, 0.86f, 0f), Screens.Facing);
            puzzle.Changed += _ => ShowLight();
            puzzle.Restored += () =>
            {
                for (var i = 0; i < leaves.Length; i++) leafTurn[i] = puzzle.GetList("turns")[i];
                ShowLeaves();
                ShowLight();
            };
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "leaves", "Tap a leaf to turn it. The screen shows what all five let through.");
            };
        }

        void ShowLight()
        {
            var light = Choir.Light(Puzzles[Choir.Leaves].GetList("turns"));
            for (var cell = 0; cell < lights.Length; cell++) lights[cell].SetActive(light[cell]);
        }

        void ShowLeaves()
        {
            for (var i = 0; i < leaves.Length; i++) leaves[i].localRotation = Screens.Facing * Quaternion.AngleAxis(-90f * leafTurn[i], Vector3.forward);
        }

        // --- 2. The Hanging Choir

        const float ArmUnit = 0.27f, BeamDrop = 0.62f;
        static readonly Spot Frame = new Spot(new Vector3(0f, 2.62f, 2.2f), Vector3.back);
        /// <summary>Where the topmost beam hangs, so that the whole is in the middle.</summary>
        static readonly Vector2 Hook = new Vector2(-0.14f, 1.42f);
        readonly Transform[] beams = new Transform[Choir.Beams.Length], birds = new Transform[Choir.PerchCount];
        readonly GameObject[] still = new GameObject[Choir.Beams.Length];
        readonly Interactable[] birdParts = new Interactable[Choir.PerchCount];
        readonly float[] tilt = new float[Choir.Beams.Length];
        readonly Vector2[] pivots = new Vector2[Choir.Beams.Length], perches = new Vector2[Choir.PerchCount], birdShown = new Vector2[Choir.PerchCount];
        GameObject chosenMark;
        int chosen = -1;

        void BuildHanging()
        {
            var puzzle = Puzzles[Choir.Hanging];
            var station = AddStation("Hanging Choir", Frame, new Vector2(5.4f, 3.4f), 4.6f, "hanging", 46f);
            var posts = new MeshBuilder().At(Vector3.zero).Of(Surface.Bark);
            foreach (var side in new[] { -1f, 1f })
                posts.At(new Vector3(side * 2.95f, 2.2f, 2.2f)).Block(Vector3.zero, new Vector3(0.26f, 4.5f, 0.26f), 0.05f).At(new Vector3(side * 2.62f, 3.98f, 2.2f), Quaternion.Euler(0f, 0f, side * 45f)).Block(Vector3.zero, new Vector3(0.14f, 0.94f, 0.14f), 0.03f);
            posts.At(new Vector3(0f, 4.4f, 2.2f)).Block(Vector3.zero, new Vector3(6.7f, 0.28f, 0.32f), 0.05f).Of(Surface.Pale).Block(new Vector3(Hook.x, -0.21f, 0f), new Vector3(0.16f, 0.2f, 0.16f), 0.03f);
            // A cloth behind it, or the birds are lost among the leaves.
            posts.Of(Surface.Pale);
            for (var i = 0; i < 6; i++) posts.At(new Vector3((i - 2.5f) * 0.86f, 2.62f, 2.8f), Quaternion.Euler(0f, i % 2 == 0 ? 4f : -4f, 0f)).Block(Vector3.zero, new Vector3(0.88f, 3.2f, 0.04f), 0.01f);
            posts.Of(Surface.Bark);
            foreach (var high in new[] { 4.24f, 1f }) posts.At(new Vector3(0f, high, 2.8f)).Block(Vector3.zero, new Vector3(5.7f, 0.1f, 0.1f), 0.02f);
            posts.At(new Vector3(-2.5f, 3.82f, 2.32f)).Block(Vector3.zero, new Vector3(0.66f, 0.42f, 0.08f), 0.03f);
            posts.Create("Choir frame", transform, true);

            for (var i = 0; i < beams.Length; i++)
            {
                var beam = Choir.Beams[i];
                var shape = new MeshBuilder().Of(Surface.Bark).Block(new Vector3((beam.Right - beam.Left) * ArmUnit * 0.5f, 0f, 0f), new Vector3((beam.Right + beam.Left) * ArmUnit + 0.08f, 0.07f, 0.09f), 0.015f);
                // A notch for every length, so that the arms can be counted.
                for (var n = -beam.Left; n <= beam.Right; n++)
                    if (n != 0) shape.Of(Surface.Gold).Block(new Vector3(n * ArmUnit, 0.045f, -0.02f), new Vector3(0.026f, 0.05f, 0.08f), 0.005f);
                beams[i] = shape.Create($"Beam {i + 1}", transform).transform;
                // The cord goes up from the pivot and does not tilt.
                var cord = new MeshBuilder().Of(Surface.Dark).Block(new Vector3(0f, (i == 0 ? 0.36f : BeamDrop) * 0.5f, 0.03f), new Vector3(0.025f, i == 0 ? 0.36f : BeamDrop, 0.025f), 0.004f).Of(Surface.Dark).Ring(new Vector3(0f, 0f, -0.05f), 0f, 0.07f, 0.04f, 14).Create($"Cord {i + 1}", beams[i]).transform;
                cord.gameObject.AddComponent<StayUpright>();
                still[i] = new MeshBuilder().Of(Surface.Light).Disc(new Vector3(0f, 0f, -0.075f), 0.05f, 14).Create($"Level {i + 1}", beams[i]);
            }
            for (var i = 0; i < birds.Length; i++)
            {
                var weight = i + 1;
                var size = 0.24f + weight * 0.016f;
                var shape = new MeshBuilder();
                Bird(shape, new Vector3(0f, -0.4f, 0.03f), Quaternion.identity, size, weight % 2 == 0 ? Surface.Glaze : Surface.Moss, Surface.Bark);
                shape.At(Vector3.zero).Of(Surface.Dark).Block(new Vector3(0f, -0.1f, 0.05f), new Vector3(0.02f, 0.2f, 0.02f), 0.004f);
                // Its weight, on a plate below it.
                shape.Of(Surface.Bark).Block(new Vector3(0f, -0.5f, 0f), new Vector3(0.25f, 0.21f, 0.05f), 0.02f);
                foreach (var dot in Dots(weight)) shape.Of(Surface.Gold).Disc(new Vector3(dot.x, -0.5f + dot.y, -0.032f), 0.024f, 10);
                birds[i] = shape.Create($"Hanging bird {weight}", transform).transform;
                var part = birdParts[i] = Interactable.Create<Interactable>($"Bird {weight}", transform, Vector3.zero, new Vector3(0.33f, 0.62f, 0.3f));
                part.Station = station;
                part.Used += () => Choose(weight);
                LockWith(puzzle, part);
            }
            chosenMark = new MeshBuilder().Of(Surface.Dark).Ring(new Vector3(0f, -0.36f, 0.12f), 0.25f, 0.35f, 0.03f, 28).Of(Surface.Light).Ring(new Vector3(0f, -0.36f, 0.1f), 0.27f, 0.32f, 0.03f, 28).Create("Chosen bird", transform);
            chosenMark.SetActive(false);
            // Their shadows on the cloth would be a second, crooked choir.
            foreach (var hung in beams.Concat(birds).Append(chosenMark.transform))
                foreach (var shape in hung.GetComponentsInChildren<MeshRenderer>(true)) shape.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            AddReset(puzzle, station, Frame.At(-2.45f, 1.2f, 0f), Frame.Facing);
            puzzle.Restored += () =>
            {
                chosen = -1;
                chosenMark.SetActive(false);
                PlaceBeams(true);
            };
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "hanging", "Tap two birds, and they change places.");
                else if (chosen >= 0) Choose(chosen);
            };
        }

        /// <summary>One to seven dots, in rows of three.</summary>
        static IEnumerable<Vector2> Dots(int count)
        {
            var rows = (count + 2) / 3;
            for (var i = 0; i < count; i++)
            {
                var inRow = i / 3 == rows - 1 ? count - i / 3 * 3 : 3;
                yield return new Vector2((i % 3 - (inRow - 1) * 0.5f) * 0.066f, ((rows - 1) * 0.5f - i / 3) * 0.062f);
            }
        }

        void Choose(int weight)
        {
            var puzzle = Puzzles[Choir.Hanging];
            var first = chosen;
            chosen = first < 0 ? weight : -1;
            chosenMark.SetActive(chosen > 0);
            Sounds.Play(chosen > 0 ? Sound.Tick : Sound.Settle, birdParts[weight - 1].transform.position, 0.6f);
            if (first < 0 || first == weight) return;
            puzzle.Set("birds", puzzle.GetList("birds").Select(b => b == first ? weight : b == weight ? first : b).ToArray());
        }

        /// <summary>Lets every beam hang from the one above it, and the birds from their perches.</summary>
        void PlaceBeams(bool atOnce)
        {
            var hung = Puzzles[Choir.Hanging].GetList("birds");
            var ease = atOnce ? 1f : 1f - Mathf.Exp(-5f * Time.deltaTime);
            pivots[0] = Hook;
            for (var i = 0; i < beams.Length; i++)
            {
                var beam = Choir.Beams[i];
                var pull = Choir.Pull(i, hung);
                // The end of the longer arm always sinks by the same small way.
                var most = Mathf.Asin(0.13f / (Mathf.Max(beam.Left, beam.Right) * ArmUnit)) * Mathf.Rad2Deg;
                tilt[i] = Mathf.Lerp(tilt[i], pull == 0 ? 0f : pull > 0 ? -most : most, ease);
                still[i].SetActive(pull == 0);
                var turned = Quaternion.AngleAxis(tilt[i], Vector3.forward);
                beams[i].localPosition = Frame.At(pivots[i].x, pivots[i].y);
                beams[i].localRotation = turned;
                foreach (var (end, arm) in new[] { (beam.LeftEnd, -beam.Left), (beam.RightEnd, beam.Right) })
                {
                    Vector2 tip = pivots[i] + (Vector2)(turned * new Vector3(arm * ArmUnit, 0f, 0f));
                    if (end < 0) perches[-1 - end] = tip;
                    else pivots[end] = tip + Vector2.down * BeamDrop;
                }
            }
            for (var perch = 0; perch < hung.Length; perch++)
            {
                var bird = hung[perch] - 1;
                birdShown[bird] = Vector2.Lerp(birdShown[bird], perches[perch], atOnce ? 1f : 1f - Mathf.Exp(-9f * Time.deltaTime));
                birds[bird].localPosition = Frame.At(birdShown[bird].x, birdShown[bird].y);
                birdParts[bird].transform.localPosition = Frame.At(birdShown[bird].x, birdShown[bird].y - 0.34f, -0.05f);
                if (chosen == bird + 1) chosenMark.transform.localPosition = birds[bird].localPosition;
            }
        }

        // --- 3. The Round

        static readonly float[] SongRadii = { 1.72f, 1.42f, 1.12f, 0.82f, 0.52f };
        const float SongBand = 0.28f, RimRadius = 1.94f, BeatSeconds = 0.36f;
        static readonly Spot Table = new Spot(new Vector3(0f, 1.3f, 16f), new Vector3(0f, 0.87f, -0.5f));
        readonly GameObject[] one = new GameObject[Choir.Beats], many = new GameObject[Choir.Beats];
        readonly Transform[] singers = new Transform[5];
        readonly float[] voice = new float[5];
        static readonly Vector3[] Seats = { new Vector3(-5.2f, 1.5f, 11.9f), new Vector3(-6f, 1.7f, 17.2f), new Vector3(-2.6f, 1.9f, 21.3f), new Vector3(2.6f, 1.9f, 21.3f), new Vector3(6f, 1.7f, 16f) };
        Transform hand;
        Coroutine singing;

        void BuildRound()
        {
            var puzzle = Puzzles[Choir.Round];
            var station = AddStation("Round", Table, new Vector2(4.6f, 4.3f), 4.7f, "round", 50f);
            var table = new MeshBuilder().At(Table.Centre, Table.Facing).Of(Surface.Stone).Ring(new Vector3(0f, 0f, 0.16f), 0f, 2.16f, 0.32f, 40).Of(Surface.Dark).Ring(new Vector3(0f, 0f, 0f), 1.76f, 2.12f, 0.03f, 40);
            // Five narrow grooves would be hard to tell apart; the hub and the edges between the rings are gold.
            table.Of(Surface.Gold).Ring(new Vector3(0f, 0f, -0.02f), 2.1f, 2.14f, 0.06f, 48).Ring(new Vector3(0f, 0f, -0.06f), 0f, 0.2f, 0.2f, 20);
            table.At(new Vector3(0f, 0f, 16.5f)).Of(Surface.Bark).Lathe(Vector3.zero, 12, new Vector2(1f, -0.05f), new Vector2(0.8f, 0.2f), new Vector2(0.42f, 0.4f), new Vector2(0.42f, 1.02f), new Vector2(0f, 1.02f));
            for (var beat = 0; beat < Choir.Beats; beat++)
            {
                var at = MeshBuilder.Clock(22.5f * beat) * RimRadius;
                table.At(Table.At(at.x, at.y, -0.01f), Table.Facing).Of(Surface.Pale).Ring(Vector3.zero, 0.085f, 0.105f, 0.03f, 16);
                one[beat] = new MeshBuilder().At(Vector3.zero, Table.Facing).Of(Surface.Light).Disc(new Vector3(0f, 0f, -0.02f), 0.08f, 16).Create($"One voice {beat + 1}", transform, false, Table.At(at.x, at.y, -0.015f));
                var cross = new MeshBuilder().Of(Surface.Pale);
                foreach (var turn in new[] { 45f, -45f }) cross.At(Vector3.zero, Table.Facing * Quaternion.AngleAxis(turn, Vector3.forward)).Block(new Vector3(0f, 0f, -0.02f), new Vector3(0.24f, 0.05f, 0.03f), 0.005f);
                many[beat] = cross.Create($"Many voices {beat + 1}", transform, false, Table.At(at.x, at.y, -0.015f));
            }
            for (var i = 0; i < Choir.Songs.Length; i++)
            {
                var song = i;
                var outer = SongRadii[i];
                var shape = new MeshBuilder().Of(i % 2 == 0 ? Surface.Pale : Surface.Stone).Ring(Vector3.zero, outer - SongBand, outer, 0.12f, 48);
                var middle = outer - SongBand * 0.5f;
                for (var beat = 0; beat < Choir.Beats; beat++)
                {
                    var at = MeshBuilder.Clock(22.5f * beat) * middle;
                    if (Choir.Songs[i].Contains(beat)) 
                    {
                        var size = Mathf.Min(0.115f, middle * 0.18f);
                        shape.Of(Surface.Dark).Ring(at + Vector3.back * 0.07f, 0f, size, 0.05f, 16).Of(Surface.Gold).Ring(at + Vector3.back * 0.09f, 0f, size * 0.62f, 0.07f, 14);
                    }
                    else shape.Of(Surface.Dark).Disc(at + Vector3.back * 0.064f, 0.02f, 8);
                }
                if (i == 0)
                {
                    // The oldest does not turn: two clamps hold its ring.
                    shape.Of(Surface.Dark);
                    foreach (var angle in new[] { 33.75f, 326.25f, 146.25f, 213.75f }) shape.At(MeshBuilder.Clock(angle) * (outer - 0.02f), Quaternion.AngleAxis(-angle, Vector3.forward)).Block(new Vector3(0f, 0f, -0.06f), new Vector3(0.14f, 0.2f, 0.06f), 0.015f);
                    shape.Create("Song 1", transform, false, Table.At(0f, 0f, -0.05f)).transform.localRotation = Table.Facing;
                    continue;
                }
                var ring = shape.Create($"Song {i + 1}", transform, false, Table.At(0f, 0f, -0.05f)).transform;
                var part = Interactable.Create<StepMechanism>($"Turn song {i + 1}", transform, Table.At(0f, 0f, -0.14f - i * 0.05f), new Vector3(outer * 2f, outer * 2f, 0.05f));
                part.transform.localRotation = Table.Facing;
                part.HowToTurn = StepMechanism.Grip.Disc;
                part.Clockwise = true;
                part.Steps = Choir.Beats;
                part.Pivot = ring;
                part.Reaches = outer + 0.02f + i * 0.02f;
                part.Station = station;
                part.Present = value => ring.localRotation = Table.Facing * Quaternion.AngleAxis(-22.5f * value, Vector3.forward);
                part.Stepped += _ => StopSinging();
                Bind(puzzle, part, "turns", song);
            }
            table.Create("Round table", transform, true);
            hand = new MeshBuilder().Of(Surface.Glaze).Block(new Vector3(0f, 1.02f, 0f), new Vector3(0.035f, 1.6f, 0.03f), 0.008f).Create("Beat hand", transform, false, Table.At(0f, 0f, -0.2f)).transform;
            hand.gameObject.SetActive(false);

            var birds = new MeshBuilder();
            for (var i = 0; i < singers.Length; i++)
            {
                var seat = Seats[i];
                birds.At(new Vector3(seat.x, 0f, seat.z)).Of(Surface.Bark).Lathe(Vector3.zero, 9, new Vector2(0.24f, 0f), new Vector2(0.14f, 0.3f), new Vector2(0.12f, seat.y - 0.16f), new Vector2(0.3f, seat.y), new Vector2(0f, seat.y)).Of(Surface.Gold);
                // As many rings on the post as its ring is far from the rim.
                for (var n = 0; n <= i; n++) birds.Lathe(new Vector3(0f, 0.4f + n * 0.12f, 0f), 9, new Vector2(0.145f, 0f), new Vector2(0.155f, 0.02f), new Vector2(0.145f, 0.04f));
                singers[i] = Bird(new MeshBuilder(), Vector3.zero, Quaternion.LookRotation((seat - Table.Centre).Flat()), 0.62f + i * 0.05f, i % 2 == 0 ? Surface.Pale : Surface.Stone, i % 2 == 0 ? Surface.Glaze : Surface.Moss)
                    .Create($"Singer {i + 1}", transform, false, seat).transform;
            }
            birds.Create("Perches", transform, true);

            var cordAt = Table.At(2.36f, -0.6f, -0.1f);
            new MeshBuilder().At(new Vector3(cordAt.x, 0f, cordAt.z)).Of(Surface.Bark).Block(new Vector3(0f, cordAt.y * 0.5f, 0.1f), new Vector3(0.14f, cordAt.y + 0.1f, 0.14f), 0.03f).Of(Surface.Gold).Lathe(new Vector3(0f, cordAt.y - 0.12f, 0f), 12, new Vector2(0.17f, 0f), new Vector2(0.13f, 0.1f), new Vector2(0.06f, 0.2f), new Vector2(0f, 0.22f)).Create("Bell", transform, false);
            var bell = Interactable.Create<Interactable>("Let them sing", transform, cordAt, new Vector3(0.5f, 0.56f, 0.5f));
            bell.Station = station;
            bell.Used += () => Sing(1);
            LockWith(puzzle, bell);
            AddReset(puzzle, station, Table.At(-2.36f, 1.4f, -0.05f), Table.Facing);
            puzzle.Changed += _ => ShowVoices();
            puzzle.Restored += () =>
            {
                StopSinging();
                ShowVoices();
            };
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "round", "Turn the four inner rings. The golden bell lets them sing.");
            };
        }

        void ShowVoices()
        {
            var voices = Choir.Voices(Puzzles[Choir.Round].GetList("turns"));
            for (var beat = 0; beat < voices.Length; beat++)
            {
                one[beat].SetActive(voices[beat] == 1);
                many[beat].SetActive(voices[beat] > 1);
            }
        }

        void StopSinging()
        {
            if (singing != null) StopCoroutine(singing);
            singing = null;
            if (hand) hand.gameObject.SetActive(false);
        }

        void Sing(int rounds)
        {
            StopSinging();
            singing = StartCoroutine(SingRounds(rounds));
        }

        IEnumerator SingRounds(int rounds)
        {
            hand.gameObject.SetActive(true);
            for (var beat = 0; beat < Choir.Beats * rounds; beat++)
            {
                hand.localRotation = Table.Facing * Quaternion.AngleAxis(-22.5f * (beat % Choir.Beats), Vector3.forward);
                var turns = Puzzles[Choir.Round].GetList("turns");
                for (var song = 0; song < Choir.Songs.Length; song++)
                    if (Choir.Songs[song].Any(note => (note + turns[song]) % Choir.Beats == beat % Choir.Beats))
                    {
                        voice[song] = 1f;
                        Sounds.PlayNote(song, singers[song].position);
                    }
                yield return new WaitForSeconds(BeatSeconds);
            }
            hand.gameObject.SetActive(false);
            singing = null;
        }

        // --- Optional: Answering

        static readonly Spot Branches = new Spot(new Vector3(-14.9f, 1.8f, 0.9f), new Vector3(0.99f, 0f, -0.14f));
        static readonly Vector2[] Nests = { new Vector2(0f, 1.02f), new Vector2(-1.05f, 0.42f), new Vector2(1.05f, 0.42f), new Vector2(0.55f, -0.3f), new Vector2(0.55f, -1f), new Vector2(1.6f, -0.3f), new Vector2(-1.05f, -0.3f), new Vector2(-1.6f, -1f), new Vector2(-0.5f, -1f) };
        readonly GameObject[] sung = new GameObject[Choir.EchoBirds], begins = new GameObject[Choir.EchoBirds];
        readonly Transform[] echoBirds = new Transform[Choir.EchoBirds];
        readonly float[] echoVoice = new float[Choir.EchoBirds];
        readonly GameObject[] beatMarks = new GameObject[Choir.EchoBeats];
        Coroutine answering;

        void BuildEcho()
        {
            var puzzle = Puzzles[Choir.Echo];
            var station = AddStation("Answering", Branches, new Vector2(4.2f, 3f), 3.7f, "echo", 48f);
            var board = new MeshBuilder().At(Branches.Centre, Branches.Facing).Of(Surface.Bark).Block(new Vector3(0f, 0f, 0.24f), new Vector3(4.2f, 2.9f, 0.16f), 0.06f);
            foreach (var side in new[] { -1f, 1f }) board.Block(new Vector3(side * 1.7f, -0.6f, 0.36f), new Vector3(0.24f, 2.6f, 0.2f), 0.04f);
            foreach (var (a, b) in Choir.Twigs)
            {
                var way = Nests[b] - Nests[a];
                var middle = (Nests[a] + Nests[b]) * 0.5f;
                board.At(Branches.At(middle.x, middle.y, 0.13f), Branches.Facing * Quaternion.AngleAxis(Mathf.Atan2(-way.x, way.y) * Mathf.Rad2Deg, Vector3.forward)).Of(Surface.Pale).Block(Vector3.zero, new Vector3(0.05f, way.magnitude, 0.05f), 0.012f);
            }
            for (var i = 0; i < Choir.EchoBirds; i++)
            {
                var bird = i;
                var at = Nests[i];
                board.At(Branches.At(at.x, at.y, 0.12f), Branches.Facing).Of(Surface.Stone).Ring(Vector3.zero, 0f, 0.27f, 0.1f, 22);
                echoBirds[i] = Bird(new MeshBuilder(), Vector3.zero, Branches.Facing, 0.36f, i % 2 == 0 ? Surface.Pale : Surface.Glaze, i % 2 == 0 ? Surface.Moss : Surface.Bark).Create($"Echo bird {i + 1}", transform, false, Branches.At(at.x, at.y - 0.19f, -0.06f)).transform;
                begins[i] = new MeshBuilder().At(Vector3.zero, Branches.Facing).Of(Surface.Gold).Ring(Vector3.zero, 0.27f, 0.315f, 0.12f, 24).Create($"Begins {i + 1}", transform, false, Branches.At(at.x, at.y, 0.1f));
                sung[i] = new MeshBuilder().At(Vector3.zero, Branches.Facing).Of(Surface.Light).Disc(new Vector3(0f, 0f, -0.01f), 0.25f, 22).Create($"Sings {i + 1}", transform, false, Branches.At(at.x, at.y, 0.065f));
                var part = Interactable.Create<Interactable>($"Echo {i + 1}", transform, Branches.At(at.x, at.y, -0.05f), new Vector3(0.6f, 0.6f, 0.4f));
                part.transform.localRotation = Branches.Facing;
                part.Station = station;
                part.Used += () =>
                {
                    StopAnswering();
                    var first = puzzle.GetList("first");
                    first[bird] = 1 - first[bird];
                    if (first[bird] == 1)
                    {
                        echoVoice[bird] = 1f;
                        Sounds.PlayNote(bird % 5, part.transform.position);
                    }
                    else Sounds.Play(Sound.Tick, part.transform.position, 0.6f);
                    puzzle.Set("first", first);
                };
                LockWith(puzzle, part);
            }
            // Four small lights count the beats.
            for (var i = 0; i < beatMarks.Length; i++)
            {
                board.At(Branches.At(-1.8f + i * 0.17f, 1.2f, 0.14f), Branches.Facing).Of(Surface.Dark).Ring(Vector3.zero, 0.045f, 0.065f, 0.05f, 14);
                beatMarks[i] = new MeshBuilder().At(Vector3.zero, Branches.Facing).Of(Surface.Light).Disc(Vector3.zero, 0.045f, 12).Create($"Beat {i + 1}", transform, false, Branches.At(-1.8f + i * 0.17f, 1.2f, 0.11f));
            }
            board.At(Branches.At(1.62f, 1.06f, 0f), Branches.Facing).Of(Surface.Pale).Block(new Vector3(0f, 0.12f, 0f), new Vector3(0.03f, 0.5f, 0.03f), 0.006f).Of(Surface.Gold).Lathe(new Vector3(0f, -0.26f, 0f), 10, new Vector2(0f, 0f), new Vector2(0.07f, 0.04f), new Vector2(0.05f, 0.14f), new Vector2(0f, 0.18f));
            var cord = Interactable.Create<Interactable>("Pull the cord", transform, Branches.At(1.62f, 1.02f, -0.02f), new Vector3(0.5f, 0.7f, 0.4f));
            cord.Station = station;
            cord.Used += () =>
            {
                StopAnswering();
                Sounds.Play(Sound.Lever, cord.transform.position, 0.6f);
                answering = StartCoroutine(AnswerFourTimes());
            };
            LockWith(puzzle, cord);
            board.Create("Branch board", transform, true);
            AddReset(puzzle, station, Branches.At(1.62f, 0.2f + 0.6f - 1.7f, 0.05f), Branches.Facing);
            puzzle.Restored += () =>
            {
                StopAnswering();
                ShowBeginning();
            };
            puzzle.Changed += _ => ShowBeginning();
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "echo", "Choose who sings first, then pull the cord.");
                else StopAnswering();
            };
        }

        void ShowBeginning()
        {
            var puzzle = Puzzles[Choir.Echo];
            var first = puzzle.GetList("first");
            for (var i = 0; i < first.Length; i++)
            {
                begins[i].SetActive(first[i] == 1);
                sung[i].SetActive(puzzle.Solved);
            }
            foreach (var mark in beatMarks) mark.SetActive(puzzle.Solved);
        }

        void StopAnswering()
        {
            if (answering == null) return;
            StopCoroutine(answering);
            answering = null;
            ShowBeginning();
        }

        IEnumerator AnswerFourTimes()
        {
            var puzzle = Puzzles[Choir.Echo];
            var now = puzzle.GetList("first");
            for (var beat = 0; beat <= Choir.EchoBeats; beat++)
            {
                if (beat > 0)
                {
                    now = Choir.Answer(now);
                    beatMarks[beat - 1].SetActive(true);
                }
                var notes = 0;
                for (var i = 0; i < now.Length; i++)
                {
                    sung[i].SetActive(now[i] == 1);
                    if (now[i] == 0) continue;
                    echoVoice[i] = 1f;
                    if (notes++ < 3) Sounds.PlayNote((i * 2 + beat) % 5, echoBirds[i].position);
                }
                yield return new WaitForSeconds(beat == Choir.EchoBeats ? 1.4f : 0.95f);
            }
            answering = null;
            var count = now.Sum();
            if (count == now.Length) puzzle.Set("answered", 1);
            else
            {
                Hud.Caption(count == 0 ? "On the fourth beat, silence." : count == 1 ? "On the fourth beat one bird sang." : $"On the fourth beat {new[] { "two", "three", "four", "five", "six", "seven", "eight" }[count - 2]} of nine sang.", 3.2f);
                ShowBeginning();
            }
        }

        // --- Time passing

        protected override void Animate()
        {
            var turns = Puzzles[Choir.Leaves].GetList("turns");
            for (var i = 0; i < leaves.Length; i++)
            {
                var left = Mathf.Repeat(turns[i] - leafTurn[i], 4f);
                leafTurn[i] = left < 0.01f || left > 3.99f ? turns[i] : leafTurn[i] + left * (1f - Mathf.Exp(-12f * Time.deltaTime));
            }
            ShowLeaves();
            PlaceBeams(false);
            for (var i = 0; i < voice.Length; i++)
            {
                voice[i] = Mathf.MoveTowards(voice[i], 0f, Time.deltaTime * 2.6f);
                singers[i].localPosition = Seats[i] + Vector3.up * (Preferences.ReducedMotion ? 0f : 0.09f * Mathf.Sin(voice[i] * Mathf.PI));
                singers[i].localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(voice[i] * Mathf.PI));
            }
            for (var i = 0; i < echoVoice.Length; i++)
            {
                echoVoice[i] = Mathf.MoveTowards(echoVoice[i], 0f, Time.deltaTime * 2.4f);
                echoBirds[i].localScale = Vector3.one * (1f + 0.16f * Mathf.Sin(echoVoice[i] * Mathf.PI));
            }
        }

        protected override IEnumerator Introduction()
        {
            yield return Player.Play(new PlayerRig.Shot { From = new Vector3(8.5f, 6.4f, -35f), To = new Vector3(1.2f, 2.5f, -32f), LookFrom = new Vector3(-2f, -2.4f, -8f), LookTo = new Vector3(0f, 1.7f, -16f), Seconds = 6.5f, Fov = 58f });
            Hud.Caption("Forty thousand leaves, and not one of them speaks.", 5.5f);
        }

        protected override void ShowRestoredWorld() => LightPortal(Puzzles.IsSolved(Choir.Round));

        protected override IEnumerator Consequence(string id)
        {
            switch (id)
            {
                case Choir.Leaves:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(2.9f, 2.7f, -14.6f), new Vector3(0f, -0.4f, -8.4f), 5.4f, new Vector3(-0.6f, 0.2f, 0.8f), 58f);
                    break;
                case Choir.Hanging:
                    yield return new WaitForSeconds(1.2f); // The beams come to rest.
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(-3.4f, 2.9f, 4.4f), new Vector3(0f, -0.2f, 8.6f), 5.4f, new Vector3(1f, 0.2f, 0.3f), 58f);
                    break;
                case Choir.Round:
                    Sing(2);
                    yield return Player.Glance(new Vector3(-0.6f, 3.7f, 10.6f), new Vector3(0f, 1.3f, 17.4f), Choir.Beats * BeatSeconds, new Vector3(1.2f, -0.2f, 0.6f), 62f);
                    OpenDoors(id);
                    LightPortal(true);
                    yield return Player.Glance(new Vector3(-1.5f, 2.9f, 19.4f), new Vector3(0f, 0.9f, 27.4f), 5.6f, new Vector3(1.2f, 0f, 0.9f), 58f);
                    break;
                case Choir.Echo:
                    ShowBeginning();
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(-11.4f, 1.9f, -0.6f), new Vector3(-13.2f, 1.4f, 3.2f), 3.2f, new Vector3(-0.2f, 0f, 0.3f));
                    break;
            }
        }
    }

    /// <summary>Hangs straight down from something that tilts.</summary>
    public sealed class StayUpright : MonoBehaviour
    {
        void LateUpdate() => transform.rotation = Quaternion.identity;
    }
}
