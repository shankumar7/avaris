using System.Collections;
using System.Linq;
using Avaris.Core;
using UnityEngine;
using Colossus = Avaris.Core.BuriedColossus;

namespace Avaris
{
    /// <summary>Level 1-5: one stone figure, buried to the chin, with puzzles in its hands, its eyes and its heart.</summary>
    public sealed class ColossusLevel : LevelScene
    {
        public override string Id => Colossus.LevelId;
        public override Track Music => Track.Colossus;

        static readonly Vector3 WestHand = new Vector3(-12.4f, 0f, -7f), EastHand = new Vector3(12.4f, 0f, -7f);
        static readonly Vector3 Desk = new Vector3(0f, 0f, -19.2f);
        static readonly Vector3 HeartAt = new Vector3(0f, 2.35f, 16.2f);
        const float NotchWidth = 0.2f, RingRadius = 1f, RingApart = 0.809f;

        Hand west, east;
        FocusStation fistStation, palmTablet;
        readonly SlideMechanism[] handles = new SlideMechanism[2];
        readonly LineRenderer[] gazes = new LineRenderer[2];
        readonly Transform[] eyes = new Transform[2];
        readonly GameObject[] shutEyes = new GameObject[2], stoneLights = new GameObject[Colossus.StonePlaces.Length], looks = new GameObject[3];
        GameObject gazeSpot;
        float blink;
        readonly StepMechanism[] rings = new StepMechanism[2];
        readonly Transform[] stones = new Transform[8];

        protected override void Build()
        {
            Desert.Build(transform);
            Desert.Light(transform, new Vector3(-0.5f, -0.72f, 0.56f), new Color(1f, 0.87f, 0.7f), 2.1f, 0.25f);
            BuildBody();
            BuildHead();
            BuildRuins();
            BuildFist();
            BuildDesk();
            BuildStones();
            BuildHeart();
            BuildCount();
            BuildPortal(new Vector3(0f, 2.15f, 20.4f));

            AddTablet("fist_rule", new Vector3(-16.4f, 1.25f, -12.8f), new Vector3(4f, 0f, -2.2f), "hand", new[] { "gate" }, 0, true);
            AddTablet("gaze_rule", new Vector3(3.4f, 1.25f, -24.6f), new Vector3(-3.4f, 0f, 2.4f), "desk", new[] { "eye" }, 0, true);
            AddTablet("gaze_first", new Vector3(-16.6f, 1.25f, -18f), new Vector3(4.2f, 0f, 3f), "hand", new string[0], 1, true);
            AddTablet("gaze_second", new Vector3(7f, 1.25f, -7.2f), new Vector3(-4.8f, 0f, 0.8f), "yard", new string[0], 2, true);
            palmTablet = AddTablet("gaze_third", WestHand + new Vector3(0f, 3.2f, -0.55f), Vector3.back, "hand", new string[0], 3);
            AddTablet("heart_rule", new Vector3(-3.19f, 1.6f, 11.4f), Vector3.right, "chamber", new[] { "dusk", "zenith", "dawn" });
            AddTablet("hand_numbers", new Vector3(16.2f, 1.25f, -11.8f), new Vector3(-3.8f, 0f, -3.2f), "other_hand", new[] { "twin" }, 0, true);
            AddTablet("hand_question", new Vector3(15.4f, 1.25f, -24f), new Vector3(1f, 0f, 3.4f), "figures_east", new[] { "eye", "twin" }, 0, true);

            var cord = new MeshBuilder().Of(Surface.Gold).At(new Vector3(0f, 0.05f, 0f), Quaternion.Euler(82f, 20f, 0f)).Ring(Vector3.zero, 0.2f, 0.24f, 0.04f, 24).Ring(new Vector3(0.05f, 0.03f, -0.03f), 0.15f, 0.19f, 0.04f, 24, 30f, 330f).Of(Surface.Dark);
            foreach (var angle in new[] { 0f, 80f, 150f, 205f, 245f, 275f, 295f }) cord.Block(MeshBuilder.Clock(angle) * 0.22f, Vector3.one * 0.075f, 0.02f);
            AddArtifact("measuring_cord", new Vector3(-10.6f, Desert.Height(-10.6f, 15f) + 0.01f, 15f), cord, "behind");
        }

        // --- The figure

        void BuildBody()
        {
            var random = new System.Random(1505);
            var body = new MeshBuilder();
            // Her chest is a chamber. The way in is where the breastbone would be.
            foreach (var side in new[] { -1f, 1f })
            {
                body.At(Vector3.zero).Of(Surface.Pale).Block(new Vector3(side * 3.3f, 1.9f, 7.6f), new Vector3(3.4f, 4.4f, 1.2f), 0.4f);
                body.Block(new Vector3(side * 6.2f, 2.2f, 9.2f), new Vector3(3.4f, 5f, 3.8f), 0.9f);
                body.Of(Surface.Stone).Block(new Vector3(side * 5.4f, 2.2f, 14.6f), new Vector3(4.2f, 5f, 8f), 0.6f);
                body.Of(Surface.Pale).Block(new Vector3(side * 7.6f, 5.6f, 11.4f), new Vector3(5f, 3f, 6.4f), 1.2f); // Shoulders.
                body.At(new Vector3(side * 9.6f, 2.4f, 7.6f), Quaternion.Euler(-28f, 0f, side * 9f)).Block(Vector3.zero, new Vector3(2.8f, 7f, 2.8f), 0.8f); // Upper arms.
                body.Of(Surface.Gold).Block(new Vector3(0f, 0.6f, 0f), new Vector3(2.92f, 0.4f, 2.92f), 0.1f);
                // The passage behind the heart.
                body.At(Vector3.zero).Of(Surface.Stone).Block(new Vector3(side * 3.45f, 2.1f, 19.4f), new Vector3(2f, 4.8f, 3.8f), 0.08f);
            }
            body.At(Vector3.zero).Of(Surface.Pale).Block(new Vector3(0f, 5.3f, 8f), new Vector3(8.6f, 2.4f, 2.4f), 0.7f);
            body.Of(Surface.Stone).Block(new Vector3(0f, 5.1f, 13.4f), new Vector3(9f, 1.9f, 10f), 0.3f);
            body.Block(new Vector3(0f, 4.7f, 19.4f), new Vector3(8.6f, 1.2f, 3.8f), 0.1f);
            // Floor, from the yard to the portal.
            body.Of(Surface.Stone).Block(new Vector3(0f, -0.12f, 13.6f), new Vector3(6.6f, 0.24f, 15.4f), 0.02f);
            // A collar of glaze and gold.
            body.Of(Surface.Glaze).Block(new Vector3(0f, 4.75f, 6.78f), new Vector3(7.4f, 0.34f, 0.12f), 0.03f).Of(Surface.Gold);
            for (var i = -5; i <= 5; i++) body.Block(new Vector3(i * 0.66f, 4.36f + Mathf.Abs(i) * 0.05f, 6.82f), new Vector3(0.16f, 0.42f, 0.1f), 0.03f);
            body.Create("Body", transform, true);

            var door = new MeshBuilder().Of(Surface.Stone).Block(Vector3.zero, new Vector3(3.3f, 4.1f, 0.5f), 0.06f).Of(Surface.Dark).Glyph("dusk", new Vector3(-0.72f, 0.1f, -0.25f), 0.42f).Glyph("dawn", new Vector3(0.72f, 0.1f, -0.25f), 0.42f)
                .Create("Breastbone", transform, true, new Vector3(0f, 2f, 7.5f)).transform;
            AddDoor(Colossus.Gaze, door, Vector3.down * 4.25f, 4f, "chamber");

            var glow = new GameObject("Chamber light").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.position = new Vector3(0f, 3.5f, 12.4f);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.78f, 0.52f);
            glow.range = 11f;
            glow.intensity = 11f;

            // Sand has run up against her on both sides.
            var drift = new MeshBuilder().Of(Surface.Sand);
            foreach (var (x, z, size) in new[] { (-9f, 20.6f, 4.6f), (9.2f, 16.4f, 5f), (8.6f, 21f, 5.4f), (-8.4f, 21.6f, 5f) })
                drift.Lathe(new Vector3(x, -0.6f, z), 14, new Vector2(size, 0f), new Vector2(size * 0.6f, size * 0.32f), new Vector2(size * 0.2f, size * 0.5f), new Vector2(0f, size * 0.52f));
            drift.Create("Drifts", transform, true);
        }

        void BuildHead()
        {
            var head = new MeshBuilder().Of(Surface.Pale)
                .Block(new Vector3(0f, 11.7f, 12.4f), new Vector3(8.6f, 6.4f, 7f), 1.7f) // Skull.
                .Block(new Vector3(0f, 8.3f, 12.1f), new Vector3(6.8f, 4.6f, 6.4f), 1.5f) // Jaw.
                .Block(new Vector3(0f, 11.95f, 8.75f), new Vector3(7.4f, 0.7f, 1f), 0.25f) // Brow.
                .Block(new Vector3(0f, 10f, 8.45f), new Vector3(1f, 3.4f, 1.3f), 0.35f)
                .Block(new Vector3(0f, 8.55f, 8.3f), new Vector3(1.7f, 0.75f, 1.4f), 0.3f)
                .Block(new Vector3(0f, 7.5f, 8.75f), new Vector3(2.4f, 0.36f, 0.7f), 0.15f)
                .Block(new Vector3(0f, 7.04f, 8.8f), new Vector3(2f, 0.42f, 0.7f), 0.18f);
            foreach (var side in new[] { -1f, 1f })
            {
                head.Of(Surface.Pale).Block(new Vector3(side * 2.75f, 9.1f, 9.1f), new Vector3(2.1f, 1.1f, 1f), 0.45f); // Cheeks.
                head.Block(new Vector3(side * 4.5f, 10.4f, 12.2f), new Vector3(0.7f, 2.4f, 1.6f), 0.3f);
                head.Of(Surface.Dark).Block(new Vector3(side * 2.6f, 10.6f, 8.93f), new Vector3(2.2f, 1.5f, 0.24f), 0.1f);
            }
            // A crown of the same broken ring that stands over the first temple.
            head.At(new Vector3(0f, 12.2f, 13.4f)).Of(Surface.Stone).Ring(Vector3.zero, 4.7f, 6.2f, 1.2f, 44, -112f, 66f).Of(Surface.Glaze).Ring(new Vector3(0f, 0f, -0.62f), 5.3f, 5.6f, 0.16f, 44, -110f, 64f);
            head.At(Vector3.zero).Of(Surface.Gold).Glyph("zenith", new Vector3(0f, 13.4f, 8.9f), 0.7f);
            head.Create("Head", transform, true);

            for (var i = 0; i < 2; i++)
            {
                var at = Colossus.Eyes[i].ToUnity();
                eyes[i] = new MeshBuilder().Of(Surface.Light).Lathe(Vector3.zero, 14, new Vector2(0f, -0.62f), new Vector2(0.44f, -0.44f), new Vector2(0.62f, 0f), new Vector2(0.44f, 0.44f), new Vector2(0f, 0.62f))
                    .Of(Surface.Gold).Ring(new Vector3(0f, 0f, -0.58f), 0.2f, 0.34f, 0.1f, 20).Create($"Eye {i + 1}", transform, false, at).transform;
                shutEyes[i] = new MeshBuilder().Of(Surface.Pale).Block(new Vector3(0f, 0.36f, 0f), new Vector3(1.7f, 0.76f, 1.4f), 0.3f).Block(new Vector3(0f, -0.36f, 0f), new Vector3(1.7f, 0.76f, 1.4f), 0.3f)
                    .Create($"Lid {i + 1}", transform, false, at);
                gazes[i] = Beam($"Gaze {i + 1}", 0.13f);
                gazes[i].positionCount = 2;
            }
        }

        void BuildRuins()
        {
            var random = new System.Random(515);
            float R(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            var ruins = new MeshBuilder().Of(Surface.Stone);
            // Two walls that carry the first figures.
            ruins.At(new Vector3(-9.4f, -0.2f, -25f), Quaternion.Euler(0f, 90f, 0f)).Masonry(Vector3.zero, new Vector3(5.4f, 1.9f, 0.7f), 0.95f, 1.8f, random);
            ruins.At(new Vector3(19.4f, -0.2f, -20.6f), Quaternion.Euler(0f, 90f, 0f)).Masonry(Vector3.zero, new Vector3(3.8f, 2.7f, 0.7f), 0.9f, 1.7f, random);
            foreach (var (x, z) in new[] { (-20f, -26f), (20f, 3f), (-20f, 2f), (21f, -8f), (-21f, -11f), (6f, -30.5f) })
                ruins.At(new Vector3(x, -0.3f, z), Quaternion.Euler(R(-4f, 4f), R(0f, 90f), R(-4f, 4f)))
                    .Lathe(Vector3.zero, 10, new Vector2(0.95f, 0f), new Vector2(0.95f, 0.4f), new Vector2(0.72f, 0.5f), new Vector2(0.66f, R(1.4f, 3.6f)), new Vector2(0f, R(3.3f, 3.6f)));
            for (var i = 0; i < 34; i++)
            {
                var x = R(-23f, 23f);
                var z = R(-31f, 6f);
                // Keep the yard, the hands and the ways between them clear.
                if (Mathf.Abs(x) < 17.5f && z > -25f || Mathf.Abs(x) < 9f) continue;
                var size = R(0.3f, 1f);
                ruins.At(new Vector3(x, Desert.Height(x, z) + size * 0.1f, z), Quaternion.Euler(R(-20f, 20f), R(0f, 360f), R(-20f, 20f)))
                    .Block(Vector3.zero, new Vector3(size * R(0.8f, 1.7f), size * R(0.5f, 0.9f), size), size * 0.12f);
            }
            ruins.Create("Ruins", transform, true);

            var figures = new MeshBuilder();
            AddFigures(figures, new Spot(new Vector3(-9.02f, 0.62f, -25f), Vector3.right), Colossus.Figures[0]);
            AddFigures(figures, new Spot(new Vector3(19.02f, 0.62f, -20.6f), Vector3.left), Colossus.Figures[1]);
            AddFigures(figures, new Spot(WestHand + new Vector3(0f, 0.72f, 0.63f), Vector3.forward), Colossus.Figures[2]);
            figures.Create("Figures", transform);
        }

        static void AddFigures(MeshBuilder shape, Spot spot, int count)
        {
            shape.At(spot.Centre, spot.Facing).Of(Surface.Dark);
            for (var i = 0; i < count; i++)
            {
                var x = (i - (count - 1) * 0.5f) * 0.235f;
                var tall = 0.3f + i * 5 % 3 * 0.03f;
                shape.Block(new Vector3(x, tall * 0.5f - 0.2f, 0f), new Vector3(0.11f, tall, 0.05f), 0.015f).Disc(new Vector3(x, tall - 0.12f, -0.03f), 0.062f, 12);
            }
        }

        // --- Hands

        /// <summary>A hand that stands in the sand with its palm to the south. Finger 0 is the thumb.</summary>
        sealed class Hand
        {
            public readonly Transform[] Roots = new Transform[5], Middles = new Transform[5], Tips = new Transform[5];
            public readonly Interactable[] Parts = new Interactable[5];
            public readonly float[] Shown = new float[5], Shake = new float[5];
            public float Side;

            /// <param name="closed">0 when raised, 1 when folded.</param>
            public void Pose(int finger, float closed)
            {
                closed += Mathf.Sin(Shake[finger] * 38f) * Shake[finger] * 0.05f;
                if (finger == 0)
                {
                    Roots[0].localRotation = Quaternion.AngleAxis(165f * Side * closed, Vector3.up) * Quaternion.AngleAxis(-Side * Mathf.Lerp(48f, 84f, closed), Vector3.forward);
                    Tips[0].localRotation = Quaternion.AngleAxis(Side * Mathf.Lerp(16f, -8f, closed), Vector3.forward);
                    return;
                }
                Roots[finger].localRotation = Quaternion.AngleAxis(-Mathf.Lerp(3f, 90f, closed), Vector3.right);
                Middles[finger].localRotation = Quaternion.AngleAxis(-Mathf.Lerp(4f, 88f, closed), Vector3.right);
                Tips[finger].localRotation = Quaternion.AngleAxis(-Mathf.Lerp(4f, 62f, closed), Vector3.right);
            }
        }

        /// <param name="side">Which way the thumb points: 1 for east, -1 for west.</param>
        Hand BuildHand(string label, Vector3 at, float side, Puzzle puzzle, string key, FocusStation station)
        {
            var hand = new Hand { Side = side };
            new MeshBuilder().Of(Surface.Pale).Block(new Vector3(0f, 0.6f, 0f), new Vector3(2.5f, 2.2f, 1.2f), 0.2f).Block(new Vector3(0f, 2.6f, 0f), new Vector3(3.3f, 2.8f, 0.95f), 0.3f)
                .Of(Surface.Gold).Block(new Vector3(0f, 1.5f, 0f), new Vector3(2.6f, 0.2f, 1.3f), 0.04f).Of(Surface.Glaze).Block(new Vector3(0f, 1.3f, 0f), new Vector3(2.56f, 0.12f, 1.26f), 0.03f)
                .Create($"{label} palm", transform, true, at);
            for (var i = 0; i < 5; i++)
            {
                var finger = i;
                var thumb = i == 0;
                var length = new[] { 1.3f, 1.05f, 1.15f, 1.08f, 0.88f }[i];
                var width = thumb ? 0.72f : 0.7f;
                Transform Piece(Transform parent, Vector3 from, float tall, bool last)
                {
                    var shape = new MeshBuilder().Of(Surface.Pale).Block(new Vector3(0f, tall * 0.5f, 0f), new Vector3(width, tall + 0.24f, 0.64f), 0.2f);
                    if (last) shape.Of(Surface.Glaze).Block(new Vector3(0f, tall * 0.72f, 0.32f), new Vector3(width * 0.55f, 0.34f, 0.05f), 0.02f);
                    return shape.Create($"{label} finger {finger + 1}", parent, false, from).transform;
                }
                var x = side * (1.23f - 0.82f * (i - 1));
                hand.Roots[i] = Piece(transform, at + (thumb ? new Vector3(side * 1.55f, 2.05f, -0.5f) : new Vector3(x, 4f, -0.05f)), length, false);
                hand.Middles[i] = thumb ? hand.Roots[i] : Piece(hand.Roots[i], Vector3.up * length, length * 0.82f, false);
                hand.Tips[i] = Piece(hand.Middles[i], Vector3.up * (thumb ? length : length * 0.82f), length * 0.72f, true);
                var part = Interactable.Create<Interactable>($"{label} touch {i + 1}", transform, at + (thumb ? new Vector3(side * 1.1f, 2.15f, -0.8f) : new Vector3(x, 4.85f, -0.6f)),
                    thumb ? new Vector3(3.6f, 1.25f, 1.7f) : new Vector3(0.8f, 4.1f, 1.8f));
                part.Station = station;
                LockWith(puzzle, part);
                hand.Parts[i] = part;
            }
            puzzle.Restored += () =>
            {
                for (var i = 0; i < 5; i++) hand.Pose(i, hand.Shown[i] = puzzle.GetList(key)[i]);
            };
            return hand;
        }

        static void AnimateHand(Hand hand, int[] closed)
        {
            for (var i = 0; i < 5; i++)
            {
                hand.Shake[i] = Mathf.MoveTowards(hand.Shake[i], 0f, Time.deltaTime * 3f);
                if (hand.Shake[i] <= 0f && Mathf.Abs(hand.Shown[i] - closed[i]) < 0.001f) continue;
                hand.Pose(i, hand.Shown[i] = Mathf.MoveTowards(Ease(hand.Shown[i], closed[i], 7f), closed[i], Time.deltaTime * 0.05f));
            }
        }

        // --- 1. The fist

        void BuildFist()
        {
            var puzzle = Puzzles[Colossus.Fist];
            fistStation = AddStation("The Closed Hand", WestHand + new Vector3(0f, 3.4f, -0.4f), new Vector3(5.4f, 6.6f, 2.2f), WestHand + new Vector3(0f, 3.5f, -8.2f), WestHand + new Vector3(0f, 3.8f, 0f), "hand", 56f);
            west = BuildHand("West", WestHand, 1f, puzzle, "closed", fistStation);
            for (var i = 0; i < 5; i++)
            {
                var finger = i;
                west.Parts[i].Used += () =>
                {
                    var closed = puzzle.GetList("closed");
                    if (LockedFingers.CanMove(closed, finger))
                    {
                        Sounds.Play(Sound.Slide, west.Parts[finger].transform.position, 0.5f);
                        puzzle.Set("closed", LockedFingers.Move(closed, finger));
                        return;
                    }
                    Sounds.Play(Sound.Knock, west.Parts[finger].transform.position, 0.6f);
                    west.Shake[finger] = 1f;
                };
            }
            AddReset(puzzle, fistStation, WestHand + new Vector3(-2.1f, 1.1f, -0.9f), Quaternion.identity);
            new MeshBuilder().Of(Surface.Stone).Block(Vector3.zero, new Vector3(0.6f, 1.5f, 0.5f), 0.08f).Create("Reset stone", transform, true, WestHand + new Vector3(-2.1f, 0.7f, -0.6f));
            Player.FocusChanged += () =>
            {
                if (Player.Station == fistStation) Hud.Lesson(Save, "fist", "Tap a finger to open or close it. A finger that is held will only shake.");
            };
        }

        /// <summary>An open hand has nothing left to touch except what it held.</summary>
        void ShowPalm()
        {
            var open = Puzzles.IsSolved(Colossus.Fist);
            fistStation.gameObject.SetActive(!open);
            foreach (var part in west.Parts) part.gameObject.SetActive(!open);
            palmTablet.gameObject.SetActive(open);
        }

        // --- 2. The eyes

        void BuildDesk()
        {
            var puzzle = Puzzles[Colossus.Gaze];
            var station = AddStation("The Desk", Desk + Vector3.up * 1.1f, new Vector3(5.8f, 1.3f, 1.8f), new Vector3(0f, 3.1f, -23.4f), new Vector3(0f, 2.4f, -8f), "desk", 58f);
            var desk = new MeshBuilder().Of(Surface.Stone).Block(new Vector3(0f, 0.4f, 0f), new Vector3(5.6f, 1.2f, 1.4f), 0.08f).Of(Surface.Pale).Block(new Vector3(0f, 1.04f, 0f), new Vector3(5.8f, 0.14f, 1.6f), 0.04f);
            for (var eye = 0; eye < 2; eye++)
            {
                var index = eye;
                var centre = Desk + new Vector3(eye == 0 ? -1.6f : 1.6f, 1.12f, 0f);
                desk.At(centre - Desk).Of(Surface.Dark).Block(Vector3.zero, new Vector3(NotchWidth * 10f + 0.24f, 0.04f, 0.16f), 0.01f).Of(Surface.Gold);
                for (var notch = 0; notch < Colossus.EyeNotches; notch++)
                    desk.Block(new Vector3((notch - 5) * NotchWidth, 0f, -0.3f), new Vector3(0.03f, 0.03f, notch % 5 == 0 ? 0.3f : 0.18f), 0.005f);
                var part = Interactable.Create<SlideMechanism>(eye == 0 ? "West handle" : "East handle", transform, centre, new Vector3(0.62f, 0.7f, 1.1f));
                new MeshBuilder().Of(Surface.Gold).Lathe(Vector3.zero, 12, new Vector2(0.17f, 0f), new Vector2(0.17f, 0.08f), new Vector2(0.07f, 0.14f), new Vector2(0.07f, 0.3f), new Vector2(0.15f, 0.38f), new Vector2(0f, 0.5f)).Create("Shape", part.transform);
                part.Station = station;
                part.Axis = Vector3.right * NotchWidth;
                part.Range = () => (0, Colossus.EyeNotches - 1);
                part.Present = value =>
                {
                    part.transform.localPosition = centre + Vector3.right * ((value - 5f) * NotchWidth);
                    ShowGaze();
                };
                part.Stepped += step =>
                {
                    var state = puzzle.GetList("eyes");
                    state[index] = step;
                    puzzle.Set("eyes", state);
                };
                puzzle.Restored += () => part.Jump(puzzle.GetList("eyes")[index]);
                LockWith(puzzle, part);
                handles[eye] = part;
            }
            desk.At(new Vector3(0f, 1.12f, 0f), Quaternion.Euler(90f, 0f, 0f)).Of(Surface.Glaze).Disc(new Vector3(0f, 0f, -0.012f), 0.4f, 28).Of(Surface.Gold).Glyph("eye", new Vector3(0f, 0f, -0.02f), 0.3f);
            desk.Create("Desk", transform, true, Desk);
            for (var i = 0; i < 3; i++)
            {
                var at = Desk + new Vector3((i - 1) * 0.3f, 1.16f, 0.58f);
                new MeshBuilder().Of(Surface.Dark).Lathe(Vector3.zero, 12, new Vector2(0.1f, -0.06f), new Vector2(0.1f, 0f), new Vector2(0f, 0.01f)).Create("Look", transform, false, at);
                looks[i] = new MeshBuilder().Of(Surface.Light).Lathe(Vector3.zero, 12, new Vector2(0.09f, 0f), new Vector2(0.07f, 0.09f), new Vector2(0f, 0.12f)).Create("Look light", transform, false, at);
            }

            var lid = Interactable.Create<Interactable>("Eyelid", transform, Desk + new Vector3(0f, 1.2f, 0f), new Vector3(0.9f, 0.4f, 0.9f));
            lid.Station = station;
            lid.Used += () =>
            {
                blink = 0.4f;
                var seen = Colossus.StoneSeen(puzzle.GetList("eyes"));
                if (seen < 0)
                {
                    Sounds.Play(Sound.Knock, lid.transform.position);
                    Hud.Caption("She closes her eyes on nothing in particular.");
                }
                else
                {
                    Sounds.Play(Sound.Lamp, lid.transform.position);
                    puzzle.Set("seen", SequenceTracker.Push(Colossus.GazeAnswer, puzzle.GetList("seen"), seen));
                }
                ShowGaze();
            };
            LockWith(puzzle, lid);
            puzzle.Restored += ShowGaze;
            Player.FocusChanged += () =>
            {
                if (Player.Station == station && puzzle.AcceptsInput) Hud.Lesson(Save, "eyes", "Slide the two handles to turn her eyes. Press the eyelid between them to keep what she sees.");
            };
        }

        void BuildStones()
        {
            for (var i = 0; i < Colossus.StonePlaces.Length; i++)
            {
                var at = Colossus.StonePlaces[i].ToUnity();
                new MeshBuilder().Of(Surface.Stone).Block(new Vector3(0f, 0.05f, 0f), new Vector3(1.4f, 0.4f, 0.8f), 0.06f).Of(Surface.Pale).Block(new Vector3(0f, 0.85f, 0f), new Vector3(1.12f, 1.4f, 0.42f), 0.1f)
                    .Of(Surface.Dark).Glyph(Colossus.StoneSigns[i], new Vector3(0f, 0.92f, -0.21f), 0.42f, 0f, 0.18f).Create($"Seen stone {i + 1}", transform, true, at);
                stoneLights[i] = new MeshBuilder().Of(Surface.Light).Glyph(Colossus.StoneSigns[i], new Vector3(0f, 0.92f, -0.225f), 0.42f, 0f, 0.2f).Block(new Vector3(0f, 1.57f, 0f), new Vector3(1f, 0.04f, 0.3f), 0.01f).Create("Seen", transform, false, at);
            }
            gazeSpot = new MeshBuilder().At(Vector3.zero, Quaternion.Euler(90f, 0f, 0f)).Of(Surface.Light).Ring(Vector3.zero, 0.75f, 0.9f, 0.04f, 32).Create("Gaze spot", transform);
        }

        void ShowGaze()
        {
            if (gazeSpot == null || handles.Any(h => h == null)) return;
            var puzzle = Puzzles[Colossus.Gaze];
            var awake = Puzzles.IsSolved(Colossus.Fist);
            var open = awake && blink <= 0f;
            float a = handles[0].Value, b = handles[1].Value;
            var crossing = Colossus.Crossing(a, b);
            // Where the lines do not meet, both eyes look over everything at the horizon.
            var depth = crossing is System.Numerics.Vector3 at ? Colossus.Eyes[0].Z - at.Z : 60f;
            for (var i = 0; i < 2; i++)
            {
                var look = Colossus.Look(handles[i].Value).ToUnity();
                var from = Colossus.Eyes[i].ToUnity();
                var to = from + look * (depth / -look.z);
                to.y = crossing.HasValue ? 0.9f : from.y - 1f;
                eyes[i].rotation = Quaternion.LookRotation(from - to);
                eyes[i].gameObject.SetActive(open);
                shutEyes[i].SetActive(!open);
                gazes[i].enabled = open;
                gazes[i].SetPositions(new[] { from, to });
            }
            gazeSpot.SetActive(open && crossing.HasValue);
            if (crossing is System.Numerics.Vector3 spot) gazeSpot.transform.localPosition = spot.ToUnity() + Vector3.up * 0.06f;
            var still = Mathf.Abs(a - Mathf.Round(a)) + Mathf.Abs(b - Mathf.Round(b)) < 0.2f;
            var seen = open && still ? Colossus.StoneSeen(new[] { Mathf.RoundToInt(a), Mathf.RoundToInt(b) }) : -1;
            for (var i = 0; i < stoneLights.Length; i++) stoneLights[i].SetActive(i == seen);
            for (var i = 0; i < 3; i++) looks[i].SetActive(i < puzzle.GetList("seen").Length);
        }

        // --- 3. The heart

        static Vector3 PlaceOnRing(int ring, float place) =>
            new Vector3((ring == 0 ? -1f : 1f) * RingApart * RingRadius, 0f, 0f) + MeshBuilder.Clock((ring == 0 ? 54f : 306f) + 72f * place) * RingRadius;

        void BuildHeart()
        {
            var puzzle = Puzzles[Colossus.Heart];
            var slab = new GameObject("Heart").transform;
            slab.SetParent(transform, false);
            slab.localPosition = HeartAt;
            var back = new MeshBuilder().Of(Surface.Stone).Block(new Vector3(0f, -0.3f, 0.2f), new Vector3(4.86f, 4.2f, 0.5f), 0.05f);
            foreach (var ring in new[] { 0, 1 })
            {
                var centre = new Vector3((ring == 0 ? -1f : 1f) * RingApart * RingRadius, 0f, -0.05f);
                back.Of(Surface.Dark).Ring(centre, RingRadius - 0.1f, RingRadius + 0.1f, 0.03f, 48);
                // Which chamber is whose is carved above it.
                back.Of(Surface.Dark).Glyph(Colossus.HeartSigns[ring * 2], new Vector3(centre.x * 1.5f, 1.52f, -0.05f), 0.15f);
            }
            back.Glyph("zenith", new Vector3(0f, 1.52f, -0.05f), 0.15f);
            back.Create("Heart slab", slab, true);
            AddDoor(Colossus.Heart, slab, Vector3.down * 4.5f, 4f);

            var station = AddStation("Two Chambers", HeartAt + Vector3.back * 0.1f, new Vector3(4.6f, 3.6f, 1f), HeartAt + new Vector3(0f, 0.05f, -4.5f), HeartAt, "chamber", 48f);
            RetireWith(puzzle, station);
            for (var i = 0; i < 2; i++)
            {
                var ring = i;
                var way = i == 0 ? -1f : 1f;
                var knob = new MeshBuilder().Of(Surface.Pale).Ring(Vector3.zero, 0.2f, 0.5f, 0.14f, 32).Of(Surface.Gold);
                for (var mark = 0; mark < 5; mark++) knob.Block(MeshBuilder.Clock((i == 0 ? 54f : 306f) + 72f * mark) * 0.36f + Vector3.back * 0.08f, new Vector3(0.09f, 0.09f, 0.03f), 0.01f);
                var turning = knob.Create("Chamber knob", slab, false, new Vector3(way * RingApart * RingRadius, 0f, -0.12f)).transform;
                var part = Interactable.Create<StepMechanism>(i == 0 ? "West chamber" : "East chamber", transform, HeartAt + new Vector3(way * 1.1f, 0f, -0.3f), new Vector3(2.2f, 2.7f, 0.4f));
                part.HowToTurn = StepMechanism.Grip.Disc;
                part.Pivot = turning;
                part.Clockwise = true;
                part.Steps = 5;
                part.Station = station;
                part.Present = value =>
                {
                    turning.localRotation = Quaternion.AngleAxis(-72f * value, Vector3.forward);
                    ShowHeart();
                };
                var before = 0;
                part.Stepped += step =>
                {
                    var by = step - before;
                    before = step;
                    puzzle.Set("stones", Colossus.Chambers.Turn(puzzle.GetList("stones"), ring, by));
                    ShowHeart();
                };
                // The knob has no place of its own in the puzzle. It starts from zero whenever the stones are laid out anew.
                puzzle.Restored += () =>
                {
                    before = 0;
                    part.Jump(0);
                };
                LockWith(puzzle, part);
                rings[i] = part;
            }
            AddReset(puzzle, station, HeartAt + new Vector3(0f, -1.62f, -0.5f), Quaternion.identity, slab);
            for (var i = 0; i < stones.Length; i++)
            {
                var kind = Colossus.HeartGoal[i];
                stones[i] = new MeshBuilder().Of(new[] { Surface.Dark, Surface.Gold, Surface.Pale }[kind]).Ring(Vector3.zero, 0.02f, 0.3f, 0.2f, 24)
                    .Of(kind == 0 ? Surface.Gold : Surface.Dark).Glyph(Colossus.HeartSigns[kind], new Vector3(0f, 0f, -0.1f), 0.18f, 0f, 0.2f).Create("Heart stone", slab).transform;
            }
            Player.FocusChanged += () =>
            {
                if (Player.Station == station && puzzle.AcceptsInput) Hud.Lesson(Save, "heart", "Tap a ring to turn it one step with the clock, or drag it round either way.");
            };
        }

        /// <summary>Stones of one kind look the same, so any of them may stand for a place that holds this kind.</summary>
        void ShowHeart()
        {
            if (stones.Any(s => s == null) || rings.Any(r => r == null)) return;
            var state = Puzzles[Colossus.Heart].GetList("stones");
            var free = Enumerable.Range(0, 8).ToList();
            for (var place = 0; place < 8; place++)
            {
                var stone = free.First(i => Colossus.HeartGoal[i] == state[place]);
                free.Remove(stone);
                var moved = Vector3.zero;
                var rest = Vector3.zero;
                for (var ring = 0; ring < 2; ring++)
                {
                    var index = System.Array.IndexOf(Colossus.Chambers.Rings[ring], place);
                    if (index < 0) continue;
                    // How far the ring is from the notch that the stones already count as reached.
                    var off = Mathf.DeltaAngle(rings[ring].Step * 72f, rings[ring].Value * 72f) / 72f;
                    rest = PlaceOnRing(ring, index);
                    moved += PlaceOnRing(ring, index + off) - rest;
                }
                stones[stone].localPosition = rest + moved + Vector3.back * 0.2f;
            }
        }

        // --- Optional: the counting hand

        void BuildCount()
        {
            var puzzle = Puzzles[Colossus.Count];
            var station = AddStation("The Counting Hand", EastHand + new Vector3(0f, 3.4f, -0.4f), new Vector3(5.4f, 6.6f, 2.2f), EastHand + new Vector3(0f, 3.5f, -8.2f), EastHand + new Vector3(0f, 3.8f, 0f), "other_hand", 56f);
            east = BuildHand("East", EastHand, -1f, puzzle, "fingers", station);
            for (var i = 0; i < 5; i++)
            {
                var finger = i;
                east.Parts[i].Used += () =>
                {
                    var closed = puzzle.GetList("fingers");
                    closed[finger] = 1 - closed[finger];
                    Sounds.Play(Sound.Slide, east.Parts[finger].transform.position, 0.5f);
                    puzzle.Set("fingers", closed);
                };
            }
            BuildNiche(Colossus.Count, "dissent", new Vector3(19.4f, 0f, -15f), Vector3.left, "other_hand");
        }

        // --- What happens

        protected override void Animate()
        {
            AnimateHand(west, Puzzles[Colossus.Fist].GetList("closed"));
            AnimateHand(east, Puzzles[Colossus.Count].GetList("fingers"));
            if (blink <= 0f) return;
            blink -= Time.deltaTime;
            if (blink <= 0f) ShowGaze();
        }

        protected override IEnumerator Introduction()
        {
            yield return Player.Play(new PlayerRig.Shot { From = new Vector3(-5f, 2.4f, -38f), To = new Vector3(0.6f, 3.2f, -34f), LookFrom = new Vector3(0f, 11f, 9f), LookTo = new Vector3(0f, 7f, 9f), Seconds = 7f, Fov = 52f });
            Hud.Caption("She was not buried. She sat down, and the desert went on.", 5f);
        }

        protected override void ShowRestoredWorld()
        {
            LightPortal(Puzzles.IsSolved(Colossus.Heart));
            ShowPalm();
            ShowGaze();
        }

        protected override IEnumerator Consequence(string id)
        {
            switch (id)
            {
                case Colossus.Fist:
                    ShowPalm();
                    yield return Player.Glance(WestHand + new Vector3(2.4f, 3f, -7.6f), WestHand + new Vector3(0f, 3.6f, 0f), 2.6f, new Vector3(-1f, 0f, 1f), 54f);
                    ShowGaze();
                    Sounds.Play(Sound.Beam, Colossus.Eyes[0].ToUnity());
                    yield return Player.Glance(new Vector3(-5f, 4f, -13f), new Vector3(0f, 10f, 8.4f), 3.4f, new Vector3(1f, 0f, -1f), 56f);
                    break;
                case Colossus.Gaze:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(2.6f, 2.2f, -4.4f), new Vector3(0f, 2.6f, 7.4f), 4.4f, new Vector3(-0.8f, 0f, 1.4f), 54f);
                    break;
                case Colossus.Heart:
                    LightPortal(true);
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(0f, 2.2f, 10.2f), new Vector3(0f, 2.1f, 20f), 4.4f, new Vector3(0f, -0.1f, 1.2f), 56f);
                    break;
                case Colossus.Count:
                    OpenDoors(id);
                    yield return Player.Glance(new Vector3(14.8f, 2f, -16.6f), new Vector3(19.4f, 1.4f, -15f), 3f, new Vector3(0.4f, 0f, 0.4f));
                    break;
            }
        }
    }
}
