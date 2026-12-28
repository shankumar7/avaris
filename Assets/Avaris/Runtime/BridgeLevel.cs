using System.Collections;
using System.Linq;
using Avaris.Core;
using UnityEngine;
using Bridge = Avaris.Core.TurningBridge;

namespace Avaris
{
    /// <summary>Level 2-2: a lake in the forest, and the bridges that its people left turned the wrong way.</summary>
    public sealed class BridgeLevel : LevelScene
    {
        public override string Id => Bridge.LevelId;
        public override Track Music => Track.Bridge;

        const float WaterLevel = -0.7f, IslandRadius = 1.8f, ArmLength = 4.22f;
        static readonly Vector3 Lake = Bridge.Lake.ToUnity();
        static Vector3 IslandPlace(int island) => Lake + new Vector3(Bridge.Islands[island].x, 0f, Bridge.Islands[island].z);
        static Vector3 PostPlace(int post) => Lake + new Vector3(Bridge.Posts[post].x, 0f, Bridge.Posts[post].z);

        static float Carve(float height, float outside, float bank, float bed) => Mathf.Lerp(bed, height, Mathf.SmoothStep(0f, 1f, outside / bank));

        static float Height(float x, float z)
        {
            float Outside(float cx, float cz, float wide, float deep) => new Vector2(Mathf.Max(Mathf.Abs(x - cx) - wide, 0f), Mathf.Max(Mathf.Abs(z - cz) - deep, 0f)).magnitude;
            var land = Carve(Forest.Height(x, z), Outside(3f, 14.1f, 12f, 13f), 2.6f, -3f);
            var pond = new Vector2((x - PondCentre.x) / PondSize.x, (z - PondCentre.z) / PondSize.y).magnitude;
            return Carve(land, Mathf.Max(pond - 0.86f, 0f), 0.2f, -1.1f);
        }

        bool IsOpen(float x, float z)
        {
            float Near(float cx, float cz) => new Vector2(x - cx, z - cz).magnitude;
            return Mathf.Abs(x) < 3.6f && z > -36f || x > -14f && x < 20f && z > -3.6f && z < 31.5f || Mathf.Abs(z + 10.6f) < 2.2f && Mathf.Abs(x) < 16f || Mathf.Abs(x) < 5f && z > 28f && z < 41f
                || Near(PondCentre.x, PondCentre.z) < 6f || Near(10f, -18f) < 5f || Near(9.4f, -5f) < 4.6f || Graph.All.Any(p => Near(p.Position.X, p.Position.Z) < 3.4f);
        }

        protected override void Build()
        {
            Desert.Ground(transform, Surface.Moss, Height);
            Forest.Light(transform, new Vector3(0.58f, -0.52f, 0.62f), Forest.Bridge);
            Forest.Build(transform, 2203, IsOpen, Height);
            Forest.Water(transform, new Vector3(3f, WaterLevel, 14.1f), new Vector2(31f, 33f), Height);
            Forest.Water(transform, PondCentre + Vector3.up * -0.42f, PondSize * 2f, Height);
            Player.WaterLine = WaterLevel - 0.05f;
            BuildRuins();
            BuildPond();
            BuildDeck();
            BuildIslands();
            BuildNight();
            BuildNiche(Bridge.Lamp, "carried_lamp", new Vector3(9f, 0f, -22.2f), new Vector3(-0.4f, 0f, 0.92f), "lamp");
            BuildPortal(new Vector3(0f, 2.15f, 35.4f));

            AddTablet("lake_order", new Vector3(2.9f, 1.25f, -16.9f), new Vector3(-0.5f, 0f, -0.87f), "path", new[] { "lamp", "water", "gate" }, 0, true);
            AddTablet("pond_rule", new Vector3(-4.3f, 1.25f, -14.2f), new Vector3(-0.3f, 0f, -0.95f), "pond", new[] { "ring" }, 1, true);
            AddTablet("lamp_rule", new Vector3(6f, 1.25f, -15.2f), new Vector3(0.4f, 0f, -0.92f), "lamp", new[] { "lamp" }, 4, true);
            AddTablet("deck_rule", new Vector3(7f, 1.25f, -9.2f), new Vector3(-0.5f, 0f, 0.87f), "deck", new[] { "mountain" }, 0, true);
            AddTablet("bridge_rule", new Vector3(3.5f, 1.25f, -3.9f), new Vector3(-0.98f, 0f, 0.2f), "shore", Bridge.PostSigns, 0, true);
            // On the island that nobody can pass by.
            AddTablet("bridge_wind", IslandPlace(Bridge.LastIsland) + new Vector3(1.15f, 1.15f, 1.15f), new Vector3(-0.7f, 0f, -0.7f), Bridge.IslandPoint(Bridge.LastIsland), new[] { "dusk" }, 0, true);

            new MeshBuilder().At(new Vector3(-10f, 0.1f, -5.2f), Quaternion.Euler(4f, 20f, -5f)).Of(Surface.Stone).Block(Vector3.zero, new Vector3(1.5f, 0.9f, 1.1f), 0.16f).Of(Surface.Moss).Block(new Vector3(-0.2f, 0.45f, 0.2f), new Vector3(0.9f, 0.14f, 0.6f), 0.06f)
                .Create("Flat rock", transform, true);
            var flask = new MeshBuilder().Of(Surface.Glaze).Lathe(Vector3.zero, 12, new Vector2(0f, 0f), new Vector2(0.13f, 0.01f), new Vector2(0.17f, 0.12f), new Vector2(0.12f, 0.24f), new Vector2(0.05f, 0.29f), new Vector2(0.05f, 0.38f))
                .Of(Surface.Gold).Lathe(new Vector3(0f, 0.38f, 0f), 12, new Vector2(0.07f, 0f), new Vector2(0.06f, 0.06f), new Vector2(0f, 0.07f));
            AddArtifact("lamp_oil", new Vector3(-9.7f, 0.56f, -5.5f), flask, "willow");
        }

        void BuildRuins()
        {
            var random = new System.Random(2204);
            var paving = new MeshBuilder();
            Vector3 P(float x, float z) => new Vector3(x, 0f, z);
            Forest.Path(paving, random, P(0f, -31f), P(0f, -3f));
            Forest.Path(paving, random, P(-1.4f, -17.4f), P(-5.8f, -17.6f), 1.9f);
            Forest.Path(paving, random, P(1.6f, -18.4f), P(8f, -18.4f), 1.9f);
            Forest.Path(paving, random, P(1.6f, -6.4f), P(6.4f, -6.4f), 1.9f);
            Forest.Path(paving, random, P(0f, 31.2f), P(0f, 36f));
            paving.Create("Paving", transform, true);

            var walls = new MeshBuilder();
            foreach (var side in new[] { -1f, 1f })
            {
                walls.At(Vector3.zero).Of(Surface.Stone).Masonry(new Vector3(side * 5f, -0.2f, -10.8f), new Vector3(6.2f, 3.9f, 1.1f), 0.8f, 1.6f, random);
                walls.Masonry(new Vector3(side * 11f, -0.2f, -10.8f), new Vector3(5.8f, 2.2f, 1f), 0.8f, 1.6f, random);
                walls.Of(Surface.Moss).Block(new Vector3(side * 10.6f, 2.02f, -10.8f), new Vector3(5f, 0.16f, 1.2f), 0.07f);
                // Landing stage and far causeway.
                walls.Of(Surface.Bark);
                foreach (var z in new[] { -2.2f, 1f }) walls.Lathe(new Vector3(side * 1.45f, -3f, z), 8, new Vector2(0.17f, 0f), new Vector2(0.15f, 4f), new Vector2(0f, 4.05f));
            }
            walls.Of(Surface.Pale).Block(new Vector3(0f, 4.05f, -10.8f), new Vector3(5f, 0.8f, 1.4f), 0.08f).Of(Surface.Glaze).Block(new Vector3(0f, 4.05f, -11.53f), new Vector3(4f, 0.2f, 0.08f), 0.02f);
            walls.Of(Surface.Stone).Block(new Vector3(0f, -1.6f, 30.2f), new Vector3(2.4f, 3.2f, 3.2f), 0.06f).Block(new Vector3(0f, -0.7f, -2.4f), new Vector3(3.4f, 1.36f, 1.1f), 0.06f);
            walls.Create("Walls", transform, true);

            var gate = new MeshBuilder().Of(Surface.Pale).Block(Vector3.zero, new Vector3(3.9f, 3.9f, 0.45f), 0.06f).Of(Surface.Dark).Glyph("water", new Vector3(0f, 0.2f, -0.235f), 0.8f)
                .Of(Surface.Gold).Block(new Vector3(0f, -1.2f, -0.24f), new Vector3(2.4f, 0.07f, 0.05f), 0.01f);
            AddDoor(Bridge.Pond, gate.Create("Water gate", transform, true, new Vector3(0f, 1.75f, -10.8f)).transform, Vector3.down * 3.95f, 5f, Bridge.BehindGate);

            // What the planks become.
            var stage = new MeshBuilder();
            for (var i = 0; i < 9; i++) stage.At(new Vector3(0f, 0f, i * 0.4f), Quaternion.Euler(0f, (i % 3 - 1) * 1.6f, 0f)).Of(i % 3 == 1 ? Surface.Pale : Surface.Bark).Block(Vector3.zero, new Vector3(2.5f, 0.16f, 0.38f), 0.03f);
            AddDoor(Bridge.Deck, stage.Create("Landing stage", transform, true, new Vector3(0f, -2.7f, -1.98f)).transform, Vector3.up * 2.62f, 5f, Bridge.OnTheLake);
        }

        // --- 1. Stepping Stones

        const float StoneStep = 0.96f;
        static readonly Vector3 PondCentre = new Vector3(-10.1f, 0f, -16.4f);
        static readonly Vector2 PondSize = new Vector2(4.1f, 3.6f);
        static Vector3 StonePlace(int stone) => PondCentre + new Vector3((stone % Bridge.PondWide - 2.5f) * StoneStep, 0f, (stone / Bridge.PondWide - 2f) * StoneStep);

        void BuildPond()
        {
            var puzzle = Puzzles[Bridge.Pond];
            var station = AddStation("Stepping Stones", PondCentre + Vector3.up * 0.3f, new Vector3(6.6f, 1f, 5.6f), PondCentre + new Vector3(0f, 6.6f, -2.9f), PondCentre + new Vector3(0f, 0f, -0.1f), "pond", 50f);
            var rim = new MeshBuilder().Of(Surface.Stone);
            var random = new System.Random(2205);
            float R(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            for (var i = 0; i < 29; i++)
            {
                var angle = i / 29f * Mathf.PI * 2f;
                rim.At(PondCentre + new Vector3(Mathf.Sin(angle) * PondSize.x, -0.1f, Mathf.Cos(angle) * PondSize.y), Quaternion.Euler(R(-8f, 8f), angle * Mathf.Rad2Deg, R(-8f, 8f))).Block(Vector3.zero, new Vector3(R(0.7f, 1f), R(0.3f, 0.5f), R(0.4f, 0.6f)), 0.12f);
            }
            var lit = new GameObject[Bridge.PondWide * Bridge.PondLong];
            for (var i = 0; i < lit.Length; i++)
            {
                if (!Bridge.HasStone(i)) continue;
                var stone = i;
                rim.At(StonePlace(i) + Vector3.down * 0.9f, Quaternion.Euler(0f, R(0f, 60f), 0f)).Of(i == Bridge.FirstStone ? Surface.Gold : i == Bridge.LastStone ? Surface.Pale : Surface.Stone)
                    .Lathe(Vector3.zero, 9, new Vector2(0.42f, 0f), new Vector2(0.41f, 0.82f), new Vector2(0.35f, 0.88f), new Vector2(0f, 0.88f));
                lit[i] = new MeshBuilder().At(StonePlace(i), Quaternion.Euler(90f, 0f, 0f)).Of(Surface.Light).Disc(new Vector3(0f, 0f, -0.005f), 0.2f, 18).Create("Woken stone", transform);
                var part = Interactable.Create<Interactable>($"Stone {i + 1}", transform, StonePlace(i), new Vector3(StoneStep, 0.3f, StoneStep));
                part.Station = station;
                part.Used += () =>
                {
                    var walk = puzzle.GetList("walk");
                    var next = Bridge.Walk(walk, stone);
                    Sounds.Play(next == null ? Sound.Knock : next.Length > walk.Length ? Sound.Settle : Sound.Tick, part.transform.position, 0.7f);
                    if (next != null) puzzle.Set("walk", next);
                };
                LockWith(puzzle, part);
            }
            rim.Create("Pond", transform, true);
            var line = Beam("Walk", 0.12f);
            void Show()
            {
                var walk = puzzle.GetList("walk");
                for (var i = 0; i < lit.Length; i++) lit[i]?.SetActive(walk.Contains(i));
                line.enabled = walk.Length > 1;
                line.positionCount = walk.Length;
                line.SetPositions(walk.Select(s => StonePlace(s) + Vector3.up * 0.06f).ToArray());
            }
            puzzle.Changed += _ => Show();
            puzzle.Restored += Show;
            var resetAt = PondCentre + new Vector3(3.7f, 0.25f, 3f);
            var padBottom = Height(resetAt.x, resetAt.z) - 0.1f;
            var padHeight = resetAt.y - 0.03f - padBottom;
            new MeshBuilder().Of(Surface.Pale).Block(new Vector3(resetAt.x, padBottom + padHeight * 0.5f, resetAt.z), new Vector3(0.54f, padHeight, 0.54f), 0.04f)
                .Create("Pond reset stone", transform, false);
            AddReset(puzzle, station, resetAt, Quaternion.Euler(90f, 0f, 0f));
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "pond", "Tap stone after stone, beginning with the gold one.");
            };
        }

        // --- 2. The Deck

        const float Square = 0.36f;
        static readonly Spot Bench = new Spot(new Vector3(9.8f, 1.7f, -5.2f), new Vector3(-0.72f, 0.69f, 0f));
        static readonly Surface[] Woods = { Surface.Pale, Surface.Stone, Surface.Water, Surface.Glaze, Surface.Moss, Surface.Gold };
        readonly CarryMechanism[] planks = new CarryMechanism[6];
        readonly Vector3[] plankGoal = new Vector3[6];
        readonly float[] plankTurn = new float[6];
        int carried = -1;

        static Vector2 OnDeck(int column, int row) => new Vector2((column - (Bridge.DeckWide - 1) * 0.5f) * Square, (row - (Bridge.DeckLong - 1) * 0.5f) * Square);

        /// <summary>Where the peg of a plank belongs, in the bench's own right and up.</summary>
        static Vector2 PlankPlace(int[] deck, int plank)
        {
            if (deck[plank * 3] >= 0) return OnDeck(deck[plank * 3], deck[plank * 3 + 1]);
            var squares = Bridge.SquaresOf(plank, deck[plank * 3 + 2]).ToList();
            var middle = new Vector2(squares.Min(s => s.x) + squares.Max(s => s.x), squares.Min(s => s.y) + squares.Max(s => s.y)) * (0.5f * Square);
            return new Vector2(plank < 3 ? -2.05f : 2.05f, (1 - plank % 3) * 1.24f) - middle;
        }

        void BuildDeck()
        {
            var puzzle = Puzzles[Bridge.Deck];
            var station = AddStation("Deck", Bench, new Vector2(5.8f, 4f), 4.7f, "deck", 48f);
            var bench = new MeshBuilder().At(Bench.Centre, Bench.Facing).Of(Surface.Bark).Block(new Vector3(0f, 0f, 0.2f), new Vector3(5.8f, 4f, 0.36f), 0.06f)
                .Of(Surface.Dark).Block(new Vector3(0f, 0f, 0.01f), new Vector3(Bridge.DeckWide * Square + 0.02f, Bridge.DeckLong * Square + 0.02f, 0.04f), 0.005f).Of(Surface.Gold);
            foreach (var side in new[] { -1f, 1f })
            {
                bench.Block(new Vector3(side * (Bridge.DeckWide * Square * 0.5f + 0.05f), 0f, -0.02f), new Vector3(0.07f, Bridge.DeckLong * Square + 0.17f, 0.1f), 0.02f);
                bench.Block(new Vector3(0f, side * (Bridge.DeckLong * Square * 0.5f + 0.05f), -0.02f), new Vector3(Bridge.DeckWide * Square + 0.03f, 0.07f, 0.1f), 0.02f);
            }
            for (var i = 0; i < Bridge.DeckWide * Bridge.DeckLong; i++)
            {
                var at = OnDeck(i % Bridge.DeckWide, i / Bridge.DeckWide);
                bench.Of(Surface.Pale).Disc(new Vector3(at.x, at.y, -0.012f), 0.03f, 8);
            }
            bench.At(new Vector3(Bench.Centre.x + 0.9f, 0.4f, Bench.Centre.z)).Of(Surface.Dark).Block(Vector3.zero, new Vector3(1.3f, 1.6f, 5f), 0.08f);
            bench.Create("Carpenter's bench", transform, true);

            for (var i = 0; i < planks.Length; i++)
            {
                var plank = i;
                var part = planks[i] = Interactable.Create<CarryMechanism>($"Plank {i + 1}", transform, Bench.Centre, Vector3.one);
                var shape = new MeshBuilder().Of(Woods[i]);
                var squares = Bridge.Planks[i];
                for (var s = 0; s < squares.Length; s++)
                {
                    var at = new Vector3(squares[s].x, squares[s].y, 0f) * Square;
                    var box = s == 0 ? part.GetComponent<BoxCollider>() : part.gameObject.AddComponent<BoxCollider>();
                    box.isTrigger = true;
                    box.center = at;
                    box.size = new Vector3(Square, Square, 0.16f);
                    shape.Block(at, new Vector3(Square - 0.03f, Square - 0.03f, 0.13f), 0.03f);
                    // Short pieces join each square to its neighbours.
                    foreach (var (x, y) in squares.Skip(s + 1))
                        if (Mathf.Abs(x - squares[s].x) + Mathf.Abs(y - squares[s].y) == 1)
                            shape.Block((at + new Vector3(x, y, 0f) * Square) * 0.5f, new Vector3(Square - 0.1f, Square - 0.1f, 0.12f), 0.01f);
                }
                shape.Create("Shape", part.transform);
                part.Station = station;
                part.SurfacePoint = Bench.At(0f, 0f, -0.1f);
                part.SurfaceFront = Bench.Facing * Vector3.back;
                part.Lifted += () =>
                {
                    carried = plank;
                    Sounds.Play(Sound.Tick, part.transform.position);
                };
                part.Moved += at => part.transform.localPosition = plankGoal[plank] = at + part.SurfaceFront * 0.16f;
                part.Dropped += at =>
                {
                    carried = -1;
                    Lay(puzzle, plank, Quaternion.Inverse(Bench.Facing) * (at - Bench.Centre));
                };
                part.Used += () => Turn(puzzle, plank);
                LockWith(puzzle, part);
            }
            AddReset(puzzle, station, Bench.At(0f, 1.55f, -0.06f), Bench.Facing);
            puzzle.Changed += _ => AimPlanks(puzzle.GetList("deck"));
            puzzle.Restored += () =>
            {
                var deck = puzzle.GetList("deck");
                carried = -1;
                AimPlanks(deck);
                for (var i = 0; i < planks.Length; i++)
                {
                    planks[i].transform.localPosition = plankGoal[i];
                    plankTurn[i] = deck[i * 3 + 2];
                }
                TurnPlanks();
            };
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "deck", "Drag a plank onto the frame. Tap it to turn it.");
            };
        }

        void AimPlanks(int[] deck)
        {
            for (var i = 0; i < planks.Length; i++)
            {
                if (i == carried) continue;
                var at = PlankPlace(deck, i);
                plankGoal[i] = Bench.At(at.x, at.y, -0.09f);
            }
        }

        void TurnPlanks()
        {
            for (var i = 0; i < planks.Length; i++) planks[i].transform.localRotation = Bench.Facing * Quaternion.AngleAxis(-90f * plankTurn[i], Vector3.forward);
        }

        void Lay(Puzzle puzzle, int plank, Vector3 at)
        {
            var deck = puzzle.GetList("deck");
            var column = Mathf.RoundToInt(at.x / Square + (Bridge.DeckWide - 1) * 0.5f);
            var row = Mathf.RoundToInt(at.y / Square + (Bridge.DeckLong - 1) * 0.5f);
            var turns = deck[plank * 3 + 2];
            var over = Bridge.SquaresOf(plank, turns).Count(s => column + s.x >= 0 && column + s.x < Bridge.DeckWide && row + s.y >= 0 && row + s.y < Bridge.DeckLong);
            if (Bridge.Fits(deck, plank, column, row, turns)) (deck[plank * 3], deck[plank * 3 + 1]) = (column, row);
            else if (over < 3) (deck[plank * 3], deck[plank * 3 + 1]) = (-1, -1); // Put aside.
            else Sounds.Play(Sound.Knock, planks[plank].transform.position, 0.5f); // Back to where it was.
            puzzle.Set("deck", deck);
            AimPlanks(puzzle.GetList("deck"));
            Sounds.Play(Sound.Settle, planks[plank].transform.position, 0.7f);
        }

        void Turn(Puzzle puzzle, int plank)
        {
            var deck = puzzle.GetList("deck");
            var turns = (deck[plank * 3 + 2] + 1) & 3;
            // Where it cannot turn in place it goes back to the rack.
            if (deck[plank * 3] >= 0 && !Bridge.Fits(deck, plank, deck[plank * 3], deck[plank * 3 + 1], turns)) (deck[plank * 3], deck[plank * 3 + 1]) = (-1, -1);
            deck[plank * 3 + 2] = turns;
            Sounds.Play(Sound.Tick, planks[plank].transform.position);
            puzzle.Set("deck", deck);
        }

        // --- 3. The Turning Bridge

        const float MapScale = 0.043f;
        readonly Transform[] bridges = new Transform[4];
        readonly float[] bridgeTurn = new float[4];
        readonly Transform[,] mapArms = new Transform[6, 4];
        readonly Transform[] wheels = new Transform[6];
        readonly float[] wheelTurn = new float[6];

        static MeshBuilder Arms(MeshBuilder into, int post, float length, float wide, float thick)
        {
            // Built looking north, or for the map standing up with north on top.
            foreach (var clock in new[] { 0f, Bridge.Straight[post] ? 180f : 90f })
            {
                var along = MeshBuilder.Clock(clock);
                into.Block(along * length * 0.5f, clock % 180f == 0f ? new Vector3(wide, length, thick) : new Vector3(length, wide, thick), thick * 0.2f);
            }
            return into;
        }

        void BuildIslands()
        {
            var puzzle = Puzzles[Bridge.Bridges];
            var ground = new MeshBuilder();
            for (var i = 0; i < Bridge.Islands.Length; i++)
            {
                ground.At(IslandPlace(i) + Vector3.down * 3.2f, Quaternion.Euler(0f, i * 23f, 0f)).Of(Surface.Stone).Lathe(Vector3.zero, 16, new Vector2(2.3f, 0f), new Vector2(1.95f, 2.2f), new Vector2(IslandRadius + 0.06f, 3.1f), new Vector2(IslandRadius - 0.04f, 3.2f));
                ground.Of(i == Bridge.LastIsland ? Surface.Pale : Surface.Moss).Lathe(Vector3.zero, 16, new Vector2(IslandRadius - 0.04f, 3.2f), new Vector2(0f, 3.2f));
                ground.Of(Surface.Pale).Lathe(new Vector3(0f, 3.2f, 0f), 16, new Vector2(1.02f, 0f), new Vector2(0.98f, 0.02f), new Vector2(0f, 0.021f));
            }
            for (var i = 0; i < 4; i++) ground.At(PostPlace(i) + Vector3.down * 3.2f).Of(Surface.Stone).Lathe(Vector3.zero, 12, new Vector2(1.1f, 0f), new Vector2(0.8f, 1.6f), new Vector2(0.75f, 2.96f), new Vector2(0f, 2.96f));
            ground.Create("Islands", transform, true);

            var flat = Quaternion.Euler(90f, 0f, 0f);
            for (var i = 0; i < 4; i++)
            {
                var bridge = new MeshBuilder().At(new Vector3(0f, -0.11f, 0f), flat).Of(Surface.Bark);
                Arms(bridge, i, ArmLength, 1.36f, 0.2f);
                bridge.At(new Vector3(0f, -0.2f, 0f)).Of(Surface.Pale).Lathe(Vector3.zero, 16, new Vector2(1.16f, 0f), new Vector2(1.16f, 0.19f), new Vector2(1.1f, 0.21f), new Vector2(0f, 0.211f));
                // Planking, drawn as pale strips across.
                foreach (var clock in new[] { 0f, Bridge.Straight[i] ? 180f : 90f })
                    for (var s = 0; s < 6; s++)
                        bridge.At(Vector3.zero, Quaternion.Euler(0f, clock, 0f)).Of(s % 2 == 0 ? Surface.Pale : Surface.Bark).Block(new Vector3(0f, -0.03f, 1.42f + s * 0.52f), new Vector3(1.42f, 0.09f, 0.46f), 0.02f);
                // A small roof on four posts, with the sign of the bridge on every side.
                for (var corner = 0; corner < 4; corner++)
                {
                    bridge.At(Vector3.zero, Quaternion.Euler(0f, corner * 90f, 0f)).Of(Surface.Bark).Block(new Vector3(0.76f, 1.3f, 0.76f), new Vector3(0.12f, 2.6f, 0.12f), 0.02f);
                    bridge.Of(Surface.Pale).Block(new Vector3(0f, 2.86f, -0.86f), new Vector3(1.9f, 0.76f, 0.1f), 0.03f).Of(Surface.Dark).Glyph(Bridge.PostSigns[i], new Vector3(0f, 2.86f, -0.92f), 0.3f);
                }
                bridge.At(Vector3.zero).Of(Surface.Glaze).Lathe(new Vector3(0f, 3.2f, 0f), 4, new Vector2(1.5f, 0f), new Vector2(1.5f, 0.06f), new Vector2(0f, 0.7f));
                bridges[i] = bridge.Create($"Bridge {i + 1}", transform, true, PostPlace(i)).transform;
            }
            for (var i = 0; i < 6; i++) BuildMap(puzzle, i);

            puzzle.Restored += () =>
            {
                for (var i = 0; i < 4; i++)
                {
                    bridgeTurn[i] = puzzle.GetList("turns")[i];
                    Graph["post_" + i].Open = Puzzles.IsSolved(Bridge.Deck);
                }
                for (var i = 0; i < wheels.Length; i++)
                {
                    if (wheelTurn[i] <= 0f) continue;
                    wheels[i].Rotate(0f, 0f, -90f * wheelTurn[i]);
                    wheelTurn[i] = 0f;
                }
                ShowBridges();
                Bridge.Connect(Graph, puzzle.GetList("turns"));
            };
        }

        /// <summary>North is up on every map, whichever way the traveller came.</summary>
        void BuildMap(Puzzle puzzle, int island)
        {
            var spot = new Spot(IslandPlace(island) + new Vector3(1.32f, 1.05f, 1.32f), new Vector3(0f, 0.8f, -0.6f));
            var station = AddStation($"Map {island + 1}", spot, new Vector2(1.3f, 1.9f), 1.95f, Bridge.IslandPoint(island), 54f);
            Vector3 OnMap(float x, float z, float raise) => new Vector3((x - 3f) * MapScale, (z - 6f) * MapScale + 0.24f, raise);
            var map = new MeshBuilder().At(spot.Centre, spot.Facing).Of(Surface.Pale).Block(new Vector3(0f, 0f, 0.08f), new Vector3(1.3f, 1.8f, 0.16f), 0.03f).Of(Surface.Dark).Block(new Vector3(0f, 0.24f, 0.004f), new Vector3(1.12f, 1.2f, 0.02f), 0.005f);
            for (var i = 0; i < Bridge.Islands.Length; i++)
            {
                // Here is gold, and where the way out lies is bright.
                map.Of(i == island ? Surface.Gold : i == Bridge.LastIsland ? Surface.Glow : Surface.Stone).Disc(OnMap(Bridge.Islands[i].x, Bridge.Islands[i].z, -0.012f), IslandRadius * MapScale, 16);
                if (i == island) map.Of(Surface.Gold).Ring(OnMap(Bridge.Islands[i].x, Bridge.Islands[i].z, -0.012f), 0.088f, 0.1f, 0.02f, 20);
            }
            for (var i = 0; i < 4; i++)
            {
                var at = OnMap(Bridge.Posts[i].x, Bridge.Posts[i].z, -0.02f);
                mapArms[island, i] = Arms(new MeshBuilder().Of(Surface.Light), i, ArmLength * MapScale, 0.045f, 0.012f).Create("Map arms", transform, false, spot.Centre + spot.Facing * at).transform;
                map.Of(Surface.Pale).Disc(at + new Vector3(0f, 0f, -0.012f), 0.072f, 18).Of(Surface.Dark).Glyph(Bridge.PostSigns[i], at + new Vector3(0f, 0f, -0.012f), 0.05f, 0f, 0.2f, 0.004f);
            }
            // The wheel, and the signs of what it turns.
            var turned = Bridge.Levers[island];
            for (var i = 0; i < turned.Length; i++)
                map.Of(Surface.Dark).Glyph(Bridge.PostSigns[turned[i]], new Vector3(i == 0 ? -0.43f : 0.43f, -0.62f, 0f), 0.14f);
            map.At(new Vector3(spot.Centre.x, -1.2f, spot.Centre.z + 0.1f)).Of(Surface.Stone).Block(Vector3.zero, new Vector3(0.5f, 4f, 0.5f), 0.06f);
            map.Create("Map", transform, true);

            var wheel = new MeshBuilder().Of(Surface.Gold).Ring(Vector3.zero, 0.15f, 0.2f, 0.07f, 24).Of(Surface.Bark);
            for (var i = 0; i < 4; i++) wheel.At(Vector3.zero, Quaternion.AngleAxis(90f * i, Vector3.forward)).Block(new Vector3(0f, 0.1f, 0f), new Vector3(0.035f, 0.2f, 0.035f), 0.008f);
            wheel.At(Vector3.zero, Quaternion.AngleAxis(0f, Vector3.forward)).Of(Surface.Gold).Block(new Vector3(0f, 0.2f, -0.04f), new Vector3(0.05f, 0.07f, 0.06f), 0.012f);
            wheels[island] = wheel.Create("Wheel", transform, false, spot.At(0f, -0.62f, -0.07f)).transform;
            var part = Interactable.Create<Interactable>($"Wheel {island + 1}", transform, spot.At(0f, -0.62f, -0.08f), new Vector3(0.5f, 0.46f, 0.24f));
            part.transform.localRotation = spot.Facing;
            part.Station = station;
            part.Used += () =>
            {
                if (BridgesMove) return; // One turn at a time.
                wheelTurn[island] += 1f;
                Sounds.Play(Sound.Slide, bridges[turned[0]].position);
                puzzle.Set("turns", Bridge.Pull(puzzle.GetList("turns"), island));
            };
            LockWith(puzzle, part);
            // Beginning again anywhere else could leave the traveller on an island that nothing reaches.
            if (island == Bridge.FirstIsland) AddReset(puzzle, station, spot.At(0.42f, -0.24f, -0.02f), spot.Facing);
            Player.FocusChanged += () =>
            {
                if (Player.Station == station && puzzle.AcceptsInput) Hud.Lesson(Save, "bridges", "The map shows the lake as it is now. Tap the wheel to turn the bridges with its signs.");
            };
            ShowWheel(island, 0f);

            void ShowWheel(int which, float value) => wheels[which].localRotation = spot.Facing * Quaternion.AngleAxis(-90f * value, Vector3.forward);
        }

        /// <summary>How far each bridge has to go on, always with the clock.</summary>
        float Remaining(int post)
        {
            var left = Mathf.Repeat(Puzzles[Bridge.Bridges].GetList("turns")[post] - bridgeTurn[post], 4f);
            return left > 3.5f ? 0f : left; // A hair past its place counts as there.
        }

        bool BridgesMove => Enumerable.Range(0, 4).Any(i => Remaining(i) > 0f);

        void ShowBridges()
        {
            for (var i = 0; i < 4; i++)
            {
                bridges[i].localRotation = Quaternion.Euler(0f, 90f * bridgeTurn[i], 0f);
                for (var map = 0; map < 6; map++) mapArms[map, i].localRotation = Quaternion.LookRotation(new Vector3(0f, -0.8f, 0.6f)) * Quaternion.AngleAxis(-90f * bridgeTurn[i], Vector3.forward);
            }
        }

        void MoveBridges()
        {
            var moving = false;
            for (var i = 0; i < 4; i++)
            {
                var left = Remaining(i);
                if (left <= 0f) continue;
                moving = true;
                var step = Mathf.Min(Time.deltaTime * Mathf.Clamp(left * 1.6f, 0.12f, 0.75f), left);
                bridgeTurn[i] = left - step < 0.002f ? Puzzles[Bridge.Bridges].GetList("turns")[i] : bridgeTurn[i] + step;
            }
            if (!moving) return;
            ShowBridges();
            // Nobody may set out over a bridge that is still turning.
            var turns = Puzzles[Bridge.Bridges].GetList("turns");
            var ready = !BridgesMove;
            for (var i = 0; i < 4; i++) Graph["post_" + i].Open = ready && Puzzles.IsSolved(Bridge.Deck);
            if (!ready) return;
            Bridge.Connect(Graph, turns);
            Sounds.Play(Sound.Thud, Player.transform.position);
        }

        // --- Optional: The Night Crossing

        static readonly Spot Night = new Spot(new Vector3(10.8f, 1.35f, -17.6f), new Vector3(-0.9f, 0.42f, -0.1f));
        readonly Transform[] walkers = new Transform[4];
        readonly bool[] chosen = new bool[4];
        Transform lamp;
        static Vector2 WalkerPlace(int walker, int side) => new Vector2(side == 0 ? -1.95f + walker * 0.42f : 0.7f + walker * 0.42f, 0.04f);
        static Vector2 LampPlace(int side) => new Vector2(side == 0 ? -0.36f : 0.36f, -0.52f);

        void BuildNight()
        {
            var puzzle = Puzzles[Bridge.Lamp];
            var station = AddStation("Night Crossing", Night, new Vector2(4.8f, 2.2f), 3.5f, "lamp", 48f);
            var table = new MeshBuilder().At(Night.Centre, Night.Facing).Of(Surface.Stone).Block(new Vector3(0f, 0f, 0.3f), new Vector3(4.9f, 2.2f, 0.4f), 0.06f).Of(Surface.Dark).Block(new Vector3(0f, 0.1f, 0.1f), new Vector3(4.5f, 1.8f, 0.04f), 0.01f);
            foreach (var side in new[] { -1f, 1f }) table.Of(Surface.Pale).Block(new Vector3(side * 1.36f, -0.2f, 0f), new Vector3(1.78f, 0.16f, 0.36f), 0.03f);
            for (var i = 0; i < 5; i++) table.Of(Surface.Bark).Block(new Vector3((i - 2) * 0.19f, -0.17f, 0f), new Vector3(0.15f, 0.06f, 0.34f), 0.01f);
            table.At(new Vector3(Night.Centre.x + 0.35f, 0.2f, Night.Centre.z)).Of(Surface.Stone).Block(Vector3.zero, new Vector3(0.7f, 1.6f, 3.4f), 0.08f);
            table.Create("Night table", transform, true);

            // Fifteen measures of oil, one bright mark each.
            var oil = new GameObject[Bridge.Oil];
            for (var i = 0; i < oil.Length; i++) oil[i] = new MeshBuilder().At(Night.At((i - 7) * 0.2f, 0.84f, 0.06f), Night.Facing).Of(Surface.Light).Block(Vector3.zero, new Vector3(0.09f, 0.2f, 0.05f), 0.01f).Create("Oil", transform);
            lamp = new MeshBuilder().Of(Surface.Gold).Lathe(new Vector3(0f, -0.14f, 0f), 12, new Vector2(0f, 0f), new Vector2(0.14f, 0f), new Vector2(0.2f, 0.12f), new Vector2(0.1f, 0.17f), new Vector2(0f, 0.17f)).Of(Surface.Light).Lathe(new Vector3(0f, 0.03f, 0f), 8, new Vector2(0.07f, 0f), new Vector2(0.06f, 0.09f), new Vector2(0f, 0.2f))
                .Create("Lamp", transform).transform;
            lamp.localRotation = Night.Facing;
            var carry = Interactable.Create<Interactable>("Carry the lamp", transform, Night.Centre, new Vector3(0.6f, 0.5f, 0.5f));
            carry.Station = station;
            for (var i = 0; i < 4; i++)
            {
                var walker = i;
                var pace = Bridge.Paces[i];
                var tall = new[] { 0.34f, 0.5f, 0.62f, 0.44f }[i];
                var shape = new MeshBuilder().Of(Surface.Pale).Lathe(new Vector3(0f, -0.16f, 0f), 10, new Vector2(0f, 0f), new Vector2(0.15f, 0f), new Vector2(0.12f, tall * 0.5f), new Vector2(0.07f, tall)).Lathe(new Vector3(0f, tall - 0.18f, 0f), 10, new Vector2(0f, 0f), new Vector2(0.09f, 0.06f), new Vector2(0.09f, 0.12f), new Vector2(0f, 0.19f));
                for (var n = 0; n < pace; n++) shape.Of(Surface.Glaze).Block(new Vector3((n % 4 - (Mathf.Min(pace, 4) - 1) * 0.5f) * 0.055f, -0.02f - n / 4 * 0.09f, -0.145f), new Vector3(0.026f, 0.07f, 0.03f), 0.004f);
                walkers[i] = shape.Create($"Walker shape {i + 1}", transform).transform;
                walkers[i].localRotation = Night.Facing;
                var part = Interactable.Create<Interactable>($"Walker {i + 1}", walkers[i], new Vector3(0f, 0.12f, 0f), new Vector3(0.4f, 0.74f, 0.4f));
                part.Station = station;
                part.Used += () =>
                {
                    var night = puzzle.GetList("night");
                    if (night[walker] != night[4] || !chosen[walker] && chosen.Count(c => c) == 2)
                    {
                        Sounds.Play(Sound.Knock, part.transform.position, 0.5f);
                        return;
                    }
                    chosen[walker] = !chosen[walker];
                    Sounds.Play(Sound.Tick, part.transform.position);
                };
                LockWith(puzzle, part);
            }
            carry.Used += () =>
            {
                var party = Enumerable.Range(0, 4).Where(i => chosen[i]).ToArray();
                var next = Bridge.Cross(puzzle.GetList("night"), party);
                if (next == null)
                {
                    Sounds.Play(Sound.Knock, lamp.position, 0.5f);
                    Hud.Caption(party.Length == 0 ? "The lamp does not walk alone. Touch one or two of them first." : "The oil would not last that far. The gold mark begins the night again.", 4f);
                    return;
                }
                System.Array.Clear(chosen, 0, 4);
                Sounds.Play(Sound.Lamp, lamp.position);
                puzzle.Set("night", next);
            };
            LockWith(puzzle, carry);
            void Show()
            {
                var night = puzzle.GetList("night");
                for (var i = 0; i < oil.Length; i++) oil[i].SetActive(i < Bridge.Oil - night[5]);
                var at = LampPlace(night[4]);
                carry.transform.localPosition = Night.At(at.x, at.y, -0.05f);
            }
            puzzle.Changed += _ => Show();
            puzzle.Restored += () =>
            {
                System.Array.Clear(chosen, 0, 4);
                Show();
                var night = puzzle.GetList("night");
                for (var i = 0; i < 4; i++) walkers[i].localPosition = WalkerGoal(night, i);
                lamp.localPosition = Night.At(LampPlace(night[4]).x, LampPlace(night[4]).y, -0.1f);
            };
            AddReset(puzzle, station, Night.At(2.1f, 0.8f, 0.04f), Night.Facing);
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "night", "Touch one or two walkers, then the lamp.");
            };
        }

        Vector3 WalkerGoal(int[] night, int walker)
        {
            var at = WalkerPlace(walker, night[walker]);
            return Night.At(at.x, at.y + (chosen[walker] ? 0.16f : 0f), chosen[walker] ? -0.12f : -0.02f);
        }

        // --- What happens

        protected override void Animate()
        {
            for (var i = 0; i < planks.Length; i++)
            {
                if (i != carried) planks[i].transform.localPosition = Vector3.Lerp(planks[i].transform.localPosition, plankGoal[i], 1f - Mathf.Exp(-12f * Time.deltaTime));
                var turns = Puzzles[Bridge.Deck].GetList("deck")[i * 3 + 2];
                var left = Mathf.Repeat(turns - plankTurn[i], 4f);
                plankTurn[i] = left < 0.01f || left > 3.5f ? turns : Mathf.Repeat(plankTurn[i] + left * (1f - Mathf.Exp(-12f * Time.deltaTime)), 4f);
            }
            TurnPlanks();
            MoveBridges();
            for (var i = 0; i < wheels.Length; i++)
            {
                if (wheelTurn[i] <= 0f) continue;
                var step = Mathf.Min(wheelTurn[i], Time.deltaTime * 0.9f);
                wheelTurn[i] -= step;
                wheels[i].Rotate(0f, 0f, -90f * step);
            }
            var night = Puzzles[Bridge.Lamp].GetList("night");
            for (var i = 0; i < 4; i++) walkers[i].localPosition = Vector3.MoveTowards(walkers[i].localPosition, WalkerGoal(night, i), Time.deltaTime * 2.6f);
            var lampAt = LampPlace(night[4]);
            lamp.localPosition = Vector3.MoveTowards(lamp.localPosition, Night.At(lampAt.x, lampAt.y, -0.1f), Time.deltaTime * 0.8f);

            var last = Puzzles[Bridge.Bridges];
            // On the way over a bridge it is still the island behind, and before the lake the first one.
            for (var i = 0; i < Bridge.Islands.Length; i++)
                if ((Player.transform.position - IslandPlace(i)).Flat().magnitude < IslandRadius) last.Here = i;
            if (!last.Solved && last.AcceptsInput && (Player.transform.position - IslandPlace(Bridge.LastIsland)).Flat().magnitude < IslandRadius - 0.3f) last.Set("arrived", 1);
        }

        protected override IEnumerator Introduction()
        {
            yield return Player.Play(new PlayerRig.Shot { From = new Vector3(-4f, 8f, -39f), To = new Vector3(-0.6f, 2.8f, -32f), LookFrom = new Vector3(3f, 7f, -8f), LookTo = new Vector3(0f, 2f, -11f), Seconds = 6.5f, Fov = 56f });
            Hud.Caption("Water, at last. It does not move, and neither does anything that crosses it.", 5.5f);
        }

        protected override void ShowRestoredWorld() => LightPortal(Puzzles.IsSolved(Bridge.Bridges));

        protected override IEnumerator Consequence(string id)
        {
            switch (id)
            {
                case Bridge.Pond:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(-1.4f, 2.4f, -17f), new Vector3(0f, 1.9f, -10.8f), 5f, new Vector3(1f, 0f, 1.4f), 56f);
                    break;
                case Bridge.Deck:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(3.6f, 3.4f, -5.6f), new Vector3(0f, 0.4f, 4f), 5.6f, new Vector3(-1.6f, 0.6f, 0f), 60f);
                    break;
                case Bridge.Bridges:
                    LightPortal(true);
                    yield return Player.Glance(new Vector3(0f, 2.3f, 27.2f), new Vector3(0f, 2.1f, 35.4f), 4.4f, new Vector3(0f, -0.2f, 1.6f), 56f);
                    break;
                case Bridge.Lamp:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(7.4f, 1.9f, -18.8f), new Vector3(9f, 1.4f, -22.2f), 3.2f, new Vector3(0.2f, 0f, -0.5f));
                    break;
            }
        }
    }
}
