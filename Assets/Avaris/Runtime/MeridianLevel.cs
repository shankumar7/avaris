using System.Collections;
using System.Linq;
using Avaris.Core;
using UnityEngine;

namespace Avaris
{
    /// <summary>Level 1-6: a clock as large as a square. Its wheels, its watches and its light close the first chapter.</summary>
    public sealed class MeridianLevel : LevelScene
    {
        public override string Id => Meridian.LevelId;
        public override Track Music => Track.Meridian;

        static readonly Vector3 Centre = Meridian.Centre.ToUnity();
        static readonly Vector3 Morning = new Vector3(-0.68f, -0.6f, 0.42f), Noon = new Vector3(0.03f, -1f, 0.06f);
        /// <summary>Metres of radius for each dot on a wheel.</summary>
        const float WheelScale = 0.085f;
        const float Tile = 0.95f;

        Light sun;
        Spot engine;
        readonly Transform[] wheels = new Transform[6];
        readonly bool[] onPeg = new bool[6];
        Transform rod, clockHand;
        GameObject chosenMark;
        int chosen = -1;
        float turn, handAngle;
        readonly StepMechanism[] mirrors = new StepMechanism[5];
        LineRenderer beam;
        GameObject sourceLight;
        readonly Transform[] tiles = new Transform[8];
        Vector3[] tileGoals;

        protected override void Build()
        {
            Desert.Build(transform);
            sun = Desert.Light(transform, Morning, new Color(1f, 0.88f, 0.7f), 2.1f, 0.15f);
            BuildSquare();
            BuildNeedle();
            BuildEngine();
            BuildWatches();
            BuildMirrors();
            BuildGate();
            BuildPicture();
            BuildPortal(new Vector3(0f, 2.15f, 20.4f));

            AddTablet("clock_wheels", new Vector3(-12.6f, 1.25f, -11.6f), new Vector3(2f, 0f, 4.2f), "engine", new[] { "zenith" }, 0, true);
            AddTablet("clock_teeth", new Vector3(-13.4f, 1.25f, -3.2f), new Vector3(2.8f, 0f, -4f), "engine", new[] { "twin" }, 0, true);
            AddTablet("watch_names", new Vector3(13.6f, 1.25f, -4f), new Vector3(-3f, 0f, 3f), "watch1", new[] { "night" }, 0, true);
            AddTablet("watch_early", Meridian.Around(45f, 13.6f).ToUnity() + Vector3.up * 1.25f, new Vector3(-1f, 0f, -1f), "watch3", new[] { "dawn", "zenith" }, 0, true);
            AddTablet("watch_late", Meridian.Around(-47f, 13.6f).ToUnity() + Vector3.up * 1.25f, new Vector3(1f, 0f, -1f), "watch6", new[] { "dusk", "night" }, 0, true);
            AddTablet("clock_light", new Vector3(5.6f, 1.25f, -17f), new Vector3(-2.8f, 0f, 3.2f), "plaza", new[] { "eye" }, 0, true);
            AddTablet("clock_truth", new Vector3(0f, 1.25f, Centre.z - 2.1f), Vector3.back, "plaza", new[] { "zenith" });

            var hand = new MeshBuilder().Of(Surface.Gold).At(new Vector3(0f, 0.05f, 0f), Quaternion.Euler(84f, 50f, 0f)).Ring(new Vector3(-0.24f, 0f, 0f), 0.05f, 0.1f, 0.04f, 18)
                .Block(new Vector3(0.06f, 0f, 0f), new Vector3(0.44f, 0.05f, 0.03f), 0.008f).Block(new Vector3(0.3f, 0f, 0f), new Vector3(0.1f, 0.12f, 0.03f), 0.01f);
            AddArtifact("short_hand", new Vector3(12f, 0.02f, 1.8f), hand, "watch1");
        }

        void BuildSquare()
        {
            var random = new System.Random(1606);
            float R(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            // The dial: one round floor with a groove for every watch.
            var floor = new MeshBuilder().Of(Surface.Pale).Lathe(new Vector3(0f, -0.3f, 0f), 64, new Vector2(15f, 0f), new Vector2(15f, 0.28f), new Vector2(14.9f, 0.32f), new Vector2(0f, 0.32f));
            floor.At(new Vector3(0f, 0.03f, 0f), Quaternion.Euler(90f, 0f, 0f)).Of(Surface.Gold).Ring(Vector3.zero, 11.7f, 11.82f, 0.03f, 96).Ring(Vector3.zero, 8.6f, 8.68f, 0.03f, 96).Of(Surface.Dark);
            for (var mark = 0; mark < 72; mark++)
            {
                var bearing = mark * 5f;
                var length = mark % 9 == 0 ? 1.1f : 0.5f;
                floor.At(Direction(bearing) * (11.6f - length * 0.5f) + Vector3.up * 0.025f, Quaternion.Euler(0f, bearing, 0f)).Block(Vector3.zero, new Vector3(mark % 9 == 0 ? 0.12f : 0.06f, 0.02f, length), 0.004f);
            }
            floor.Create("Dial floor", transform, true, Centre);

            var paving = new MeshBuilder().Of(Surface.Stone);
            for (var z = -31f; z < -17.4f; z += 1.7f)
                for (var x = -3.4f; x <= 3.5f; x += 1.7f)
                    paving.Block(new Vector3(x, R(-0.14f, -0.11f), z), new Vector3(1.67f, 0.24f, 1.67f), 0.03f);
            paving.Block(new Vector3(0f, -0.14f, -24f), new Vector3(8.6f, 0.2f, 15f), 0.01f); // Fills the joints.
            paving.Create("Way in", transform, true);

            var ruins = new MeshBuilder().Of(Surface.Stone);
            foreach (var side in new[] { -1f, 1f })
                foreach (var z in new[] { -29f, -24.4f, -19.8f })
                    ruins.At(new Vector3(side * 5.4f, -0.3f, z), Quaternion.Euler(R(-2f, 2f), R(0f, 40f), R(-2f, 2f)))
                        .Lathe(Vector3.zero, 10, new Vector2(0.95f, 0f), new Vector2(0.95f, 0.4f), new Vector2(0.72f, 0.5f), new Vector2(0.66f, R(2.4f, 5.2f)), new Vector2(0f, R(5.2f, 5.6f)));
            for (var i = 0; i < 40; i++)
            {
                var x = R(-23f, 23f);
                var z = R(-31f, 20f);
                if (new Vector2(x - Centre.x, z - Centre.z).magnitude < 18f || Mathf.Abs(x) < 7f) continue;
                var size = R(0.3f, 1.1f);
                ruins.At(new Vector3(x, Desert.Height(x, z) + size * 0.1f, z), Quaternion.Euler(R(-20f, 20f), R(0f, 360f), R(-20f, 20f)))
                    .Block(Vector3.zero, new Vector3(size * R(0.8f, 1.7f), size * R(0.5f, 0.9f), size), size * 0.12f);
            }
            ruins.Create("Ruins", transform, true);

            // The rings of the first temple stand on the horizon: this is where they were pointing.
            var far = new MeshBuilder().Of(Surface.Stone);
            foreach (var (x, z, scale, tilt) in new[] { (-190f, 210f, 1.1f, 32f), (90f, 330f, 1.6f, -12f), (240f, 120f, 0.9f, -58f) })
                far.At(new Vector3(x, 14f * scale, z), Quaternion.Euler(0f, tilt, 5f)).Ring(Vector3.zero, 17f * scale, 23f * scale, 6f * scale, 30, 60f, 385f);
            far.Create("Horizon", transform);
        }

        static Vector3 Direction(float bearing) => (Meridian.Around(bearing, 1f) - Meridian.Centre).ToUnity();

        /// <summary>The needle whose shadow the whole place was built to catch.</summary>
        void BuildNeedle()
        {
            var needle = new MeshBuilder().Of(Surface.Stone).Lathe(Vector3.zero, 24, new Vector2(2f, -0.2f), new Vector2(2f, 0.5f), new Vector2(1.75f, 0.62f), new Vector2(1.75f, 1.1f), new Vector2(1.5f, 1.2f), new Vector2(0f, 1.2f))
                .Of(Surface.Glaze).Lathe(new Vector3(0f, 1.2f, 0f), 24, new Vector2(1.4f, 0f), new Vector2(1.4f, 0.14f), new Vector2(0f, 0.14f)).Of(Surface.Pale);
            needle.Lathe(new Vector3(0f, 1.3f, 0f), 4, new Vector2(1.15f, 0f), new Vector2(0.62f, 9.6f), new Vector2(0f, 11f));
            needle.Of(Surface.Gold).Lathe(new Vector3(0f, 10.7f, 0f), 4, new Vector2(0.72f, 0f), new Vector2(0.66f, 0.24f), new Vector2(0f, 1.75f));
            needle.Create("Needle", transform, true, Centre);

            // A bronze hand that sweeps the floor once the wheels run.
            clockHand = new MeshBuilder().Of(Surface.Gold).Ring(Vector3.zero, 2.06f, 2.3f, 0.06f, 48).Block(new Vector3(0f, 5.1f, 0f), new Vector3(0.14f, 5.7f, 0.05f), 0.015f)
                .Ring(new Vector3(0f, 8.2f, 0f), 0.24f, 0.36f, 0.05f, 28).Create("Clock hand", transform, false, Centre + Vector3.up * 0.07f).transform;
            clockHand.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        // --- 1. The wheels

        /// <summary>Pegs from left to right. The second and the third are joined by a rod.</summary>
        static Vector3 Peg(int peg)
        {
            var first = Meridian.Train.Reach[0] * WheelScale;
            var second = Meridian.Train.Reach[1] * WheelScale;
            const float Between = 1.95f;
            var left = -(first + Between + second) * 0.5f;
            return new Vector3(left + new[] { 0f, first, first + Between, first + Between + second }[peg], 1.12f, -0.42f);
        }

        static Vector3 Seat(int wheel)
        {
            const float Gap = 0.16f;
            var numbers = Meridian.Train.Wheels;
            var x = -(numbers.Sum() * 2 * WheelScale + Gap * (numbers.Length - 1)) * 0.5f;
            for (var i = 0; i < wheel; i++) x += numbers[i] * 2 * WheelScale + Gap;
            return new Vector3(x + numbers[wheel] * WheelScale, -1.42f, -0.42f);
        }

        void BuildEngine()
        {
            var puzzle = Puzzles[Meridian.Wheels];
            engine = new Spot(new Vector3(-17f, 2.75f, -7.2f), Vector3.right);
            var station = AddStation("The First Wheel", engine, new Vector2(8.6f, 5.2f), 6.5f, "engine", 48f);
            var wall = new MeshBuilder().At(engine.Centre, engine.Facing).Of(Surface.Stone).Block(new Vector3(0f, 0f, 0.35f), new Vector3(9.2f, 6f, 0.9f), 0.1f)
                .Of(Surface.Dark).Block(new Vector3(0f, 1.12f, -0.12f), new Vector3(8.6f, 2.5f, 0.1f), 0.03f).Block(new Vector3(0f, -1.42f, -0.12f), new Vector3(8.6f, 2.4f, 0.1f), 0.03f)
                .Of(Surface.Glaze).Block(new Vector3(0f, 2.62f, -0.13f), new Vector3(8.4f, 0.16f, 0.08f), 0.02f).Of(Surface.Gold)
                // One day at the first peg, a night and a dawn at the last: many watches.
                .Glyph("zenith", new Vector3(-3.62f, 1.12f, -0.18f), 0.22f).Glyph("night", new Vector3(3.62f, 1.12f, -0.18f), 0.22f);
            for (var peg = 0; peg < 4; peg++)
            {
                var index = peg;
                wall.At(engine.At(Peg(peg).x, Peg(peg).y, -0.36f), engine.Facing).Of(Surface.Gold).Ring(Vector3.zero, 0.01f, 0.075f, 0.44f, 14);
                var part = Interactable.Create<Interactable>($"Peg {peg + 1}", transform, engine.At(Peg(peg).x, Peg(peg).y, -0.5f), new Vector3(1f, 2.1f, 0.7f));
                part.transform.localRotation = engine.Facing;
                part.Station = station;
                part.Used += () => UsePeg(puzzle, index);
                LockWith(puzzle, part);
            }
            wall.Create("Engine wall", transform, true);

            for (var i = 0; i < wheels.Length; i++)
            {
                var wheel = i;
                wheels[i] = WheelShape(Meridian.Train.Wheels[i]).Create($"Wheel {i + 1}", transform).transform;
                var part = Interactable.Create<Interactable>($"Seat {i + 1}", transform, engine.At(Seat(i).x, Seat(i).y, -0.5f), new Vector3(Mathf.Max(0.66f, Meridian.Train.Wheels[i] * 2 * WheelScale + 0.1f), 2.1f, 0.7f));
                part.transform.localRotation = engine.Facing;
                part.Station = station;
                part.Used += () =>
                {
                    if (onPeg[wheel]) return;
                    chosen = chosen == wheel ? -1 : wheel;
                    Sounds.Play(Sound.Tick, part.transform.position);
                    ShowWheels();
                };
                LockWith(puzzle, part);
            }
            chosenMark = new MeshBuilder().Of(Surface.Light).Block(Vector3.zero, new Vector3(0.5f, 0.07f, 0.08f), 0.015f).Create("Chosen wheel", transform);
            chosenMark.transform.localRotation = engine.Facing;
            rod = new MeshBuilder().Of(Surface.Gold).Block(Vector3.zero, new Vector3(Peg(2).x - Peg(1).x + 0.16f, 0.12f, 0.07f), 0.03f).Create("Rod", transform).transform;
            rod.localRotation = engine.Facing;
            AddReset(puzzle, station, engine.At(3.75f, 2.1f, -0.25f), engine.Facing);
            puzzle.Changed += _ => ShowWheels();
            puzzle.Restored += () =>
            {
                chosen = -1;
                ShowWheels();
            };
            Player.FocusChanged += () =>
            {
                chosen = -1;
                ShowWheels();
                if (Player.Station == station && puzzle.AcceptsInput) Hud.Lesson(Save, "wheels", "Tap a wheel, then a peg. Tap a wheel on a peg to take it off.");
            };
        }

        /// <summary>Four teeth for every dot, so that wheels which touch also mesh.</summary>
        static MeshBuilder WheelShape(int number)
        {
            var radius = number * WheelScale;
            var shape = new MeshBuilder().Of(number % 2 == 0 ? Surface.Stone : Surface.Pale).Ring(Vector3.zero, 0.08f, radius - 0.035f, 0.18f, Mathf.Max(16, number * 4)).Of(Surface.Gold);
            for (var tooth = 0; tooth < number * 4; tooth++)
            {
                var angle = 90f * tooth / number;
                var at = MeshBuilder.Clock(angle);
                shape.At(at * radius, Quaternion.AngleAxis(-angle, Vector3.forward)).Block(Vector3.zero, new Vector3(0.055f, 0.09f, 0.14f), 0.01f);
            }
            shape.At(Vector3.zero).Of(Surface.Dark);
            var circle = radius * (number > 4 ? 0.7f : 0.62f);
            for (var dot = 0; dot < number; dot++) shape.Disc(MeshBuilder.Clock(360f * dot / number) * circle + Vector3.back * 0.1f, number > 4 ? 0.055f : 0.045f, 12);
            return shape;
        }

        void UsePeg(Puzzle puzzle, int peg)
        {
            var pegs = puzzle.GetList("pegs");
            var at = engine.At(Peg(peg).x, Peg(peg).y);
            if (pegs[peg] != 0) pegs[peg] = 0;
            else if (chosen < 0)
            {
                Sounds.Play(Sound.Knock, at, 0.5f);
                return;
            }
            else if (!Meridian.Train.Fits(pegs, peg, chosen))
            {
                Sounds.Play(Sound.Knock, at);
                Hud.Caption("It does not fit beside the other wheel.");
                return;
            }
            else
            {
                pegs[peg] = chosen + 1;
                chosen = -1;
            }
            Sounds.Play(Sound.Settle, at);
            puzzle.Set("pegs", pegs);
        }

        void ShowWheels()
        {
            var pegs = Puzzles[Meridian.Wheels].GetList("pegs");
            for (var i = 0; i < wheels.Length; i++)
            {
                var peg = System.Array.IndexOf(pegs, i + 1);
                onPeg[i] = peg >= 0;
                var at = onPeg[i] ? Peg(peg) : Seat(i);
                wheels[i].localPosition = engine.At(at.x, at.y, at.z - (i == chosen ? 0.2f : 0f));
                if (!onPeg[i]) wheels[i].localRotation = engine.Facing;
            }
            chosenMark.SetActive(chosen >= 0);
            if (chosen >= 0) chosenMark.transform.localPosition = engine.At(Seat(chosen).x, -2.5f, -0.3f);
            TurnWheels(pegs);
        }

        void TurnWheels(int[] pegs)
        {
            var angles = new float[4];
            int Number(int peg) => pegs[peg] == 0 ? 0 : Meridian.Train.Wheels[pegs[peg] - 1];
            angles[0] = pegs[0] == 0 ? 0f : turn;
            // Half a tooth of offset lets the teeth of one wheel stand in the gaps of the other.
            if (Meridian.Train.Meshes(pegs, 0)) angles[1] = (45f - angles[0] * Number(0)) / Number(1);
            angles[2] = angles[1];
            if (Meridian.Train.Meshes(pegs, 1)) angles[3] = (45f - angles[2] * Number(2)) / Number(3);
            for (var peg = 0; peg < 4; peg++)
                if (pegs[peg] != 0) wheels[pegs[peg] - 1].localRotation = engine.Facing * Quaternion.AngleAxis(-angles[peg], Vector3.forward);
            var pin = MeshBuilder.Clock(angles[1]) * 0.15f;
            rod.localPosition = engine.At((Peg(1).x + Peg(2).x) * 0.5f + pin.x, Peg(1).y + pin.y, -0.6f);
        }

        // --- 2. The watches

        void BuildWatches()
        {
            var puzzle = Puzzles[Meridian.Watches];
            for (var i = 0; i < 8; i++)
            {
                var at = Meridian.Around(Meridian.PillarBearing(i), 13f).ToUnity();
                var facing = Quaternion.LookRotation((at - Centre).Flat());
                var pillar = new MeshBuilder().At(Vector3.zero, facing).Of(Surface.Stone).Block(new Vector3(0f, 0.42f, 0f), new Vector3(1.35f, 0.9f, 1.35f), 0.08f)
                    .Block(new Vector3(0f, 2.14f, 0f), new Vector3(1.35f, 0.24f, 1.35f), 0.06f).Lathe(new Vector3(0f, 2.24f, 0f), 8, new Vector2(0.5f, 0f), new Vector2(0.42f, 1.9f), new Vector2(0f, 2.4f))
                    .Of(Surface.Gold).Block(new Vector3(0f, 0.8f, -0.69f), new Vector3(0.5f, 0.05f, 0.06f), 0.01f);
                // The first pillar carries a mark, because a row can be read from two ends.
                if (i == 0) pillar.Disc(new Vector3(0f, 0.42f, -0.69f), 0.17f, 24);
                pillar.Create($"Watch pillar {i + 1}", transform, true, at);
                var drum = new MeshBuilder().Of(Surface.Pale).Block(Vector3.zero, new Vector3(1.1f, 1.1f, 1.1f), 0.09f).Of(Surface.Dark);
                for (var face = 0; face < 4; face++) drum.At(Vector3.zero, Quaternion.AngleAxis(-90f * face, Vector3.up)).Glyph(Glyphs.Hours[face], new Vector3(0f, 0f, -0.55f), 0.38f);
                var turning = drum.Create("Watch", transform, true, at + Vector3.up * 1.45f).transform;
                var part = Interactable.Create<StepMechanism>($"Turn watch {i + 1}", transform, at + Vector3.up * 1.4f, new Vector3(1.6f, 2.1f, 1.6f));
                part.Steps = 4;
                part.Radius = 0.62f;
                part.Reach = 4f;
                part.Approach = Graph[$"watch{i + 1}"];
                part.Present = value => turning.localRotation = facing * Quaternion.AngleAxis(90f * value, Vector3.up);
                Bind(puzzle, part, "row", i);
            }
        }

        // --- 3. The light

        void BuildMirrors()
        {
            var puzzle = Puzzles[Meridian.Light];
            MeshBuilder Foot() => new MeshBuilder().Of(Surface.Stone).Lathe(Vector3.zero, 10, new Vector2(0.62f, -0.1f), new Vector2(0.62f, 0.3f), new Vector2(0.3f, 0.42f), new Vector2(0.24f, 1.1f), new Vector2(0f, 1.14f));
            var from = Meridian.Source.ToUnity();
            Foot().Create("Source foot", transform, true, from.Flat());
            new MeshBuilder().Of(Surface.Gold).Ring(Vector3.zero, 0.5f, 0.66f, 0.2f, 32).Block(new Vector3(0f, -0.78f, 0f), new Vector3(0.14f, 0.4f, 0.14f), 0.03f).Create("Source ring", transform, false, from)
                .transform.localRotation = Quaternion.LookRotation(Meridian.Mirrors[0].ToUnity() - from);
            sourceLight = new MeshBuilder().Of(Surface.Light).Lathe(Vector3.zero, 12, new Vector2(0f, -0.34f), new Vector2(0.24f, -0.24f), new Vector2(0.34f, 0f), new Vector2(0.24f, 0.24f), new Vector2(0f, 0.34f)).Create("Source light", transform, false, from);
            beam = Beam("Long light", 0.08f);
            Air.AttachBeamDust(beam);
            var near = new[] { "east", "north_east", "north_west", "west", "south_west" };
            for (var i = 0; i < mirrors.Length; i++)
            {
                var mirror = i;
                var at = Meridian.Mirrors[i].ToUnity();
                var foot = Foot().Of(Surface.Dark);
                // One to five notches round the foot, in the order the light should pass.
                for (var face = 0; face < 4; face++)
                {
                    foot.At(Vector3.zero, Quaternion.AngleAxis(90f * face, Vector3.up));
                    for (var notch = 0; notch <= i; notch++) foot.Block(new Vector3((notch - i * 0.5f) * 0.12f, 0.12f, -0.6f), new Vector3(0.05f, 0.24f, 0.06f), 0.008f);
                }
                foot.Create($"Mirror foot {i + 1}", transform, true, at.Flat());
                var turning = new MeshBuilder().Of(Surface.Gold).Ring(Vector3.zero, 0.6f, 0.76f, 0.16f, 36).Block(new Vector3(0f, -0.86f, 0f), new Vector3(0.14f, 0.24f, 0.14f), 0.03f)
                    .Of(Surface.Dark).At(Vector3.zero, Quaternion.AngleAxis(180f, Vector3.up)).Disc(new Vector3(0f, 0f, -0.03f), 0.61f)
                    .At(Vector3.zero).Of(Surface.Mirror).Disc(new Vector3(0f, 0f, -0.03f), 0.61f).Create($"Mirror {i + 1}", transform, false, at).transform;
                var part = Interactable.Create<StepMechanism>($"Turn mirror {i + 1}", transform, at + Vector3.down * 0.2f, new Vector3(1.8f, 2.6f, 1.8f));
                part.Steps = Meridian.TurnSteps;
                part.Radius = 0.76f;
                part.Reach = 5f;
                part.Approach = Graph[near[i]];
                part.Present = value =>
                {
                    // Fronts are -Z, so the shape looks where it faces when +Z points away.
                    turning.rotation = Quaternion.LookRotation(-Meridian.Facing(mirror, value).ToUnity());
                    ShowBeam();
                };
                Bind(puzzle, part, "mirrors", i);
                mirrors[i] = part;
            }
        }

        void ShowBeam()
        {
            if (beam == null || mirrors.Any(m => m == null)) return;
            var lit = Puzzles.IsSolved(Meridian.Watches);
            sourceLight.SetActive(lit);
            beam.enabled = lit;
            if (!lit) return;
            var path = Meridian.TraceLight(mirrors.Select(m => m.Value).ToArray(), StopAtStone);
            beam.positionCount = path.Points.Count;
            beam.SetPositions(path.Points.Select(p => p.ToUnity()).ToArray());
        }

        void BuildGate()
        {
            var random = new System.Random(66);
            var walls = new MeshBuilder();
            foreach (var side in new[] { -1f, 1f })
            {
                walls.Of(Surface.Stone).Masonry(new Vector3(side * 6.4f, -0.2f, 15.8f), new Vector3(8.4f, 6f, 1.4f), 0.95f, 1.9f, random);
                walls.Of(Surface.Glaze).Block(new Vector3(side * 6.4f, 5.1f, 15.06f), new Vector3(8f, 0.26f, 0.08f), 0.02f);
                walls.Of(Surface.Stone).Block(new Vector3(side * 3f, 1.8f, 19.2f), new Vector3(0.9f, 4.2f, 5.6f), 0.06f);
            }
            walls.Block(new Vector3(0f, 5.2f, 15.8f), new Vector3(5.6f, 1.6f, 1.6f), 0.1f).Of(Surface.Gold).Glyph("zenith", new Vector3(0f, 5.2f, 15f), 0.5f);
            walls.Of(Surface.Stone).Block(new Vector3(0f, -0.12f, 17f), new Vector3(5.4f, 0.24f, 9f), 0.03f);
            walls.Create("North wall", transform, true);
            var gate = new MeshBuilder().Of(Surface.Pale).Block(new Vector3(0f, 0f, 0.5f), new Vector3(4.6f, 4.6f, 0.6f), 0.06f).Of(Surface.Gold).Ring(new Vector3(0f, -0.2f, 0.16f), 0.78f, 0.92f, 0.12f, 36)
                .Of(Surface.Light).Lathe(new Vector3(0f, -0.2f, 0f), 6, new Vector2(0f, -0.62f), new Vector2(0.36f, 0f), new Vector2(0f, 0.62f)).Of(Surface.Gold);
            for (var ray = 0; ray < 12; ray++)
            {
                var angle = ray * 30f;
                gate.At(new Vector3(0f, -0.2f, 0.18f) + MeshBuilder.Clock(angle) * 1.4f, Quaternion.AngleAxis(-angle, Vector3.forward)).Block(Vector3.zero, new Vector3(0.07f, 0.62f, 0.06f), 0.015f);
            }
            var slab = gate.Create("Noon gate", transform, true, new Vector3(0f, 2.2f, Meridian.Crystal.Z)).transform;
            AddDoor(Meridian.Light, slab, Vector3.down * 4.75f, 4.6f);
        }

        // --- Optional: the broken picture

        void BuildPicture()
        {
            var puzzle = Puzzles[Meridian.Picture];
            var spot = new Spot(new Vector3(16f, 2.2f, -9.4f), Vector3.left);
            var size = Tile * 3f;
            var station = AddStation("The Broken Sun", spot, new Vector2(size + 0.8f, size + 0.8f), 4.6f, "picture", 46f);
            var frame = new MeshBuilder().At(spot.Centre, spot.Facing).Of(Surface.Stone).Block(new Vector3(0f, 0f, 0.42f), new Vector3(size + 0.9f, size + 1.7f, 0.5f), 0.08f).Of(Surface.Dark).Block(new Vector3(0f, 0f, 0.14f), new Vector3(size, size, 0.1f), 0.01f).Of(Surface.Stone);
            foreach (var side in new[] { -1f, 1f })
                frame.Block(new Vector3(side * (size * 0.5f + 0.16f), 0f, 0.02f), new Vector3(0.32f, size + 0.64f, 0.4f), 0.04f).Block(new Vector3(0f, side * (size * 0.5f + 0.16f), 0.02f), new Vector3(size, 0.32f, 0.4f), 0.04f);
            frame.Block(new Vector3(0f, -2f, 0.36f), new Vector3(size + 0.9f, 0.8f, 0.8f), 0.05f);
            frame.Create("Picture frame", transform, true);

            Vector3 Place(int place) => new Vector3((place % 3 - 1) * Tile, (1 - place / 3) * Tile, -0.02f);
            tileGoals = new Vector3[8];
            for (var i = 0; i < 8; i++) tiles[i] = TileShape(i, new Vector3(-Place(i).x, -Place(i).y, 0f)).Create($"Tile {i + 1}", transform).transform;
            foreach (var tile in tiles) tile.localRotation = spot.Facing;
            for (var place = 0; place < 9; place++)
            {
                var index = place;
                var part = Interactable.Create<Interactable>($"Picture place {place + 1}", transform, spot.At(Place(place).x, Place(place).y, -0.1f), new Vector3(Tile, Tile, 0.3f));
                part.transform.localRotation = spot.Facing;
                part.Station = station;
                part.Used += () =>
                {
                    var next = Meridian.Tiles.Slide(puzzle.GetList("tiles"), index);
                    Sounds.Play(next == null ? Sound.Knock : Sound.Slide, part.transform.position, 0.5f);
                    if (next != null) puzzle.Set("tiles", next);
                };
                LockWith(puzzle, part);
            }
            void Aim()
            {
                var state = puzzle.GetList("tiles");
                for (var i = 0; i < 8; i++)
                {
                    var at = Place(System.Array.IndexOf(state, i));
                    tileGoals[i] = spot.At(at.x, at.y, at.z);
                }
            }
            puzzle.Changed += _ => Aim();
            puzzle.Restored += () =>
            {
                Aim();
                for (var i = 0; i < 8; i++) tiles[i].localPosition = tileGoals[i];
            };
            AddReset(puzzle, station, spot.At(-size * 0.5f - 0.16f, size * 0.5f + 0.2f, -0.24f), spot.Facing);
            BuildNiche(Meridian.Picture, "held_noon", new Vector3(16.2f, 0f, -14.8f), Vector3.left, "picture");
        }

        /// <summary>One ninth of a sun with rays. The middle of the whole picture is given from the middle of the tile.</summary>
        static MeshBuilder TileShape(int index, Vector3 middle)
        {
            var shape = new MeshBuilder().Of(Surface.Pale).Block(Vector3.zero, new Vector3(Tile - 0.03f, Tile - 0.03f, 0.2f), 0.03f);
            var column = index % 3 - 1;
            var row = 1 - index / 3;
            middle += Vector3.back * 0.1f;
            if (index == 4) shape.Of(Surface.Gold).Disc(middle + Vector3.back * 0.01f, 0.36f, 32).Of(Surface.Dark).Glyph("eye", middle + Vector3.back * 0.012f, 0.22f);
            else
            {
                var bearing = Mathf.Atan2(column, row) * Mathf.Rad2Deg;
                // A circle as wide as a tile crosses each outer tile once: the middle ones for 60 degrees, the corners for 30.
                var half = column == 0 || row == 0 ? 28.5f : 13.5f;
                shape.Of(Surface.Glaze).Ring(middle, Tile * 0.96f, Tile * 1.06f, 0.05f, 12, bearing - half, bearing + half);
                var reach = column == 0 || row == 0 ? 1.27f : 1.32f;
                var length = column == 0 || row == 0 ? 0.24f : 0.3f;
                shape.Of(Surface.Gold).At(middle + MeshBuilder.Clock(bearing) * (reach * Tile), Quaternion.AngleAxis(-bearing, Vector3.forward)).Block(Vector3.zero, new Vector3(0.09f, length, 0.05f), 0.012f).At(Vector3.zero);
                // The inner end of the ray, up to the sun.
                shape.At(middle + MeshBuilder.Clock(bearing) * (0.76f * Tile), Quaternion.AngleAxis(-bearing, Vector3.forward)).Block(Vector3.zero, new Vector3(0.09f, 0.2f, 0.05f), 0.012f).At(Vector3.zero);
            }
            // The dots stand in the lower left corner, in rows of four.
            shape.Of(Surface.Dark);
            for (var dot = 0; dot <= index; dot++) shape.Disc(new Vector3(-0.38f + dot % 4 * 0.09f, -0.38f + dot / 4 * 0.09f, -0.107f), 0.03f, 10);
            return shape;
        }

        // --- What happens

        protected override void Animate()
        {
            var pegs = Puzzles[Meridian.Wheels].GetList("pegs");
            if (pegs[0] != 0)
            {
                turn += Time.deltaTime * 15f;
                TurnWheels(pegs);
            }
            if (Puzzles.IsSolved(Meridian.Wheels))
            {
                handAngle += Time.deltaTime * 4f;
                clockHand.localRotation = Quaternion.Euler(0f, handAngle, 0f) * Quaternion.Euler(90f, 0f, 0f);
            }
            for (var i = 0; i < tiles.Length; i++) tiles[i].localPosition = Vector3.Lerp(tiles[i].localPosition, tileGoals[i], 1f - Mathf.Exp(-14f * Time.deltaTime));
        }

        protected override IEnumerator Introduction()
        {
            yield return Player.Play(new PlayerRig.Shot { From = new Vector3(-9f, 12f, -34f), To = new Vector3(-1f, 6.5f, -33f), LookFrom = Centre + Vector3.up * 2f, LookTo = Centre + Vector3.up * 3f, Seconds = 7f, Fov = 56f });
            Hud.Caption("A clock as large as a square. It has not stopped. It was stopped.", 5f);
        }

        protected override void ShowRestoredWorld()
        {
            var done = Puzzles.IsSolved(Meridian.Light);
            LightPortal(done);
            ShowBeam();
            if (done) sun.transform.rotation = Quaternion.LookRotation(Noon);
        }

        /// <summary>The morning runs on to noon, and every shadow in the square draws in.</summary>
        IEnumerator RiseToNoon(float seconds)
        {
            for (var t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                sun.transform.rotation = Quaternion.LookRotation(Vector3.Lerp(Morning, Noon, Mathf.SmoothStep(0f, 1f, t)));
                yield return null;
            }
            sun.transform.rotation = Quaternion.LookRotation(Noon);
        }

        protected override IEnumerator Consequence(string id)
        {
            switch (id)
            {
                case Meridian.Wheels:
                    yield return Player.Glance(new Vector3(-9f, 6f, -14f), Centre + Vector3.up, 4f, new Vector3(1.4f, 0.6f, -0.6f), 58f);
                    break;
                case Meridian.Watches:
                    ShowBeam();
                    Sounds.Play(Sound.Beam, Meridian.Source.ToUnity());
                    yield return Player.Glance(new Vector3(-3.4f, 3f, -21.4f), new Vector3(3f, 1.8f, -10f), 3.8f, new Vector3(0.8f, 0f, 0.8f), 56f);
                    break;
                case Meridian.Light:
                    StartCoroutine(RiseToNoon(5f));
                    yield return Player.Glance(new Vector3(-8f, 9f, -15f), Centre + Vector3.up * 1.5f, 5.4f, new Vector3(2f, 1f, 0f), 60f);
                    LightPortal(true);
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(0f, 2.4f, 7.4f), new Vector3(0f, 2f, 17f), 5f, new Vector3(0f, -0.2f, 1.8f), 56f);
                    break;
                case Meridian.Picture:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(11.4f, 2f, -13.4f), new Vector3(16.2f, 1.4f, -14.8f), 3f, new Vector3(0.4f, 0f, -0.2f));
                    break;
            }
        }
    }
}
