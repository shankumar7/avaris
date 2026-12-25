using System.Collections;
using System.Linq;
using Avaris.Core;
using UnityEngine;
using Hall = Avaris.Core.WeighingHall;

namespace Avaris
{
    /// <summary>Level 1-2: a roofless hall at noon, in three rooms, around a pair of scales the height of a house.</summary>
    public sealed class HallLevel : LevelScene
    {
        public override string Id => Hall.LevelId;
        public override Track Music => Track.Hall;

        // The scales
        const float ArmLength = 2.5f, DegreesPerMeasure = 2.2f, PanDrop = 1.75f;
        static readonly Vector3 Pivot = new Vector3(0f, 4f, 1.1f);
        Transform beam, westPan, eastPan;
        readonly Transform[] stones = new Transform[6];
        /// <summary>Where the stones are. Follows the puzzle until it is solved; after that the scales can still be used to measure.</summary>
        int[] places = new int[6];
        float tilt;

        protected override void Build()
        {
            Desert.Build(transform);
            Desert.Light(transform, new Vector3(0.42f, -1f, 0.5f), new Color(1f, 0.92f, 0.78f), 1.9f);
            BuildRooms();
            BuildFrame(Puzzles[Hall.Bolt], Hall.Frame, new Spot(new Vector3(4.6f, 1.95f, -9.3f), Vector3.back), 0.62f, "bolt");
            BuildScales();
            BuildLedger();
            BuildSeeds();
            BuildPortal(new Vector3(0f, 2.15f, 16.4f));

            AddTablet("hall_door", new Vector3(-4f, 1.5f, -9.12f), Vector3.back, "welcome", new[] { "gate" });
            AddTablet("hall_needle", new Vector3(-8.88f, 1.5f, -2f), Vector3.right, "hall_west", new[] { "star" });
            AddTablet("hall_sum", new Vector3(8.88f, 1.5f, -2f), Vector3.left, "hall_east", new[] { "eye", "water", "gate" });
            AddTablet("hall_hollow", new Vector3(5.6f, 1.5f, 5.88f), Vector3.back, "alcove", new[] { "seed" });
            AddTablet("hall_order", new Vector3(8.88f, 1.5f, 10f), Vector3.left, "order", new[] { "dusk", "dawn" });

            var weight = new MeshBuilder().Of(Surface.Gold).Lathe(Vector3.zero, 10, new Vector2(0f, 0f), new Vector2(0.16f, 0f), new Vector2(0.18f, 0.05f), new Vector2(0.12f, 0.24f), new Vector2(0.09f, 0.24f), new Vector2(0.09f, 0.1f), new Vector2(0f, 0.1f));
            AddArtifact("hollow_weight", new Vector3(7.9f, 0.02f, 4.9f), weight, "alcove");
        }

        void BuildRooms()
        {
            var random = new System.Random(1202);
            var walls = new MeshBuilder();
            foreach (var side in new[] { -1f, 1f })
            {
                walls.At(new Vector3(side * 9.5f, -0.2f, -5f), Quaternion.Euler(0f, 90f, 0f)).Masonry(Vector3.zero, new Vector3(46f, 5.6f, 1f), 0.95f, 2.1f, random);
                // The two inner walls leave a doorway in the middle.
                foreach (var z in new[] { -8.5f, 6.5f })
                    walls.At(Vector3.zero).Masonry(new Vector3(side * 5.3f, -0.2f, z), new Vector3(7.4f, 5.6f, 1f), 0.95f, 1.8f, random);
            }
            foreach (var z in new[] { -28f, 18f }) walls.Masonry(new Vector3(0f, -0.2f, z), new Vector3(20f, 5.6f, 1f), 0.95f, 2f, random);
            foreach (var z in new[] { -8.5f, 6.5f })
            {
                walls.Of(Surface.Stone).Block(new Vector3(0f, 4.35f, z), new Vector3(4.2f, 1.9f, 1.1f), 0.08f);
                walls.Of(Surface.Glaze).Block(new Vector3(0f, 4.3f, z - 0.56f), new Vector3(3.2f, 0.3f, 0.08f), 0.02f);
            }
            // Bands of glaze and gold, and beams that carried a roof once.
            foreach (var side in new[] { -1f, 1f })
            {
                walls.Of(Surface.Glaze).Block(new Vector3(side * 8.97f, 4.1f, -5f), new Vector3(0.08f, 0.24f, 45f), 0.02f);
                walls.Of(Surface.Gold).Block(new Vector3(side * 8.96f, 3.9f, -5f), new Vector3(0.08f, 0.06f, 45f), 0.01f);
            }
            walls.Of(Surface.Stone);
            foreach (var z in new[] { -23f, -14f, -5.4f, 9f, 14.6f }) walls.Block(new Vector3(0f, 5.65f, z), new Vector3(19.6f, 0.5f, 0.8f), 0.08f);
            walls.Create("Walls", transform, true);

            var floor = new MeshBuilder();
            float R(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            for (var z = -26.6f; z < 17.4f; z += 1.8f)
                for (var x = -9f; x < 9.1f; x += 1.8f)
                    floor.Of(Mathf.Abs(x) < 1f ? Surface.Pale : Surface.Stone).Block(new Vector3(x, R(-0.12f, -0.1f), z), new Vector3(1.77f, 0.24f, 1.77f), 0.03f);
            floor.Of(Surface.Stone).Block(new Vector3(0f, -0.13f, -5f), new Vector3(19f, 0.2f, 46f), 0.01f); // Fills the joints.
            floor.Create("Floor", transform, true);

            var columns = new MeshBuilder();
            foreach (var at in new[] { new Vector2(-5.5f, -21.6f), new Vector2(5.5f, -21.6f), new Vector2(-5.5f, -15.4f), new Vector2(7.6f, -15.4f), new Vector2(-7.4f, 3.6f), new Vector2(-7.7f, 9f) })
                columns.At(new Vector3(at.x, 0f, at.y)).Of(Surface.Pale).Block(new Vector3(0f, 0.2f, 0f), new Vector3(1.5f, 0.4f, 1.5f), 0.06f)
                    .Of(Surface.Stone).Lathe(Vector3.zero, 10, new Vector2(0.62f, 0.4f), new Vector2(0.56f, 4.9f), new Vector2(0.78f, 5.2f), new Vector2(0.78f, 5.4f), new Vector2(0f, 5.4f))
                    .Of(Surface.Glaze).Lathe(new Vector3(0f, 4.5f, 0f), 10, new Vector2(0.585f, 0f), new Vector2(0.585f, 0.2f));
            columns.Create("Columns", transform, true);

            var bolted = new MeshBuilder().Of(Surface.Pale).Block(Vector3.zero, new Vector3(3.2f, 3.6f, 0.5f), 0.06f).Of(Surface.Gold).Glyph("twin", new Vector3(0f, 0.2f, -0.25f), 0.7f)
                .Create("First door", transform, true, new Vector3(0f, 1.7f, -8.5f)).transform;
            AddDoor(Hall.Bolt, bolted, Vector3.down * 3.75f, 3f, Hall.BeyondBolt);
            var weighed = new MeshBuilder().Of(Surface.Pale).Block(Vector3.zero, new Vector3(3.2f, 3.6f, 0.5f), 0.06f).Of(Surface.Gold).Glyph("mountain", new Vector3(0f, 0.2f, -0.25f), 0.7f)
                .Create("Second door", transform, true, new Vector3(0f, 1.7f, 6.5f)).transform;
            AddDoor(Hall.Balance, weighed, Vector3.down * 3.75f, 3f, Hall.BeyondBalance);
        }

        // --- 2. The Great Scales

        void BuildScales()
        {
            var puzzle = Puzzles[Hall.Balance];
            var station = AddStation("Scales", new Vector3(0f, 1.8f, -0.4f), new Vector3(6.4f, 3.6f, 3.4f), new Vector3(0f, 2.9f, -6.4f), new Vector3(0f, 2.35f, 0f), "hall", 58f);
            station.LookLimit = new Vector2(22f, 14f);

            var post = new MeshBuilder().Of(Surface.Pale).Lathe(new Vector3(0f, -0.2f, 1.1f), 24, new Vector2(1.3f, 0f), new Vector2(1.3f, 0.5f), new Vector2(1.15f, 0.62f), new Vector2(0f, 0.62f))
                .Of(Surface.Stone).Lathe(new Vector3(0f, 0.4f, 1.1f), 8, new Vector2(0.42f, 0f), new Vector2(0.26f, 3.2f), new Vector2(0.4f, 3.5f), new Vector2(0f, 3.6f));
            // The scale the needle moves over: one mark for each measure, a longer one for every fifth.
            post.Of(Surface.Dark).At(Pivot + new Vector3(0f, 0f, 0.2f)).Ring(Vector3.zero, 1.2f, 1.72f, 0.1f, 30, -30f, 30f);
            for (var mark = -12; mark <= 12; mark++)
            {
                var angle = mark * DegreesPerMeasure;
                var tall = mark == 0 ? 0.4f : mark % 5 == 0 ? 0.28f : 0.15f;
                post.At(Pivot + new Vector3(0f, 0f, 0.14f), Quaternion.AngleAxis(-angle, Vector3.forward)).Of(mark == 0 ? Surface.Light : Surface.Gold)
                    .Block(new Vector3(0f, 1.66f - tall * 0.5f, 0f), new Vector3(mark % 5 == 0 ? 0.034f : 0.022f, tall, 0.02f), 0.004f);
            }
            post.Create("Post", transform, true);

            beam = new MeshBuilder().Of(Surface.Gold).Block(Vector3.zero, new Vector3(ArmLength * 2f, 0.16f, 0.16f), 0.04f)
                .Block(new Vector3(0f, 0.75f, 0f), new Vector3(0.05f, 1.45f, 0.05f), 0.01f)
                .Ring(Vector3.zero, 0.16f, 0.3f, 0.26f, 24).Create("Beam", transform, false, Pivot).transform;
            MeshBuilder Pan()
            {
                var pan = new MeshBuilder().Of(Surface.Gold).Lathe(new Vector3(0f, -PanDrop, 0f), 24, new Vector2(0f, -0.12f), new Vector2(0.7f, -0.1f), new Vector2(1.12f, 0f), new Vector2(1.12f, 0.06f), new Vector2(1.02f, 0f), new Vector2(0f, -0.02f));
                for (var i = 0; i < 3; i++)
                {
                    var foot = MeshBuilder.Clock(120f * i + 60f) * 1.05f;
                    var from = new Vector3(foot.x, -PanDrop, foot.y);
                    pan.At(from * 0.5f, Quaternion.FromToRotation(Vector3.up, -from)).Block(Vector3.zero, new Vector3(0.03f, from.magnitude, 0.03f), 0.005f);
                }
                return pan;
            }
            westPan = Pan().At(new Vector3(0f, -PanDrop, 0.62f)).Of(Surface.Gold).Lathe(Vector3.zero, 6, new Vector2(0.3f, 0f), new Vector2(0.3f, 0.3f), new Vector2(0.2f, 0.42f), new Vector2(0f, 0.42f)).Create("West pan", transform).transform;
            eastPan = Pan().Create("East pan", transform).transform;

            new MeshBuilder().Of(Surface.Stone).Block(new Vector3(0f, 0.4f, 0f), new Vector3(4.9f, 0.8f, 0.8f), 0.06f).Of(Surface.Pale).Block(new Vector3(0f, 0.84f, 0f), new Vector3(5.1f, 0.12f, 0.95f), 0.03f)
                .Create("Stone shelf", transform, true, new Vector3(0f, 0f, -2.2f));
            // Size says nothing about weight, on purpose.
            var sizes = new[] { 0.5f, 0.44f, 0.54f, 0.4f, 0.48f, 0.6f };
            for (var i = 0; i < 6; i++)
            {
                var stone = i;
                var part = Interactable.Create<Interactable>($"Stone {Hall.Signs[i]}", transform, Resting(i), new Vector3(0.68f, 0.72f, 0.6f));
                new MeshBuilder().Of(Surface.Stone).Block(new Vector3(0f, sizes[i] * 0.5f - 0.3f, 0f), new Vector3(sizes[i], sizes[i], sizes[i] * 0.8f), 0.07f)
                    .Of(Surface.Dark).Glyph(Hall.Signs[i], new Vector3(0f, sizes[i] * 0.5f - 0.3f, -sizes[i] * 0.4f), sizes[i] * 0.33f).Create("Shape", part.transform);
                part.Station = station;
                stones[i] = part.transform;
                part.Used += () =>
                {
                    // Shelf, west, east, and back to the shelf.
                    places[stone] = (places[stone] + 1) % 3;
                    if (puzzle.AcceptsInput) puzzle.Set("places", places);
                    Sounds.Play(Sound.Settle, part.transform.position, 0.8f);
                };
            }
            puzzle.Restored += () =>
            {
                places = puzzle.GetList("places");
                tilt = Tilt;
                PlaceScales(1000f);
            };
            void Lock()
            {
                foreach (var stone in stones) stone.GetComponent<Interactable>().Locked = !puzzle.Available;
            }
            puzzle.Restored += Lock;
            puzzle.AvailabilityChanged += Lock;
            Player.FocusChanged += () =>
            {
                if (Player.Station == station) Hud.Lesson(Save, "scales", "Tap a stone to move it: shelf, left pan, right pan.");
            };
        }

        float Tilt => Mathf.Clamp(Hall.Scales.Difference(places), -12f, 12f) * DegreesPerMeasure;

        static Vector3 Resting(int stone) => new Vector3((stone - 2.5f) * 0.8f, 1.21f, -2.2f);

        Vector3 Place(int stone)
        {
            if (places[stone] == BalanceScale.Shelf) return Resting(stone);
            var pan = places[stone] == BalanceScale.West ? westPan : eastPan;
            // Three beside each other, two on those, one on top: however many there are, all can be seen and touched.
            var before = 0;
            for (var i = 0; i < stone; i++)
                if (places[i] == places[stone]) before++;
            var (x, row) = before < 3 ? (before - 1f, 0) : before < 5 ? (before - 3.5f, 1) : (0f, 2);
            return pan.localPosition + new Vector3(x * 0.64f, -PanDrop + 0.32f + row * 0.58f, -0.2f);
        }

        void PlaceScales(float rate)
        {
            tilt = Ease(tilt, Tilt, rate * 0.35f);
            // Heavier in the west turns the beam against the clock.
            var turn = Quaternion.AngleAxis(tilt, Vector3.forward);
            beam.localRotation = turn;
            westPan.localPosition = Pivot + turn * Vector3.left * ArmLength;
            eastPan.localPosition = Pivot + turn * Vector3.right * ArmLength;
            for (var i = 0; i < stones.Length; i++)
            {
                var goal = Place(i);
                stones[i].localPosition = rate > 100f ? goal : Vector3.Lerp(stones[i].localPosition, goal, 1f - Mathf.Exp(-rate * Time.deltaTime));
            }
        }

        protected override void Animate() => PlaceScales(7f);

        // --- 3. The Ledger

        void BuildLedger()
        {
            var puzzle = Puzzles[Hall.Ledger];
            var spot = new Spot(new Vector3(-5.65f, 1.75f, 16.7f), Vector3.back);
            BuildSigns(puzzle, "seats", Hall.Signs, spot, "ledger");
            new MeshBuilder().At(spot.Centre, spot.Facing).Of(Surface.Stone).Block(new Vector3(0f, -1.35f, 0.1f), new Vector3(5.6f, 1.1f, 1f), 0.06f).Create("Ledger foot", transform, true);
        }

        // --- Optional: four seeds

        void BuildSeeds()
        {
            var puzzle = Puzzles[Hall.Seeds];
            var fronts = new[] { Vector3.right, Vector3.forward, Vector3.forward, Vector3.left };
            var near = new[] { "corner", "column", "behind", "niche" };
            var found = new GameObject[4];
            // Two of the places need a small face to be carved on.
            new MeshBuilder().Of(Surface.Stone).Block(new Vector3(5.5f, 1.1f, -21.08f), new Vector3(0.5f, 0.5f, 0.2f), 0.04f).Block(new Vector3(0f, 0.4f, 2.3f), new Vector3(0.6f, 0.7f, 0.2f), 0.04f).Create("Seed stones", transform, true);
            for (var i = 0; i < 4; i++)
            {
                var index = i;
                var spot = new Spot(Hall.HiddenSeeds[i].ToUnity(), fronts[i]);
                new MeshBuilder().At(Vector3.zero, spot.Facing).Of(Surface.Dark).Glyph("seed", Vector3.zero, 0.15f).Create("Seed", transform, false, spot.Centre);
                found[i] = new MeshBuilder().At(Vector3.zero, spot.Facing).Of(Surface.Light).Glyph("seed", new Vector3(0f, 0f, -0.01f), 0.17f).Create("Seed light", transform, false, spot.Centre);
                var part = Interactable.Create<Interactable>($"Seed {i + 1}", transform, spot.Centre, Vector3.one * 0.6f);
                part.Approach = Graph[near[i]];
                part.Reach = 4.6f;
                part.Used += () =>
                {
                    var state = puzzle.GetList("found");
                    if (state[index] == 1) return;
                    state[index] = 1;
                    puzzle.Set("found", state);
                    Show();
                    Sounds.PlayNote(state.Sum() - 1, spot.Centre);
                    if (!puzzle.Solved) Hud.Caption($"A carved seed lights up. {state.Sum()} of 4.");
                };
            }
            void Show()
            {
                for (var i = 0; i < 4; i++) found[i].SetActive(puzzle.GetList("found")[i] == 1);
            }
            puzzle.Restored += Show;
            BuildNiche(Hall.Seeds, "counted", new Vector3(6.2f, 0f, 16.4f), Vector3.back, "niche");
        }

        // --- What happens

        protected override IEnumerator Introduction()
        {
            yield return Player.Play(new PlayerRig.Shot { From = new Vector3(-7f, 5f, -26f), To = new Vector3(-2.5f, 3f, -25f), LookFrom = new Vector3(3f, 2f, -9f), LookTo = new Vector3(0f, 2f, -9f), Seconds = 5f, Fov = 56f });
            Hud.Caption("Below the gate is a hall without a roof. Something heavy used to be decided here.", 5f);
        }

        protected override void ShowRestoredWorld() => LightPortal(Puzzles.IsSolved(Hall.Ledger));

        protected override IEnumerator Consequence(string id)
        {
            switch (id)
            {
                case Hall.Bolt:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(-1.5f, 2.2f, -14.5f), new Vector3(0f, 1.9f, -8.5f), 3.6f, new Vector3(1f, 0f, 1.2f), 56f);
                    break;
                case Hall.Balance:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(-3.6f, 2.6f, 1.6f), new Vector3(0f, 1.8f, 6.5f), 3.6f, new Vector3(0.6f, 0f, 0.8f), 56f);
                    break;
                case Hall.Ledger:
                    LightPortal(true);
                    yield return Player.Glance(new Vector3(-2.4f, 2f, 9f), new Vector3(0f, 2.1f, 16.4f), 3.2f, new Vector3(1.2f, 0f, 0.8f), 56f);
                    break;
                case Hall.Seeds:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(3f, 2f, 11.4f), new Vector3(6.2f, 1.4f, 16.4f), 3f, new Vector3(0.6f, 0f, 0.6f));
                    break;
            }
        }
    }
}
