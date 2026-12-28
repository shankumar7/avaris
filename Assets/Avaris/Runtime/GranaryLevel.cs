using System.Collections;
using System.Linq;
using Avaris.Core;
using UnityEngine;
using Granary = Avaris.Core.GranaryOfHours;

namespace Avaris
{
    /// <summary>Level 1-4: a yard between grain towers, after sunset, where sand does the work.</summary>
    public sealed class GranaryLevel : LevelScene
    {
        public override string Id => Granary.LevelId;
        public override Track Music => Track.Granary;

        const float Measure = 0.26f;
        static readonly Vector3 VesselRow = new Vector3(0f, 0.55f, 0f);
        readonly Transform[] sand = new Transform[3];
        readonly GameObject[] chosenMarks = new GameObject[3];
        readonly float[] shown = new float[3];
        int chosen = -1;
        LineRenderer stream;
        readonly StepMechanism[] rings = new StepMechanism[4];

        protected override void Build()
        {
            Desert.Build(transform);
            Desert.Light(transform, new Vector3(0.72f, -0.62f, 0.5f), Desert.Granary);
            BuildYard();
            BuildVessels();
            BuildChannels();
            BuildDial();
            var jars = new Spot(new Vector3(12.3f, 2.25f, 1f), Vector3.left);
            BuildFrame(Puzzles[Granary.Jars], Granary.Stack, jars, 0.56f, "jars", true);
            BuildNiche(Granary.Jars, "last_harvest", new Vector3(11f, 0f, 5.2f), Vector3.left, "riddle_gate");
            BuildPortal(new Vector3(0f, 2.15f, 20f));

            AddTablet("grain_even", new Vector3(3.6f, 1.25f, -8.2f), new Vector3(-0.45f, 0f, -0.9f), "hoppers", new[] { "dawn", "night" }, 0, true);
            AddTablet("grain_channels", new Vector3(-11.6f, 1.25f, -4.6f), new Vector3(0.9f, 0f, 0.44f), "west", new[] { "mountain" }, 0, true);
            AddTablet("grain_rings", new Vector3(4.4f, 1.5f, 13.28f), Vector3.back, "rings", new[] { "spiral" });
            AddTablet("riddle_seed", new Vector3(-8.9f, 1.25f, -23f), new Vector3(0.78f, 0f, 0.62f), "riddle_seed", new string[0], 1, true);
            AddTablet("riddle_water", new Vector3(10.6f, 1.25f, -14f), Vector3.left, "riddle_water", new string[0], 2, true);
            AddTablet("riddle_star", new Vector3(-10.8f, 1.25f, 8.4f), Vector3.right, "riddle_star", new string[0], 3, true);
            AddTablet("riddle_gate", new Vector3(10.8f, 1.25f, 9.4f), Vector3.left, "riddle_gate", new string[0], 4, true);

            var jar = new MeshBuilder().Of(Surface.Glaze).Lathe(Vector3.zero, 12, new Vector2(0f, 0f), new Vector2(0.12f, 0f), new Vector2(0.22f, 0.18f), new Vector2(0.18f, 0.36f), new Vector2(0.1f, 0.42f), new Vector2(0.1f, 0.48f))
                .Of(Surface.Pale).Lathe(new Vector3(0f, 0.48f, 0f), 12, new Vector2(0.13f, 0f), new Vector2(0.12f, 0.05f), new Vector2(0f, 0.06f));
            AddArtifact("seed_jar", new Vector3(17.2f, Desert.Height(17.2f, -9.8f) + 0.01f, -9.8f), jar, "silo");
        }

        void BuildYard()
        {
            var random = new System.Random(1404);
            float R(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            var towers = new MeshBuilder();
            foreach (var (x, z, radius, height) in new[] { (-15.5f, 14f, 3.6f, 10f), (15.8f, 15f, 4f, 12f), (-16.5f, -14f, 3.8f, 9f), (18f, -3.4f, 3.4f, 9.5f), (20f, -17f, 4f, 11f), (-19f, 1f, 3.4f, 11.5f), (-10.5f, -31f, 3.2f, 8f), (11f, -30f, 3.6f, 9f) })
            {
                towers.At(new Vector3(x, -0.4f, z)).Of(Surface.Stone).Lathe(Vector3.zero, 18, new Vector2(radius, 0f), new Vector2(radius * 0.94f, height * 0.45f), new Vector2(radius * 0.86f, height));
                towers.Of(Surface.Glaze).Lathe(new Vector3(0f, height, 0f), 18, new Vector2(radius * 0.9f, 0f), new Vector2(radius * 0.9f, 0.3f), new Vector2(radius * 0.86f, 0.3f));
                towers.Of(Surface.Pale).Lathe(new Vector3(0f, height + 0.3f, 0f), 18, new Vector2(radius * 0.86f, 0f), new Vector2(radius * 0.6f, height * 0.16f), new Vector2(0f, height * 0.24f));
                ContactShadow.Place(transform, new Vector3(x, Desert.Height(x, z), z), radius * 1.28f, radius * 1.28f, 0.85f);
            }
            towers.Create("Towers", transform, true);

            var ground = new MeshBuilder();
            for (var z = -31f; z < 21.5f; z += 1.75f)
                for (var x = -10.5f; x < 11f; x += 1.75f)
                {
                    if (random.NextDouble() < 0.07 && Mathf.Abs(x) > 2f) continue; // Sand has taken a few.
                    ground.Of(Mathf.Abs(x) < 1f ? Surface.Pale : Surface.Stone).Block(new Vector3(x, R(-0.13f, -0.1f), z), new Vector3(1.72f, 0.24f, 1.72f), 0.03f);
                }
            ground.Of(Surface.Stone).Block(new Vector3(0f, -0.13f, -4.7f), new Vector3(22f, 0.2f, 54f), 0.01f); // Fills the joints.
            ground.Create("Yard", transform, true);

            var walls = new MeshBuilder();
            foreach (var side in new[] { -1f, 1f })
            {
                walls.At(Vector3.zero).Masonry(new Vector3(side * 7.6f, -0.2f, 14f), new Vector3(10f, 6.2f, 1.2f), 0.95f, 1.9f, random);
                walls.At(new Vector3(side * 13f, -0.2f, 1f), Quaternion.Euler(0f, 90f, 0f)).Masonry(Vector3.zero, new Vector3(6.6f, 5f, 1f), 0.95f, 1.7f, random);
                walls.At(Vector3.zero).Of(Surface.Stone).Block(new Vector3(side * 4.4f, 1.8f, 18.6f), new Vector3(0.8f, 4f, 8f), 0.06f);
            }
            walls.Block(new Vector3(0f, 5.65f, 14f), new Vector3(5.6f, 0.9f, 1.4f), 0.08f);
            walls.Of(Surface.Glaze).Block(new Vector3(0f, 5.65f, 13.27f), new Vector3(4.6f, 0.26f, 0.08f), 0.02f);
            walls.Create("Yard walls", transform, true);
        }

        // --- 1. Three Vessels

        static float Column(int vessel) => (vessel - 1) * 2.1f;

        void BuildVessels()
        {
            var puzzle = Puzzles[Granary.Hoppers];
            var station = AddStation("Vessels", new Vector3(0f, 2f, 0f), new Vector3(6.6f, 4f, 1.8f), new Vector3(0f, 2.6f, -6.6f), new Vector3(0f, 2.25f, 0f), "hoppers", 50f);
            var frame = new MeshBuilder().Of(Surface.Stone).Block(new Vector3(0f, 0.2f, 0f), new Vector3(7f, 0.7f, 1.7f), 0.08f);
            for (var i = 0; i < 3; i++)
            {
                var vessel = i;
                var x = Column(i);
                var tall = Granary.Measures.Capacity[i] * Measure;
                frame.At(VesselRow + new Vector3(x, 0f, 0f)).Of(Surface.Dark).Block(new Vector3(0f, tall * 0.5f, 0.42f), new Vector3(1.24f, tall, 0.1f), 0.01f).Of(Surface.Glaze);
                foreach (var side in new[] { -1f, 1f }) frame.Block(new Vector3(side * 0.72f, tall * 0.5f + 0.08f, 0f), new Vector3(0.22f, tall + 0.16f, 1f), 0.04f);
                for (var mark = 1; mark <= Granary.Measures.Capacity[i]; mark++)
                {
                    var goal = Granary.SandGoal[i] == mark;
                    frame.Of(goal ? Surface.Gold : Surface.Pale).Block(new Vector3(0.72f, mark * Measure, -0.51f), new Vector3(goal ? 0.24f : 0.12f, goal ? 0.06f : 0.025f, 0.04f), 0.006f);
                    if (goal) frame.Block(new Vector3(-0.72f, mark * Measure, -0.51f), new Vector3(0.24f, 0.06f, 0.04f), 0.006f);
                }
                sand[i] = new MeshBuilder().Of(Surface.Sand).Block(new Vector3(0f, 0.5f, 0f), new Vector3(1.2f, 1f, 0.72f), 0.001f).Create($"Sand {i + 1}", transform, false, VesselRow + new Vector3(x, 0f, 0f)).transform;
                chosenMarks[i] = new MeshBuilder().Of(Surface.Light).Block(Vector3.zero, new Vector3(1.24f, 0.08f, 0.1f), 0.01f).Create("Chosen", transform, false, VesselRow + new Vector3(x, tall + 0.2f, -0.45f));
                chosenMarks[i].SetActive(false);
                var part = Interactable.Create<Interactable>($"Vessel {i + 1}", transform, VesselRow + new Vector3(x, tall * 0.5f, 0f), new Vector3(1.8f, tall + 0.6f, 1.3f));
                part.Station = station;
                part.Used += () => Choose(puzzle, vessel);
                LockWith(puzzle, part);
            }
            frame.Create("Vessels", transform, true);
            stream = Beam("Pouring sand", 0.16f);
            stream.startColor = stream.endColor = new Color(0.88f, 0.66f, 0.42f, 1f);
            stream.positionCount = 3;
            AddReset(puzzle, station, new Vector3(3.15f, 0.32f, -0.88f), Quaternion.identity);
            puzzle.Restored += () =>
            {
                Unchoose();
                for (var i = 0; i < 3; i++) shown[i] = puzzle.GetList("sand")[i];
                ShowSand();
            };
            Player.FocusChanged += () =>
            {
                Unchoose();
                if (Player.Station == station) Hud.Lesson(Save, "vessels", "Tap a vessel to pour from, then one to pour into.");
            };
        }

        void Unchoose()
        {
            chosen = -1;
            foreach (var mark in chosenMarks) mark.SetActive(false);
        }

        void Choose(Puzzle puzzle, int vessel)
        {
            var levels = puzzle.GetList("sand");
            var from = chosen;
            Unchoose();
            if (from == vessel) return;
            if (from < 0)
            {
                if (levels[vessel] == 0)
                {
                    Sounds.Play(Sound.Knock, sand[vessel].position, 0.5f);
                    return;
                }
                chosen = vessel;
                chosenMarks[vessel].SetActive(true);
                Sounds.Play(Sound.Tick, sand[vessel].position);
                return;
            }
            var next = Granary.Measures.Pour(levels, from, vessel);
            if (next.SequenceEqual(levels))
            {
                Sounds.Play(Sound.Knock, sand[vessel].position, 0.5f);
                return;
            }
            Sounds.Play(Sound.Pour, sand[vessel].position);
            StartCoroutine(Stream(from, vessel));
            puzzle.Set("sand", next);
        }

        IEnumerator Stream(int from, int to)
        {
            Vector3 Mouth(int vessel) => VesselRow + new Vector3(Column(vessel), Granary.Measures.Capacity[vessel] * Measure + 0.12f, -0.1f);
            Vector3 a = Mouth(from), b = Mouth(to);
            var top = Vector3.Lerp(a, b, 0.5f);
            top.y = Mathf.Max(a.y, b.y) + 0.5f;
            stream.SetPositions(new[] { a, top, b });
            stream.enabled = true;
            yield return new WaitForSeconds(0.7f);
            stream.enabled = false;
        }

        void ShowSand()
        {
            for (var i = 0; i < 3; i++) sand[i].localScale = new Vector3(1f, Mathf.Max(shown[i] * Measure, 0.004f), 1f);
        }

        protected override void Animate()
        {
            var levels = Puzzles[Granary.Hoppers].GetList("sand");
            for (var i = 0; i < 3; i++) shown[i] = Mathf.Abs(shown[i] - levels[i]) < 0.01f ? levels[i] : Ease(shown[i], levels[i], 5f);
            ShowSand();
        }

        // --- 2. The Channels

        void BuildChannels()
        {
            const float Cell = 0.78f;
            var puzzle = Puzzles[Granary.Channels];
            var spot = new Spot(new Vector3(-12.36f, 2.2f, 1f), Vector3.right);
            var station = AddStation("Channels", spot, new Vector2(4.6f, 4.2f), 5.2f, "channels", 48f);
            float X(int column) => (column - (Granary.Columns - 1) * 0.5f) * Cell;
            float Y(int row) => ((Granary.Rows - 1) * 0.5f - row) * Cell;
            var wall = new MeshBuilder().At(spot.Centre, spot.Facing).Of(Surface.Dark).Block(new Vector3(0f, 0f, 0.1f), new Vector3(Granary.Columns * Cell + 0.3f, Granary.Rows * Cell + 0.3f, 0.12f), 0.02f)
                .Of(Surface.Gold).Block(new Vector3(X(Granary.Inlet), Y(-1) + 0.1f, 0f), new Vector3(0.24f, 0.44f, 0.16f), 0.03f);
            var mouths = new GameObject[Granary.Outlets.Length];
            for (var i = 0; i < mouths.Length; i++)
            {
                var at = new Vector3(X(Granary.Outlets[i]), Y(Granary.Rows) + 0.1f, 0f);
                wall.Of(Surface.Gold).Block(at, new Vector3(0.36f, 0.3f, 0.16f), 0.04f);
                mouths[i] = new MeshBuilder().At(spot.Centre, spot.Facing).Of(Surface.Light).Block(at, new Vector3(0.24f, 0.36f, 0.2f), 0.04f).Create("Mouth", transform);
            }
            wall.Create("Channel wall", transform, true);

            var full = new GameObject[Granary.TileEnds.Length];
            for (var i = 0; i < Granary.TileEnds.Length; i++)
            {
                var at = spot.At(X(i % Granary.Columns), Y(i / Granary.Columns), -0.02f);
                var turning = new MeshBuilder().Of(Surface.Stone).Ring(Vector3.zero, 0.3f, 0.365f, 0.12f, 24).Disc(new Vector3(0f, 0f, -0.02f), 0.31f, 24).Create("Tile", transform, false, at).transform;
                foreach (var carrying in new[] { false, true })
                {
                    var channel = new MeshBuilder().Of(carrying ? Surface.Light : Surface.Dark);
                    var raise = carrying ? -0.075f : -0.065f;
                    channel.Disc(new Vector3(0f, 0f, raise - 0.02f), 0.09f, 14);
                    for (var end = 0; end < 4; end++)
                    {
                        if ((Granary.TileEnds[i] & (1 << end)) == 0) continue; // North, east, south, west: with the clock.
                        channel.At(Vector3.zero, Quaternion.AngleAxis(-90f * end, Vector3.forward)).Block(new Vector3(0f, 0.18f, raise), new Vector3(carrying ? 0.13f : 0.15f, 0.36f, 0.04f), 0.008f);
                        channel.At(Vector3.zero);
                    }
                    var drawn = channel.Create(carrying ? "Sand in channel" : "Channel", turning);
                    if (carrying) full[i] = drawn;
                }
                var part = Interactable.Create<StepMechanism>($"Turn tile {i + 1}", transform, at, new Vector3(Cell, Cell, 0.3f));
                part.transform.localRotation = spot.Facing;
                part.Steps = 4;
                part.HowToTurn = StepMechanism.Grip.Disc;
                part.Clockwise = true;
                part.Pivot = turning;
                part.Station = station;
                part.Present = value => turning.localRotation = spot.Facing * Quaternion.AngleAxis(-90f * value, Vector3.forward);
                Bind(puzzle, part, "tiles", i);
            }
            void Show()
            {
                var turns = puzzle.GetList("tiles");
                var carrying = puzzle.Available ? Granary.Carrying(turns) : new bool[turns.Length];
                for (var i = 0; i < full.Length; i++) full[i].SetActive(carrying[i]);
                for (var i = 0; i < mouths.Length; i++) mouths[i].SetActive(puzzle.Available && Granary.Delivers(turns, Granary.Outlets[i]));
            }
            puzzle.Changed += _ => Show();
            puzzle.Restored += Show;
            puzzle.AvailabilityChanged += Show;
        }

        // --- 3. Rings That Lean

        void BuildDial()
        {
            var puzzle = Puzzles[Granary.Rings];
            var centre = new Vector3(0f, 2.55f, 13.35f);
            var slab = new MeshBuilder().Of(Surface.Pale).Block(Vector3.zero, new Vector3(5.2f, 5.2f, 0.6f), 0.05f)
                .Of(Surface.Gold).Block(new Vector3(0f, 2.3f, -0.36f), new Vector3(0.14f, 0.3f, 0.12f), 0.03f).Of(Surface.Dark).Disc(new Vector3(0f, 0f, -0.31f), 0.3f)
                .Create("Granary gate", transform, true, new Vector3(0f, 2.55f, 13.8f)).transform;
            AddDoor(Granary.Rings, slab, Vector3.down * 5.3f, 6f);
            var station = AddStation("Rings", centre, new Vector3(4.8f, 4.8f, 0.6f), new Vector3(0f, 2.5f, 8.1f), centre, "rings", 50f);
            var built = BuildRings(slab, centre, station, new[] { 2.06f, 1.62f, 1.18f, 0.74f }, 0.4f, Granary.RingShows, 0.165f);
            for (var i = 0; i < 4; i++)
            {
                var ring = i;
                rings[i] = built[i];
                rings[i].Stepped += step =>
                {
                    var before = puzzle.GetList("rings");
                    var after = Granary.Gears.Turn(before, ring, step - before[ring]);
                    for (var other = 0; other < 4; other++)
                        if (other != ring) rings[other].Glide(after[other]);
                    puzzle.Set("rings", after);
                    Hud.Lesson(Save, "joined_rings", "The rings are joined: when you turn one, another one turns with it.");
                };
                puzzle.Restored += () => rings[ring].Jump(puzzle.GetList("rings")[ring]);
                LockWith(puzzle, rings[i]);
            }
            RetireWith(puzzle, station);
        }

        // --- What happens

        protected override IEnumerator Introduction()
        {
            yield return Player.Play(new PlayerRig.Shot { From = new Vector3(7f, 9f, -38f), To = new Vector3(1.5f, 3.2f, -33f), LookFrom = new Vector3(0f, 4f, 0f), LookTo = new Vector3(0f, 2f, 0f), Seconds = 6f, Fov = 54f });
            Hud.Caption("Towers of grain, sealed and full. Nobody plans a famine this carefully.", 5f);
        }

        protected override void ShowRestoredWorld() => LightPortal(Puzzles.IsSolved(Granary.Rings));

        protected override IEnumerator Consequence(string id)
        {
            switch (id)
            {
                case Granary.Hoppers:
                    yield return Player.Glance(new Vector3(-6f, 2.6f, -2.4f), new Vector3(-12.4f, 2.4f, 1f), 3.4f, new Vector3(-0.8f, 0f, 0.8f), 56f);
                    break;
                case Granary.Channels:
                    yield return Player.Glance(new Vector3(-2.6f, 2.4f, 5.4f), new Vector3(0f, 2.6f, 13.8f), 3.4f, new Vector3(1.2f, 0f, 0.8f), 56f);
                    break;
                case Granary.Rings:
                    LightPortal(true);
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(0f, 2.6f, 5.6f), new Vector3(0f, 2.2f, 16f), 6.4f, new Vector3(0f, -0.3f, 2.4f), 56f);
                    break;
                case Granary.Jars:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(6.8f, 2f, 3.6f), new Vector3(11.6f, 1.4f, 5.2f), 3f, new Vector3(0.6f, 0f, 0.4f));
                    break;
            }
        }
    }
}
