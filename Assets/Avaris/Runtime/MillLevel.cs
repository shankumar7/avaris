using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Avaris.Core;
using UnityEngine;
using Mill = Avaris.Core.QuietMill;

namespace Avaris
{
    /// <summary>Level 2-4: a mill that was stopped by hand, swept twice and left ready to run.</summary>
    public sealed class MillLevel : LevelScene
    {
        public override string Id => Mill.LevelId;
        public override Track Music => Track.Mill;

        const float RaceX = -8.5f, HighWater = -0.45f, LowWater = -1.5f, AxleY = 1.75f, AxleZ = -3f;
        Transform race, waterWheel, runner;
        float wheelSpeed, wheelAngle;

        static float Height(float x, float z)
        {
            // The race begins below the weirs and runs north, out of sight.
            var outside = new Vector2(Mathf.Max(Mathf.Abs(x - RaceX) - 1.05f, 0f), Mathf.Max(-14.8f - z, 0f)).magnitude;
            return Mathf.Lerp(-1.9f, Forest.Height(x, z), Mathf.SmoothStep(0f, 1f, outside / 0.9f));
        }

        bool IsOpen(float x, float z)
        {
            float Near(float cx, float cz) => new Vector2(x - cx, z - cz).magnitude;
            return Mathf.Abs(x) < 3.6f && z > -36f && z < -8f || Mathf.Abs(x) < 9.2f && z > -11.6f && z < 6f || Mathf.Abs(x) < 7.6f && z >= 6f && z < 31f || Mathf.Abs(x - RaceX) < 3f && z > -20f && z < 60f || x > -15.5f && x < -6f && z > -15f && z < 4f || x > -8f && x < 0f && z > -33f && z < -17f
                || Mathf.Abs(z - 21.6f) < 2f && Mathf.Abs(x) < 11f || Near(-9.6f, -18.4f) < 5f || Near(9.8f, -15.6f) < 3.6f || Graph.All.Any(p => Near(p.Position.X, p.Position.Z) < 3.2f);
        }

        protected override void Build()
        {
            Desert.Ground(transform, Surface.Moss, Height);
            Forest.Light(transform, new Vector3(-0.52f, -0.70f, 0.46f), Forest.Mill);
            Forest.Build(transform, 2404, IsOpen, Height);
            race = Forest.Water(transform, new Vector3(RaceX, HighWater, 21f), new Vector2(3.7f, 73f), Height);
            Player.WaterLine = HighWater - 0.12f; // Also while the race is dry: nobody climbs down into it.
            BuildMill();
            BuildWaterWheel();
            BuildWeirs();
            BuildWheels();
            BuildCount();
            BuildYard();
            BuildNiche(Mill.Count, "last_loaf", new Vector3(5f, 0f, -7.4f), new Vector3(-0.7f, 0f, 0.71f), "count");
            BuildPortal(new Vector3(0f, 2.15f, 27.2f));

            AddTablet("mill_door", new Vector3(3.2f, 1.25f, -11.6f), new Vector3(-0.72f, 0f, -0.69f), "gate", new[] { "seed", "dusk" }, 0, true);
            AddTablet("weir_rule", new Vector3(-5.4f, 1.25f, -22f), new Vector3(0.1f, 0f, 0.99f), "weirs", new[] { "water" }, 0, true);
            AddTablet("wheel_rule", new Vector3(-4.1f, 1.7f, -8.32f), Vector3.forward, "wheels", new[] { "twin" }, 7);
            AddTablet("count_rule", new Vector3(5.92f, 1.7f, -0.9f), Vector3.left, "shelf", new[] { "zenith" }, 3);
            AddTablet("drum_rule", new Vector3(2.8f, 1.25f, 6f), new Vector3(-0.56f, 0f, 0.83f), "drum", new[] { "spiral" }, 5, true);
            AddTablet("drum_note", new Vector3(-6f, 1.25f, 11f), new Vector3(0.36f, 0f, -0.93f), "yard_west", new[] { "eye" }, 0, true);

            // A bench in the sun, for things that have to dry.
            var bench = new MeshBuilder().At(new Vector3(10f, 0f, -15.6f), Quaternion.Euler(0f, 62f, 0f)).Of(Surface.Bark).Block(new Vector3(0f, 0.46f, 0f), new Vector3(1.9f, 0.1f, 0.56f), 0.03f);
            foreach (var side in new[] { -1f, 1f }) bench.Block(new Vector3(side * 0.7f, 0.2f, 0f), new Vector3(0.14f, 0.5f, 0.46f), 0.03f);
            bench.Create("Bench", transform, true);
            var apron = new MeshBuilder();
            for (var i = 0; i < 4; i++) apron.At(new Vector3(0f, 0.03f + i * 0.045f, 0f), Quaternion.Euler(0f, i * 1.5f, 0f)).Of(i == 2 ? Surface.Glaze : Surface.Pale).Block(Vector3.zero, new Vector3(0.42f - i * 0.012f, 0.04f, 0.3f), 0.015f);
            AddArtifact("folded_apron", new Vector3(10f, 0.51f, -15.6f), apron, "glade");
        }

        // --- The building

        void BuildMill()
        {
            var random = new System.Random(2405);
            var paving = new MeshBuilder();
            Vector3 P(float x, float z) => new Vector3(x, 0f, z);
            Forest.Path(paving, random, P(0f, -31f), P(0f, -9.6f));
            Forest.Path(paving, random, P(-1.4f, -20.4f), P(-5.4f, -18.7f), 1.9f);
            Forest.Path(paving, random, P(-1.4f, 7.9f), P(4.9f, 7.9f), 1.8f);
            Forest.Path(paving, random, P(-3f, 4.8f), P(-1.9f, 7.4f), 1.8f);
            foreach (var side in new[] { -1f, 1f }) Forest.Path(paving, random, P(side * 4.9f, 8.6f), P(side * 4.9f, 19.4f), 1.7f);
            Forest.Path(paving, random, P(-4.4f, 19.5f), P(4.4f, 19.5f), 1.7f);
            Forest.Path(paving, random, P(0f, 20.6f), P(0f, 28f));
            // The floor of the mill, laid close.
            for (var x = 0; x < 7; x++)
                for (var z = 0; z < 7; z++)
                    paving.At(new Vector3((x - 3) * 1.84f, -0.06f, -2.2f + (z - 3) * 1.86f)).Of((x * 3 + z * 5) % 7 == 0 ? Surface.Stone : Surface.Pale).Block(Vector3.zero, new Vector3(1.81f, 0.14f, 1.83f), 0.02f);
            paving.Create("Paving", transform, true);

            var walls = new MeshBuilder();
            const float High = 4.2f;
            void Wall(Vector3 bottom, float length, bool alongZ, float height = High) =>
                walls.At(bottom, Quaternion.Euler(0f, alongZ ? 90f : 0f, 0f)).Of(Surface.Stone).Masonry(Vector3.zero, new Vector3(length, height, 0.7f), 0.7f, 1.6f, random);
            foreach (var side in new[] { -1f, 1f })
            {
                Wall(new Vector3(side * 4.2f, -0.2f, -8.8f), 5.6f, false);
                Wall(new Vector3(side * 6.6f, -0.2f, -2.2f), 12.6f, true);
                walls.At(new Vector3(side * 6.6f, High - 0.1f, -2.2f)).Of(Surface.Pale).Block(Vector3.zero, new Vector3(0.94f, 0.2f, 13.6f), 0.04f);
            }
            Wall(new Vector3(-5.6f, -0.2f, 4.4f), 2.6f, false);
            Wall(new Vector3(2.6f, -0.2f, 4.4f), 8.6f, false);
            walls.At(new Vector3(0f, 3.36f, -8.8f)).Of(Surface.Pale).Block(Vector3.zero, new Vector3(3.6f, 0.7f, 0.94f), 0.06f).Of(Surface.Glaze).Block(new Vector3(0f, 0f, -0.49f), new Vector3(2.8f, 0.14f, 0.06f), 0.02f);
            walls.At(new Vector3(-3f, 3.3f, 4.4f)).Of(Surface.Pale).Block(Vector3.zero, new Vector3(3f, 0.6f, 0.9f), 0.06f);
            walls.Create("Mill walls", transform, true);

            // Of the roof only the timber is left, and the slates over the far end.
            var roof = new MeshBuilder().Of(Surface.Bark);
            for (var i = 0; i < 6; i++)
            {
                var z = -8f + i * 2.36f;
                roof.At(new Vector3(0f, High + 0.08f, z)).Block(Vector3.zero, new Vector3(13.4f, 0.26f, 0.24f), 0.04f);
                foreach (var side in new[] { -1f, 1f })
                    roof.At(new Vector3(side * 3.35f, High + 1.36f, z), Quaternion.Euler(0f, 0f, side * -20f)).Block(Vector3.zero, new Vector3(7.2f, 0.2f, 0.2f), 0.03f);
            }
            roof.At(new Vector3(0f, High + 2.56f, -2.1f)).Block(Vector3.zero, new Vector3(0.26f, 0.3f, 12.6f), 0.04f);
            foreach (var side in new[] { -1f, 1f })
                for (var row = 0; row < 5; row++)
                {
                    if (side > 0f && row > 2) continue;
                    roof.At(new Vector3(side * (0.85f + row * 1.32f), High + 2.44f - row * 0.48f, 2.6f), Quaternion.Euler(0f, 0f, side * -20f)).Of(row % 2 == 0 ? Surface.Dark : Surface.Stone).Block(Vector3.zero, new Vector3(1.5f, 0.09f, 3.6f), 0.02f);
                }
            roof.Create("Roof timber", transform, false);

            var door = new MeshBuilder();
            for (var i = 0; i < 5; i++) door.Of(i % 2 == 0 ? Surface.Bark : Surface.Dark).Block(new Vector3((i - 2) * 0.58f, 0f, 0f), new Vector3(0.57f, 3.1f, 0.2f), 0.02f);
            foreach (var y in new[] { -1f, 1f }) door.Of(Surface.Gold).Block(new Vector3(0f, y, -0.12f), new Vector3(2.8f, 0.12f, 0.06f), 0.02f);
            // The gold sign stands on a dark plate, not half on light planks. A dark back closes the joints.
            door.Of(Surface.Dark).Block(new Vector3(0f, 0.1f, -0.11f), new Vector3(1.15f, 1.25f, 0.05f), 0.02f).Block(new Vector3(0f, 0f, 0.04f), new Vector3(2.8f, 3.06f, 0.06f), 0f);
            door.Of(Surface.Gold).Glyph("seed", new Vector3(0f, 0.1f, -0.145f), 0.5f);
            AddDoor(Mill.Weirs, door.Create("Mill door", transform, true, new Vector3(0f, 1.48f, -8.8f)).transform, Vector3.up * 3.2f, 5f, Mill.InTheMill);
            var back = new MeshBuilder();
            for (var i = 0; i < 4; i++) back.Of(i % 2 == 0 ? Surface.Bark : Surface.Dark).Block(new Vector3((i - 1.5f) * 0.66f, 0f, 0f), new Vector3(0.65f, 3.1f, 0.18f), 0.02f);
            back.Of(Surface.Gold).Block(new Vector3(0f, 0f, -0.11f), new Vector3(2.4f, 0.12f, 0.06f), 0.02f);
            AddDoor(Mill.Wheels, back.Create("Back door", transform, true, new Vector3(-3f, 1.48f, 4.4f)).transform, Vector3.right * 2.7f, 4f, Mill.InTheYard);

            // The stones that everything here was for.
            var stones = new MeshBuilder().At(new Vector3(0f, 0f, 0.5f)).Of(Surface.Bark).Lathe(Vector3.zero, 8, new Vector2(1.36f, 0f), new Vector2(1.36f, 0.46f), new Vector2(1.2f, 0.5f), new Vector2(0f, 0.5f))
                .Of(Surface.Stone).Lathe(Vector3.zero, 24, new Vector2(1.1f, 0.5f), new Vector2(1.1f, 0.78f), new Vector2(0f, 0.78f)).Of(Surface.Bark);
            foreach (var side in new[] { -1f, 1f }) stones.Block(new Vector3(side * 1.5f, 1.2f, 0f), new Vector3(0.18f, 2.4f, 0.18f), 0.03f);
            stones.Block(new Vector3(0f, 2.36f, 0f), new Vector3(3.2f, 0.18f, 0.22f), 0.03f).Lathe(new Vector3(0f, 1.62f, 0f), 4, new Vector2(0.16f, 0f), new Vector2(0.62f, 0.7f), new Vector2(0.56f, 0.7f), new Vector2(0.1f, 0.06f));
            stones.Create("Lower millstone", transform, true);
            var upper = new MeshBuilder().Of(Surface.Pale).Lathe(Vector3.zero, 24, new Vector2(0.2f, 0f), new Vector2(1.06f, 0f), new Vector2(1.06f, 0.3f), new Vector2(0.96f, 0.36f), new Vector2(0.24f, 0.36f), new Vector2(0.2f, 0f)).Of(Surface.Dark);
            for (var i = 0; i < 6; i++) upper.At(Vector3.zero, Quaternion.Euler(0f, i * 60f, 0f)).Block(new Vector3(0.6f, 0.36f, 0.1f), new Vector3(0.66f, 0.02f, 0.05f), 0.004f);
            upper.At(Vector3.zero).Of(Surface.Bark).Lathe(Vector3.zero, 8, new Vector2(0.09f, 0f), new Vector2(0.09f, 0.95f));
            runner = upper.Create("Running stone", transform, false, new Vector3(0f, 0.8f, 0.5f)).transform;

            // Everything clean, everything where it belongs.
            var shelf = new MeshBuilder().Of(Surface.Bark);
            foreach (var y in new[] { 0.7f, 1.5f }) shelf.At(new Vector3(5.86f, y, 2.4f)).Block(Vector3.zero, new Vector3(0.7f, 0.08f, 2.4f), 0.02f);
            foreach (var z in new[] { 1.26f, 3.54f }) shelf.At(new Vector3(5.86f, 0.9f, z)).Block(Vector3.zero, new Vector3(0.66f, 1.9f, 0.08f), 0.02f);
            for (var i = 0; i < 4; i++)
                shelf.At(new Vector3(5.82f, 1.54f, 1.66f + i * 0.5f)).Of(i % 2 == 0 ? Surface.Pale : Surface.Glaze).Lathe(Vector3.zero, 12, new Vector2(0f, 0f), new Vector2(0.13f, 0f), new Vector2(0.19f, 0.16f), new Vector2(0.17f, 0.17f), new Vector2(0.1f, 0.03f), new Vector2(0f, 0.03f));
            for (var i = 0; i < 3; i++) shelf.At(new Vector3(5.8f, 0.76f + i * 0.16f, 1.86f)).Of(Surface.Pale).Block(new Vector3(0f, 0.06f, 0f), new Vector3(0.44f, 0.15f, 0.62f), 0.06f);
            for (var i = 0; i < 3; i++) shelf.At(new Vector3(5.8f, 0.76f, 2.6f + i * 0.3f)).Of(Surface.Bark).Lathe(Vector3.zero, 10, new Vector2(0f, 0f), new Vector2(0.12f, 0f), new Vector2(0.12f, 0.34f), new Vector2(0f, 0.34f));
            shelf.Create("Shelf", transform, true);

            // The wall behind the yard. Its gate waits for the cart.
            var yard = new MeshBuilder();
            foreach (var side in new[] { -1f, 1f })
                yard.At(new Vector3(side * 5.5f, -0.2f, 21.6f)).Of(Surface.Stone).Masonry(Vector3.zero, new Vector3(8.2f, 3f, 0.9f), 0.75f, 1.6f, random).Of(Surface.Pale).Block(new Vector3(0f, 3.1f, 0f), new Vector3(8.4f, 0.2f, 1.1f), 0.05f)
                    .Of(Surface.Moss).Block(new Vector3(side * 1.6f, 3.22f, 0f), new Vector3(3.4f, 0.12f, 1f), 0.05f).Of(Surface.Pale).Block(new Vector3(side * -3.7f, 1.7f, 0f), new Vector3(0.9f, 3.8f, 1.2f), 0.08f);
            yard.At(new Vector3(0f, 3.7f, 21.6f)).Of(Surface.Pale).Block(Vector3.zero, new Vector3(4.8f, 0.5f, 1.2f), 0.07f);
            yard.Create("Yard wall", transform, true);
            var last = new MeshBuilder().Of(Surface.Pale).Block(Vector3.zero, new Vector3(2.9f, 3.6f, 0.4f), 0.05f).Of(Surface.Dark).Glyph("spiral", new Vector3(0f, 0.3f, -0.21f), 0.66f).Of(Surface.Gold).Block(new Vector3(0f, -0.9f, -0.21f), new Vector3(1.9f, 0.06f, 0.05f), 0.01f);
            AddDoor(Mill.Drum, last.Create("Last gate", transform, true, new Vector3(0f, 1.66f, 21.6f)).transform, Vector3.down * 3.7f, 5f);
        }

        void BuildWaterWheel()
        {
            var wheel = new MeshBuilder();
            const int Paddles = 12;
            var side = Quaternion.Euler(0f, 90f, 0f); // Rings stand in the plane of the race.
            foreach (var x in new[] { -0.62f, 0.62f })
            {
                wheel.At(new Vector3(x, 0f, 0f), side).Of(Surface.Bark).Ring(Vector3.zero, 2.0f, 2.24f, 0.14f, 24);
                for (var i = 0; i < 6; i++) wheel.At(new Vector3(x, 0f, 0f), Quaternion.Euler(i * 30f, 0f, 0f)).Block(Vector3.zero, new Vector3(0.1f, 4.1f, 0.14f), 0.02f);
            }
            for (var i = 0; i < Paddles; i++) wheel.At(Vector3.zero, Quaternion.Euler(i * 360f / Paddles, 0f, 0f)).Of(i % 3 == 0 ? Surface.Moss : Surface.Pale).Block(new Vector3(0f, 2.16f, 0f), new Vector3(1.3f, 0.52f, 0.07f), 0.02f);
            wheel.At(Vector3.zero, Quaternion.Euler(0f, 0f, 90f)).Of(Surface.Dark).Lathe(new Vector3(0f, -1.6f, 0f), 10, new Vector2(0.17f, -0.5f), new Vector2(0.17f, 2.6f), new Vector2(0f, 2.6f));
            waterWheel = wheel.Create("Water wheel", transform, false, new Vector3(RaceX, AxleY, AxleZ)).transform;
            // Two trestles carry it, and boards keep the race from the wall.
            var stand = new MeshBuilder().Of(Surface.Bark);
            foreach (var z in new[] { -1f, 1f }) stand.At(new Vector3(RaceX - 1.25f, 0.2f, AxleZ + z * 0.7f), Quaternion.Euler(z * -22f, 0f, 0f)).Block(Vector3.zero, new Vector3(0.2f, 3.8f, 0.2f), 0.03f);
            stand.Create("Trestle", transform, true);
        }

        // --- 1. Shares of the Stream

        const float WeirStep = 0.95f, WeirDrop = 0.66f, Measure = 0.066f;
        static readonly Spot Board = new Spot(new Vector3(-10f, 1.75f, -18.4f), new Vector3(0.72f, 0.69f, 0f));
        readonly Transform[] leftGates = new Transform[Mill.WeirCount], rightGates = new Transform[Mill.WeirCount], streams = new Transform[Mill.WeirCount * 2], levels = new Transform[Mill.WeirRows + 1];
        readonly MeshFilter[] pips = new MeshFilter[Mill.WeirCount];
        readonly GameObject[] full = new GameObject[Mill.WeirRows + 1];
        readonly float[] shown = new float[Mill.WeirRows + 1];
        Mesh[] pipMeshes;

        /// <summary>The place of a weir on the board. The row after the last one is the troughs.</summary>
        static Vector3 WeirPlace(int row, int place) => new Vector3((place - row * 0.5f) * WeirStep, 1.42f - row * WeirDrop, 0f);
        static (int row, int place) WeirAt(int weir)
        {
            var row = 0;
            while (Mill.Weir(row + 1, 0) <= weir) row++;
            return (row, weir - Mill.Weir(row, 0));
        }

        void BuildWeirs()
        {
            var puzzle = Puzzles[Mill.Weirs];
            var station = AddStation("Weirs", Board, new Vector2(5f, 4.4f), 5f, "weirs", 50f);
            var board = new MeshBuilder().At(Board.Centre, Board.Facing).Of(Surface.Stone).Block(new Vector3(0f, 0f, 0.26f), new Vector3(5.2f, 4.5f, 0.4f), 0.06f).Of(Surface.Dark).Block(new Vector3(0f, 0f, 0.05f), new Vector3(4.8f, 4.1f, 0.04f), 0.01f)
                .Of(Surface.Glaze).Block(new Vector3(0f, 1.84f, 0f), new Vector3(0.34f, 0.5f, 0.06f), 0.01f);
            for (var trough = 0; trough < Mill.Owed.Length; trough++)
            {
                var at = WeirPlace(Mill.WeirRows, trough);
                var bottom = at.y - 0.72f;
                board.Of(Surface.Pale);
                foreach (var side in new[] { -1f, 1f }) board.Block(at + new Vector3(side * 0.25f, -0.38f, -0.03f), new Vector3(0.06f, 0.76f, 0.16f), 0.01f);
                board.Block(at + new Vector3(0f, -0.75f, -0.03f), new Vector3(0.56f, 0.06f, 0.16f), 0.01f);
                // One line for each measure on the left post, and the gold mark where the share ends.
                for (var i = 1; i <= 10; i++) board.Of(Surface.Pale).Block(new Vector3(at.x - 0.17f, bottom + i * Measure, 0.02f), new Vector3(0.09f, 0.012f, 0.02f), 0.002f);
                board.Of(Surface.Gold).Block(new Vector3(at.x + 0.3f, bottom + Mill.Owed[trough] * Measure, -0.06f), new Vector3(0.16f, 0.034f, 0.12f), 0.008f).Block(new Vector3(at.x, bottom + Mill.Owed[trough] * Measure, 0.02f), new Vector3(0.42f, 0.014f, 0.025f), 0.002f);
                // The share again as a number of notches, to be counted at leisure.
                for (var i = 0; i < Mill.Owed[trough]; i++) board.Of(Surface.Gold).Block(new Vector3(at.x + (i - (Mill.Owed[trough] - 1) * 0.5f) * 0.09f, bottom - 0.13f, 0.02f), new Vector3(0.03f, 0.1f, 0.03f), 0.005f);
                levels[trough] = new MeshBuilder().Of(Surface.Glaze).Block(new Vector3(0f, 0.5f, 0f), new Vector3(0.42f, 1f, 0.05f), 0.001f).Create("Trough water", transform, false, Board.At(at.x, bottom, 0.02f)).transform;
                levels[trough].localRotation = Board.Facing;
                full[trough] = new MeshBuilder().At(Vector3.zero, Board.Facing).Of(Surface.Light).Block(Vector3.zero, new Vector3(0.44f, 0.05f, 0.06f), 0.01f).Create("Full trough", transform, false, Board.At(at.x, at.y + 0.04f, -0.09f));
            }
            // The channels, so that every way shows where it leads before any water runs in it.
            for (var i = 0; i < streams.Length; i++)
            {
                var (row, place) = WeirAt(i / 2);
                Vector3 from = WeirPlace(row, place), way = WeirPlace(row + 1, place + i % 2) - from;
                board.At(Board.Centre + Board.Facing * (from + way * 0.5f + Vector3.forward * 0.026f), Board.Facing * Quaternion.AngleAxis(Mathf.Atan2(-way.x, way.y) * Mathf.Rad2Deg, Vector3.forward)).Of(Surface.Stone).Block(Vector3.zero, new Vector3(0.3f, way.magnitude, 0.02f), 0f);
            }
            board.At(new Vector3(Board.Centre.x - 0.9f, 0.4f, Board.Centre.z)).Of(Surface.Stone).Block(Vector3.zero, new Vector3(1.3f, 1.7f, 4.8f), 0.08f);
            board.At(new Vector3(-9.1f, -0.5f, -15.4f)).Block(Vector3.zero, new Vector3(2.6f, 1.2f, 0.8f), 0.08f);
            board.Create("Weir board", transform, true);

            pipMeshes = Enumerable.Range(1, Mill.Stream).Select(PipMesh).ToArray();
            for (var i = 0; i < Mill.WeirCount; i++)
            {
                var weir = i;
                var (row, place) = WeirAt(i);
                var at = WeirPlace(row, place);
                for (var side = 0; side < 2; side++)
                {
                    var to = WeirPlace(row + 1, place + side);
                    var way = to - at;
                    var stream = new MeshBuilder().Of(Surface.Glaze).Block(Vector3.zero, new Vector3(1f, way.magnitude + 0.04f, 0.04f), 0.001f).Create("Stream", transform, false, Board.At((at.x + to.x) * 0.5f, (at.y + to.y) * 0.5f, 0.015f)).transform;
                    stream.localRotation = Board.Facing * Quaternion.AngleAxis(Mathf.Atan2(-way.x, way.y) * Mathf.Rad2Deg, Vector3.forward);
                    streams[i * 2 + side] = stream;
                    var gate = new MeshBuilder().Of(Surface.Pale).Block(Vector3.zero, new Vector3(0.36f, 0.08f, 0.16f), 0.015f).Create("Weir gate", transform).transform;
                    gate.localRotation = stream.localRotation;
                    (side == 0 ? leftGates : rightGates)[i] = gate;
                }
                new MeshBuilder().At(Vector3.zero, Board.Facing).Of(Surface.Pale).Ring(Vector3.zero, 0f, 0.21f, 0.12f, 20).Of(Surface.Dark).Disc(new Vector3(0f, 0f, -0.065f), 0.17f, 20).Create("Weir", transform, false, Board.At(at.x, at.y, -0.01f));
                var marks = new GameObject("Measures");
                marks.transform.SetParent(transform, false);
                marks.transform.localPosition = Board.At(at.x, at.y, -0.085f);
                marks.transform.localRotation = Board.Facing;
                pips[i] = marks.AddComponent<MeshFilter>();
                marks.AddComponent<MeshRenderer>().sharedMaterial = Palette.Get(Surface.Light);
                var part = Interactable.Create<Interactable>($"Weir {i + 1}", transform, Board.At(at.x, at.y, -0.05f), new Vector3(0.62f, 0.56f, 0.3f));
                part.transform.localRotation = Board.Facing;
                part.Station = station;
                part.Used += () =>
                {
                    var weirs = puzzle.GetList("weirs");
                    weirs[weir] = (weirs[weir] + 1) % 3;
                    Sounds.Play(Sound.Settle, part.transform.position, 0.6f);
                    Sounds.Play(Sound.Pour, part.transform.position, 0.35f);
                    puzzle.Set("weirs", weirs);
                };
                LockWith(puzzle, part);
            }
            AddReset(puzzle, station, Board.At(2.1f, 1.8f, 0f), Board.Facing);
            puzzle.Changed += _ => ShowWeirs(false);
            puzzle.Restored += () => ShowWeirs(true);
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "weirs", "Tap a weir: left, half each way, right. The lights on it count its water.");
            };
        }

        /// <summary>Up to sixteen small lights in rows of four, to be counted at a glance.</summary>
        static Mesh PipMesh(int count)
        {
            var lights = new MeshBuilder().Of(Surface.Light);
            var rows = (count + 3) / 4;
            for (var i = 0; i < count; i++)
            {
                var inRow = i / 4 == rows - 1 ? count - i / 4 * 4 : 4;
                lights.Disc(new Vector3((i % 4 - (inRow - 1) * 0.5f) * 0.062f, ((rows - 1) * 0.5f - i / 4) * 0.062f, 0f), 0.022f, 6);
            }
            var holder = lights.Create("Measures " + count, null);
            var mesh = holder.GetComponent<MeshFilter>().sharedMesh;
            Destroy(holder);
            return mesh;
        }

        void ShowWeirs(bool atOnce)
        {
            var weirs = Puzzles[Mill.Weirs].GetList("weirs");
            var flow = Mill.Flow(weirs);
            for (var i = 0; i < Mill.WeirCount; i++)
            {
                pips[i].gameObject.SetActive(flow[i] > 0);
                if (flow[i] > 0) pips[i].sharedMesh = pipMeshes[flow[i] - 1];
                var (row, place) = WeirAt(i);
                var left = weirs[i] == 0 ? flow[i] : weirs[i] == 1 ? flow[i] / 2 : 0;
                for (var side = 0; side < 2; side++)
                {
                    var water = side == 0 ? left : flow[i] - left;
                    streams[i * 2 + side].gameObject.SetActive(water > 0);
                    streams[i * 2 + side].localScale = new Vector3(0.05f + water * 0.016f, 1f, 1f);
                    var closed = weirs[i] == (side == 0 ? 2 : 0);
                    var at = Vector3.Lerp(WeirPlace(row, place), WeirPlace(row + 1, place + side), 0.38f);
                    (side == 0 ? leftGates : rightGates)[i].localPosition = Board.At(at.x, at.y, closed ? -0.06f : 0.16f);
                }
            }
            for (var i = 0; i < levels.Length; i++)
            {
                var water = flow[Mill.WeirCount + i];
                full[i].SetActive(water == Mill.Owed[i]);
                if (atOnce) shown[i] = water;
            }
            ShowLevels();
        }

        void ShowLevels()
        {
            for (var i = 0; i < levels.Length; i++) levels[i].localScale = new Vector3(1f, Mathf.Clamp(shown[i], 0.02f, 10.6f) * Measure, 1f);
        }

        // --- 2. Idle Wheels

        const float Pitch = 0.6f;
        static readonly Spot Rack = new Spot(new Vector3(-6.02f, AxleY, AxleZ - 1.5f * Pitch), Vector3.right);
        readonly Transform[] cogs = new Transform[Mill.Pegs.Length];
        readonly GameObject[] spares = new GameObject[Mill.SpareWheels], working = new GameObject[Mill.Driven.Length];
        int[] turning = new int[0];
        float cogAngle, strain;

        static MeshBuilder Cog(Surface surface, float radius, int teeth, float thick)
        {
            var cog = new MeshBuilder().Of(surface).Ring(Vector3.zero, radius * 0.62f, radius * 0.9f, thick, 20);
            for (var i = 0; i < teeth; i++)
                cog.At(Vector3.zero, Quaternion.AngleAxis(360f / teeth * i, Vector3.forward)).Block(new Vector3(0f, radius * 0.97f, 0f), new Vector3(radius * 0.24f, radius * 0.26f, thick * 0.9f), 0f);
            for (var i = 0; i < 3; i++) cog.At(Vector3.zero, Quaternion.AngleAxis(60f * i, Vector3.forward)).Of(Surface.Bark).Block(Vector3.zero, new Vector3(radius * 0.16f, radius * 1.3f, thick * 0.6f), 0f);
            cog.At(Vector3.zero);
            return cog;
        }

        void BuildWheels()
        {
            var puzzle = Puzzles[Mill.Wheels];
            var station = AddStation("Idle Wheels", Rack, new Vector2(3.6f, 3.2f), 3.9f, "wheels", 50f);
            var rack = new MeshBuilder().At(Rack.Centre, Rack.Facing).Of(Surface.Bark).Block(new Vector3(0f, 0.12f, 0.16f), new Vector3(3.7f, 3.3f, 0.14f), 0.03f).Of(Surface.Pale).Block(new Vector3(0f, 1.52f, 0.06f), new Vector3(3.3f, 0.36f, 0.08f), 0.02f);
            for (var peg = 0; peg < cogs.Length; peg++)
            {
                var index = peg;
                var place = Mill.PegPlace(peg);
                var at = new Vector3(place.X, place.Y, 0f) * Pitch;
                if (Mill.Broken.Contains(peg))
                {
                    // A splintered stump that holds nothing any more.
                    rack.Of(Surface.Dark).Disc(at + new Vector3(0f, 0f, 0.085f), 0.12f, 9).Of(Surface.Bark).Block(at + new Vector3(0.02f, 0f, 0.07f), new Vector3(0.05f, 0.07f, 0.08f), 0.01f);
                    continue;
                }
                rack.Of(Surface.Pale).Disc(at + new Vector3(0f, 0f, 0.085f), 0.09f, 14).Of(Surface.Gold).Block(at + new Vector3(0f, 0f, 0.02f), new Vector3(0.06f, 0.06f, 0.18f), 0.015f);
                var driven = System.Array.FindIndex(Mill.Driven, d => d.peg == index);
                var cog = Cog(driven >= 0 ? Surface.Gold : peg == Mill.Shaft ? Surface.Glaze : Surface.Pale, Pitch * 0.5f, 12, 0.1f);
                cogs[peg] = cog.Create("Cog", transform, false, Rack.Centre + Rack.Facing * at).transform;
                if (driven >= 0 || peg == Mill.Shaft)
                {
                    // A cap that stands still and says which way this wheel has to go.
                    var clock = driven < 0 || Mill.Driven[driven].clock;
                    var cap = new MeshBuilder().At(Vector3.zero, Rack.Facing).Of(Surface.Dark).Disc(new Vector3(0f, 0f, -0.075f), 0.165f, 22).Of(Surface.Pale).Ring(new Vector3(0f, 0f, -0.08f), 0.085f, 0.115f, 0.02f, 24, clock ? 200f : 60f, clock ? 480f : 340f);
                    cap.At(Rack.Facing * (MeshBuilder.Clock(clock ? 124f : 56f) * 0.1f + Vector3.back * 0.095f), Rack.Facing * Quaternion.AngleAxis(clock ? -120f : -60f, Vector3.forward))
                        .Triangle(new Vector3(0f, 0.055f, 0f), new Vector3(0f, -0.055f, 0f), new Vector3(clock ? 0.085f : -0.085f, 0f, 0f), Vector3.back);
                    cap.Create("Arrow", transform, false, Rack.Centre + Rack.Facing * at);
                    if (driven >= 0) working[driven] = new MeshBuilder().At(Vector3.zero, Rack.Facing).Of(Surface.Light).Disc(new Vector3(0f, 0f, -0.082f), 0.05f, 14).Create("Works", transform, false, Rack.Centre + Rack.Facing * at);
                }
                if (Mill.IsFixed(peg)) continue;
                var part = Interactable.Create<Interactable>($"Peg {peg + 1}", transform, Rack.Centre + Rack.Facing * (at + Vector3.back * 0.02f), new Vector3(0.52f, 0.5f, 0.3f));
                part.transform.localRotation = Rack.Facing;
                part.Station = station;
                part.Used += () =>
                {
                    var next = Mill.Place(puzzle.GetList("wheels"), index);
                    Sounds.Play(next == null ? Sound.Knock : Sound.Settle, part.transform.position, 0.7f);
                    if (next == null) Hud.Caption("No wheel is left. Take one from another peg first.", 3f);
                    else puzzle.Set("wheels", next);
                };
                LockWith(puzzle, part);
            }
            rack.Create("Rack", transform, true);
            for (var i = 0; i < spares.Length; i++)
            {
                spares[i] = Cog(Surface.Pale, 0.15f, 12, 0.06f).Create("Spare wheel", transform, false, Rack.At((i - 3) * 0.42f, 1.52f, -0.01f));
                spares[i].transform.localRotation = Rack.Facing;
            }
            AddReset(puzzle, station, Rack.At(1.66f, -1.3f, 0.06f), Rack.Facing);
            puzzle.Changed += _ => ShowWheels();
            puzzle.Restored += ShowWheels;
            puzzle.AvailabilityChanged += ShowWheels;
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "wheels", "Tap a peg to hang a wheel on it, or to take it off again.");
            };
        }

        void ShowWheels()
        {
            var wheels = Puzzles[Mill.Wheels].GetList("wheels");
            var before = turning;
            turning = Mill.Turning(wheels);
            for (var i = 0; i < cogs.Length; i++)
                if (Mill.IsFree(i)) cogs[i].gameObject.SetActive(wheels[i] == 1);
            for (var i = 0; i < spares.Length; i++) spares[i].SetActive(i < Mill.SpareWheels - wheels.Sum());
            for (var i = 0; i < working.Length; i++)
                working[i].SetActive(Puzzles.IsSolved(Mill.Weirs) && turning.Length > 0 && turning[Mill.Driven[i].peg] == (Mill.Driven[i].clock ? 1 : -1));
            if (turning.Length == 0 && before.Length > 0 && Puzzles[Mill.Wheels].AcceptsInput) Sounds.Play(Sound.Knock, Rack.Centre, 0.9f);
            PlaceCogs(0f);
        }

        void PlaceCogs(float shake)
        {
            for (var i = 0; i < cogs.Length; i++)
            {
                if (!cogs[i] || !cogs[i].gameObject.activeSelf) continue;
                // Neighbours stand half a tooth apart, so that they fit into each other.
                var way = turning.Length > 0 ? turning[i] : (i * 7 % 2 == 0 ? 1 : -1);
                cogs[i].localRotation = Rack.Facing * Quaternion.AngleAxis(way >= 0 ? -(way * cogAngle) + shake : cogAngle + 15f - shake, Vector3.forward);
            }
        }

        // --- Optional: The Long Count

        static readonly Spot Counter = new Spot(new Vector3(6.02f, 1.75f, -4.2f), Vector3.left);
        static readonly float[] CountSize = { 0.4f, 0.46f, 0.52f }, CountX = { -1.28f, -0.14f, 1.14f };
        readonly Transform[] countWheels = new Transform[3];
        readonly float[] countShown = new float[3], countRaise = new float[3];
        Transform crank;
        float crankTurn;

        void BuildCount()
        {
            var puzzle = Puzzles[Mill.Count];
            var station = AddStation("Long Count", Counter, new Vector2(3.9f, 2.8f), 3.5f, "count", 48f);
            var board = new MeshBuilder().At(Counter.Centre, Counter.Facing).Of(Surface.Stone).Block(new Vector3(0f, 0f, 0.14f), new Vector3(3.9f, 2.7f, 0.2f), 0.04f).Of(Surface.Dark).Block(new Vector3(0f, 0.32f, 0.03f), new Vector3(3.6f, 1.7f, 0.03f), 0.01f);
            for (var i = 0; i < 3; i++)
            {
                var index = i;
                var at = new Vector3(CountX[i], 0.26f, -0.04f);
                // The fixed mark at the top.
                board.Of(Surface.Pale).Block(at + new Vector3(0f, CountSize[i] + 0.2f, 0.03f), new Vector3(0.05f, 0.16f, 0.05f), 0.01f);
                board.Of(Surface.Gold).Disc(at + new Vector3(0f, 0f, 0.05f), 0.1f, 16);
                var wheel = Cog(Surface.Pale, CountSize[i], Mill.Teeth[i], 0.12f);
                wheel.Of(Surface.Gold).Block(new Vector3(0f, CountSize[i] * 0.88f, -0.07f), new Vector3(0.09f, CountSize[i] * 0.42f, 0.05f), 0.01f);
                countWheels[i] = wheel.Create("Counting wheel", transform, false, Counter.Centre + Counter.Facing * at).transform;
                var part = Interactable.Create<Interactable>($"Counting wheel {i + 1}", transform, Counter.Centre + Counter.Facing * (at + Vector3.back * 0.1f), new Vector3(CountSize[i] * 2f, CountSize[i] * 2f, 0.4f));
                part.transform.localRotation = Counter.Facing;
                part.Station = station;
                part.Used += () =>
                {
                    Sounds.Play(Sound.Lever, part.transform.position, 0.6f);
                    puzzle.Set("count", Mill.Lift(puzzle.GetList("count"), index));
                };
                LockWith(puzzle, part);
            }
            board.Create("Counting board", transform, true);
            var arm = new MeshBuilder().Of(Surface.Gold).Ring(Vector3.zero, 0f, 0.15f, 0.12f, 18).Block(new Vector3(0f, 0.17f, -0.06f), new Vector3(0.11f, 0.4f, 0.06f), 0.02f).Of(Surface.Pale).Block(new Vector3(0f, 0.32f, -0.17f), new Vector3(0.13f, 0.13f, 0.24f), 0.03f);
            crank = arm.Create("Crank", transform, false, Counter.At(0f, -0.92f, -0.02f)).transform;
            crank.localRotation = Counter.Facing;
            var turn = Interactable.Create<Interactable>("Turn the crank", transform, Counter.At(0f, -0.88f, -0.1f), new Vector3(0.9f, 0.76f, 0.4f));
            turn.transform.localRotation = Counter.Facing;
            turn.Station = station;
            turn.Used += () =>
            {
                crankTurn += 1f;
                Sounds.Play(Sound.Tick, turn.transform.position);
                puzzle.Set("count", Mill.Crank(puzzle.GetList("count")));
            };
            LockWith(puzzle, turn);
            AddReset(puzzle, station, Counter.At(1.6f, -1.02f, 0.02f), Counter.Facing);
            puzzle.Restored += () =>
            {
                var count = puzzle.GetList("count");
                for (var i = 0; i < 3; i++) (countShown[i], countRaise[i]) = (count[i], count[3] == i ? 1f : 0f);
                ShowCount();
            };
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "count", "Tap a wheel to lift it out. Tap the crank to turn the others by one tooth.");
            };
        }

        void ShowCount()
        {
            for (var i = 0; i < 3; i++)
            {
                countWheels[i].localPosition = Counter.At(CountX[i], 0.26f + countRaise[i] * 0.07f, -0.04f - countRaise[i] * 0.24f);
                countWheels[i].localRotation = Counter.Facing * Quaternion.AngleAxis(-360f / Mill.Teeth[i] * countShown[i], Vector3.forward);
            }
        }

        // --- 3. The Drum

        const float StepSeconds = 0.44f;
        static readonly Spot Console = new Spot(new Vector3(0f, 0.95f, 9.9f), new Vector3(0f, 0.8f, -0.6f));
        readonly Transform[] pegs = new Transform[Mill.DrumPegs];
        readonly float[] pegTurn = new float[Mill.DrumPegs];
        readonly GameObject[] strikes = new GameObject[Mill.DrumPegs];
        Transform cart, drum, drumLever;
        List<(int x, int y)> way;
        int strike;
        float strikeTime, leverPull, drumTurn;

        static Vector3 PegOnConsole(int peg) => new Vector3((peg - 2) * 0.62f - 0.24f, 0.02f, -0.05f);

        void BuildYard()
        {
            var puzzle = Puzzles[Mill.Drum];
            var station = AddStation("Drum", Console.Centre + new Vector3(0f, 0.1f, 0f), new Vector3(4f, 1.6f, 1.4f), new Vector3(0f, 7f, 5.4f), new Vector3(0f, 0f, 12.6f), "drum", 48f);
            RetireWith(puzzle, station);
            var floor = new MeshBuilder();
            for (var x = 0; x < Mill.Floor; x++)
                for (var y = 0; y < Mill.Floor; y++)
                {
                    var at = Mill.OnFloor(x, y).ToUnity();
                    var home = (x, y) == Mill.Home;
                    floor.At(at + Vector3.down * 0.02f).Of(home ? Surface.Gold : (x + y) % 2 == 0 ? Surface.Pale : Surface.Stone).Block(Vector3.zero, new Vector3(Mill.FloorStep - 0.05f, 0.2f, Mill.FloorStep - 0.05f), 0.03f);
                    if (Mill.IsWall(x, y)) floor.Of(Surface.Stone).Block(Vector3.up * 0.42f, new Vector3(Mill.FloorStep - 0.1f, 0.72f, Mill.FloorStep - 0.1f), 0.1f).Of(Surface.Moss).Block(new Vector3(0.06f, 0.8f, 0.05f), new Vector3(Mill.FloorStep - 0.3f, 0.08f, Mill.FloorStep - 0.36f), 0.04f);
                }
            const float Half = Mill.FloorStep * Mill.Floor * 0.5f + 0.16f;
            foreach (var side in new[] { -1f, 1f })
            {
                floor.At(Mill.FloorCentre.ToUnity() + new Vector3(side * Half, 0.12f, 0f)).Of(Surface.Bark).Block(Vector3.zero, new Vector3(0.24f, 0.5f, Half * 2f + 0.24f), 0.04f);
                floor.At(Mill.FloorCentre.ToUnity() + new Vector3(0f, 0.12f, side * Half)).Block(Vector3.zero, new Vector3(Half * 2f - 0.24f, 0.5f, 0.24f), 0.04f);
            }
            floor.Create("Cart floor", transform, true);
            // Home is a ring as well as gold, and where the cart begins there is a sign.
            new MeshBuilder().At(Mill.OnFloor(Mill.Home.x, Mill.Home.y).ToUnity() + Vector3.up * 0.09f, Quaternion.Euler(90f, 0f, 0f)).Of(Surface.Dark).Ring(Vector3.zero, 0.3f, 0.4f, 0.03f, 28).Create("Home", transform);

            var shape = new MeshBuilder().Of(Surface.Bark).Block(new Vector3(0f, 0.3f, 0f), new Vector3(0.72f, 0.14f, 0.8f), 0.03f);
            foreach (var x in new[] { -0.36f, 0.36f })
                foreach (var z in new[] { -0.26f, 0.26f }) shape.At(new Vector3(x, 0.17f, z), Quaternion.Euler(0f, 90f, 0f)).Of(Surface.Dark).Ring(Vector3.zero, 0.02f, 0.16f, 0.07f, 12);
            shape.At(new Vector3(0f, 0.37f, 0f)).Of(Surface.Pale).Lathe(Vector3.zero, 18, new Vector2(0.32f, 0f), new Vector2(0.32f, 0.16f), new Vector2(0.28f, 0.2f), new Vector2(0.07f, 0.2f), new Vector2(0.07f, 0.02f)).Of(Surface.Gold).Lathe(Vector3.zero, 18, new Vector2(0.33f, 0.05f), new Vector2(0.33f, 0.1f));
            cart = shape.Create("Cart", transform).transform;

            var console = new MeshBuilder().At(Console.Centre, Console.Facing).Of(Surface.Stone).Block(new Vector3(0f, 0f, 0.14f), new Vector3(3.9f, 1.1f, 0.24f), 0.05f).Of(Surface.Dark).Block(new Vector3(-0.24f, 0.02f, 0.02f), new Vector3(3.16f, 0.72f, 0.03f), 0.01f);
            console.At(new Vector3(0f, 0.3f, Console.Centre.z + 0.12f)).Of(Surface.Stone).Block(Vector3.zero, new Vector3(3.4f, 1f, 0.6f), 0.06f);
            foreach (var side in new[] { -1f, 1f }) console.At(new Vector3(side * 1.86f, 0.5f, Console.Centre.z + 0.66f)).Of(Surface.Bark).Block(Vector3.zero, new Vector3(0.16f, 1.1f, 0.3f), 0.03f);
            console.Create("Drum console", transform, true);
            for (var i = 0; i < pegs.Length; i++)
            {
                var index = i;
                var at = Console.Centre + Console.Facing * PegOnConsole(i);
                var arrow = new MeshBuilder().Of(Surface.Pale).Ring(Vector3.zero, 0f, 0.27f, 0.08f, 24).Of(Surface.Dark).Block(new Vector3(0f, -0.05f, -0.05f), new Vector3(0.07f, 0.24f, 0.03f), 0.005f);
                arrow.Triangle(new Vector3(-0.12f, 0.05f, -0.062f), new Vector3(0.12f, 0.05f, -0.062f), new Vector3(0f, 0.21f, -0.062f), Vector3.back);
                pegs[i] = arrow.Create("Drum peg", transform, false, at).transform;
                strikes[i] = new MeshBuilder().At(Vector3.zero, Console.Facing).Of(Surface.Light).Ring(Vector3.zero, 0.275f, 0.315f, 0.06f, 28).Create("Strike", transform, false, at);
                var part = Interactable.Create<Interactable>($"Drum peg {i + 1}", transform, at, new Vector3(0.6f, 0.66f, 0.3f));
                part.transform.localRotation = Console.Facing;
                part.Station = station;
                part.Used += () =>
                {
                    if (way != null)
                    {
                        Sounds.Play(Sound.Knock, part.transform.position, 0.5f); // Not while it runs.
                        return;
                    }
                    var set = puzzle.GetList("pegs");
                    set[index] = (set[index] + 1) & 3;
                    Sounds.Play(Sound.Tick, part.transform.position);
                    puzzle.Set("pegs", set);
                };
                LockWith(puzzle, part);
            }
            var roller = new MeshBuilder().At(Vector3.zero, Quaternion.Euler(0f, 0f, 90f)).Of(Surface.Bark).Lathe(new Vector3(0f, -1.7f, 0f), 16, new Vector2(0f, 0f), new Vector2(0.3f, 0f), new Vector2(0.3f, 3.4f), new Vector2(0f, 3.4f));
            for (var i = 0; i < Mill.DrumPegs; i++) roller.At(Vector3.zero, Quaternion.Euler(i * 72f, 0f, 0f)).Of(Surface.Gold).Block(new Vector3(PegOnConsole(i).x, 0.32f, 0f), new Vector3(0.09f, 0.12f, 0.09f), 0.02f);
            drum = roller.Create("Drum", transform, false, new Vector3(0f, 0.92f, Console.Centre.z + 0.66f)).transform;

            drumLever = new MeshBuilder().Of(Surface.Bark).Block(new Vector3(0f, 0.2f, 0f), new Vector3(0.08f, 0.46f, 0.08f), 0.02f).Of(Surface.Gold).Lathe(new Vector3(0f, 0.38f, 0f), 10, new Vector2(0f, 0f), new Vector2(0.09f, 0.05f), new Vector2(0.09f, 0.12f), new Vector2(0f, 0.18f)).Create("Drum lever arm", transform, false, Console.At(1.62f, -0.1f, -0.04f)).transform;
            var lever = Interactable.Create<Interactable>("Drum lever", transform, Console.At(1.62f, 0.04f, -0.14f), new Vector3(0.6f, 0.9f, 0.6f));
            lever.transform.localRotation = Console.Facing;
            lever.Station = station;
            lever.Used += () =>
            {
                leverPull = 1f;
                Sounds.Play(Sound.Lever, lever.transform.position);
                if (way != null) StopDrum();
                else
                {
                    way = Mill.Run(puzzle.GetList("pegs"));
                    strike = 0;
                    strikeTime = 0f;
                }
            };
            LockWith(puzzle, lever);
            AddReset(puzzle, station, Console.At(1.62f, -0.42f, -0.02f), Console.Facing);
            puzzle.Restored += () =>
            {
                var set = puzzle.GetList("pegs");
                for (var i = 0; i < pegs.Length; i++) pegTurn[i] = set[i];
                ShowPegs();
                StopDrum();
            };
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "drum", "Tap a peg to point it another way. Then pull the lever.");
            };
        }

        void StopDrum()
        {
            way = null;
            foreach (var mark in strikes) mark.SetActive(false);
            var at = Puzzles.IsSolved(Mill.Drum) ? Mill.Home : Mill.CartStart;
            cart.localPosition = Mill.OnFloor(at.x, at.y).ToUnity() + Vector3.up * 0.08f;
        }

        void ShowPegs()
        {
            for (var i = 0; i < pegs.Length; i++) pegs[i].localRotation = Console.Facing * Quaternion.AngleAxis(-90f * pegTurn[i], Vector3.forward);
        }

        void RunDrum()
        {
            if (way == null) return;
            strikeTime += Time.deltaTime;
            drumTurn = (strike + Mathf.Clamp01(strikeTime / StepSeconds)) * 72f;
            drum.localRotation = Quaternion.Euler(-drumTurn, 0f, 0f);
            if (strike + 1 >= way.Count)
            {
                if (strikeTime < 1.1f) return;
                var home = way[way.Count - 1] == Mill.Home;
                if (home)
                {
                    way = null;
                    foreach (var mark in strikes) mark.SetActive(false);
                    Puzzles[Mill.Drum].Set("home", 1);
                    return;
                }
                Hud.Caption("It walks in a circle now. Someone has to bring it back.", 3f);
                StopDrum();
                return;
            }
            Vector3 from = Mill.OnFloor(way[strike].x, way[strike].y).ToUnity(), to = Mill.OnFloor(way[strike + 1].x, way[strike + 1].y).ToUnity();
            var t = Mathf.Clamp01(strikeTime / (StepSeconds * 0.8f));
            var set = Puzzles[Mill.Drum].GetList("pegs");
            for (var i = 0; i < strikes.Length; i++) strikes[i].SetActive(i == strike % Mill.DrumPegs);
            // Against a wall it only gives a start and rolls back.
            if (way[strike] == way[strike + 1])
            {
                var push = MeshBuilder.Clock(90f * set[strike % Mill.DrumPegs]);
                to = from + new Vector3(push.x, 0f, push.y) * (Mathf.Sin(t * Mathf.PI) * 0.1f);
                t = 1f;
            }
            cart.localPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * 0.08f;
            if (strikeTime < StepSeconds) return;
            Sounds.Play(way[strike] == way[strike + 1] ? Sound.Knock : Sound.Step, cart.position, 0.6f);
            strikeTime = 0f;
            strike++;
        }

        // --- What happens

        protected override void Animate()
        {
            var running = Puzzles.IsSolved(Mill.Weirs);
            var jammed = turning.Length == 0;
            race.localPosition = new Vector3(RaceX, Mathf.MoveTowards(race.localPosition.y, running ? HighWater : LowWater, Time.deltaTime * 0.3f), race.localPosition.z);
            wheelSpeed = Mathf.MoveTowards(wheelSpeed, running && !jammed && race.localPosition.y > HighWater - 0.3f ? 26f : 0f, Time.deltaTime * (jammed ? 90f : 12f));
            wheelAngle = Mathf.Repeat(wheelAngle + wheelSpeed * Time.deltaTime, 360f);
            cogAngle = Mathf.Repeat(cogAngle + wheelSpeed * Time.deltaTime, 360f);
            waterWheel.localRotation = Quaternion.Euler(-wheelAngle, 0f, 0f);
            strain = running && jammed ? strain + Time.deltaTime : 0f;
            PlaceCogs(strain > 0f && !Preferences.ReducedMotion ? Mathf.Sin(strain * 31f) * 1.3f : 0f);
            if (Puzzles.IsSolved(Mill.Wheels)) runner.Rotate(0f, wheelSpeed * 1.7f * Time.deltaTime, 0f);

            var flow = Mill.Flow(Puzzles[Mill.Weirs].GetList("weirs"));
            for (var i = 0; i < shown.Length; i++) shown[i] = Mathf.MoveTowards(shown[i], flow[Mill.WeirCount + i], Time.deltaTime * 9f);
            ShowLevels();

            var count = Puzzles[Mill.Count].GetList("count");
            for (var i = 0; i < 3; i++)
            {
                var left = Mathf.Repeat(count[i] - countShown[i], Mill.Teeth[i]);
                if (left > Mill.Teeth[i] - 0.001f) left = 0f;
                countShown[i] = left < 0.01f ? count[i] : countShown[i] + left * (1f - Mathf.Exp(-10f * Time.deltaTime));
                countRaise[i] = Mathf.MoveTowards(countRaise[i], count[3] == i ? 1f : 0f, Time.deltaTime * 4f);
            }
            ShowCount();
            if (crankTurn > 0f)
            {
                crankTurn = Mathf.Max(0f, crankTurn - Time.deltaTime * 2.6f);
                crank.localRotation = Counter.Facing * Quaternion.AngleAxis(360f * crankTurn, Vector3.forward);
            }

            var set = Puzzles[Mill.Drum].GetList("pegs");
            for (var i = 0; i < pegs.Length; i++)
            {
                var left = Mathf.Repeat(set[i] - pegTurn[i], 4f);
                pegTurn[i] = left < 0.01f || left > 3.99f ? set[i] : pegTurn[i] + left * (1f - Mathf.Exp(-12f * Time.deltaTime));
            }
            ShowPegs();
            leverPull = Mathf.MoveTowards(leverPull, 0f, Time.deltaTime * 1.8f);
            drumLever.localRotation = Console.Facing * Quaternion.Euler(-50f * Mathf.Sin(leverPull * Mathf.PI), 0f, 0f);
            RunDrum();
        }

        protected override IEnumerator Introduction()
        {
            yield return Player.Play(new PlayerRig.Shot { From = new Vector3(-9f, 7.6f, -34f), To = new Vector3(-1.4f, 2.8f, -31.4f), LookFrom = new Vector3(-6f, 1f, -4f), LookTo = new Vector3(-0.6f, 2f, -8.8f), Seconds = 6.5f, Fov = 56f });
            Hud.Caption("The wheel stands still, but its axle is greased.", 5.5f);
        }

        protected override void ShowRestoredWorld()
        {
            var running = Puzzles.IsSolved(Mill.Weirs);
            race.localPosition = new Vector3(RaceX, running ? HighWater : LowWater, race.localPosition.z);
            wheelSpeed = running && turning.Length > 0 ? 26f : 0f;
            ShowWheels();
            StopDrum();
            LightPortal(Puzzles.IsSolved(Mill.Drum));
        }

        protected override IEnumerator Consequence(string id)
        {
            switch (id)
            {
                case Mill.Weirs:
                    ShowWheels();
                    yield return Player.Glance(new Vector3(-13.6f, 3.4f, -11.4f), new Vector3(RaceX, 1.2f, AxleZ), 5.6f, new Vector3(1f, -0.4f, 1.2f), 56f);
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(-1.6f, 2.2f, -16f), new Vector3(0f, 1.8f, -8.8f), 4.2f, new Vector3(0.8f, 0f, 1.2f), 54f);
                    break;
                case Mill.Wheels:
                    yield return Player.Glance(new Vector3(2.4f, 2.5f, -3.2f), new Vector3(0f, 0.9f, 0.5f), 3.6f, new Vector3(-0.6f, 0f, 0.2f), 52f);
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(-2.4f, 1.9f, -1.6f), new Vector3(-3f, 1.6f, 4.4f), 3.6f, new Vector3(-0.2f, 0f, 0.7f), 54f);
                    break;
                case Mill.Drum:
                    OpenDoors(id);
                    LightPortal(true);
                    yield return Player.Glance(new Vector3(-2.6f, 2.6f, 14.8f), new Vector3(0f, 1.8f, 23f), 5.4f, new Vector3(1.8f, -0.2f, 1.4f), 56f);
                    break;
                case Mill.Count:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(2.2f, 1.9f, -4.6f), new Vector3(5f, 1.4f, -7.4f), 3.2f, new Vector3(0.2f, 0f, -0.3f));
                    break;
            }
        }
    }
}
