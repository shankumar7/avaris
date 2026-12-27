using System;
using UnityEngine;

namespace Avaris
{
    /// <summary>Trees, undergrowth and the green light that the levels of the second chapter stand in.</summary>
    public static class Forest
    {
        /// <summary>Mossy ground, level where people lived and rising into hills around it, before a level carves water into it.</summary>
        public static float Height(float x, float z)
        {
            var outside = new Vector2(Mathf.Max(Mathf.Abs(x) - 17f, 0f), Mathf.Max(Mathf.Abs(z + 1f) - 35f, 0f)).magnitude;
            var hills = Mathf.SmoothStep(0f, 1f, outside / 46f) * (7f + Mathf.PerlinNoise(x * 0.03f + 11f, z * 0.03f + 5f) * 9f);
            return -0.09f + (Mathf.PerlinNoise(x * 0.16f + 9f, z * 0.16f + 3f) - 0.5f) * 0.2f + hills;
        }

        // Sun and strength, ambient sky, vertical faces, ground bounce, then haze and its density.
        public static readonly Look.Daylight Root     = new Look.Daylight(0xFFE5B0, 1.75f, 0x81ACB4, 0x78978C, 0x53654A, 0xA3C4AF, 0.0165f);
        public static readonly Look.Daylight Bridge   = new Look.Daylight(0xFFD59A, 1.70f, 0x779EAD, 0x778F88, 0x5D6849, 0xABC2A0, 0.0135f);
        public static readonly Look.Daylight Lake     = new Look.Daylight(0xFFC88D, 1.60f, 0x7897B1, 0x778D91, 0x556458, 0x96B4B3, 0.0120f);
        public static readonly Look.Daylight Mill     = new Look.Daylight(0xFFEDC7, 1.70f, 0x87AEBD, 0x849D93, 0x606E4D, 0xB6CEAB, 0.0140f);
        public static readonly Look.Daylight Choir    = new Look.Daylight(0xFFC47F, 1.72f, 0x828FAB, 0x878B82, 0x656047, 0xCAB686, 0.0150f);
        public static readonly Look.Daylight Sluice   = new Look.Daylight(0xFFA66E, 1.55f, 0x707FA7, 0x79798B, 0x574E50, 0x998898, 0.0170f);

        public static Light Light(Transform parent, Vector3 direction, Look.Daylight light)
        {
            var sun = Look.Apply(parent, Look.Forest, direction, light);
            Air.Attach(parent, Air.Kind.Forest);
            return sun;
        }

        /// <param name="open">Places that have to stay free of trees.</param>
        /// <param name="height">The ground, so that nothing floats.</param>
        /// <param name="waterline">Height of still water that shows the nearer trees, if there is any.</param>
        public static void Build(Transform parent, int seed, Func<float, float, bool> open, Func<float, float, float> height, float? waterline = null)
        {
            var random = new System.Random(seed);
            float R(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            // Pieces around the compass, so that the ones behind the player need not be drawn.
            const int Pieces = 8;
            var trunks = new MeshBuilder[Pieces];
            var crowns = new MeshBuilder[Pieces];
            for (var i = 0; i < Pieces; i++) (trunks[i], crowns[i]) = (new MeshBuilder(), new MeshBuilder());

            // Rings of trees that stand closer together the further out they are, seen from the middle of the level.
            for (var ring = 0; ring < 9; ring++)
            {
                var radius = 9f + ring * 6.4f;
                var count = 7 + ring * 3;
                for (var i = 0; i < count; i++)
                {
                    var angle = (i + R(-0.35f, 0.35f)) / count * Mathf.PI * 2f;
                    var out_ = radius + R(-2.4f, 2.4f);
                    var at = new Vector3(Mathf.Sin(angle) * out_, 0f, Mathf.Cos(angle) * out_ * 1.15f - 2f);
                    if (open(at.x, at.z)) continue;
                    at.y = height(at.x, at.z) - 0.25f;
                    var piece = Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(at.x, at.z + 2f) / (Mathf.PI * 2f), 1f) * Pieces) % Pieces;
                    Tree(trunks[piece], crowns[piece], at, R(0.8f, 1.25f), ring > 3, R);
                    if (ring <= 3) ContactShadow.Place(parent, new Vector3(at.x, at.y + 0.25f, at.z), 1.9f, 1.9f, 0.72f);
                }
            }
            for (var i = 0; i < Pieces; i++)
            {
                trunks[i].Create("Trunks", parent, true);
                crowns[i].Create("Crowns", parent);
                if (!(waterline is float water) || i == 3 || i == 4) continue; // Nobody looks south across the water.
                trunks[i].Reflect("Trunks in the water", parent, water);
                crowns[i].Reflect("Crowns in the water", parent, water);
            }

            var low = new MeshBuilder();
            for (var i = 0; i < 230; i++)
            {
                var at = new Vector3(R(-26f, 26f), 0f, R(-34f, 34f));
                var free = open(at.x, at.z);
                at.y = height(at.x, at.z);
                if (at.y < -0.4f) continue; // Under water.
                if (free)
                {
                    // Between the paving only a few tufts.
                    if (i % 4 == 0 && Mathf.Abs(at.x) > 2.4f) Fern(low, at, R(0.16f, 0.26f), R);
                }
                else if (i % 7 == 0) low.At(at, Quaternion.Euler(R(-20f, 20f), R(0f, 360f), R(-20f, 20f))).Of(i % 2 == 0 ? Surface.Moss : Surface.Stone).Block(Vector3.zero, new Vector3(R(0.5f, 1.4f), R(0.4f, 0.9f), R(0.5f, 1.1f)), 0.2f);
                else Fern(low, at, R(0.4f, 0.8f), R);
            }
            low.Create("Undergrowth", parent);
        }

        static void Tree(MeshBuilder trunk, MeshBuilder crown, Vector3 at, float size, bool far, Func<float, float, float> r)
        {
            var tall = r(11f, 16f) * size;
            var thick = r(0.5f, 0.75f) * size;
            var turned = Quaternion.Euler(r(-3f, 3f), r(0f, 360f), r(-3f, 3f));
            var sides = far ? 6 : 9;
            trunk.At(at, turned).Of(Surface.Bark).Lathe(Vector3.zero, sides, new Vector2(thick * 1.9f, 0f), new Vector2(thick * 1.15f, thick * 1.2f), new Vector2(thick, tall * 0.35f), new Vector2(thick * 0.7f, tall));
            if (!far)
            {
                trunk.Of(Surface.Moss).Lathe(Vector3.zero, sides, new Vector2(thick * 1.98f, 0f), new Vector2(thick * 1.36f, thick * 0.8f), new Vector2(thick * 1.2f, thick * 1f));
                trunk.Of(Surface.Bark);
                // Roots, and a few bare branches below the crown.
                for (var i = 0; i < 5; i++)
                {
                    trunk.At(at, turned * Quaternion.Euler(0f, i * 72f + r(-20f, 20f), 0f) * Quaternion.Euler(74f, 0f, 0f));
                    trunk.Lathe(new Vector3(0f, thick * 0.6f, -thick * 0.32f), 5, new Vector2(thick * 0.55f, 0f), new Vector2(thick * 0.3f, thick * 1.6f), new Vector2(0.02f, thick * 3.4f));
                }
                for (var i = 0; i < 3; i++)
                {
                    trunk.At(at + Vector3.up * tall * r(0.5f, 0.8f), Quaternion.Euler(0f, r(0f, 360f), 0f) * Quaternion.Euler(r(45f, 65f), 0f, 0f));
                    trunk.Lathe(Vector3.zero, 5, new Vector2(thick * 0.3f, 0f), new Vector2(thick * 0.1f, tall * 0.28f));
                }
            }
            var clouds = far ? 2 : 4;
            for (var i = 0; i < clouds; i++)
            {
                var wide = r(2.6f, 3.8f) * size * (far ? 1.25f : 1f);
                var flat = wide * r(0.45f, 0.62f);
                var angle = i * Mathf.PI * 2f / clouds + r(-0.5f, 0.5f);
                var away = i == 0 ? 0f : wide * 0.6f;
                crown.At(at + new Vector3(Mathf.Sin(angle) * away, tall + (i == 0 ? flat * 0.7f : r(-1.4f, 0.6f)), Mathf.Cos(angle) * away), Quaternion.Euler(r(-14f, 14f), r(0f, 360f), r(-14f, 14f)));
                crown.Of(i % 3 == 2 ? Surface.Moss : Surface.Leaf).Lathe(Vector3.zero, far ? 6 : 8, new Vector2(0f, -flat * 0.7f), new Vector2(wide * 0.75f, -flat * 0.45f), new Vector2(wide, flat * 0.1f), new Vector2(wide * 0.68f, flat * 0.7f), new Vector2(0f, flat));
            }
        }

        static void Fern(MeshBuilder low, Vector3 at, float size, Func<float, float, float> r)
        {
            var start = r(0f, 360f);
            for (var leaf = 0; leaf < 5; leaf++)
            {
                low.At(at, Quaternion.Euler(0f, start + leaf * 72f, 0f)).Of(leaf % 2 == 0 ? Surface.Leaf : Surface.Moss);
                Vector3 root = Vector3.zero, tip = new Vector3(0f, size * 0.45f, size * 1.2f), bend = new Vector3(0f, size * 0.8f, size * 0.6f);
                var side = Vector3.right * size * 0.17f;
                foreach (var face in new[] { Vector3.up, Vector3.down })
                {
                    low.Triangle(root, bend - side, bend + side, face + Vector3.back * face.y);
                    low.Triangle(bend - side, bend + side, tip, face);
                }
            }
        }

        /// <summary>Still or slow water: a wide, thin sheet that nobody can stand on.</summary>
        public static Transform Water(Transform parent, Vector3 centre, Vector2 size, Func<float, float, float> height = null)
        {
            var sheet = new MeshBuilder().Of(Surface.Water);
            sheet.Quad(new Vector3(-size.x, 0f, -size.y) * 0.5f, new Vector3(-size.x, 0f, size.y) * 0.5f, new Vector3(size.x, 0f, size.y) * 0.5f, new Vector3(size.x, 0f, -size.y) * 0.5f, Vector3.up);
            var water = sheet.Create("Water", parent, false, centre);
            WaterMotion.Attach(water, centre, size, height);
            return water.transform;
        }

        /// <summary>A clear, unmoving sheet. What it shows is built below it with <see cref="MeshBuilder.Reflect"/>.</summary>
        public static void StillWater(Transform parent, Vector3 centre, Vector2 size)
        {
            var sheet = new MeshBuilder().Of(Surface.Water);
            sheet.Quad(new Vector3(-size.x, 0f, -size.y) * 0.5f, new Vector3(-size.x, 0f, size.y) * 0.5f, new Vector3(size.x, 0f, size.y) * 0.5f, new Vector3(size.x, 0f, -size.y) * 0.5f, Vector3.up);
            sheet.Create("Still water", parent, false, centre).AddComponent<StillSheet>();
        }

        /// <summary>A line of old paving slabs from one place to another, a little uneven.</summary>
        public static void Path(MeshBuilder into, System.Random random, Vector3 from, Vector3 to, float wide = 2.4f)
        {
            float R(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            var along = to - from;
            var count = Mathf.Max(1, Mathf.RoundToInt(along.magnitude / 1.3f));
            for (var i = 0; i <= count; i++)
                foreach (var side in new[] { -0.25f, 0.25f })
                {
                    if (random.NextDouble() < 0.08) continue; // Moss has taken a few.
                    into.At(Vector3.Lerp(from, to, i / (float)count), Quaternion.LookRotation(along) * Quaternion.Euler(R(-1f, 1f), R(-5f, 5f), R(-1f, 1f)));
                    into.Of(random.NextDouble() < 0.2 ? Surface.Moss : Surface.Pale).Block(new Vector3(side * wide, R(-0.12f, -0.09f), R(-0.1f, 0.1f)), new Vector3(wide * 0.47f, 0.24f, 1.18f), 0.05f);
                }
            into.At(Vector3.zero);
        }
    }
}
