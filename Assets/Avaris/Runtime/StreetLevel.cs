using System.Collections;
using System.Linq;
using Avaris.Core;
using UnityEngine;
using Street = Avaris.Core.StreetOfShadows;

namespace Avaris
{
    /// <summary>Level 1-3: a street at dusk that opens on a court, where a bronze disc turns the sun.</summary>
    public sealed class StreetLevel : LevelScene
    {
        public override string Id => Street.LevelId;
        public override Track Music => Track.Street;

        Light sun;
        StepMechanism disc;
        readonly SlideMechanism[] obelisks = new SlideMechanism[3];
        readonly GameObject[] reached = new GameObject[3];
        readonly GameObject[] flames = new GameObject[6];
        Transform namesCover;

        protected override void Build()
        {
            Desert.Build(transform);
            sun = Desert.Light(transform, Street.Sunlight(1f).ToUnity(), new Color(1f, 0.72f, 0.47f), 1.9f, 0.7f);
            BuildStreet();
            BuildLamps();
            BuildSundial();
            BuildNames();
            BuildDoors();
            BuildFootprints();
            BuildPortal(new Vector3(0f, 2.15f, 19.5f));

            AddTablet("street_lamps", new Vector3(-3.1f, 1.25f, -27.4f), new Vector3(0.8f, 0f, -0.6f), "start", new[] { "lamp" }, 0, true);
            AddTablet("street_hour", new Vector3(3.6f, 1.25f, -7f), new Vector3(-0.94f, 0f, 0.34f), "court", new[] { "zenith" }, 0, true);
            AddTablet("street_spiral", new Vector3(-4.87f, 1.5f, -21.4f), Vector3.right, "lamps_middle", new[] { "spiral", "seed" });
            AddTablet("street_twins", new Vector3(4.87f, 1.55f, -14.85f), Vector3.left, "lamps_north", new[] { "twin" });
            AddTablet("street_star", new Vector3(-13.9f, 1.25f, -2.6f), Vector3.right, "garden", new[] { "seed", "star", "eye" }, 0, true);
            AddTablet("street_eye", new Vector3(14.9f, 1.25f, -2f), Vector3.left, "east_wall", new[] { "eye" }, 0, true);

            var key = new MeshBuilder().Of(Surface.Gold).At(new Vector3(0f, 0.05f, 0f), Quaternion.Euler(80f, 35f, 0f)).Ring(new Vector3(-0.2f, 0f, 0f), 0.06f, 0.11f, 0.04f, 18)
                .Block(new Vector3(0.05f, 0f, 0f), new Vector3(0.36f, 0.04f, 0.04f), 0.008f).Block(new Vector3(0.18f, -0.06f, 0f), new Vector3(0.04f, 0.1f, 0.04f), 0.008f);
            AddArtifact("door_key", new Vector3(-13.6f, 0.05f, 9.6f), key, "west_wall");
        }

        void BuildStreet()
        {
            var random = new System.Random(1303);
            float R(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            var houses = new MeshBuilder();
            foreach (var side in new[] { -1f, 1f })
                foreach (var z in new[] { -27f, -19.6f, -12.2f })
                {
                    var tall = R(3.2f, 4.3f);
                    houses.At(new Vector3(side * 7.5f, -0.2f, z), Quaternion.Euler(0f, 90f, 0f)).Of(Surface.Stone).Masonry(Vector3.zero, new Vector3(6.6f, tall, 5f), 0.8f, 1.6f, random);
                    houses.At(Vector3.zero).Of(Surface.Pale).Block(new Vector3(side * 7.5f, tall - 0.05f, z), new Vector3(5.4f, 0.3f, 7f), 0.06f);
                    houses.Of(Surface.Dark).Block(new Vector3(side * 5f, tall - 0.9f, z + 2f), new Vector3(0.12f, 0.5f, 0.5f), 0.02f);
                }
            houses.Create("Houses", transform, true);

            var paving = new MeshBuilder().Of(Surface.Stone);
            for (var z = -30.4f; z < -7.6f; z += 1.6f)
                for (var x = -4.8f; x <= 4.9f; x += 1.6f)
                    paving.Block(new Vector3(x, R(-0.13f, -0.1f), z), new Vector3(1.57f, 0.24f, 1.57f), 0.03f);
            paving.Block(new Vector3(0f, -0.13f, -19f), new Vector3(10.4f, 0.2f, 24f), 0.01f); // Fills the joints.
            // The court is one smooth floor, so that shadows can be read on it.
            paving.Of(Surface.Pale).Block(new Vector3(0f, -0.12f, 3.2f), new Vector3(31f, 0.24f, 20.6f), 0.03f);
            paving.Block(new Vector3(0f, -0.12f, 17.6f), new Vector3(8f, 0.24f, 8f), 0.03f);
            paving.Create("Paving", transform, true);

            var walls = new MeshBuilder();
            foreach (var side in new[] { -1f, 1f })
            {
                walls.At(Vector3.zero).Of(Surface.Stone).Masonry(new Vector3(side * 8.8f, -0.2f, 14f), new Vector3(14.2f, 5f, 1.2f), 0.95f, 1.9f, random);
                // Low walls close the court without throwing shade on it.
                walls.At(new Vector3(side * 16f, -0.2f, 3f), Quaternion.Euler(0f, 90f, 0f)).Masonry(Vector3.zero, new Vector3(21f, 1.3f, 0.9f), 0.65f, 1.7f, random);
                walls.At(Vector3.zero).Masonry(new Vector3(side * 13.2f, -0.2f, -7.6f), new Vector3(6.4f, 1.3f, 0.9f), 0.65f, 1.7f, random);
                walls.Of(Surface.Glaze).Block(new Vector3(side * 8.8f, 4.2f, 13.38f), new Vector3(13.6f, 0.26f, 0.08f), 0.02f);
                walls.Of(Surface.Stone).Block(new Vector3(side * 4.4f, 1.6f, 18.4f), new Vector3(0.8f, 3.6f, 7.6f), 0.06f);
            }
            walls.Of(Surface.Stone).Block(new Vector3(0f, 4.3f, 14f), new Vector3(4.6f, 1.2f, 1.4f), 0.08f);
            walls.Of(Surface.Gold).Glyph("dusk", new Vector3(0f, 4.3f, 13.3f), 0.42f);
            // People on the wall, and not one of them has a shadow.
            for (var i = 0; i < 7; i++)
            {
                var x = 3.6f + i * 0.95f;
                walls.Of(Surface.Dark).Block(new Vector3(x, 1.5f, 13.36f), new Vector3(0.3f, 0.95f, 0.05f), 0.02f).Disc(new Vector3(x, 2.2f, 13.33f), 0.15f, 14);
            }
            walls.Of(Surface.Gold).Disc(new Vector3(11.6f, 3.1f, 13.33f), 0.42f, 28);
            walls.Create("Court walls", transform, true);

            var gate = new MeshBuilder().Of(Surface.Pale).Block(Vector3.zero, new Vector3(3.3f, 3.8f, 0.6f), 0.06f).Of(Surface.Gold).Glyph("gate", new Vector3(0f, 0.2f, -0.3f), 0.8f)
                .Create("Street gate", transform, true, new Vector3(0f, 1.8f, 14f)).transform;
            AddDoor(Street.Names, gate, Vector3.down * 4f, 4f);
        }

        /// <summary>One trail, from the portal to the far end of the street. All of it leads out.</summary>
        void BuildFootprints()
        {
            var prints = new MeshBuilder().Of(Surface.Dark);
            var step = 0;
            for (var z = 17.4f; z > -31f; z -= 0.74f)
            {
                step++;
                var x = 1.1f + Mathf.Sin(z * 0.16f) * 0.4f + (step % 2 == 0 ? 0.13f : -0.13f);
                if (z < 1.6f && z > -1.6f) x += 0.5f; // Around the disc.
                prints.Block(new Vector3(x, 0.012f, z), new Vector3(0.11f, 0.012f, 0.17f), 0.003f).Block(new Vector3(x, 0.012f, z + 0.14f), new Vector3(0.08f, 0.012f, 0.08f), 0.003f);
            }
            prints.Create("Footprints", transform);
        }

        // --- 1. The Lamplighter

        void BuildLamps()
        {
            var puzzle = Puzzles[Street.Lamps];
            var grooves = new MeshBuilder().Of(Surface.Gold);
            for (var a = 0; a < 6; a++)
                foreach (var b in Street.Grooves.Links[a])
                {
                    if (b < a) continue;
                    Vector3 from = Street.LampPlaces[a].ToUnity(), to = Street.LampPlaces[b].ToUnity();
                    grooves.At((from + to) * 0.5f + Vector3.up * 0.022f, Quaternion.LookRotation(to - from)).Block(Vector3.zero, new Vector3(0.09f, 0.02f, Vector3.Distance(from, to) - 0.9f), 0.004f);
                }
            grooves.Create("Grooves", transform);
            var near = new[] { "lamps_south", "lamps_south", "lamps_middle", "lamps_middle", "lamps_north", "lamps_north" };
            for (var i = 0; i < 6; i++)
            {
                var lamp = i;
                var at = Street.LampPlaces[i].ToUnity();
                new MeshBuilder().Of(Surface.Stone).Lathe(Vector3.zero, 8, new Vector2(0.42f, 0f), new Vector2(0.42f, 0.2f), new Vector2(0.18f, 0.32f), new Vector2(0.14f, 1.25f), new Vector2(0.2f, 1.35f), new Vector2(0f, 1.35f))
                    .Of(Surface.Glaze).Lathe(new Vector3(0f, 1.35f, 0f), 12, new Vector2(0.14f, 0f), new Vector2(0.38f, 0.18f), new Vector2(0.4f, 0.26f), new Vector2(0.32f, 0.22f), new Vector2(0f, 0.16f))
                    .Create($"Lamp {i + 1}", transform, true, at);
                flames[i] = new MeshBuilder().Of(Surface.Light).Lathe(new Vector3(0f, 1.55f, 0f), 7, new Vector2(0f, 0f), new Vector2(0.15f, 0.14f), new Vector2(0.09f, 0.34f), new Vector2(0f, 0.58f)).Create("Flame", transform, false, at);
                var part = Interactable.Create<Interactable>($"Touch lamp {i + 1}", transform, at + Vector3.up * 1.3f, new Vector3(1f, 1.9f, 1f));
                part.Approach = Graph[near[i]];
                part.Used += () =>
                {
                    puzzle.Set("lit", Street.Grooves.Touch(puzzle.GetList("lit"), lamp));
                    Sounds.Play(Sound.Lamp, part.transform.position);
                };
                LockWith(puzzle, part);
            }
            void Show()
            {
                for (var i = 0; i < 6; i++) flames[i].SetActive(puzzle.GetList("lit")[i] == 1);
            }
            puzzle.Changed += _ => Show();
            puzzle.Restored += Show;
        }

        // --- 2. The Hour of Long Shadows

        void BuildSundial()
        {
            var puzzle = Puzzles[Street.Shadows];
            new MeshBuilder().Of(Surface.Stone).Lathe(Vector3.zero, 12, new Vector2(0.75f, 0f), new Vector2(0.75f, 0.25f), new Vector2(0.4f, 0.4f), new Vector2(0.4f, 0.86f), new Vector2(0f, 0.86f)).Create("Disc foot", transform, true);
            var dial = new MeshBuilder().Of(Surface.Gold).Lathe(Vector3.zero, 32, new Vector2(0f, 0f), new Vector2(0.86f, 0f), new Vector2(0.92f, 0.05f), new Vector2(0.86f, 0.1f), new Vector2(0f, 0.12f));
            dial.At(new Vector3(0f, 0.12f, 0f), Quaternion.Euler(90f, 0f, 0f)).Of(Surface.Dark).Ring(Vector3.zero, 0.58f, 0.64f, 0.02f, 32);
            // A small sun on the rim, on the side the light comes from.
            dial.Of(Surface.Light).Disc(new Vector3(0f, 0.74f, -0.02f), 0.09f, 16).Of(Surface.Dark).Block(new Vector3(0f, 0.3f, 0f), new Vector3(0.05f, 0.6f, 0.03f), 0.005f);
            var turning = dial.Create("Disc", transform, false, new Vector3(0f, 0.86f, 0f)).transform;
            disc = Interactable.Create<StepMechanism>("Turn disc", transform, new Vector3(0f, 0.9f, 0f), new Vector3(2.1f, 0.9f, 2.1f));
            disc.Steps = Street.Hours;
            disc.Radius = 0.9f;
            disc.Approach = Graph["sundial"];
            disc.Present = value =>
            {
                var light = Street.Sunlight(value).ToUnity();
                sun.transform.rotation = Quaternion.LookRotation(light);
                turning.localRotation = Quaternion.LookRotation(-light.Flat());
                ShowReached();
            };
            Bind(puzzle, disc, "hour");

            var tracks = new MeshBuilder();
            for (var i = 0; i < 3; i++)
            {
                var index = i;
                var start = Street.TrackStarts[i].ToUnity();
                tracks.At(start + new Vector3((Street.Notches - 1) * 0.5f, 0f, 0f)).Of(Surface.Dark).Block(new Vector3(0f, 0.01f, 0f), new Vector3(Street.Notches + 0.2f, 0.03f, 0.34f), 0.005f).Of(Surface.Gold);
                for (var notch = 0; notch < Street.Notches; notch++)
                    tracks.Block(new Vector3(notch - (Street.Notches - 1) * 0.5f, 0.03f, -0.42f), new Vector3(0.05f, 0.02f, 0.2f), 0.004f);
                var mark = Street.Marks[i].ToUnity();
                tracks.At(mark + Vector3.up * 0.02f, Quaternion.Euler(90f, 0f, 0f)).Ring(Vector3.zero, 0.36f, 0.46f, 0.03f, 28);
                reached[i] = new MeshBuilder().At(Vector3.zero, Quaternion.Euler(90f, 0f, 0f)).Of(Surface.Light).Ring(Vector3.zero, 0.33f, 0.49f, 0.05f, 28).Create("Mark light", transform, false, mark + Vector3.up * 0.03f);

                var tall = Street.ObeliskHeights[i];
                var part = Interactable.Create<SlideMechanism>($"Slide obelisk {i + 1}", transform, start, new Vector3(1.3f, tall + 0.2f, 1.3f));
                part.GetComponent<BoxCollider>().center = Vector3.up * tall * 0.5f;
                new MeshBuilder().Of(Surface.Pale).Block(new Vector3(0f, 0.17f, 0f), new Vector3(0.8f, 0.3f, 0.8f), 0.05f).Of(Surface.Stone)
                    .Lathe(Vector3.zero, 4, new Vector2(0.4f, 0.3f), new Vector2(0.24f, tall - 0.4f), new Vector2(0f, tall)).Create("Shape", part.transform);
                part.Axis = Vector3.right;
                part.Reach = 7f;
                part.Approach = Graph[new[] { "obelisk_west", "obelisk_middle", "obelisk_east" }[i]];
                part.Range = () => (0, Street.Notches - 1);
                part.Present = value =>
                {
                    part.transform.localPosition = start + Vector3.right * value;
                    ShowReached();
                };
                part.Stepped += step =>
                {
                    var state = puzzle.GetList("notches");
                    state[index] = step;
                    puzzle.Set("notches", state);
                };
                puzzle.Restored += () => part.Jump(puzzle.GetList("notches")[index]);
                LockWith(puzzle, part);
                obelisks[i] = part;
            }
            tracks.Create("Tracks", transform);
        }

        void ShowReached()
        {
            for (var i = 0; i < 3; i++)
                if (obelisks[i] != null) reached[i].SetActive(Puzzles[Street.Shadows].Available && Street.Touches(i, obelisks[i].Value, disc.Value));
        }

        // --- 3. Five Families

        void BuildNames()
        {
            var spot = new Spot(new Vector3(-6.6f, 1.75f, 12.7f), Vector3.back);
            var station = BuildSigns(Puzzles[Street.Names], "seats", Street.Families, spot, "names");
            new MeshBuilder().Of(Surface.Stone).Block(new Vector3(-6.6f, 0.4f, 12.8f), new Vector3(5.6f, 1.1f, 1f), 0.06f).Create("Names foot", transform, true);
            namesCover = new MeshBuilder().Of(Surface.Pale).Block(Vector3.zero, new Vector3(6.1f, 1.7f, 0.2f), 0.05f).Of(Surface.Gold).Glyph("dusk", new Vector3(0f, 0f, -0.1f), 0.5f)
                .Create("Names cover", transform, true, new Vector3(-6.6f, 1.75f, 11.9f)).transform;
            AddDoor(Street.Shadows, namesCover, Vector3.down * 2.75f, 2.6f);
            void Show() => station.gameObject.SetActive(Puzzles.IsSolved(Street.Shadows));
            Puzzles[Street.Shadows].Restored += Show;
            Puzzles[Street.Shadows].SolvedNow += Show;
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "names", "Five seats, from west to east. The tablets you have read are under Notes in the pause menu.");
            };
        }

        // --- Optional: The Knocking Game

        void BuildDoors()
        {
            var puzzle = Puzzles[Street.Knocks];
            var places = new[] { new Vector3(-4.98f, 0f, -27f), new Vector3(4.98f, 0f, -27f), new Vector3(4.98f, 0f, -19.6f), new Vector3(-4.98f, 0f, -12.2f) };
            var near = new[] { "lamps_south", "lamps_south", "lamps_middle", "lamps_north" };
            for (var i = 0; i < 4; i++)
            {
                var door = i;
                var spot = new Spot(places[i], places[i].x < 0f ? Vector3.right : Vector3.left);
                new MeshBuilder().At(Vector3.zero, spot.Facing).Of(Surface.Dark).Block(new Vector3(0f, 1f, 0f), new Vector3(1.05f, 2f, 0.16f), 0.03f)
                    .Of(Surface.Pale).Block(new Vector3(0f, 2.18f, -0.03f), new Vector3(1.5f, 0.5f, 0.26f), 0.05f).Block(new Vector3(-0.65f, 1f, -0.02f), new Vector3(0.24f, 2f, 0.24f), 0.04f).Block(new Vector3(0.65f, 1f, -0.02f), new Vector3(0.24f, 2f, 0.24f), 0.04f)
                    .Of(Surface.Dark).Glyph(Street.DoorSigns[i], new Vector3(0f, 2.18f, -0.16f), 0.18f).Of(Surface.Gold).Ring(new Vector3(0.3f, 1.05f, -0.1f), 0.06f, 0.1f, 0.03f, 16)
                    .Create($"Door {i + 1}", transform, true, places[i]);
                var part = Interactable.Create<Interactable>($"Knock {i + 1}", transform, spot.At(0f, 1.1f, -0.1f), new Vector3(0.7f, 2.3f, 1.3f));
                part.Approach = Graph[near[i]];
                part.Reach = 6f;
                part.Used += () =>
                {
                    Sounds.Play(Sound.Knock, part.transform.position);
                    if (puzzle.AcceptsInput) puzzle.Set("entered", SequenceTracker.Push(Street.KnockOrder, puzzle.GetList("entered"), door));
                };
            }
            // The clue, at the height of a child's hand.
            var low = new Spot(new Vector3(4.87f, 0.7f, -12.9f), Vector3.left);
            var scratches = new MeshBuilder().At(low.Centre, low.Facing).Of(Surface.Pale).Block(Vector3.zero, new Vector3(1.9f, 0.5f, 0.2f), 0.04f).Of(Surface.Dark);
            for (var i = 0; i < Street.KnockOrder.Length; i++)
                scratches.Glyph(Street.DoorSigns[Street.KnockOrder[i]], new Vector3((i - 2) * 0.34f, 0.02f * (i % 2 == 0 ? 1 : -1), -0.1f), 0.12f, i % 2 == 0 ? 6f : -8f, 0.12f);
            scratches.Create("Scratches", transform, true);
            var station = AddStation("Inscription street_game", low, new Vector2(2.1f, 1f), 1.9f, "lamps_north", 48f);
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) ReadStory("street_game");
            };
            BuildNiche(Street.Knocks, "procession", new Vector3(11.4f, 0f, -6.4f), Vector3.forward, "east_wall");
        }

        // --- What happens

        protected override IEnumerator Introduction()
        {
            yield return Player.Play(new PlayerRig.Shot { From = new Vector3(-2.5f, 5.5f, -36f), To = new Vector3(0.4f, 3f, -33f), LookFrom = new Vector3(0f, 2f, 0f), LookTo = new Vector3(0f, 1.6f, 0f), Seconds = 6f, Fov = 54f });
            Hud.Caption("Evening, and nobody is home. Someone has walked out of here, once, and never back.", 5f);
        }

        protected override void ShowRestoredWorld()
        {
            LightPortal(Puzzles.IsSolved(Street.Names));
            ShowReached();
        }

        protected override IEnumerator Consequence(string id)
        {
            switch (id)
            {
                case Street.Lamps:
                    ShowReached();
                    yield return Player.Glance(new Vector3(-3.4f, 3.2f, -7.4f), new Vector3(0f, 0.9f, 0f), 3.4f, new Vector3(1.2f, -0.6f, 1f), 56f);
                    break;
                case Street.Shadows:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(-2.4f, 2.6f, 5.6f), new Vector3(-6.6f, 1.6f, 12.4f), 3.4f, new Vector3(-0.8f, -0.4f, 0.8f), 56f);
                    break;
                case Street.Names:
                    LightPortal(true);
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(0f, 2.2f, 6.6f), new Vector3(0f, 2f, 16f), 4.4f, new Vector3(0f, -0.2f, 1.6f), 56f);
                    break;
                case Street.Knocks:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(8.8f, 2f, -1.6f), new Vector3(11.4f, 1.4f, -6.4f), 3f, new Vector3(0.6f, 0f, -0.4f));
                    break;
            }
        }
    }
}
