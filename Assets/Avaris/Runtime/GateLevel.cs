using System;
using System.Collections;
using System.Linq;
using Avaris.Core;
using UnityEngine;
using Gate = Avaris.Core.GateOfAwakening;

namespace Avaris
{
    /// <summary>
    /// Level 1-1. Builds the mechanisms, connects them to the rules in <see cref="GateOfAwakening"/>, and shows
    /// what each solution changes. It holds no rules of its own.
    /// </summary>
    public sealed class GateLevel : LevelScene
    {
        public override string Id => Gate.LevelId;
        public override Track Music => Track.Gate;

        Transform daisLid, gateSlab, lensInHeliostat;
        GameObject floorWriting;
        Pickup lens;
        LineRenderer beam, crystalBeam;
        readonly StepMechanism[] turners = new StepMechanism[3];
        readonly Transform[] singingStones = new Transform[5];

        protected override void Build()
        {
            GateScenery.Build(transform);
            BuildHours();
            BuildWeights();
            BuildSun();
            BuildDial();
            BuildSingingStones();
            BuildDiscoveries();
        }

        protected override IEnumerator Introduction()
        {
            yield return Player.Play(
                new PlayerRig.Shot { From = new Vector3(-46f, 21f, -70f), To = new Vector3(-28f, 13f, -56f), LookFrom = new Vector3(0f, 7f, 14f), LookTo = new Vector3(0f, 6f, 14f), Seconds = 6f, Fov = 46f },
                new PlayerRig.Shot { From = new Vector3(3f, 0.5f, -26f), To = new Vector3(1f, 1.6f, -33f), LookFrom = new Vector3(0f, 8f, 14f), LookTo = new Vector3(0f, 6f, 14f), Seconds = 5f, Fov = 54f });
            Hud.Lesson(Save, "look", "Drag to look around. Tap the ground to walk.");
        }

        static readonly Vector3 DaisRise = Vector3.up * 1.05f;

        // --- 1. The Four Hours

        void BuildHours()
        {
            var puzzle = Puzzles[Gate.Hours];
            for (var i = 0; i < 4; i++)
            {
                var at = Gate.Pillars[i].ToUnity();
                var toPath = at.x > 0f ? Vector3.left : Vector3.right;
                var facing = Quaternion.LookRotation(-toPath); // Shapes show their front to -Z.
                var pillar = new MeshBuilder().At(Vector3.zero, facing)
                    .Block(new Vector3(0f, 0.45f, 0f), new Vector3(1.9f, 1.1f, 1.9f), 0.08f)
                    .Block(new Vector3(0f, 2.62f, 0f), new Vector3(1.5f, 0.3f, 1.5f), 0.06f)
                    .Lathe(new Vector3(0f, 2.77f, 0f), 8, new Vector2(0.62f, 0f), new Vector2(0.5f, 2.3f + i * 0.35f), new Vector2(0f, 2.9f + i * 0.35f));
                pillar.Of(Surface.Gold).Block(new Vector3(0f, 1.06f, -0.9f), new Vector3(0.5f, 0.05f, 0.12f), 0.01f);
                for (var notch = 0; notch <= i; notch++)
                    pillar.Of(Surface.Dark).Block(new Vector3((notch - i * 0.5f) * 0.24f, 0.55f, -0.95f), new Vector3(0.09f, 0.42f, 0.05f), 0.01f);
                pillar.Create($"Pillar {i + 1}", transform, true, at);

                var drum = new MeshBuilder().Of(Surface.Pale).Block(Vector3.zero, new Vector3(1.36f, 1.36f, 1.36f), 0.1f).Of(Surface.Dark);
                for (var face = 0; face < 4; face++)
                {
                    drum.At(Vector3.zero, Quaternion.AngleAxis(-90f * face, Vector3.up));
                    drum.Glyph(Glyphs.Hours[face], new Vector3(0f, 0f, -0.68f), 0.46f);
                }
                var turning = drum.Create("Drum", transform, true, at + Vector3.up * 1.78f).transform;

                var part = Interactable.Create<StepMechanism>($"Turn pillar {i + 1}", transform, at + Vector3.up * 1.5f, new Vector3(1.9f, 2.6f, 1.9f));
                part.Steps = 4;
                part.Reach = 5.6f;
                part.Radius = 0.75f;
                part.Approach = Graph[at.z < -17f ? "pillars_south" : "pillars_north"];
                part.Present = value => turning.localRotation = facing * Quaternion.AngleAxis(90f * value, Vector3.up);
                Bind(puzzle, part, "pillars", i);
            }

            // The fallen slab that explains them: the sun's course over four marked pillars.
            var stelaAt = new Vector3(-4.2f, 0.75f, -29.4f);
            var leaning = Quaternion.LookRotation(stelaAt - new Vector3(-1.6f, 1.6f, -31f)) * Quaternion.Euler(12f, 0f, 0f);
            var stela = new MeshBuilder().Of(Surface.Pale).Block(Vector3.zero, new Vector3(3.4f, 2f, 0.4f), 0.09f);
            var heights = new[] { 0.12f, 0.56f, 0.12f, -0.02f };
            for (var i = 0; i < 4; i++)
            {
                var x = (i - 1.5f) * 0.78f;
                stela.Of(Surface.Stone).Block(new Vector3(x, -0.55f, -0.2f), new Vector3(0.42f, 0.56f, 0.12f), 0.03f);
                stela.Of(Surface.Dark).Glyph(Glyphs.Hours[i], new Vector3(x, heights[i] + 0.1f, -0.2f), 0.24f);
                for (var notch = 0; notch <= i; notch++)
                    stela.Block(new Vector3(x + (notch - i * 0.5f) * 0.085f, -0.55f, -0.265f), new Vector3(0.035f, 0.3f, 0.02f), 0.005f);
            }
            stela.Create("Stela", transform, true, stelaAt).transform.localRotation = leaning;
            var view = stelaAt + leaning * new Vector3(0f, 0.25f, -2.7f);
            AddInscription("stela", stelaAt, new Vector3(3.4f, 2.2f, 3f), view, stelaAt, "stela");
        }

        // --- 2. The Three Weights

        void BuildWeights()
        {
            var puzzle = Puzzles[Gate.Weights];
            var room = new Vector3(-14.4f, 0f, -1f);
            var facing = Quaternion.LookRotation(Vector3.left); // Fronts look east, at the player.
            Vector3 World(Vector3 local) => room + facing * local;

            var shrineSlab = new MeshBuilder().At(Vector3.zero, facing).Of(Surface.Pale).Block(Vector3.zero, new Vector3(4.1f, 3.4f, 0.4f), 0.06f)
                .Of(Surface.Gold).Glyph("dawn", new Vector3(0f, 0.1f, -0.2f), 0.8f)
                .Create("Shrine slab", transform, true, new Vector3(-11.75f, 1.6f, -1f)).transform;
            AddDoor(Gate.Hours, shrineSlab, Vector3.down * 3.6f, 3f, "shrine");

            var station = AddStation("Weights", World(new Vector3(0f, 1.6f, 0.6f)), new Vector3(4f, 3f, 3.6f),
                World(new Vector3(0f, 1.85f, -2.1f)), World(new Vector3(0f, 1.55f, 2f)), "shrine", 62f);

            const float Bottom = 1.05f, Notch = 0.62f;
            var frame = new MeshBuilder();
            var stones = new Transform[3];
            for (var i = 0; i < 3; i++)
            {
                var x = (i - 1) * 1.15f;
                frame.At(World(new Vector3(x, 0f, 2.72f)), facing).Of(Surface.Dark).Block(new Vector3(0f, 2.05f, 0f), new Vector3(0.72f, 3f, 0.08f), 0.02f);
                // Four marks per shaft; the gold one, which is also the long one, is where the stone belongs.
                for (var notch = 0; notch < 4; notch++)
                {
                    var goal = Gate.WeightsGoal[i] == notch;
                    frame.Of(goal ? Surface.Gold : Surface.Stone)
                        .Block(new Vector3(0.47f, Bottom + notch * Notch, -0.06f), new Vector3(goal ? 0.24f : 0.09f, goal ? 0.08f : 0.04f, 0.06f), 0.01f);
                }
                stones[i] = new MeshBuilder().At(Vector3.zero, facing).Of(Surface.Pale).Block(Vector3.zero, new Vector3(0.6f, 0.5f, 0.4f), 0.06f)
                    .Of(Surface.Gold).Block(new Vector3(0f, 0f, -0.2f), new Vector3(0.62f, 0.07f, 0.04f), 0.01f)
                    .Create($"Weight {i + 1}", transform).transform;

                var lever = i;
                var pivot = World(new Vector3(x, 0.95f, 0.55f));
                frame.At(World(new Vector3(x, 0f, 0.6f)), facing).Of(Surface.Stone).Block(new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.95f, 0.5f), 0.05f);
                // One dot per weight, filled large for the ones this lever lifts.
                for (var weight = 0; weight < 3; weight++)
                {
                    var lifts = Gate.Shrine.Levers[i].Contains(weight);
                    frame.Of(lifts ? Surface.Gold : Surface.Dark).Disc(new Vector3((weight - 1) * 0.17f, 0.68f, -0.262f), lifts ? 0.062f : 0.022f, 14);
                }
                var arm = new GameObject($"Lever {i + 1}").transform;
                arm.SetParent(transform, false);
                arm.SetPositionAndRotation(pivot, facing);
                var handle = new MeshBuilder().Of(Surface.Dark).Block(new Vector3(0f, 0.26f, 0f), new Vector3(0.07f, 0.55f, 0.07f), 0.015f)
                    .Of(Surface.Gold).Block(new Vector3(0f, 0.55f, 0f), new Vector3(0.24f, 0.1f, 0.1f), 0.03f).Create("Handle", arm).transform;
                var part = Interactable.Create<LeverMechanism>($"Pull lever {i + 1}", transform, pivot + Vector3.up * 0.2f, new Vector3(0.8f, 1.2f, 0.9f));
                part.Arm = handle;
                part.Station = station;
                part.Pulled += () =>
                {
                    if (puzzle.Set("heights", Gate.Shrine.Pull(puzzle.GetList("heights"), lever))) Sounds.Play(Sound.Settle, stones[1].position, 0.6f);
                };
                LockWith(puzzle, part);
            }
            // A slit in the ceiling lets in enough daylight to read the marks by.
            frame.At(World(new Vector3(0f, 4.17f, 0.5f)), facing).Of(Surface.Light).Block(Vector3.zero, new Vector3(2.6f, 0.06f, 0.22f), 0.01f);
            frame.Create("Weight frame", transform, true);
            var daylight = new GameObject("Shrine light").AddComponent<Light>();
            daylight.transform.SetParent(transform, false);
            daylight.transform.position = World(new Vector3(0f, 3.4f, 0.1f));
            daylight.type = LightType.Point;
            daylight.color = new Color(1f, 0.83f, 0.6f);
            daylight.range = 8f;
            daylight.intensity = 7f;

            Vector3 Hanging(int i, int height) => World(new Vector3((i - 1) * 1.15f, Bottom + height * Notch, 2.5f));
            puzzle.Changed += _ => StartCoroutine(Hang(stones, Hanging, puzzle));
            puzzle.Restored += () =>
            {
                for (var i = 0; i < 3; i++) stones[i].position = Hanging(i, puzzle.GetList("heights")[i]);
            };

            // A turned stone beside the door puts everything back.
            AddReset(puzzle, station, World(new Vector3(1.75f, 1.3f, 0.2f)), facing);

            AddInscription("shrine", new Vector3(-10.6f, 1.5f, -4.2f), new Vector3(1.4f, 1.6f, 0.8f), new Vector3(-10.2f, 1.6f, -6.4f), new Vector3(-10.6f, 1.4f, -4.2f), "shrine_door");
            new MeshBuilder().Of(Surface.Pale).Block(Vector3.zero, new Vector3(1.1f, 1.7f, 0.3f), 0.05f).Of(Surface.Dark).Glyph("twin", new Vector3(0f, 0.25f, -0.15f), 0.36f)
                .Create("Shrine tablet", transform, true, new Vector3(-10.6f, 0.9f, -4.2f));
        }

        static IEnumerator Hang(Transform[] stones, Func<int, int, Vector3> place, Puzzle puzzle)
        {
            var goals = puzzle.GetList("heights");
            var from = stones.Select(s => s.position).ToArray();
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
            {
                for (var i = 0; i < stones.Length; i++) stones[i].position = Vector3.Lerp(from[i], place(i, goals[i]), Mathf.SmoothStep(0f, 1f, t));
                yield return null;
                if (!goals.SequenceEqual(puzzle.GetList("heights"))) yield break; // A newer pull has taken over.
            }
            for (var i = 0; i < stones.Length; i++) stones[i].position = place(i, goals[i]);
        }

        // --- 3. The Borrowed Sun

        void BuildSun()
        {
            var puzzle = Puzzles[Gate.Sun];
            // The dais that hides the lens.
            var dais = new Vector3(0f, 0f, -3.5f);
            new MeshBuilder().Of(Surface.Pale)
                .Lathe(new Vector3(0f, -0.2f, 0f), 36, new Vector2(2.5f, 0f), new Vector2(2.5f, 0.24f), new Vector2(2.44f, 0.3f), new Vector2(0f, 0.3f))
                .At(new Vector3(0f, 0.1f, 0f), Quaternion.Euler(90f, 0f, 0f)).Of(Surface.Gold).Ring(Vector3.zero, 2.0f, 2.1f, 0.04f)
                .Create("Dais", transform, true, dais);
            daisLid = new MeshBuilder().Of(Surface.Stone).Lathe(Vector3.zero, 12, new Vector2(0.7f, -1.1f), new Vector2(0.55f, 0f), new Vector2(0f, 0.03f))
                .At(new Vector3(0f, 0.035f, 0f), Quaternion.Euler(90f, 0f, 0f)).Of(Surface.Dark).Glyph("zenith", Vector3.zero, 0.38f)
                .Create("Reliquary", transform, true, dais + Vector3.up * 0.1f).transform;
            lens = Pickup.Create("sun_lens", daisLid, Vector3.up * 0.42f, LensShape(), Journey, Hud);
            lens.Approach = Graph["square_west"];
            lens.Reach = 5f;

            // The bronze eye and its two mirrors.
            var waypoints = new[] { "heliostat", "west_mirror", "east_mirror" };
            var devices = new[] { "heliostat", "west", "east" };
            var places = new[] { Gate.Heliostat.ToUnity(), Gate.WestMirror.ToUnity(), Gate.EastMirror.ToUnity() };
            for (var i = 0; i < 3; i++)
            {
                var device = devices[i];
                var post = new MeshBuilder().Lathe(Vector3.zero, 10, new Vector2(1f, -0.2f), new Vector2(1f, 0.3f), new Vector2(0.42f, 0.4f), new Vector2(0.34f, 1.1f), new Vector2(0f, 1.15f));
                post.Create($"{device} foot", transform, true, places[i].Flat());
                var head = new MeshBuilder().Of(Surface.Gold).Ring(Vector3.zero, 0.62f, 0.78f, 0.16f, 36)
                    .Block(new Vector3(0f, -0.95f, 0f), new Vector3(0.16f, 0.4f, 0.16f), 0.03f);
                if (i > 0) head.Of(Surface.Mirror).Disc(new Vector3(0f, 0f, -0.02f), 0.63f);
                var turning = head.Create(device, transform, false, places[i]).transform;
                if (i == 0)
                {
                    lensInHeliostat = LensShape().Create("Lens", turning).transform;
                    lensInHeliostat.localScale = Vector3.one * 2.1f;
                }
                var part = Interactable.Create<StepMechanism>($"Turn {device}", transform, places[i] + Vector3.down * 0.3f, new Vector3(2f, 3f, 2f));
                turners[i] = part;
                part.Steps = Gate.TurnSteps;
                part.Radius = 0.8f;
                part.Reach = 4.2f;
                part.Approach = Graph[waypoints[i]];
                part.Present = value =>
                {
                    // Fronts are -Z, so the shape looks where it faces when +Z points away.
                    turning.rotation = Quaternion.LookRotation(-Gate.Facing(device, value).ToUnity());
                    ShowBeam();
                };
                Bind(puzzle, part, device);
                part.Stepped += _ => Gate.UpdateSun(puzzle);
            }

            var socket = Interactable.Create<Interactable>("Lens socket", transform, places[0] + Vector3.up * 0.1f, new Vector3(2.3f, 2.2f, 2.3f));
            socket.Approach = Graph["heliostat"];
            socket.Reach = 4.2f;
            void ShowLens()
            {
                var placed = puzzle.Get("lens") == 1;
                lensInHeliostat.gameObject.SetActive(placed);
                socket.gameObject.SetActive(!placed);
                ShowBeam();
            }
            socket.Used += () =>
            {
                if (!puzzle.AcceptsInput || !Journey.Use("sun_lens"))
                {
                    Sounds.Play(Sound.Knock, socket.transform.position);
                    Hud.Caption("An empty ring. Something round and clear belongs here.");
                    return;
                }
                puzzle.Set("lens", 1);
                ShowLens();
                Sounds.Play(Sound.Beam, socket.transform.position);
                Gate.UpdateSun(puzzle);
                StoreState();
            };
            puzzle.Restored += ShowLens;

            var crystal = new MeshBuilder().Of(Surface.Light).Lathe(Vector3.zero, 6, new Vector2(0f, -1.1f), new Vector2(0.55f, 0f), new Vector2(0f, 1.1f))
                .Create("Crystal", transform, false, Gate.Crystal.ToUnity());
            crystal.AddComponent<Drift>();
            beam = Beam("Sunbeam", 0.08f);
            // It meets the rim beside the writing: in the middle it would cover the glyphs, and it would cross the view of the dial.
            crystalBeam = Beam("Crystal light", 0.26f);
            crystalBeam.endColor = new Color(1f, 0.82f, 0.5f, 0.1f);
            crystalBeam.positionCount = 2;
            crystalBeam.SetPositions(new[] { Gate.Crystal.ToUnity(), new Vector3(1.85f, 0.05f, 5.35f) });

            // What the crystal writes: large, medium and small, for the large, middle and small ring of the dial.
            var writing = new MeshBuilder().At(Vector3.zero, Quaternion.Euler(90f, 0f, 0f)).Of(Surface.Light);
            for (var i = 0; i < 3; i++)
            {
                var y = new[] { 1.12f, -0.28f, -1.28f }[i];
                var size = new[] { 0.66f, 0.46f, 0.32f }[i];
                writing.Glyph(Gate.Revealed[i], new Vector3(0f, y, 0f), size, 0f, 0.15f, 0.02f);
            }
            writing.Ring(new Vector3(0f, 0f, -0.01f), 2.02f, 2.08f, 0.02f);
            floorWriting = writing.Create("Writing", transform, false, new Vector3(0f, 0.05f, 4.4f));
        }

        static MeshBuilder LensShape() => new MeshBuilder().Of(Surface.Light)
            .At(Vector3.zero, Quaternion.Euler(90f, 0f, 0f))
            .Lathe(Vector3.zero, 24, new Vector2(0f, -0.07f), new Vector2(0.2f, -0.04f), new Vector2(0.28f, 0f), new Vector2(0.2f, 0.04f), new Vector2(0f, 0.07f));

        void ShowBeam()
        {
            if (beam == null || turners.Any(t => t == null)) return;
            beam.enabled = Puzzles[Gate.Sun].Get("lens") == 1;
            if (!beam.enabled) return;
            var path = Gate.TraceSun(turners[0].Value, turners[1].Value, turners[2].Value, StopAtStone);
            beam.positionCount = path.Points.Count;
            beam.SetPositions(path.Points.Select(p => p.ToUnity()).ToArray());
        }

        /// <summary>For drawing only: the beam ends where it meets a wall. The rules do not depend on the scene.</summary>
        static System.Numerics.Vector3? StopAtStone(System.Numerics.Vector3 from, System.Numerics.Vector3 to)
        {
            Vector3 a = from.ToUnity(), b = to.ToUnity();
            var direction = (b - a).normalized;
            // Start and stop short, so a device's own frame does not count.
            var length = Vector3.Distance(a, b) - 2.4f;
            return length > 0f && Physics.Raycast(a + direction * 1.2f, direction, out var hit, length, 1, QueryTriggerInteraction.Ignore)
                ? hit.point.ToCore() : (System.Numerics.Vector3?)null;
        }

        // --- 4. The Dial

        void BuildDial()
        {
            var puzzle = Puzzles[Gate.Dial];
            var centre = new Vector3(0f, 3.9f, 13.95f);
            gateSlab = new MeshBuilder().Of(Surface.Pale).Block(Vector3.zero, new Vector3(4.8f, 5.4f, 0.7f), 0.05f)
                .Of(Surface.Gold).Block(new Vector3(0f, 1.98f, -0.42f), new Vector3(0.14f, 0.36f, 0.12f), 0.03f)
                .Of(Surface.Dark).Disc(new Vector3(0f, 0f, -0.36f), 0.36f)
                .Create("Gate", transform, true, new Vector3(0f, 3.9f, 14.4f)).transform;
            var station = AddStation("Dial", centre, new Vector3(4.6f, 5f, 0.6f), new Vector3(0f, 3.5f, 9.1f), centre, "landing", 50f);
            var rings = BuildRings(gateSlab, centre, station, new[] { 1.72f, 1.26f, 0.8f }, 0.42f, Gate.RingShows, 0.172f);
            for (var ring = 0; ring < rings.Length; ring++) Bind(puzzle, rings[ring], "rings", ring);
            puzzle.SolvedNow += () => station.gameObject.SetActive(false);
            puzzle.Restored += () => station.gameObject.SetActive(!puzzle.Solved);

            AddDoor(Gate.Dial, gateSlab, Vector3.down * 5.6f, 6f, "sanctum");
            BuildPortal(new Vector3(0f, 3.5f, 23.2f));
        }

        // --- Optional: The Singing Stones

        void BuildSingingStones()
        {
            var puzzle = Puzzles[Gate.Stones];
            var centre = new Vector3(19f, 0f, -14f);
            var facing = Quaternion.LookRotation(centre - Graph["stones"].Position.ToUnity());
            Vector3 World(Vector3 local) => centre + facing * local;
            var station = AddStation("Singing stones", World(new Vector3(0f, 1f, 0f)), new Vector3(4.6f, 2.6f, 4.6f),
                World(new Vector3(0f, 1.9f, -4f)), World(new Vector3(0f, 0.95f, 0f)), "stones", 56f);
            for (var i = 0; i < 5; i++)
            {
                var stone = i;
                var height = new[] { 1.2f, 1.6f, 1.0f, 1.8f, 1.4f }[i];
                var at = World(new Vector3((i - 2) * 0.95f, 0f, Mathf.Abs(i - 2) * -0.22f));
                var shape = new MeshBuilder().At(Vector3.zero, facing).Of(Surface.Pale).Block(new Vector3(0f, height * 0.5f - 0.1f, 0f), new Vector3(0.52f, height + 0.2f, 0.4f), 0.09f)
                    .Create($"Singing stone {i + 1}", transform, true, at);
                singingStones[i] = new MeshBuilder().At(Vector3.zero, facing).Of(Surface.Light).Disc(new Vector3(0f, height - 0.28f, -0.215f), 0.13f, 20)
                    .Create("Mark", shape.transform).transform;
                singingStones[i].gameObject.SetActive(false);
                var part = Interactable.Create<Interactable>($"Touch stone {i + 1}", transform, at + Vector3.up * height * 0.5f, new Vector3(0.75f, height + 0.3f, 0.75f));
                part.Station = station;
                part.Used += () =>
                {
                    StartCoroutine(Ring(stone));
                    if (puzzle.AcceptsInput) puzzle.Set("entered", SequenceTracker.Push(Gate.Song, puzzle.GetList("entered"), stone));
                };
            }
            BuildNiche(Gate.Stones, "shadowless", World(new Vector3(0f, 0f, 1.5f)), facing * Vector3.back, "stones", station);
            StartCoroutine(WindSong(puzzle, centre));
        }

        IEnumerator Ring(int stone)
        {
            Sounds.PlayNote(stone, singingStones[stone].position);
            singingStones[stone].gameObject.SetActive(true);
            yield return new WaitForSeconds(0.55f);
            singingStones[stone].gameObject.SetActive(false);
        }

        /// <summary>The wind plays the answer now and then. Each stone also lights up, so it can be read in silence.</summary>
        IEnumerator WindSong(Puzzle puzzle, Vector3 centre)
        {
            var explained = false;
            while (!puzzle.Solved)
            {
                yield return new WaitForSeconds(14f);
                if (puzzle.Solved || puzzle.GetList("entered").Length > 0) continue;
                if (Vector3.Distance(Player.transform.position, centre) > 15f) continue;
                if (!explained) Hud.Caption("[The wind rises. The stones answer, one after another.]");
                explained = true;
                foreach (var stone in Gate.Song)
                {
                    StartCoroutine(Ring(stone));
                    yield return new WaitForSeconds(0.8f);
                }
            }
        }

        // --- Discoveries

        void BuildDiscoveries()
        {
            AddInscription("colossus", new Vector3(-14.6f, 1f, -17.6f), new Vector3(2.2f, 3.6f, 2.4f), new Vector3(-10.7f, 1.8f, -20.9f), new Vector3(-17.2f, 2.7f, -18.6f), "colossus");
            AddInscription("sanctum", new Vector3(-3f, 3.1f, 19.4f), new Vector3(0.5f, 2.2f, 2.4f), new Vector3(0f, 3f, 19.4f), new Vector3(-3.1f, 3.05f, 19.4f), "sanctum");
            var shape = new MeshBuilder().Of(Surface.Glaze)
                .Lathe(Vector3.zero, 10, new Vector2(0.07f, 0f), new Vector2(0.17f, 0.07f), new Vector2(0.15f, 0.13f), new Vector2(0.05f, 0.15f), new Vector2(0f, 0.15f))
                .Block(new Vector3(0.19f, 0.1f, 0f), new Vector3(0.14f, 0.05f, 0.07f), 0.015f);
            AddArtifact("unlit_lamp", new Vector3(-20.4f, Desert.Height(-20.4f, -16.4f) + 0.02f, -16.4f), shape, "behind_colossus");
        }

        // --- What each solution changes

        protected override void ShowRestoredWorld()
        {
            if (Puzzles.IsSolved(Gate.Weights)) daisLid.localPosition += DaisRise;
            lens.gameObject.SetActive(Puzzles.IsSolved(Gate.Weights) && Puzzles[Gate.Sun].Get("lens") == 0 && !Journey.Has("sun_lens"));
            crystalBeam.enabled = Puzzles.IsSolved(Gate.Sun) && !Puzzles.IsSolved(Gate.Dial);
            floorWriting.SetActive(Puzzles.IsSolved(Gate.Sun));
            LightPortal(Puzzles.IsSolved(Gate.Dial));
        }

        protected override IEnumerator Consequence(string id)
        {
            switch (id)
            {
                case Gate.Hours:
                    Journey.Unlock("first_turn");
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(-4.5f, 2.4f, -3.4f), new Vector3(-12f, 1.6f, -1f), 3.8f, new Vector3(-1f, 0f, 0.4f));
                    break;
                case Gate.Weights:
                    lens.gameObject.SetActive(true);
                    StartCoroutine(Slide(daisLid, DaisRise, 2.6f));
                    yield return Player.Glance(new Vector3(-3.6f, 2.3f, -7f), new Vector3(0f, 0.8f, -3.5f), 3.6f, new Vector3(0.8f, -0.2f, 0.4f));
                    break;
                case Gate.Sun:
                    Journey.Unlock("borrowed_sun");
                    crystalBeam.enabled = true;
                    floorWriting.SetActive(true);
                    Sounds.Play(Sound.Beam, Gate.Crystal.ToUnity());
                    yield return Player.Glance(new Vector3(-5.5f, 4.6f, -3f), new Vector3(0f, 3.2f, 7f), 4.4f, new Vector3(1.5f, -0.6f, 1f), 60f);
                    break;
                case Gate.Dial:
                    Journey.Unlock("gate_open");
                    crystalBeam.enabled = false; // Its work is done, and it would cross the view of the opening gate.
                    LightPortal(true);
                    OpenDoors(id);
                    yield return Player.Play(new PlayerRig.Shot { From = new Vector3(0f, 3f, 6f), To = new Vector3(0f, 2.9f, 9.6f), LookFrom = new Vector3(0f, 4.6f, 14f), LookTo = new Vector3(0f, 3.5f, 20f), Seconds = 7f, Fov = 56f });
                    break;
                case Gate.Stones:
                    Journey.Unlock("listener");
                    OpenDoors(id);
                    break;
            }
        }
    }
}
