using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Avaris.Core;
using UnityEngine;
using Sluice = Avaris.Core.LastSluice;

namespace Avaris
{
    /// <summary>Level 2-6: the last village of the forest at dusk, its sluice, and the bridge that was taken up behind the last ones to leave.</summary>
    public sealed class SluiceLevel : LevelScene
    {
        public override string Id => Sluice.LevelId;
        public override Track Music => Track.Sluice;

        const float HighWater = -0.45f, LowWater = -1.45f, DamZ = -9.6f, BigGateX = -7.6f;
        Transform canal, bigGate;

        static float Height(float x, float z)
        {
            var land = Forest.Height(x, z);
            var water = Mathf.Max(Mathf.Abs(z - Sluice.CanalZ) - 1.1f, 0f);
            land = Mathf.Lerp(-1.95f, land, Mathf.SmoothStep(0f, 1f, water / 0.95f));
            var deep = Mathf.Max(Mathf.Abs(z - Sluice.RavineZ + Mathf.Sin(x * 0.21f) * Mathf.Clamp(Mathf.Abs(x) - 5f, 0f, 12f) * 0.18f) - 2f, 0f);
            return Mathf.Lerp(-8.5f, land, Mathf.SmoothStep(0f, 1f, deep / 1.7f));
        }

        bool IsOpen(float x, float z)
        {
            float Near(float cx, float cz) => new Vector2(x - cx, z - cz).magnitude;
            return Mathf.Abs(x) < 3.6f && z > -36f && z < 41f || Mathf.Abs(z - DamZ) < 2.6f && Mathf.Abs(x) < 19f || Mathf.Abs(z - Sluice.CanalZ) < 3.2f || Mathf.Abs(z - Sluice.RavineZ) < 5.6f
                || Mathf.Abs(x) < 9.8f && z > -8f && z < 14f || Houses.Any(h => Near(h.x, h.z) < 3.8f) || Mathf.Abs(x) < 11f && z > -24f && z < -14f || Near(8.8f, -25f) < 3.6f
                || Graph.All.Any(p => Near(p.Position.X, p.Position.Z) < 3.4f);
        }

        protected override void Build()
        {
            Desert.Ground(transform, Surface.Moss, Height);
            Forest.Light(transform, new Vector3(-0.60f, -0.50f, 0.42f), new Color(1f, 0.70f, 0.46f), 1.75f);
            // The sun is nearly gone, and what is left of the light is blue.
            RenderSettings.ambientSkyColor = new Color(0.40f, 0.45f, 0.58f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.38f, 0.40f);
            RenderSettings.fogColor = new Color(0.56f, 0.50f, 0.52f);
            Forest.Build(transform, 2606, IsOpen, Height);
            canal = Forest.Water(transform, new Vector3(0f, HighWater, Sluice.CanalZ), new Vector2(84f, 3.9f), Height);
            Player.WaterLine = HighWater - 0.12f;
            BuildVillage();
            BuildDam();
            BuildCrossings();
            BuildHearths();
            BuildGates();
            BuildMap();
            BuildEmbers();
            BuildFarSide();
            BuildNiche(Sluice.Embers, "last_line", new Vector3(7.6f, 0f, -21.6f), new Vector3(-0.78f, 0f, 0.62f), "embers");
            BuildPortal(new Vector3(0f, 2.15f, 31.4f));

            AddTablet("sluice_order", new Vector3(3f, 1.25f, -27.2f), new Vector3(-0.72f, 0f, -0.69f), "start", new[] { "lamp", "water", "spiral", "gate" }, 0, true);
            AddTablet("hearth_rule", new Vector3(-4.6f, 1.25f, -21f), new Vector3(0.2f, 0f, 0.98f), "hearths", new[] { "lamp" }, 1, true);
            AddTablet("ember_rule", new Vector3(5.4f, 1.25f, -14.4f), new Vector3(-0.23f, 0f, -0.97f), "embers", new[] { "lamp", "night" }, 1, true);
            AddTablet("gate_rule", new Vector3(-3.6f, 1.25f, -6.7f), new Vector3(0f, 0f, 1f), "gates", new[] { "water" }, 4, true);
            AddTablet("map_rule", new Vector3(-4.4f, 1.25f, 13.4f), new Vector3(0.23f, 0f, -0.97f), "map", new[] { "twin" }, 2, true);
            AddTablet("map_note", new Vector3(7f, 1.25f, 11.2f), new Vector3(-0.94f, 0f, -0.34f), "court_east", new[] { "gate", "seed" }, 0, true);
            AddTablet("cold_note", new Vector3(3.3f, 1.25f, 27.6f), new Vector3(-0.9f, 0f, -0.43f), "far_side", new[] { "mountain" }, 0, true);

            // Four hooks, and one wedge more, laid on the rim of the well.
            var wedge = new MeshBuilder().At(Vector3.zero, Quaternion.Euler(0f, 38f, 0f));
            Wedge(wedge, Vector3.up * 0.07f, 1.5f);
            AddArtifact("fifth_wedge", new Vector3(8.2f, 0.86f, -24.72f), wedge, "well");
        }

        /// <summary>A wedge of oak that looks out of the front of what it is put on.</summary>
        static void Wedge(MeshBuilder into, Vector3 at, float size) =>
            into.Of(Surface.Gold).Block(at, new Vector3(0.09f, 0.16f, 0.1f) * size, 0.02f * size).Block(at + Vector3.down * 0.11f * size, new Vector3(0.05f, 0.1f, 0.07f) * size, 0.012f * size);

        // --- The village

        static readonly (float x, float z, float turn)[] Houses =
        {
            (-7.4f, -26f, 62f), (6.4f, -31.4f, -28f), (-6.4f, -32.4f, 24f), (13.6f, -21.2f, -84f), (-13.2f, -20.6f, 88f), (-9.8f, -13.4f, 118f), (9.6f, -12.9f, -128f), (13.4f, -28f, -66f), (-14f, -28f, 70f), (15.6f, -14.4f, -100f),
        };
        readonly List<GameObject> windows = new List<GameObject>(), lamps = new List<GameObject>();

        void BuildVillage()
        {
            var random = new System.Random(2607);
            var paving = new MeshBuilder();
            Vector3 P(float x, float z) => new Vector3(x, 0f, z);
            Forest.Path(paving, random, P(0f, -31f), P(0f, -10.6f));
            Forest.Path(paving, random, P(-1.4f, -17.8f), P(-4.6f, -17.6f), 1.9f);
            Forest.Path(paving, random, P(1.4f, -17.8f), P(5.2f, -17.8f), 1.9f);
            Forest.Path(paving, random, P(1.4f, -23.4f), P(6.6f, -24.2f), 1.7f);
            Forest.Path(paving, random, P(0f, -8.2f), P(0f, -0.2f));
            Forest.Path(paving, random, P(-1.4f, -3.8f), P(-4.4f, -3.4f), 1.9f);
            Forest.Path(paving, random, P(0f, 5.4f), P(0f, 13.9f));
            Forest.Path(paving, random, P(-1.4f, 9.6f), P(-4.4f, 10f), 1.9f);
            Forest.Path(paving, random, P(1.4f, 9.6f), P(4.6f, 10f), 1.9f);
            Forest.Path(paving, random, P(0f, 24.2f), P(0f, 32f));
            paving.Create("Paving", transform, true);

            foreach (var (x, z, turn) in Houses)
            {
                var facing = Quaternion.Euler(0f, turn, 0f);
                var at = new Vector3(x, 0f, z);
                Vector3 Place(float right, float up, float deep) => at + facing * new Vector3(right, up, deep);
                var house = new MeshBuilder().At(at, facing).Of(Surface.Pale).Block(new Vector3(0f, 1.05f, 0f), new Vector3(3.4f, 2.4f, 3f), 0.12f).Of(Surface.Stone).Block(new Vector3(0f, 0.12f, 0f), new Vector3(3.6f, 0.66f, 3.2f), 0.1f);
                house.Of(Surface.Bark).Block(new Vector3(-0.6f, 0.95f, 1.5f), new Vector3(1f, 1.9f, 0.14f), 0.04f).Of(Surface.Dark).Block(new Vector3(-0.6f, 0.9f, 1.56f), new Vector3(0.78f, 1.66f, 0.08f), 0.02f)
                    .Block(new Vector3(0.85f, 1.35f, 1.5f), new Vector3(0.78f, 0.66f, 0.1f), 0.02f);
                foreach (var side in new[] { -1f, 1f })
                {
                    house.At(at, facing).Of(Surface.Pale).Triangle(new Vector3(side * 1.68f, 2.2f, -1.45f), new Vector3(side * 1.68f, 2.2f, 1.45f), new Vector3(side * 1.68f, 3.5f, 0f), Vector3.right * side);
                    for (var row = 0; row < 3; row++)
                        house.At(Place(0f, 2.36f + row * 0.47f, side * (1.62f - row * 0.56f)), facing * Quaternion.Euler(side * 40f, 0f, 0f)).Of((row + (int)x) % 3 == 0 ? Surface.Moss : Surface.Bark).Block(Vector3.zero, new Vector3(4f, 0.12f, 0.84f), 0.03f);
                }
                // Every house has its chimney at the wall where its hearth stands.
                house.At(at, facing).Of(Surface.Stone).Block(new Vector3(1.75f, 2f, -0.5f), new Vector3(0.6f, 4.4f, 0.7f), 0.08f).Of(Surface.Dark).Block(new Vector3(1.75f, 4.22f, -0.5f), new Vector3(0.34f, 0.08f, 0.44f), 0.01f);
                house.Create("House", transform, true);
                var glow = new MeshBuilder().At(Vector3.zero, facing).Of(Surface.Light).Block(Vector3.zero, new Vector3(0.62f, 0.5f, 0.04f), 0.01f).Of(Surface.Dark).Block(Vector3.zero, new Vector3(0.05f, 0.52f, 0.07f), 0.005f).Block(Vector3.zero, new Vector3(0.64f, 0.05f, 0.07f), 0.005f);
                windows.Add(glow.Create("Window", transform, false, Place(0.85f, 1.35f, 1.55f)));
            }

            var well = new MeshBuilder().At(new Vector3(8.8f, 0f, -25f)).Of(Surface.Stone).Lathe(Vector3.zero, 14, new Vector2(1f, -0.2f), new Vector2(0.94f, 0.72f), new Vector2(0.98f, 0.84f), new Vector2(0.66f, 0.84f), new Vector2(0.62f, 0.3f)).Of(Surface.Dark).Lathe(Vector3.zero, 14, new Vector2(0.64f, 0.3f), new Vector2(0f, 0.3f)).Of(Surface.Bark);
            foreach (var side in new[] { -1f, 1f }) well.Block(new Vector3(0f, 1.2f, side * 0.86f), new Vector3(0.14f, 2.2f, 0.14f), 0.03f);
            well.Block(new Vector3(0f, 2.3f, 0f), new Vector3(0.16f, 0.16f, 2.1f), 0.03f).Of(Surface.Pale).Block(new Vector3(0f, 1.85f, 0f), new Vector3(0.03f, 0.8f, 0.03f), 0.004f).Create("Well", transform, true);

            // Lamps along the way, from the first house to the ravine.
            var posts = new MeshBuilder();
            foreach (var (x, z) in new[] { (-2.3f, -25f), (2.3f, -19f), (-2.3f, -12.4f), (2.3f, -5.6f), (2.3f, 6.4f), (-2.3f, 13.2f) })
            {
                posts.At(new Vector3(x, 0f, z)).Of(Surface.Bark).Block(new Vector3(0f, 1f, 0f), new Vector3(0.13f, 2.3f, 0.13f), 0.03f).Of(Surface.Dark).Block(new Vector3(0f, 2.16f, 0f), new Vector3(0.32f, 0.05f, 0.32f), 0.01f).Block(new Vector3(0f, 2.6f, 0f), new Vector3(0.36f, 0.07f, 0.36f), 0.02f);
                foreach (var side in new[] { -1f, 1f })
                    foreach (var end in new[] { -1f, 1f }) posts.Block(new Vector3(side * 0.14f, 2.38f, end * 0.14f), new Vector3(0.03f, 0.4f, 0.03f), 0.004f);
                lamps.Add(new MeshBuilder().Of(Surface.Light).Lathe(Vector3.zero, 8, new Vector2(0f, -0.14f), new Vector2(0.09f, -0.06f), new Vector2(0.06f, 0.08f), new Vector2(0f, 0.18f)).Create("Lamp", transform, false, new Vector3(x, 2.34f, z)));
            }
            posts.Create("Lamp posts", transform, true);
        }

        void BuildDam()
        {
            var random = new System.Random(2608);
            var wall = new MeshBuilder().At(Vector3.zero).Of(Surface.Stone);
            foreach (var side in new[] { -1f, 1f })
            {
                wall.At(Vector3.zero).Of(Surface.Stone).Masonry(new Vector3(side * 5.4f, -0.2f, DamZ), new Vector3(7.4f, 3.9f, 1.2f), 0.78f, 1.6f, random).Masonry(new Vector3(side * 13f, -0.2f, DamZ), new Vector3(7.8f, 3.1f, 1.1f), 0.78f, 1.6f, random);
                wall.Of(Surface.Moss).Block(new Vector3(side * 12.8f, 2.93f, DamZ), new Vector3(7.6f, 0.16f, 1.3f), 0.07f).Of(Surface.Pale).Block(new Vector3(side * 5.4f, 3.78f, DamZ), new Vector3(7.6f, 0.2f, 1.44f), 0.05f);
                foreach (var x in new[] { 3f, 8.6f }) wall.Of(Surface.Stone).Block(new Vector3(side * x, 1.2f, DamZ - 0.8f), new Vector3(0.9f, 2.9f, 0.7f), 0.12f);
            }
            wall.Of(Surface.Pale).Block(new Vector3(0f, 3.86f, DamZ), new Vector3(4.4f, 0.9f, 1.5f), 0.08f).Of(Surface.Glaze).Block(new Vector3(0f, 3.86f, DamZ - 0.78f), new Vector3(3.4f, 0.18f, 0.08f), 0.02f);
            wall.Create("Dam", transform, true);
            var door = new MeshBuilder();
            for (var i = 0; i < 5; i++) door.Of(i % 2 == 0 ? Surface.Bark : Surface.Dark).Block(new Vector3((i - 2) * 0.66f, 0f, 0f), new Vector3(0.65f, 3.5f, 0.26f), 0.03f);
            foreach (var y in new[] { -1.1f, 1.1f }) door.Of(Surface.Gold).Block(new Vector3(0f, y, -0.15f), new Vector3(3.2f, 0.13f, 0.06f), 0.02f);
            door.Of(Surface.Gold).Glyph("lamp", new Vector3(0f, 0f, -0.14f), 0.55f);
            AddDoor(Sluice.Hearths, door.Create("Dam door", transform, true, new Vector3(0f, 1.62f, DamZ)).transform, Vector3.down * 3.5f, 5f, Sluice.InTheWorks);
        }

        void BuildCrossings()
        {
            // The last sluice itself, across the canal.
            var frame = new MeshBuilder().At(new Vector3(BigGateX, 0f, Sluice.CanalZ)).Of(Surface.Stone);
            foreach (var side in new[] { -1f, 1f }) frame.Block(new Vector3(0f, 0.9f, side * 1.9f), new Vector3(1.1f, 5.4f, 0.8f), 0.1f).Of(Surface.Gold).Block(new Vector3(0f, 3.1f, side * 1.9f), new Vector3(1.16f, 0.1f, 0.86f), 0.02f).Of(Surface.Stone);
            frame.Of(Surface.Pale).Block(new Vector3(0f, 3.8f, 0f), new Vector3(1.3f, 0.5f, 4.9f), 0.08f).Create("Sluice frame", transform, true);
            var slab = new MeshBuilder();
            for (var i = 0; i < 5; i++) slab.Of(i % 2 == 0 ? Surface.Bark : Surface.Dark).Block(new Vector3(0f, (i - 2) * 0.46f, 0f), new Vector3(0.26f, 0.45f, 3.1f), 0.03f);
            foreach (var side in new[] { -1f, 1f }) slab.Of(Surface.Gold).Block(new Vector3(0f, 0f, side * 1.1f), new Vector3(0.34f, 2.3f, 0.12f), 0.02f);
            bigGate = slab.Create("Last sluice", transform, true, new Vector3(BigGateX, 2.2f, Sluice.CanalZ)).transform;

            var random = new System.Random(2609);
            var ford = new MeshBuilder();
            for (var i = 0; i < 5; i++)
                ford.At(new Vector3(0f, 0f, (i - 2) * 0.98f), Quaternion.Euler(0f, (float)random.NextDouble() * 4f - 2f, 0f)).Of(i % 2 == 0 ? Surface.Stone : Surface.Pale).Block(new Vector3(0f, -0.6f, 0f), new Vector3(2.7f, 1.2f, 0.95f), 0.05f);
            AddDoor(Sluice.Gates, ford.Create("Causeway", transform, true, new Vector3(0f, -1.7f, Sluice.CanalZ)).transform, Vector3.up * 1.68f, 5f, Sluice.AcrossTheCanal);

            const float Long = 8.6f;
            var bridge = new MeshBuilder().Of(Surface.Dark).Block(new Vector3(0f, -0.17f, 0f), new Vector3(2.4f, 0.06f, Long), 0.01f);
            for (var i = 0; i < 21; i++) bridge.At(new Vector3(0f, -0.08f, (i - 10) * Long / 21f), Quaternion.Euler(0f, (float)random.NextDouble() * 2.4f - 1.2f, 0f)).Of(i % 7 == 3 ? Surface.Pale : Surface.Bark).Block(Vector3.zero, new Vector3(2.6f, 0.13f, Long / 21f - 0.03f), 0.02f);
            bridge.At(Vector3.zero).Of(Surface.Bark);
            foreach (var side in new[] { -1f, 1f })
            {
                bridge.Block(new Vector3(side * 1.1f, -0.34f, 0f), new Vector3(0.24f, 0.32f, Long), 0.04f).Block(new Vector3(side * 1.22f, 0.92f, 0f), new Vector3(0.12f, 0.1f, Long), 0.02f);
                for (var i = 0; i < 7; i++) bridge.Block(new Vector3(side * 1.22f, 0.4f, (i - 3) * 1.38f), new Vector3(0.11f, 1.1f, 0.11f), 0.02f);
            }
            AddDoor(Sluice.Bridges, bridge.Create("Last bridge", transform, true, new Vector3(0f, -6.4f, Sluice.RavineZ)).transform, Vector3.up * 6.4f, 6f, Sluice.AcrossTheRavine);
        }

        // --- 1. Ten Hearths

        const float YardCell = 0.42f;
        static readonly Spot YardTable = new Spot(new Vector3(-7f, 1.22f, -17.6f), new Vector3(0.6f, 0.8f, 0f));
        readonly GameObject[] fires = new GameObject[Sluice.Yard * Sluice.Yard], swept = new GameObject[Sluice.Yard * Sluice.Yard];

        static Vector2 CellPlace(int cell) => new Vector2((cell % Sluice.Yard - 3) * YardCell + 0.16f, (3 - cell / Sluice.Yard) * YardCell - 0.16f);

        void BuildHearths()
        {
            var puzzle = Puzzles[Sluice.Hearths];
            var station = AddStation("Ten Hearths", YardTable, new Vector2(3.9f, 3.7f), 4.1f, "hearths", 50f);
            var table = new MeshBuilder().At(YardTable.Centre, YardTable.Facing).Of(Surface.Bark).Block(new Vector3(0f, 0f, 0.16f), new Vector3(3.66f, 3.5f, 0.2f), 0.05f).Of(Surface.Dark).Block(new Vector3(0.16f, -0.16f, 0.05f), new Vector3(YardCell * 7f + 0.08f, YardCell * 7f + 0.08f, 0.04f), 0.01f);
            foreach (var side in new[] { -1f, 1f }) table.At(YardTable.At(side * 1.5f, 0.7f, 0.3f)).Of(Surface.Bark).Block(new Vector3(0f, -1f, 0f), new Vector3(0.2f, 2.2f, 0.2f), 0.04f).At(YardTable.At(side * 1.5f, -1.2f, 0.3f)).Block(new Vector3(0f, -0.4f, 0f), new Vector3(0.2f, 0.9f, 0.2f), 0.04f);
            void Notches(float x, float y, int count, bool upright)
            {
                for (var i = 0; i < count; i++)
                    table.At(YardTable.At(x + (upright ? (i - (count - 1) * 0.5f) * 0.11f : 0f), y + (upright ? 0f : (i - (count - 1) * 0.5f) * 0.11f), 0.05f), YardTable.Facing).Of(Surface.Pale).Block(Vector3.zero, upright ? new Vector3(0.045f, 0.2f, 0.05f) : new Vector3(0.2f, 0.045f, 0.05f), 0.01f);
            }
            for (var i = 0; i < Sluice.Yard; i++)
            {
                Notches(CellPlace(i).x, 1.53f, Sluice.InColumn[i], true);
                Notches(-1.53f, CellPlace(i * Sluice.Yard).y, Sluice.InRow[i], false);
            }
            for (var cell = 0; cell < fires.Length; cell++)
            {
                var place = cell;
                var at = CellPlace(cell);
                table.At(YardTable.At(at.x, at.y, 0.02f), YardTable.Facing);
                if (Sluice.IsHouse(cell))
                {
                    table.Of(Surface.Pale).Block(new Vector3(0f, 0f, -0.07f), new Vector3(0.32f, 0.28f, 0.18f), 0.02f).Of(Surface.Glaze);
                    foreach (var side in new[] { -1f, 1f })
                        table.At(YardTable.At(at.x, at.y + side * 0.075f, -0.17f), YardTable.Facing * Quaternion.Euler(side * 38f, 0f, 0f)).Block(Vector3.zero, new Vector3(0.37f, 0.2f, 0.035f), 0.01f);
                    continue;
                }
                table.Of(Surface.Stone).Block(Vector3.zero, new Vector3(YardCell - 0.03f, YardCell - 0.03f, 0.03f), 0.006f);
                fires[cell] = new MeshBuilder().At(Vector3.zero, YardTable.Facing).Of(Surface.Dark).Ring(new Vector3(0f, 0f, -0.03f), 0.1f, 0.155f, 0.09f, 14).Of(Surface.Light).Disc(new Vector3(0f, 0f, -0.035f), 0.1f, 14).Lathe(new Vector3(0f, -0.06f, -0.06f), 6, new Vector2(0.05f, 0f), new Vector2(0.06f, 0.05f), new Vector2(0f, 0.17f))
                    .Create($"Fire {cell + 1}", transform, false, YardTable.At(at.x, at.y));
                var broom = new MeshBuilder().Of(Surface.Dark);
                for (var line = -1; line <= 1; line++) broom.At(YardTable.Facing * new Vector3(line * 0.075f, 0f, 0f), YardTable.Facing * Quaternion.AngleAxis(-24f, Vector3.forward)).Block(Vector3.zero, new Vector3(0.028f, 0.2f, 0.02f), 0.004f);
                swept[cell] = broom.Create($"Swept {cell + 1}", transform, false, YardTable.At(at.x, at.y));
                var part = Interactable.Create<Interactable>($"Yard {cell / Sluice.Yard + 1}-{cell % Sluice.Yard + 1}", transform, YardTable.At(at.x, at.y, -0.03f), new Vector3(YardCell, YardCell, 0.14f));
                part.transform.localRotation = YardTable.Facing;
                part.Station = station;
                part.Used += () =>
                {
                    var next = Sluice.Mark(puzzle.GetList("yard"), place);
                    Sounds.Play(next[place] == 1 ? Sound.Lamp : Sound.Tick, part.transform.position, 0.6f);
                    puzzle.Set("yard", next);
                };
                LockWith(puzzle, part);
            }
            table.Create("Yard table", transform, true);
            AddReset(puzzle, station, YardTable.At(-1.53f, 1.5f, 0f), YardTable.Facing);
            void Show()
            {
                var yard = puzzle.GetList("yard");
                for (var cell = 0; cell < yard.Length; cell++)
                {
                    if (fires[cell] == null) continue;
                    fires[cell].SetActive(yard[cell] == 1);
                    swept[cell].SetActive(yard[cell] == 2);
                }
            }
            puzzle.Changed += _ => Show();
            puzzle.Restored += Show;
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "hearths", "Tap a bare place: a hearth, swept clean, bare again.");
            };
        }

        // --- 2. Eight Gates, Four Wedges

        static readonly Spot GateBoard = new Spot(new Vector3(-7.1f, 1.62f, -3.1f), new Vector3(0.93f, 0.36f, 0f));
        static readonly Vector2[] GatePlaces = { new Vector2(-1.85f, 0.62f), new Vector2(-1f, 0.62f), new Vector2(-0.62f, -0.32f), new Vector2(-0.12f, 0.62f), new Vector2(0.28f, -0.3f), new Vector2(0.92f, -0.86f), new Vector2(1.1f, 0.3f), new Vector2(1.92f, -0.36f) };
        readonly Transform[] slabs = new Transform[Sluice.GateCount];
        readonly GameObject[] calm = new GameObject[Sluice.GateCount], hooks = new GameObject[Sluice.Wedges];
        readonly float[] shutShown = new float[Sluice.GateCount];

        void BuildGates()
        {
            var puzzle = Puzzles[Sluice.Gates];
            var station = AddStation("Eight Gates", GateBoard, new Vector2(5f, 3.3f), 3.9f, "gates", 48f);
            var board = new MeshBuilder().At(GateBoard.Centre, GateBoard.Facing).Of(Surface.Stone).Block(new Vector3(0f, 0f, 0.2f), new Vector3(5f, 3.1f, 0.24f), 0.06f).Of(Surface.Pale).Block(new Vector3(0f, -0.12f, 0.06f), new Vector3(4.8f, 2.6f, 0.05f), 0.02f);
            foreach (var side in new[] { -1f, 1f }) board.At(GateBoard.At(side * 2.1f, -0.7f, 0.42f)).Of(Surface.Bark).Block(new Vector3(0f, -0.45f, 0f), new Vector3(0.24f, 1.2f, 0.24f), 0.04f);
            void Channel(Vector2 from, Vector2 to)
            {
                var way = to - from;
                var middle = (from + to) * 0.5f;
                var turned = GateBoard.Facing * Quaternion.AngleAxis(Mathf.Atan2(-way.x, way.y) * Mathf.Rad2Deg, Vector3.forward);
                board.At(GateBoard.At(middle.x, middle.y, 0.022f), turned).Of(Surface.Dark).Block(Vector3.zero, new Vector3(0.2f, way.magnitude, 0.02f), 0.002f).Of(Surface.Glaze).Block(new Vector3(0f, 0f, -0.008f), new Vector3(0.13f, way.magnitude, 0.02f), 0.002f);
                // Which way it runs.
                foreach (var side in new[] { -1f, 1f }) board.At(GateBoard.At(middle.x, middle.y, 0f) + turned * new Vector3(side * 0.045f, 0f, 0f), turned * Quaternion.AngleAxis(side * 42f, Vector3.forward)).Of(Surface.Pale).Block(Vector3.zero, new Vector3(0.03f, 0.15f, 0.02f), 0.003f);
            }
            Channel(new Vector2(-2.36f, 0.62f), GatePlaces[0]);
            for (var gate = 0; gate < Sluice.GateCount; gate++)
                foreach (var from in Sluice.Feeds[gate]) Channel(GatePlaces[from], GatePlaces[gate]);
            Channel(GatePlaces[Sluice.Last], new Vector2(2.38f, -0.36f));
            for (var i = 0; i < Sluice.GateCount; i++)
            {
                var gate = i;
                var at = GatePlaces[i];
                board.At(GateBoard.At(at.x, at.y, 0f), GateBoard.Facing).Of(Surface.Stone);
                foreach (var side in new[] { -1f, 1f }) board.Block(new Vector3(side * 0.23f, 0f, -0.05f), new Vector3(0.11f, 0.52f, 0.18f), 0.02f);
                board.Block(new Vector3(0f, 0.27f, -0.05f), new Vector3(0.57f, 0.09f, 0.18f), 0.02f).Of(Surface.Gold);
                // Its number: notches in rows of four, above it, or below where a channel comes in from above.
                for (var n = 0; n <= i; n++)
                {
                    var inRow = Mathf.Min(4, i + 1 - n / 4 * 4);
                    board.Of(Surface.Dark).Block(new Vector3((n % 4 - (inRow - 1) * 0.5f) * 0.075f, (i == 2 || i == 4 || i == 5 ? -0.48f : 0.39f) + (i / 4 - n / 4) * 0.13f, 0.02f), new Vector3(0.032f, 0.1f, 0.03f), 0.004f);
                }
                var slab = new MeshBuilder().Of(Surface.Bark).Block(Vector3.zero, new Vector3(0.36f, 0.42f, 0.07f), 0.015f).Of(Surface.Dark).Block(new Vector3(0f, 0.08f, -0.035f), new Vector3(0.3f, 0.03f, 0.02f), 0.004f).Block(new Vector3(0f, -0.08f, -0.035f), new Vector3(0.3f, 0.03f, 0.02f), 0.004f);
                Wedge(slab, new Vector3(0f, 0.12f, -0.08f), 1f);
                slabs[i] = slab.Create($"Small gate {i + 1}", transform, false, GateBoard.At(at.x, at.y)).transform;
                slabs[i].localRotation = GateBoard.Facing;
                calm[i] = new MeshBuilder().At(Vector3.zero, GateBoard.Facing).Of(Surface.Light).Disc(new Vector3(0f, 0f, -0.012f), 0.05f, 14).Create($"Calm {i + 1}", transform, false, GateBoard.At(at.x + 0.23f, at.y - 0.17f, -0.14f));
                var part = Interactable.Create<Interactable>($"Gate {i + 1}", transform, GateBoard.At(at.x, at.y + 0.02f, -0.1f), new Vector3(0.62f, 0.68f, 0.24f));
                part.transform.localRotation = GateBoard.Facing;
                part.Station = station;
                part.Used += () =>
                {
                    var gates = puzzle.GetList("gates");
                    var next = Sluice.Move(gates, gate);
                    if (next == null)
                    {
                        Sounds.Play(Sound.Knock, part.transform.position, 0.6f);
                        Hud.Caption(Sluice.IsStill(gates, gate) ? "No wedge is left to hold it." : "The water is still running against it.", 2.2f);
                        return;
                    }
                    Sounds.Play(next[gate] == 1 ? Sound.Thud : Sound.Slide, part.transform.position, 0.5f);
                    puzzle.Set("gates", next);
                };
                LockWith(puzzle, part);
            }
            for (var i = 0; i < hooks.Length; i++)
            {
                board.At(GateBoard.At(0.9f + i * 0.32f, 1.32f, 0.04f), GateBoard.Facing).Of(Surface.Dark).Ring(Vector3.zero, 0.025f, 0.05f, 0.08f, 10);
                var wedge = new MeshBuilder().At(Vector3.zero, GateBoard.Facing);
                Wedge(wedge, new Vector3(0f, -0.1f, -0.02f), 1.15f);
                hooks[i] = wedge.Create($"Wedge {i + 1}", transform, false, GateBoard.At(0.9f + i * 0.32f, 1.32f));
            }
            board.Create("Gate board", transform, true);
            AddReset(puzzle, station, GateBoard.At(-2.05f, -1.08f, 0f), GateBoard.Facing);
            void Show()
            {
                var gates = puzzle.GetList("gates");
                var free = Sluice.Wedges - gates.Sum();
                for (var i = 0; i < hooks.Length; i++) hooks[i].SetActive(i < free);
                for (var i = 0; i < gates.Length; i++) calm[i].SetActive(Sluice.IsStill(gates, i));
            }
            puzzle.Changed += _ => Show();
            puzzle.Restored += () =>
            {
                for (var i = 0; i < shutShown.Length; i++) shutShown[i] = puzzle.GetList("gates")[i];
                Show();
            };
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "gates", "Tap a gate to shut or open it. A small light says that it can move now.");
            };
        }

        // --- 3. The Bridges Last

        const float PostStep = 0.5f;
        static readonly Spot MapTable = new Spot(new Vector3(-7f, 1.34f, 10.35f), new Vector3(0.66f, 0.75f, 0f));
        readonly GameObject[] onePlank = new GameObject[Sluice.Spans.Length], twoPlanks = new GameObject[Sluice.Spans.Length], enough = new GameObject[Sluice.Posts.Length];

        static Vector2 PostPlace(int post) => new Vector2((Sluice.Posts[post].x - 3) * PostStep, (3 - Sluice.Posts[post].y) * PostStep);

        void BuildMap()
        {
            var puzzle = Puzzles[Sluice.Bridges];
            var station = AddStation("The Keeper's Map", MapTable, new Vector2(3.9f, 3.9f), 4.3f, "map", 50f);
            var table = new MeshBuilder().At(MapTable.Centre, MapTable.Facing).Of(Surface.Bark).Block(new Vector3(0f, 0f, 0.16f), new Vector3(3.8f, 3.7f, 0.2f), 0.05f).Of(Surface.Glaze).Block(new Vector3(0f, 0f, 0.05f), new Vector3(3.56f, 3.46f, 0.04f), 0.01f);
            foreach (var side in new[] { -1f, 1f }) table.At(MapTable.At(side * 1.6f, 0.7f, 0.3f)).Of(Surface.Bark).Block(new Vector3(0f, -1.1f, 0f), new Vector3(0.2f, 2.4f, 0.2f), 0.04f).At(MapTable.At(side * 1.6f, -1.3f, 0.3f)).Block(new Vector3(0f, -0.35f, 0f), new Vector3(0.2f, 0.8f, 0.2f), 0.04f);
            for (var i = 0; i < Sluice.Posts.Length; i++)
            {
                var at = PostPlace(i);
                table.At(MapTable.At(at.x, at.y, 0f), MapTable.Facing).Of(Surface.Pale).Ring(new Vector3(0f, 0f, -0.02f), 0f, 0.165f, 0.12f, 20);
                var count = Sluice.Posts[i].planks;
                for (var n = 0; n < count; n++)
                {
                    var rows = (count + 2) / 3;
                    var inRow = n / 3 == rows - 1 ? count - n / 3 * 3 : 3;
                    table.Of(Surface.Dark).Disc(new Vector3((n % 3 - (inRow - 1) * 0.5f) * 0.082f, ((rows - 1) * 0.5f - n / 3) * 0.086f, -0.085f), 0.03f, 10);
                }
                enough[i] = new MeshBuilder().At(Vector3.zero, MapTable.Facing).Of(Surface.Light).Ring(new Vector3(0f, 0f, -0.05f), 0.168f, 0.196f, 0.08f, 24).Create($"Enough {i + 1}", transform, false, MapTable.At(at.x, at.y));
            }
            for (var i = 0; i < Sluice.Spans.Length; i++)
            {
                var span = i;
                Vector2 from = PostPlace(Sluice.Spans[i].a), to = PostPlace(Sluice.Spans[i].b);
                var middle = (from + to) * 0.5f;
                var length = (to - from).magnitude;
                var along = (to - from) / length;
                var turned = MapTable.Facing * Quaternion.AngleAxis(Mathf.Abs(along.x) > 0.5f ? 90f : 0f, Vector3.forward);
                // Where a bridge could be: a row of small dots in the water.
                for (var d = 0.25f; d < length - 0.2f; d += 0.125f) table.At(MapTable.At(from.x + along.x * d, from.y + along.y * d, 0.02f), MapTable.Facing).Of(Surface.Pale).Disc(new Vector3(0f, 0f, 0f), 0.014f, 6);
                GameObject Planks(string label, params float[] aside)
                {
                    var shape = new MeshBuilder().At(Vector3.zero, turned).Of(Surface.Bark);
                    foreach (var x in aside) shape.Block(new Vector3(x, 0f, -0.01f), new Vector3(0.075f, length - 0.3f, 0.06f), 0.012f);
                    return shape.Create(label, transform, false, MapTable.At(middle.x, middle.y));
                }
                onePlank[i] = Planks($"One plank {i + 1}", 0f);
                twoPlanks[i] = Planks($"Two planks {i + 1}", -0.06f, 0.06f);
                // It can be touched everywhere but where another way crosses it.
                var stops = new List<float> { 0.08f, length - 0.08f };
                for (var other = 0; other < Sluice.Spans.Length; other++)
                    if (Sluice.Cross(i, other)) stops.Add(Vector2.Dot(new Vector2(PostPlace(Sluice.Spans[other].a).x, PostPlace(Sluice.Spans[other].a).y) - from, along) is var x && x > 0f && x < length ? x : Vector2.Dot(PostPlace(Sluice.Spans[other].b) - from, along));
                stops.Sort();
                for (var s = 0; s + 1 < stops.Count; s++)
                {
                    var centre = from + along * ((stops[s] + stops[s + 1]) * 0.5f);
                    var part = Interactable.Create<Interactable>(s == 0 ? $"Span {i + 1}" : $"Span {i + 1} part {s + 1}", transform, MapTable.At(centre.x, centre.y, -0.02f), new Vector3(0.36f, stops[s + 1] - stops[s] - 0.16f, 0.14f));
                    part.transform.localRotation = turned;
                    part.Station = station;
                    part.Used += () =>
                    {
                        var next = Sluice.Lay(puzzle.GetList("planks"), span);
                        Sounds.Play(next == null ? Sound.Knock : next[span] == 0 ? Sound.Tick : Sound.Settle, part.transform.position, 0.6f);
                        if (next == null) Hud.Caption("Other planks lie across.", 2f);
                        else puzzle.Set("planks", next);
                    };
                    LockWith(puzzle, part);
                }
            }
            table.Create("Map table", transform, true);
            AddReset(puzzle, station, MapTable.At(-1f, 0.5f, 0f), MapTable.Facing);
            void Show()
            {
                var planks = puzzle.GetList("planks");
                var ends = Sluice.Ends(planks);
                for (var i = 0; i < planks.Length; i++)
                {
                    onePlank[i].SetActive(planks[i] == 1);
                    twoPlanks[i].SetActive(planks[i] == 2);
                }
                for (var i = 0; i < ends.Length; i++) enough[i].SetActive(ends[i] == Sluice.Posts[i].planks);
            }
            puzzle.Changed += _ => Show();
            puzzle.Restored += Show;
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "map", "Tap between two posts to lay planks. A ring of light says that a post has enough.");
            };
        }

        // --- Optional: The Last Ember

        const float HollowStep = 0.45f;
        static readonly Spot EmberPlate = new Spot(new Vector3(7.6f, 1.12f, -17.8f), new Vector3(-0.64f, 0.77f, 0f));
        readonly Transform[] embers = new Transform[Sluice.Hollows.Length];
        GameObject emberRing;
        int chosen = -1;

        static Vector2 HollowPlace(int hollow) => new Vector2((Sluice.Hollows[hollow].column - 2.5f) * HollowStep - 0.18f, (2 - Sluice.Hollows[hollow].row) * HollowStep);

        void BuildEmbers()
        {
            var puzzle = Puzzles[Sluice.Embers];
            var station = AddStation("Ember Plate", EmberPlate, new Vector2(3.9f, 3f), 3.7f, "embers", 48f);
            var plate = new MeshBuilder().At(EmberPlate.Centre, EmberPlate.Facing).Of(Surface.Stone).Block(new Vector3(0f, 0f, 0.18f), new Vector3(3.8f, 2.7f, 0.28f), 0.08f);
            plate.Of(Surface.Dark);
            foreach (var side in new[] { -1f, 1f }) plate.Ring(new Vector3(1.52f, side * 0.95f, 0.04f), 0f, 0.23f, 0.03f, 20);
            plate.Of(Surface.Stone).At(new Vector3(8f, 0f, -17.8f)).Block(new Vector3(0f, 0.3f, 0f), new Vector3(1.1f, 1f, 2f), 0.1f);
            for (var i = 0; i < embers.Length; i++)
            {
                var hollow = i;
                var at = HollowPlace(i);
                plate.At(EmberPlate.At(at.x, at.y, 0.03f), EmberPlate.Facing).Of(Surface.Dark).Ring(Vector3.zero, 0f, 0.175f, 0.03f, 20).Of(Surface.Pale).Ring(Vector3.zero, 0.165f, 0.19f, 0.06f, 20);
                embers[i] = new MeshBuilder().At(Vector3.zero, EmberPlate.Facing * Quaternion.Euler(-90f, 0f, 0f)).Of(Surface.Light).Lathe(Vector3.zero, 9, new Vector2(0.115f, 0f), new Vector2(0.125f, 0.05f), new Vector2(0.08f, 0.13f), new Vector2(0f, 0.15f)).Create($"Ember {i + 1}", transform, false, EmberPlate.At(at.x, at.y)).transform;
                var part = Interactable.Create<Interactable>($"Hollow {i + 1}", transform, EmberPlate.At(at.x, at.y, -0.05f), new Vector3(HollowStep - 0.01f, HollowStep - 0.01f, 0.2f));
                part.transform.localRotation = EmberPlate.Facing;
                part.Station = station;
                part.Used += () => TouchHollow(hollow, part.transform.position);
                LockWith(puzzle, part);
            }
            plate.Create("Ember plate", transform, true);
            emberRing = new MeshBuilder().At(Vector3.zero, EmberPlate.Facing).Of(Surface.Dark).Ring(new Vector3(0f, 0f, -0.05f), 0.185f, 0.25f, 0.06f, 24).Of(Surface.Light).Ring(new Vector3(0f, 0f, -0.06f), 0.2f, 0.235f, 0.08f, 24).Create("Chosen ember", transform);
            // Half a ring takes back half a thing: one leap.
            var undoAt = EmberPlate.At(1.52f, -0.95f, 0f);
            new MeshBuilder().At(Vector3.zero, EmberPlate.Facing).Of(Surface.Gold).Ring(Vector3.zero, 0.09f, 0.16f, 0.06f, 14, 180f, 360f).Create("Undo mark", transform, false, undoAt);
            var undo = Interactable.Create<Interactable>("Take back a leap", transform, undoAt, Vector3.one * 0.55f);
            undo.Station = station;
            undo.Used += () =>
            {
                var jumps = puzzle.GetList("jumps");
                Choose(-1);
                Sounds.Play(jumps.Length == 0 ? Sound.Knock : Sound.Tick, undoAt, 0.6f);
                if (jumps.Length > 0) puzzle.Set("jumps", jumps.Take(jumps.Length - 1).ToArray());
            };
            LockWith(puzzle, undo);
            AddReset(puzzle, station, EmberPlate.At(1.52f, 0.95f, 0f), EmberPlate.Facing);
            void Show()
            {
                var glowing = Sluice.Glowing(puzzle.GetList("jumps"));
                for (var i = 0; i < glowing.Length; i++) embers[i].gameObject.SetActive(glowing[i]);
            }
            puzzle.Changed += _ => Show();
            puzzle.Restored += () =>
            {
                Choose(-1);
                Show();
            };
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "embers", "Tap an ember, then the empty hollow behind its neighbour. The half ring takes back one leap.");
                else Choose(-1);
            };
        }

        void Choose(int hollow)
        {
            chosen = hollow;
            emberRing.SetActive(hollow >= 0);
            if (hollow >= 0) emberRing.transform.localPosition = EmberPlate.At(HollowPlace(hollow).x, HollowPlace(hollow).y);
        }

        void TouchHollow(int hollow, Vector3 at)
        {
            var puzzle = Puzzles[Sluice.Embers];
            var jumps = puzzle.GetList("jumps");
            if (Sluice.Glowing(jumps)[hollow])
            {
                Choose(chosen == hollow ? -1 : hollow);
                Sounds.Play(Sound.Tick, at, 0.6f);
                return;
            }
            var next = chosen < 0 ? null : Sluice.Jump(jumps, chosen, hollow);
            Sounds.Play(next == null ? Sound.Knock : Sound.Lamp, at, 0.6f);
            if (next == null) return;
            Choose(-1);
            puzzle.Set("jumps", next);
        }

        // --- The far side

        void BuildFarSide()
        {
            var random = new System.Random(2610);
            float R(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            // Frost, thicker the further one goes.
            var frost = new MeshBuilder().Of(Surface.Pale);
            for (var i = 0; i < 70; i++)
            {
                var z = R(23.6f, 42f);
                var x = R(-15f, 15f);
                if (Mathf.Abs(x) < 1.3f || Height(x, z) < -0.5f) continue;
                var wide = R(0.4f, 1.1f) * Mathf.Lerp(0.6f, 1.6f, (z - 23f) / 16f);
                frost.At(new Vector3(x, Height(x, z), z), Quaternion.Euler(0f, R(0f, 360f), 0f)).Lathe(Vector3.zero, 9, new Vector2(wide, -0.08f), new Vector2(wide * 0.8f, 0.03f), new Vector2(0f, 0.06f));
            }
            frost.Create("Frost", transform);
            var rocks = new MeshBuilder();
            foreach (var (x, z, size) in new[] { (-4.4f, 25.4f, 1f), (5.6f, 24.8f, 1.3f), (-5.4f, 30.4f, 1.6f), (4.8f, 32.4f, 1.8f), (-3.4f, 34.6f, 1.2f), (8.4f, 29.4f, 1.1f) })
            {
                var turn = Quaternion.Euler(R(-8f, 8f), R(0f, 360f), R(-8f, 8f));
                rocks.At(new Vector3(x, size * 0.3f, z), turn).Of(Surface.Stone).Block(Vector3.zero, new Vector3(size * 1.2f, size, size * 0.9f), size * 0.18f).Of(Surface.Pale).Block(new Vector3(0f, size * 0.48f, 0f), new Vector3(size * 0.98f, size * 0.12f, size * 0.7f), size * 0.05f);
            }
            rocks.Create("Frosted rocks", transform, true);
            var cold = new GameObject("Cold light").AddComponent<Light>();
            cold.transform.SetParent(transform, false);
            cold.transform.localPosition = new Vector3(0f, 4.6f, 30f);
            cold.type = LightType.Point;
            cold.color = new Color(0.55f, 0.75f, 1f);
            cold.range = 15f;
            cold.intensity = 10f;
        }

        // --- Time passing

        protected override void Animate()
        {
            var gates = Puzzles[Sluice.Gates].GetList("gates");
            for (var i = 0; i < slabs.Length; i++)
            {
                shutShown[i] = Mathf.MoveTowards(shutShown[i], gates[i], Time.deltaTime * 4f);
                var open = Mathf.SmoothStep(0f, 1f, 1f - shutShown[i]);
                // Drawn up, a gate is a thin edge under its beam, and its wedge is gone with it.
                slabs[i].localPosition = GateBoard.At(GatePlaces[i].x, GatePlaces[i].y + open * 0.17f, -0.03f);
                slabs[i].localScale = new Vector3(1f, 1f - open * 0.8f, 1f - open * 0.6f);
            }
        }

        protected override IEnumerator Introduction()
        {
            yield return Player.Play(new PlayerRig.Shot { From = new Vector3(3.6f, 6.4f, -39f), To = new Vector3(1.4f, 2.6f, -33.4f), LookFrom = new Vector3(-4f, 0f, -14f), LookTo = new Vector3(0f, 1.8f, -12f), Seconds = 7f, Fov = 58f });
            Hud.Caption("The last village. Someone put everything away, and left a light on.", 5.5f);
        }

        protected override void ShowRestoredWorld()
        {
            if (Puzzles.IsSolved(Sluice.Hearths)) foreach (var window in windows) window.SetActive(false);
            if (Puzzles.IsSolved(Sluice.Gates))
            {
                canal.localPosition = new Vector3(canal.localPosition.x, LowWater, canal.localPosition.z);
                bigGate.localPosition = new Vector3(BigGateX, -0.75f, Sluice.CanalZ);
            }
            if (Puzzles.IsSolved(Sluice.Bridges)) foreach (var lamp in lamps) lamp.SetActive(false);
            LightPortal(Puzzles.IsSolved(Sluice.Bridges));
        }

        /// <summary>One light after another goes out.</summary>
        IEnumerator PutOut(List<GameObject> lights, float apart)
        {
            foreach (var light in lights)
            {
                yield return new WaitForSeconds(apart);
                light.SetActive(false);
                Sounds.Play(Sound.Lamp, light.transform.position, 0.5f);
            }
        }

        protected override IEnumerator Consequence(string id)
        {
            switch (id)
            {
                case Sluice.Hearths:
                    StartCoroutine(PutOut(windows, 0.4f));
                    yield return Player.Glance(new Vector3(2.6f, 5.4f, -12.6f), new Vector3(-5f, 0.6f, -25f), 4.8f, new Vector3(-1.6f, 0.4f, 0.6f), 60f);
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(-1.6f, 2f, -15f), new Vector3(0f, 1.9f, DamZ), 3.6f, new Vector3(0.8f, 0f, 1f), 54f);
                    break;
                case Sluice.Gates:
                    StartCoroutine(Slide(bigGate, Vector3.down * 2.95f, 3f));
                    StartCoroutine(Slide(canal, Vector3.up * (LowWater - HighWater), 6f));
                    yield return Player.Glance(new Vector3(-2.4f, 2.7f, -1.3f), new Vector3(BigGateX, 0.9f, Sluice.CanalZ), 3.8f, new Vector3(0.4f, 0.1f, 0f), 54f);
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(3.4f, 2.6f, -1.6f), new Vector3(0f, -0.4f, Sluice.CanalZ), 4.8f, new Vector3(-0.8f, 0.1f, 0.2f), 54f);
                    break;
                case Sluice.Bridges:
                    StartCoroutine(PutOut(lamps, 0.75f));
                    yield return Player.Glance(new Vector3(3.8f, 6.8f, 14.6f), new Vector3(0f, 0.4f, -8f), 5.2f, new Vector3(-1.6f, 0.4f, 0f), 60f);
                    OpenDoors(id);
                    LightPortal(true);
                    yield return Player.Glance(new Vector3(3.3f, 2.6f, 12.6f), new Vector3(0f, 0.2f, 21f), 6.6f, new Vector3(-1.4f, 0f, 0.6f), 58f);
                    break;
                case Sluice.Embers:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(4.6f, 1.9f, -18.8f), new Vector3(7.6f, 1.4f, -21.6f), 3.2f, new Vector3(0.3f, 0f, -0.2f));
                    break;
            }
        }
    }
}
