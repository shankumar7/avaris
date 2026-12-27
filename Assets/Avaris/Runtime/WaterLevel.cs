using System.Collections;
using System.Linq;
using Avaris.Core;
using UnityEngine;
using Water = Avaris.Core.StillWater;

namespace Avaris
{
    /// <summary>Level 2-3: a hall that stands in unmoving water. The water still shows it as it was.</summary>
    public sealed class WaterLevel : LevelScene
    {
        public override string Id => Water.LevelId;
        public override Track Music => Track.Water;

        const float Waterline = -0.35f;
        static readonly Rect Lake = new Rect(-12.6f, -0.2f, 25.2f, 31.4f), Pool = new Rect(-12.9f, -19.4f, 8.2f, 5.6f);

        static bool Inside(Rect water, float x, float z, float margin = 0f) =>
            x > water.xMin - margin && x < water.xMax + margin && z > water.yMin - margin && z < water.yMax + margin;

        static float Height(float x, float z) =>
            // Just under the surface at the rim. Further in there is no ground, only the reflection.
            Inside(Lake, x, z, 0.3f) || Inside(Pool, x, z, 0.3f) ? -0.62f : Mathf.Min(Forest.Height(x, z), Inside(Lake, x, z, 1.4f) || Inside(Pool, x, z, 1.4f) ? -0.1f : 99f);

        bool IsOpen(float x, float z)
        {
            float Near(float cx, float cz) => new Vector2(x - cx, z - cz).magnitude;
            return Mathf.Abs(x) < 3.6f && z > -36f && z < 0f || Inside(Lake, x, z, 2f) || Inside(Pool, x, z, 2.6f) || Mathf.Abs(z + 9.4f) < 2.2f && Mathf.Abs(x) < 16f || Mathf.Abs(x) < 13f && z > -9.4f && z < 0f
                || Near(11f, -17.4f) < 3.4f || Graph.All.Any(p => Near(p.Position.X, p.Position.Z) < 3.4f);
        }

        protected override void Build()
        {
            Desert.Ground(transform, Surface.Moss, Height, Lake, Pool);
            Forest.Light(transform, new Vector3(0.66f, -0.42f, 0.5f), new Color(1f, 0.80f, 0.58f), 1.65f);
            Forest.Build(transform, 2303, IsOpen, Height, Waterline);
            foreach (var water in new[] { Lake, Pool }) Forest.StillWater(transform, new Vector3(water.center.x, Waterline, water.center.y), new Vector2(water.width + 0.6f, water.height + 0.6f));
            Player.WaterLine = Waterline - 0.05f;
            BuildRuins();
            BuildColumns();
            BuildHalves();
            BuildKnots();
            BuildField();
            BuildMap();
            BuildNiche(Water.Lanterns, "leaning_over", new Vector3(-9.8f, 0f, -5.6f), new Vector3(0.86f, 0f, 0.5f), "west_quay");
            BuildPortal(new Vector3(0f, 2.15f, 25.6f));
            new MeshBuilder().Of(Surface.Pale).Ring(Vector3.zero, 1.6f, 2.05f, 0.5f, 40).Of(Surface.Gold).Ring(new Vector3(0f, 0f, -0.24f), 1.6f, 1.68f, 0.06f, 40).Reflect("Portal in the water", transform, Waterline, new Vector3(0f, 2.15f, 25.6f));

            AddTablet("water_order", new Vector3(3f, 1.25f, -17.2f), new Vector3(-0.5f, 0f, -0.87f), "path", new[] { "lamp", "water" }, 0, true);
            AddTablet("half_rule", new Vector3(-4.2f, 1.25f, -20.6f), new Vector3(-0.72f, 0f, -0.7f), "pool", new[] { "twin" }, 0, true);
            AddTablet("knot_rule", new Vector3(8.2f, 1.25f, -8f), new Vector3(-0.62f, 0f, 0.78f), "knots", new[] { "spiral" }, 0, true);
            AddTablet("double_rule", new Vector3(-3f, 1.25f, -0.62f), new Vector3(0.6f, 0f, -0.8f), "shore", new[] { "eye", "twin", "eye" }, 0, true);
            AddTablet("lamps_rule", new Vector3(8.2f, 1.25f, -1.6f), new Vector3(-0.92f, 0f, -0.4f), "lamps", new[] { "lamp" }, 4, true);
            AddTablet("double_note", new Vector3(-8.8f, 1.25f, -1.5f), new Vector3(0.86f, 0f, -0.5f), "west_quay", new[] { "dusk" }, 0, true);

            new MeshBuilder().At(new Vector3(11.4f, 0.1f, -17f), Quaternion.Euler(4f, -24f, 4f)).Of(Surface.Stone).Block(Vector3.zero, new Vector3(1.6f, 0.8f, 1.2f), 0.16f).Of(Surface.Moss).Block(new Vector3(0.24f, 0.4f, 0.2f), new Vector3(0.9f, 0.14f, 0.6f), 0.06f)
                .Create("Flat rock", transform, true);
            AddArtifact("skipping_stone", new Vector3(11.1f, 0.54f, -17.2f), new MeshBuilder().Of(Surface.Pale).Lathe(Vector3.zero, 14, new Vector2(0f, 0f), new Vector2(0.12f, 0.005f), new Vector2(0.17f, 0.04f), new Vector2(0.12f, 0.075f), new Vector2(0f, 0.08f)), "glade");
        }

        void BuildRuins()
        {
            var random = new System.Random(2304);
            var paving = new MeshBuilder();
            Vector3 P(float x, float z) => new Vector3(x, 0f, z);
            Forest.Path(paving, random, P(0f, -31f), P(0f, -4.4f));
            Forest.Path(paving, random, P(-1.4f, -21.5f), P(-9.4f, -21.5f), 1.9f);
            Forest.Path(paving, random, P(1.6f, -5.6f), P(5.6f, -5.6f), 1.9f);
            paving.Create("Paving", transform, true);

            // The rims reach as far below the water as above it, so they are their own reflection.
            var rims = new MeshBuilder().Of(Surface.Pale);
            const float Deep = 0.74f, Middle = Waterline;
            void Rim(float x0, float z0, float x1, float z1, float wide)
            {
                var along = new Vector3(x1 - x0, 0f, z1 - z0);
                var count = Mathf.Max(1, Mathf.RoundToInt(along.magnitude / 2.1f));
                for (var i = 0; i < count; i++)
                    rims.At(new Vector3(x0, Middle, z0) + along * ((i + 0.5f) / count), Quaternion.LookRotation(along)).Of(random.NextDouble() < 0.16 ? Surface.Moss : Surface.Pale)
                        .Block(Vector3.zero, new Vector3(wide, Deep, along.magnitude / count - 0.03f), 0.06f);
            }
            void Around(Rect water, float wide, bool south)
            {
                var o = wide * 0.5f - 0.1f;
                Rim(water.xMin - o, water.yMin - o * 2f, water.xMin - o, water.yMax + o * 2f, wide);
                Rim(water.xMax + o, water.yMin - o * 2f, water.xMax + o, water.yMax + o * 2f, wide);
                Rim(water.xMin, water.yMax + o, water.xMax, water.yMax + o, wide);
                if (south) Rim(water.xMin, water.yMin - o, water.xMax, water.yMin - o, wide);
            }
            Around(Lake, 1.5f, false);
            Around(Pool, 1.1f, true);
            // The quay is wide enough to stand on.
            Rim(-13.8f, -1.9f, 13.8f, -1.9f, 3.6f);
            rims.At(new Vector3(0f, Middle, 24.2f)).Of(Surface.Pale).Block(Vector3.zero, new Vector3(6.4f, Deep, 7.6f), 0.08f);
            foreach (var side in new[] { -1f, 1f }) rims.At(new Vector3(side * 2.4f, 0.4f, 26.8f)).Of(Surface.Stone).Block(Vector3.zero, new Vector3(0.9f, 0.9f, 0.9f), 0.12f);
            rims.Create("Rims", transform, true);

            var walls = new MeshBuilder();
            foreach (var side in new[] { -1f, 1f })
            {
                walls.At(Vector3.zero).Of(Surface.Stone).Masonry(new Vector3(side * 9.2f, -0.2f, -9.4f), new Vector3(12.4f, 2.6f, 0.9f), 0.65f, 1.5f, random)
                    .Of(Surface.Pale).Block(new Vector3(side * 9.2f, 2.5f, -9.4f), new Vector3(12.6f, 0.22f, 1.1f), 0.05f)
                    .Of(Surface.Moss).Block(new Vector3(side * 11f, 2.63f, -9.4f), new Vector3(5f, 0.14f, 1f), 0.06f);
                foreach (var x in new[] { 1.9f, 3.1f }) Column(walls, new Vector3(side * x, -0.2f, -9.4f), 3.9f, 0.38f);
            }
            walls.At(Vector3.zero).Of(Surface.Pale).Block(new Vector3(0f, 4f, -9.4f), new Vector3(7.6f, 0.62f, 1.1f), 0.07f).Of(Surface.Glaze).Block(new Vector3(0f, 4f, -9.98f), new Vector3(6.4f, 0.16f, 0.08f), 0.02f)
                .Of(Surface.Stone).Block(new Vector3(0f, 4.46f, -9.4f), new Vector3(8f, 0.24f, 1.4f), 0.06f);
            walls.Create("Walls", transform, true);
            walls.Reflect("Walls in the water", transform, Waterline);

            var gate = new MeshBuilder().Of(Surface.Gold);
            for (var i = 0; i < 9; i++) gate.Lathe(new Vector3((i - 4) * 0.37f, -1.7f, 0f), 6, new Vector2(0.05f, 0f), new Vector2(0.05f, 3.3f), new Vector2(0f, 3.48f));
            foreach (var y in new[] { -1.45f, 0f, 1.35f }) gate.Of(y == 0f ? Surface.Dark : Surface.Gold).Block(new Vector3(0f, y, 0f), new Vector3(3.2f, 0.14f, 0.14f), 0.03f);
            gate.Of(Surface.Gold).Ring(Vector3.zero, 0.42f, 0.52f, 0.12f, 28).Of(Surface.Dark).Glyph("twin", new Vector3(0f, 0f, -0.05f), 0.3f, 0f, 0.2f);
            AddDoor(Water.Halves, gate.Create("Grille", transform, true, new Vector3(0f, 1.72f, -9.4f)).transform, Vector3.up * 3.5f, 5f, Water.BehindGate);
        }

        static void Column(MeshBuilder into, Vector3 foot, float tall, float thick, bool whole = true)
        {
            into.At(foot).Of(Surface.Pale).Lathe(Vector3.zero, 12, new Vector2(thick * 1.45f, 0f), new Vector2(thick * 1.45f, 0.22f), new Vector2(thick, 0.34f), new Vector2(thick * 0.86f, tall - (whole ? 0.4f : 0f)), new Vector2(whole ? thick * 0.86f : 0f, tall - (whole ? 0.4f : 0.16f)));
            if (whole) into.Of(Surface.Stone).Lathe(Vector3.zero, 12, new Vector2(thick * 0.86f, tall - 0.4f), new Vector2(thick * 1.4f, tall - 0.12f), new Vector2(thick * 1.4f, tall), new Vector2(0f, tall));
        }

        // --- Two rows of columns. Above the water a ruin, in it the hall.

        const float ColumnHeight = 4.6f;
        static readonly float[][] Standing = { new[] { 4.6f, 1.3f, 4.6f, 4.6f, 0.5f, 4.6f, 4.6f }, new[] { 4.6f, 4.6f, 0.9f, 4.6f, 2.6f, 0.4f, 4.6f } };
        static Vector3 ColumnPlace(int side, int column) => new Vector3((side * 2 - 1) * Water.ColumnRow, Waterline, Water.FirstColumn + column * Water.ColumnStep);

        void BuildColumns()
        {
            var ruin = new MeshBuilder();
            var hall = new MeshBuilder();
            for (var side = 0; side < 2; side++)
                for (var i = 0; i < Water.Columns; i++)
                {
                    var tall = Standing[side][i];
                    Column(ruin, ColumnPlace(side, i), tall, 0.44f, tall >= ColumnHeight);
                    Column(hall, ColumnPlace(side, i), ColumnHeight, 0.44f);
                    if (i == Water.Columns - 1) continue;
                    var between = ColumnPlace(side, i) + new Vector3(0f, ColumnHeight + 0.28f, Water.ColumnStep * 0.5f);
                    if (tall >= ColumnHeight && Standing[side][i + 1] >= ColumnHeight) Lintel(ruin, between);
                    Lintel(hall, between);
                }
            // What fell still lies where it fell.
            foreach (var (x, z, turn) in new[] { (-8.4f, 6.9f, 24f), (8.2f, 11f, -31f), (8.6f, 19.2f, 12f) })
                ruin.At(new Vector3(x, Waterline + 0.05f, z), Quaternion.Euler(86f, turn, 0f)).Of(Surface.Pale).Lathe(new Vector3(0f, -1f, 0f), 12, new Vector2(0f, 0f), new Vector2(0.42f, 0f), new Vector2(0.39f, 2f), new Vector2(0f, 2.1f));
            ruin.Create("Columns", transform, true);
            hall.Reflect("The hall in the water", transform, Waterline);

            var puzzle = Puzzles[Water.Lanterns];
            var flames = new GameObject[Water.Lamps.Length];
            for (var i = 0; i < flames.Length; i++)
            {
                var index = i;
                var (side, after) = Water.Lamps[i];
                var at = ColumnPlace(side < 0 ? 0 : 1, after - 1) + new Vector3(0f, 2.9f, Water.ColumnStep * 0.5f);
                new MeshBuilder().Of(Surface.Dark).Block(new Vector3(0f, 0.95f, 0f), new Vector3(0.05f, 1.3f, 0.05f), 0.01f).Of(Surface.Gold).Lathe(Vector3.zero, 8, new Vector2(0f, -0.42f), new Vector2(0.24f, -0.36f), new Vector2(0.3f, -0.3f), new Vector2(0.06f, -0.29f))
                    .Lathe(Vector3.zero, 8, new Vector2(0.3f, 0.22f), new Vector2(0.3f, 0.28f), new Vector2(0.08f, 0.44f), new Vector2(0f, 0.45f)).Of(Surface.Glaze).Lathe(Vector3.zero, 8, new Vector2(0.21f, -0.3f), new Vector2(0.21f, 0.24f))
                    .Reflect("Lamp in the water", transform, Waterline, at);
                flames[i] = new MeshBuilder().Of(Surface.Light).Lathe(Vector3.zero, 8, new Vector2(0.23f, -0.28f), new Vector2(0.25f, 0f), new Vector2(0.23f, 0.22f)).Reflect("Flame in the water", transform, Waterline, at);
                var touch = Interactable.Create<Interactable>($"Lamp {i + 1}", transform, new Vector3(at.x, 2f * Waterline - at.y, at.z), new Vector3(1.1f, 1.3f, 1.1f));
                touch.Reach = 60f;
                touch.Used += () =>
                {
                    var lamps = puzzle.GetList("lamps");
                    if (lamps[index] == 1) return;
                    lamps[index] = 1;
                    Sounds.Play(Sound.Lamp, Player.transform.position + (touch.transform.position - Player.transform.position).normalized * 3f);
                    puzzle.Set("lamps", lamps);
                    Hud.Caption(lamps.Sum() == 1 ? "It takes the flame. Above the water there is nothing there." : $"{lamps.Sum()} of {lamps.Length} lamps", 3.5f);
                };
                LockWith(puzzle, touch);
            }
            void Show()
            {
                for (var i = 0; i < flames.Length; i++) flames[i].SetActive(puzzle.GetList("lamps")[i] == 1);
            }
            puzzle.Changed += _ => Show();
            puzzle.Restored += Show;
        }

        static void Lintel(MeshBuilder into, Vector3 at) =>
            into.At(at).Of(Surface.Pale).Block(Vector3.zero, new Vector3(1.05f, 0.56f, Water.ColumnStep - 0.03f), 0.06f).Of(Surface.Stone).Block(new Vector3(0f, 0.36f, 0f), new Vector3(1.3f, 0.18f, Water.ColumnStep - 0.03f), 0.04f);

        // --- 1. Half Figures

        const float Plate = 0.3f, StoneGap = 1.86f, StonesZ = -15.2f;
        static readonly Vector3 PoolMiddle = new Vector3(-8.8f, Waterline, StonesZ);
        readonly Transform[][] plates = new Transform[4][], platesBelow = new Transform[4][];
        readonly Vector2[][] plateAt = new Vector2[4][];
        readonly float[] stoneTurn = new float[4], stoneSunk = new float[4];
        readonly Transform[] sinkWheels = new Transform[4], sinkWheelsBelow = new Transform[4];

        static Vector3 StonePlace(int stone) => PoolMiddle + new Vector3((stone - 1.5f) * StoneGap, 0f, 0f);

        void BuildHalves()
        {
            var puzzle = Puzzles[Water.Halves];
            var station = AddStation("Half Figures", PoolMiddle + new Vector3(0f, 0.9f, 0f), new Vector3(StoneGap * 4f, 2.4f, 1f), new Vector3(PoolMiddle.x, 1.05f, StonesZ - 5.7f), new Vector3(PoolMiddle.x, 0.5f, StonesZ), "pool", 52f);
            var frame = new MeshBuilder();
            const float High = Plate * Water.StoneSize;
            for (var i = 0; i < 4; i++)
            {
                // Board and posts reach as far down as up, so that the water need not show them separately.
                frame.At(StonePlace(i)).Of(Surface.Dark).Block(new Vector3(0f, 0f, 0.13f), new Vector3(High + 0.06f, High * 2f + 0.06f, 0.1f), 0.01f).Of(Surface.Stone);
                foreach (var side in new[] { -1f, 1f }) frame.Block(new Vector3(side * (High * 0.5f + 0.1f), 0f, 0.08f), new Vector3(0.14f, High * 2f + 0.62f, 0.3f), 0.03f);
                foreach (var side in new[] { -1f, 1f }) frame.Block(new Vector3(0f, side * (High + 0.24f), 0.08f), new Vector3(High + 0.36f, 0.3f, 0.34f), 0.05f);
            }
            frame.Create("Stone frames", transform, false);

            var wall = new MeshBuilder();
            var random = new System.Random(2305);
            wall.At(new Vector3(PoolMiddle.x, -0.2f, -13f)).Of(Surface.Stone).Masonry(Vector3.zero, new Vector3(8.6f, 3.3f, 0.7f), 0.66f, 1.5f, random).Of(Surface.Pale).Block(new Vector3(0f, 3.4f, 0f), new Vector3(8.8f, 0.24f, 0.9f), 0.05f)
                .Of(Surface.Moss).Block(new Vector3(2.4f, 3.55f, 0f), new Vector3(2.8f, 0.12f, 0.8f), 0.05f)
                .Of(Surface.Dark).Block(new Vector3(0f, 2.45f, -0.36f), new Vector3(5.6f, 1.16f, 0.1f), 0.02f);
            const float Small = 0.15f;
            for (var figure = 0; figure < Water.Figures.Length; figure++)
            {
                var rows = Water.Figures[figure].rows;
                for (var row = 0; row < rows.Length; row++)
                    for (var column = 0; column < Water.StoneSize; column++)
                        if (rows[row][column] == '#')
                            foreach (var side in new[] { -1f, 1f })
                                wall.Of(Surface.Pale).Block(new Vector3((figure - 1.5f) * 1.36f + (column - 2) * Small, 2.45f + side * (rows.Length - row - 0.5f) * Small, -0.43f), new Vector3(Small - 0.014f, Small - 0.014f, 0.07f), 0f);
            }
            wall.Create("Wall of figures", transform, true);
            wall.Reflect("Wall in the water", transform, Waterline);

            var size = new Vector3(Plate - 0.03f, Plate - 0.03f, 0.14f);
            GameObject plate = null, below = null;
            Transform Copy(ref GameObject original, bool under)
            {
                var one = new MeshBuilder().Of(Surface.Pale).Block(Vector3.zero, size, 0.03f);
                if (original == null) return (original = under ? one.Reflect("Plate in the water", transform, 0f) : one.Create("Plate", transform)).transform;
                var copy = new GameObject(original.name);
                copy.transform.SetParent(transform, false);
                copy.AddComponent<MeshFilter>().sharedMesh = original.GetComponent<MeshFilter>().sharedMesh;
                copy.AddComponent<MeshRenderer>().sharedMaterials = original.GetComponent<MeshRenderer>().sharedMaterials;
                return copy.transform;
            }
            for (var i = 0; i < 4; i++)
            {
                var stone = i;
                plateAt[i] = Enumerable.Range(0, Water.StoneSize * Water.StoneSize).Where(n => Water.HasPlate(stone, 0, n / Water.StoneSize, n % Water.StoneSize))
                    .Select(n => new Vector2(n % Water.StoneSize - 2, 2 - n / Water.StoneSize) * Plate).ToArray();
                plates[i] = plateAt[i].Select(_ => Copy(ref plate, false)).ToArray();
                platesBelow[i] = plateAt[i].Select(_ => Copy(ref below, true)).ToArray();

                var turn = Interactable.Create<Interactable>($"Stone {i + 1}", transform, StonePlace(i) + new Vector3(0f, High * 0.5f, 0f), new Vector3(High + 0.1f, High, 0.5f));
                turn.Station = station;
                turn.Used += () => Change(stone * 2, 4, Sound.Slide);
                LockWith(puzzle, turn);
                var wheelAt = StonePlace(i) + new Vector3(0f, High + 0.24f, -0.16f);
                var wheel = new MeshBuilder().Of(Surface.Gold).Ring(Vector3.zero, 0.15f, 0.21f, 0.08f, 20).Of(Surface.Bark);
                for (var spoke = 0; spoke < 3; spoke++) wheel.At(Vector3.zero, Quaternion.AngleAxis(60f * spoke, Vector3.forward)).Block(Vector3.zero, new Vector3(0.04f, 0.32f, 0.04f), 0.01f);
                sinkWheels[i] = wheel.Create("Sinking wheel", transform, false, wheelAt).transform;
                sinkWheelsBelow[i] = wheel.Reflect("Wheel in the water", transform, Waterline, wheelAt).transform;
                var sink = Interactable.Create<Interactable>($"Sink {i + 1}", transform, wheelAt, new Vector3(0.7f, 0.44f, 0.4f));
                sink.Station = station;
                sink.Used += () => Change(stone * 2 + 1, Water.Depths, Sound.Pour);
                LockWith(puzzle, sink);
            }
            void Change(int at, int of, Sound sound)
            {
                var state = puzzle.GetList("stones");
                state[at] = (state[at] + 1) % of;
                Sounds.Play(sound, StonePlace(at / 2), 0.5f);
                puzzle.Set("stones", state);
            }
            AddReset(puzzle, station, PoolMiddle + new Vector3(StoneGap * 2f + 0.16f, 0.5f, 0f), Quaternion.identity);
            puzzle.Restored += () =>
            {
                var state = puzzle.GetList("stones");
                for (var i = 0; i < 4; i++) (stoneTurn[i], stoneSunk[i]) = (state[i * 2], state[i * 2 + 1]);
                ShowPlates();
            };
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "halves", "Tap a stone to turn it. Tap the wheel above it to sink it further.");
            };
        }

        void ShowPlates()
        {
            for (var i = 0; i < 4; i++)
            {
                var spin = Quaternion.AngleAxis(-90f * stoneTurn[i], Vector3.forward);
                var middle = StonePlace(i) + Vector3.up * (Water.StoneSize * 0.5f - stoneSunk[i]) * Plate;
                for (var n = 0; n < plates[i].Length; n++)
                {
                    var at = middle + spin * plateAt[i][n];
                    // Under the surface the stone itself cannot be seen, only what stands out and its reflection.
                    var visible = at.y > Waterline + 0.02f;
                    plates[i][n].gameObject.SetActive(visible);
                    platesBelow[i][n].gameObject.SetActive(visible);
                    plates[i][n].localPosition = at;
                    plates[i][n].localRotation = spin;
                    platesBelow[i][n].localPosition = new Vector3(at.x, 2f * Waterline - at.y, at.z);
                    platesBelow[i][n].localRotation = Quaternion.AngleAxis(90f * stoneTurn[i], Vector3.forward);
                }
                sinkWheels[i].localRotation = Quaternion.AngleAxis(-90f * stoneSunk[i], Vector3.forward);
                sinkWheelsBelow[i].localRotation = Quaternion.AngleAxis(90f * stoneSunk[i], Vector3.forward);
            }
        }

        // --- 2. Five Knots

        const float PlaceStep = 0.58f;
        static readonly Spot Table = new Spot(new Vector3(9.2f, 1.3f, -5.4f), new Vector3(-0.8f, 0.6f, 0f));
        readonly Transform[] pieces = new Transform[Water.Side * Water.Side];
        readonly Transform[] knobs = new Transform[5];
        readonly float[] knobTurn = new float[5];
        static Vector3 OnTable(int place) => new Vector3((place % Water.Side - 1.5f) * PlaceStep, (1.5f - place / Water.Side) * PlaceStep, -0.07f);

        void BuildKnots()
        {
            var puzzle = Puzzles[Water.Knots];
            var station = AddStation("Five Knots", Table, new Vector2(3f, 2.9f), 3.5f, "knots", 48f);
            const float Half = PlaceStep * Water.Side * 0.5f + 0.14f;
            var table = new MeshBuilder().At(Table.Centre, Table.Facing).Of(Surface.Stone).Block(new Vector3(0f, 0f, 0.22f), new Vector3(3.1f, 3f, 0.36f), 0.06f)
                .Of(Surface.Pale).Block(new Vector3(0f, Half * 0.5f, 0.02f), new Vector3(Half * 2f, Half, 0.06f), 0.01f).Of(Surface.Glaze).Block(new Vector3(0f, -Half * 0.5f, 0.02f), new Vector3(Half * 2f, Half, 0.06f), 0.01f)
                .Of(Surface.Gold).Block(new Vector3(0f, 0f, -0.012f), new Vector3(Half * 2f, 0.03f, 0.03f), 0.005f);
            for (var place = 0; place < pieces.Length; place++) table.Of(Surface.Dark).Disc(OnTable(place) + new Vector3(0f, 0f, 0.055f), 0.05f, 10);
            for (var k = 0; k < knobs.Length; k++) table.Of(Surface.Dark).Ring(KnotMiddle(k) + new Vector3(0f, 0f, 0.02f), PlaceStep * 0.70f - 0.02f, PlaceStep * 0.70f + 0.02f, 0.05f, 32);
            table.At(new Vector3(Table.Centre.x + 0.5f, 0.2f, Table.Centre.z)).Of(Surface.Stone).Block(Vector3.zero, new Vector3(1f, 1.5f, 2.2f), 0.08f);
            table.Create("Table of knots", transform, true);

            for (var k = 0; k < knobs.Length; k++)
            {
                var knot = k;
                var shape = new MeshBuilder().Of(Surface.Gold).Ring(Vector3.zero, 0.07f, 0.15f, 0.08f, 20, 20f, 300f);
                // The head of an arrow, with the clock.
                shape.At(MeshBuilder.Clock(304f) * 0.11f, Quaternion.AngleAxis(-304f, Vector3.forward)).Triangle(new Vector3(0f, 0.09f, -0.05f), new Vector3(0f, -0.09f, -0.05f), new Vector3(0.12f, 0f, -0.05f), Vector3.back);
                knobs[k] = shape.Create("Knot", transform, false, Table.Centre + Table.Facing * KnotMiddle(k)).transform;
                knobs[k].localRotation = Table.Facing;
                var part = Interactable.Create<Interactable>($"Knot {k + 1}", transform, Table.Centre + Table.Facing * (KnotMiddle(k) + Vector3.back * 0.06f), new Vector3(0.52f, 0.52f, 0.24f));
                part.transform.localRotation = Table.Facing;
                part.Station = station;
                part.Used += () =>
                {
                    var round = Water.Carries(knot);
                    var last = pieces[round[3]];
                    for (var i = 3; i > 0; i--) pieces[round[i]] = pieces[round[i - 1]];
                    pieces[round[0]] = last;
                    knobTurn[knot] += 1f;
                    Sounds.Play(Sound.Tick, part.transform.position);
                    puzzle.Set("places", Water.Turn(puzzle.GetList("places"), knot));
                };
                LockWith(puzzle, part);
            }
            var stones = new System.Collections.Generic.List<(int kind, Transform shape)>();
            foreach (var kind in Water.KnotsStart.Where(k => k > 0))
            {
                var shape = new MeshBuilder();
                if (kind == 1) shape.Of(Surface.Gold).Ring(Vector3.zero, 0.09f, 0.18f, 0.12f, 24);
                else shape.Of(Surface.Dark).Block(Vector3.zero, new Vector3(0.27f, 0.27f, 0.16f), 0.03f);
                stones.Add((kind, shape.Create(kind == 1 ? "Ring stone" : "Cube stone", transform).transform));
                stones[stones.Count - 1].shape.localRotation = Table.Facing;
            }
            AddReset(puzzle, station, Table.At(1.38f, 1.28f, 0f), Table.Facing);
            puzzle.Restored += () =>
            {
                var places = puzzle.GetList("places");
                System.Array.Clear(pieces, 0, pieces.Length);
                var free = stones.ToList();
                for (var place = 0; place < places.Length; place++)
                {
                    if (places[place] == 0) continue;
                    var next = free.First(s => s.kind == places[place]);
                    free.Remove(next);
                    pieces[place] = next.shape;
                    next.shape.localPosition = Table.Centre + Table.Facing * OnTable(place);
                }
            };
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "knots", "Tap a knot to carry the four places around it one step on.");
            };
        }

        static Vector3 KnotMiddle(int knot) => (OnTable(Water.KnotAt[knot]) + OnTable(Water.KnotAt[knot] + Water.Side + 1)) * 0.5f;

        // --- 3. The Other Walker

        Transform twin, markYou, markTwin;
        Vector3 twinGoal;
        int standing = Water.Entry;

        void BuildField()
        {
            var stones = new MeshBuilder();
            void Stone(Vector3 at, bool special)
            {
                stones.At(at + Vector3.down * 0.72f).Of(special ? Surface.Gold : Surface.Pale).Lathe(Vector3.zero, 14, new Vector2(0.86f, 0f), new Vector2(0.86f, 0.66f), new Vector2(0.8f, 0.72f));
                stones.Of(special ? Surface.Pale : Surface.Stone).Lathe(Vector3.zero, 14, new Vector2(0.8f, 0.72f), new Vector2(0f, 0.72f));
            }
            for (var cell = 0; cell < Water.FieldWide * Water.FieldLong; cell++)
            {
                if (Water.HasNear(cell)) Stone(Water.NearPlace(cell).ToUnity(), cell == Water.Meeting);
                if (Water.HasFar(cell)) Stone(Water.FarPlace(cell).ToUnity(), cell == Water.Meeting);
            }
            // One step from the quay to the first stone, and the line that both sides share.
            stones.At(new Vector3(0f, Waterline, 0.36f)).Of(Surface.Pale).Block(Vector3.zero, new Vector3(1.5f, 0.7f, 1.1f), 0.05f);
            for (var i = -6; i <= 6; i++)
                if (i != 0) stones.At(new Vector3(i * 0.82f, Waterline, Water.Line)).Of(Surface.Gold).Lathe(new Vector3(0f, -0.08f, 0f), 8, new Vector2(0.09f, 0f), new Vector2(0.09f, 0.14f), new Vector2(0f, 0.18f));
            AddDoor(Water.Knots, stones.Create("Stepping stones", transform, true, new Vector3(0f, -1.5f, 0f)).transform, Vector3.up * 1.5f, 6f, Water.OnTheWater);

            // It has no face, and it carries no shadow.
            var figure = new MeshBuilder().Of(Surface.Glow).Lathe(Vector3.zero, 10, new Vector2(0.3f, 0.02f), new Vector2(0.26f, 0.5f), new Vector2(0.18f, 1f), new Vector2(0.25f, 1.3f), new Vector2(0.09f, 1.44f), new Vector2(0.08f, 1.5f))
                .Lathe(Vector3.zero, 10, new Vector2(0.05f, 1.48f), new Vector2(0.14f, 1.58f), new Vector2(0.14f, 1.7f), new Vector2(0f, 1.82f));
            twin = figure.Create("The other walker", transform).transform;
            twin.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var way = new MeshBuilder();
            for (var i = 0; i < 6; i++) way.At(new Vector3(0f, 0f, i * 1.46f)).Of(i % 2 == 0 ? Surface.Pale : Surface.Stone).Block(Vector3.zero, new Vector3(1.7f, 0.7f, 1.43f), 0.04f);
            AddDoor(Water.Double, way.Create("Way across", transform, true, new Vector3(0f, -2.2f, Water.Line - 0.2f + 1.43f * 0.5f)).transform, Vector3.up * (Waterline + 2.2f + 0.02f), 5f, Water.Across);

            var puzzle = Puzzles[Water.Double];
            puzzle.Restored += () =>
            {
                standing = puzzle.Get("you");
                twin.localPosition = twinGoal = Water.FarPlace(puzzle.Get("twin")).ToUnity();
                ShowMap();
            };
            puzzle.Changed += _ =>
            {
                twinGoal = Water.FarPlace(puzzle.Get("twin")).ToUnity();
                ShowMap();
            };
            puzzle.AvailabilityChanged += () => twin.gameObject.SetActive(puzzle.AcceptsInput);
        }

        // North is up: the traveller's stones below the line, the other's above it.
        const float MapStep = 0.21f;
        static readonly Spot MapStone = new Spot(new Vector3(5.9f, 1.62f, 10.4f), new Vector3(-0.42f, 0.12f, -0.9f));
        static Vector3 OnMap(int cell, bool far, float raise) => new Vector3((cell % Water.FieldWide - 2) * MapStep, (far ? 1f : -1f) * (0.13f + (Water.FieldLong - 1 - cell / Water.FieldWide) * MapStep), raise);

        void BuildMap()
        {
            var puzzle = Puzzles[Water.Double];
            var station = AddStation("Map stone", MapStone, new Vector2(1.7f, 2.6f), 2.9f, "shore", 52f);
            station.FromAfar = true;
            var map = new MeshBuilder().At(MapStone.Centre, MapStone.Facing).Of(Surface.Stone).Block(new Vector3(0f, 0f, 0.14f), new Vector3(1.6f, 2.5f, 0.26f), 0.06f).Of(Surface.Dark).Block(new Vector3(0f, 0f, 0.006f), new Vector3(1.24f, 2.16f, 0.02f), 0.005f)
                .Of(Surface.Gold).Block(new Vector3(0f, 0f, -0.01f), new Vector3(1.24f, 0.016f, 0.02f), 0.003f);
            for (var cell = 0; cell < Water.FieldWide * Water.FieldLong; cell++)
            {
                if (Water.HasNear(cell)) map.Of(cell == Water.Meeting ? Surface.Gold : Surface.Pale).Disc(OnMap(cell, false, -0.012f), 0.084f, 14);
                if (Water.HasFar(cell)) map.Of(cell == Water.Meeting ? Surface.Gold : Surface.Pale).Disc(OnMap(cell, true, -0.012f), 0.084f, 14);
            }
            map.At(new Vector3(MapStone.Centre.x + 0.06f, Waterline, MapStone.Centre.z + 0.14f), Quaternion.Euler(0f, 25f, 0f)).Of(Surface.Stone).Block(Vector3.zero, new Vector3(1.1f, 1.7f, 0.5f), 0.06f);
            map.Create("Map stone", transform, true);
            map.Reflect("Map in the water", transform, Waterline);
            // A ring for the traveller, a star for the other one.
            markYou = new MeshBuilder().Of(Surface.Light).Ring(Vector3.zero, 0.035f, 0.066f, 0.03f, 18).Create("Traveller on the map", transform).transform;
            var star = new MeshBuilder().Of(Surface.Glow);
            for (var i = 0; i < 3; i++) star.At(Vector3.zero, Quaternion.AngleAxis(60f * i, Vector3.forward)).Block(Vector3.zero, new Vector3(0.03f, 0.13f, 0.03f), 0.005f);
            markTwin = star.Create("Other one on the map", transform).transform;
            markYou.localRotation = markTwin.localRotation = MapStone.Facing;
            AddReset(puzzle, station, MapStone.At(0.7f, 1.12f, -0.02f), MapStone.Facing);
            // Beginning again means standing on the first stone again.
            Find($"Reset {puzzle.Id}").Used += () =>
            {
                if (Player.transform.position.z > 0.6f) Player.Teleport(Water.NearPlace(Water.Entry).ToUnity(), 0f);
                standing = Water.Entry;
            };
            Player.FocusChanged += () =>
            {
                if (Player.Station == station && puzzle.AcceptsInput) Hud.Lesson(Save, "double", "The ring is you. The star is the other one. Bring both to the gold stones at the line.");
            };

            Interactable Find(string part) => GetComponentsInChildren<Interactable>(true).First(i => i.gameObject.name == part);
        }

        void ShowMap()
        {
            if (!markYou) return;
            var puzzle = Puzzles[Water.Double];
            markYou.localPosition = MapStone.Centre + MapStone.Facing * OnMap(puzzle.Get("you"), false, -0.03f);
            markTwin.localPosition = MapStone.Centre + MapStone.Facing * OnMap(puzzle.Get("twin"), true, -0.03f);
        }

        void FollowSteps()
        {
            var puzzle = Puzzles[Water.Double];
            if (!puzzle.AcceptsInput) return;
            var here = -1;
            for (var cell = 0; cell < Water.FieldWide * Water.FieldLong && here < 0; cell++)
                if (Water.HasNear(cell) && (Water.NearPlace(cell).ToUnity() - Player.transform.position).Flat().magnitude < 0.62f) here = cell;
            if (here < 0 || here == standing) return;
            var answer = Water.Answer(puzzle.Get("twin"), standing, here);
            if (answer == puzzle.Get("twin") && Water.AreBeside(standing, here)) Sounds.Play(Sound.Knock, twin.position, 0.4f);
            standing = here;
            puzzle.Set("twin", answer);
            puzzle.Set("you", here);
        }

        // --- What happens

        protected override void Animate()
        {
            var state = Puzzles[Water.Halves].GetList("stones");
            var moved = false;
            for (var i = 0; i < 4; i++)
            {
                moved |= Follow(ref stoneTurn[i], state[i * 2], 4f);
                moved |= Follow(ref stoneSunk[i], state[i * 2 + 1]);
            }
            if (moved) ShowPlates();
            for (var place = 0; place < pieces.Length; place++)
                if (pieces[place]) pieces[place].localPosition = Vector3.Lerp(pieces[place].localPosition, Table.Centre + Table.Facing * OnTable(place), 1f - Mathf.Exp(-11f * Time.deltaTime));
            for (var i = 0; i < knobs.Length; i++)
            {
                if (knobTurn[i] <= 0f) continue;
                var step = Mathf.Min(knobTurn[i], Time.deltaTime * 4f);
                knobTurn[i] -= step;
                knobs[i].localRotation = Table.Facing * Quaternion.AngleAxis(90f * knobTurn[i], Vector3.forward);
            }
            FollowSteps();
            twin.localPosition = Vector3.MoveTowards(twin.localPosition, twinGoal, Time.deltaTime * 4.4f);
        }

        /// <summary>Lets a shown value run on to its place, round the circle if it has one. True while it moves.</summary>
        static bool Follow(ref float shown, int goal, float circle = 0f)
        {
            var left = circle > 0f ? Mathf.Repeat(goal - shown, circle) : goal - shown;
            if (Mathf.Abs(left) < 0.0005f || circle > 0f && left > circle - 0.0005f) return false;
            shown = Mathf.Abs(left) < 0.01f ? goal : shown + left * (1f - Mathf.Exp(-10f * Time.deltaTime));
            return true;
        }

        protected override IEnumerator Introduction()
        {
            yield return Player.Play(new PlayerRig.Shot { From = new Vector3(-6f, 7f, -37f), To = new Vector3(-1f, 2.6f, -31.6f), LookFrom = new Vector3(2f, 3f, 6f), LookTo = new Vector3(0f, 1.8f, -9.4f), Seconds = 6.5f, Fov = 56f });
            Hud.Caption("No wind here, and no birds. Only water, and everything in it twice.", 5.5f);
        }

        protected override void ShowRestoredWorld()
        {
            twin.gameObject.SetActive(Puzzles[Water.Double].AcceptsInput);
            LightPortal(Puzzles.IsSolved(Water.Double));
        }

        protected override IEnumerator Consequence(string id)
        {
            switch (id)
            {
                case Water.Halves:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(-1.2f, 2.2f, -17f), new Vector3(0f, 1.8f, -9.4f), 5f, new Vector3(0.8f, 0f, 1.6f), 56f);
                    break;
                case Water.Knots:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(2.8f, 4.2f, -5.2f), new Vector3(0f, -0.4f, 7f), 6.6f, new Vector3(-1.8f, 0.8f, 0f), 60f);
                    break;
                case Water.Double:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(1.5f, 2.1f, 5.6f), new Vector3(0f, 1.1f, 11f), 3.4f, new Vector3(-0.5f, 0f, 0.7f), 54f);
                    twin.gameObject.SetActive(false);
                    LightPortal(true);
                    yield return Player.Glance(new Vector3(0f, 2.2f, 14.6f), new Vector3(0f, 2f, 25.6f), 3.6f, new Vector3(0f, -0.1f, 1.6f), 54f);
                    break;
                case Water.Lanterns:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(-6.2f, 1.8f, -3.2f), new Vector3(-9.8f, 1.4f, -5.6f), 3.4f, new Vector3(-0.3f, 0f, -0.2f));
                    break;
            }
        }
    }
}
