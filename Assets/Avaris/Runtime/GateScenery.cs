using Avaris.Core;
using UnityEngine;
using Gate = Avaris.Core.GateOfAwakening;

namespace Avaris
{
    /// <summary>The place itself, without rules: desert, temple, ruins and light. Also the backdrop of the main menu.</summary>
    public static class GateScenery
    {
        public const float LandingHeight = 1.2f;

        public static GameObject Build(Transform parent)
        {
            var root = new GameObject("Scenery");
            root.transform.SetParent(parent, false);
            var random = new System.Random(1101);
            Desert.Build(root.transform);
            BuildSquare(root.transform, random);
            BuildTemple(root.transform, random);
            BuildShrine(root.transform, random);
            BuildRuins(root.transform, random);
            // Low, behind the player's left shoulder.
            Desert.Light(root.transform, new Vector3(0.56f, -0.5f, 0.66f), new Color(1f, 0.84f, 0.62f), 1.9f);
            return root;
        }

        // --- Buildings

        static void BuildSquare(Transform parent, System.Random random)
        {
            float R(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            var paving = new MeshBuilder();
            // The processional way, half swallowed by sand.
            for (var z = -34f; z < -8.5f; z += 1.7f)
                for (var x = -1.7f; x <= 1.7f; x += 1.7f)
                    if (random.NextDouble() > 0.16)
                        paving.At(new Vector3(x + R(-0.05f, 0.05f), R(-0.13f, -0.08f), z), Quaternion.Euler(R(-1.2f, 1.2f), R(-2f, 2f), R(-1.2f, 1.2f)))
                            .Block(Vector3.zero, new Vector3(R(1.55f, 1.66f), 0.24f, R(1.55f, 1.66f)), 0.04f);
            // The square between the way and the steps.
            for (var z = -7.6f; z < 7.9f; z += 1.72f)
                for (var x = -10.3f; x <= 10.4f; x += 1.72f)
                {
                    var toDais = new Vector2(x, z + 3.5f).magnitude;
                    var toFloor = new Vector2(x, z - 4.4f).magnitude;
                    if (toDais < 2.5f || toFloor < 2.2f) continue;
                    paving.At(new Vector3(x, R(-0.12f, -0.09f), z)).Block(Vector3.zero, new Vector3(1.69f, 0.24f, 1.69f), 0.035f);
                }
            paving.At(Vector3.zero).Of(Surface.Pale);
            paving.Lathe(new Vector3(0f, -0.2f, 4.4f), 40, new Vector2(2.25f, 0f), new Vector2(2.25f, 0.2f), new Vector2(2.2f, 0.24f), new Vector2(0f, 0.24f));
            paving.Create("Paving", parent, true);
        }

        static void BuildTemple(Transform parent, System.Random random)
        {
            var temple = new MeshBuilder();
            for (var step = 0; step < 6; step++)
                temple.Of(Surface.Pale).Block(new Vector3(0f, 0.1f + step * 0.2f - 0.3f, 8.25f + step * 0.5f + 2.9f),
                    new Vector3(9f, 0.8f, 5.8f), 0.03f);
            foreach (var side in new[] { -1f, 1f })
            {
                temple.At(Vector3.zero).Of(Surface.Stone).Masonry(new Vector3(side * 7.7f, -0.2f, 14.9f), new Vector3(7f, 11.7f, 4.8f), 0.95f, 1.9f, random, 0.09f);
                temple.Of(Surface.Glaze).Block(new Vector3(side * 7.7f, 9.1f, 12.98f + 0.25f), new Vector3(5.1f, 0.5f, 0.5f), 0.04f);
                temple.Of(Surface.Gold).Block(new Vector3(side * 7.7f, 9.45f, 12.98f + 0.27f), new Vector3(5.1f, 0.09f, 0.5f), 0.02f);
                // Follow the battered front face (0.09 m inward per 0.975 m course).
                temple.At(new Vector3(side * 7.7f, 5.6f, 12.90f), Quaternion.Euler(5.27f, 0f, 0f))
                    .Of(Surface.Dark).Glyph(side < 0f ? "zenith" : "eye", Vector3.zero, 1.5f);
                temple.At(Vector3.zero);
                // Jambs beside the gate.
                temple.Of(Surface.Stone).Block(new Vector3(side * 3.35f, 3.9f, 14.6f), new Vector3(1.9f, 5.4f, 2.6f), 0.08f);
                temple.Of(Surface.Gold).Block(new Vector3(side * 2.52f, 3.9f, 13.28f), new Vector3(0.1f, 5.2f, 0.08f), 0.02f);
                ContactShadow.Place(parent, new Vector3(side * 7.7f, -0.05f, 14.9f), 4.4f, 3.3f, 0.9f);
            }
            temple.Of(Surface.Stone).Block(new Vector3(0f, 7.15f, 14.6f), new Vector3(8.6f, 1.1f, 3f), 0.1f);
            temple.Of(Surface.Glaze).Block(new Vector3(0f, 7.15f, 13.1f), new Vector3(6.2f, 0.35f, 0.12f), 0.03f);
            // The sun ring that carries the crystal. One piece has fallen and lies east of the steps.
            temple.Of(Surface.Pale).Ring(new Vector3(0f, 10.5f, 14.6f), 2.9f, 3.9f, 1.1f, 44, 78f, 402f);
            temple.Of(Surface.Gold).Ring(new Vector3(0f, 10.5f, 14.02f), 2.95f, 3.1f, 0.12f, 44, 80f, 400f);
            temple.At(new Vector3(15f, -2.4f, 8.5f), Quaternion.Euler(18f, 40f, 12f)).Of(Surface.Pale).Ring(Vector3.zero, 2.9f, 3.9f, 1.1f, 8, -20f, 18f);
            temple.Create("Temple", parent, true);

            var sanctum = new MeshBuilder().Of(Surface.Pale);
            sanctum.Block(new Vector3(0f, LandingHeight - 0.25f, 19.5f), new Vector3(8f, 0.5f, 11f), 0.02f);
            sanctum.Of(Surface.Stone).Block(new Vector3(-3.6f, 4f, 20f), new Vector3(1f, 6f, 9f), 0.06f);
            sanctum.Block(new Vector3(3.6f, 4f, 20f), new Vector3(1f, 6f, 9f), 0.06f);
            sanctum.Block(new Vector3(0f, 4f, 24.6f), new Vector3(8f, 6f, 1f), 0.06f);
            sanctum.Block(new Vector3(0f, 7.2f, 20.4f), new Vector3(8.2f, 0.8f, 9.4f), 0.06f);
            sanctum.At(new Vector3(-3.1f, 3.1f, 19.4f), Quaternion.LookRotation(Vector3.left)).Of(Surface.Gold).Glyph("dusk", Vector3.zero, 0.75f);
            sanctum.Create("Sanctum", parent, true);
        }

        static void BuildShrine(Transform parent, System.Random random)
        {
            var shrine = new MeshBuilder();
            foreach (var side in new[] { -1f, 1f })
                shrine.At(Vector3.zero, Quaternion.Euler(0f, 0f, 0f)).Masonry(new Vector3(-14.6f, -0.2f, -1f + side * 2.6f), new Vector3(6.2f, 4.4f, 1f), 0.88f, 1.6f, random);
            shrine.At(new Vector3(-17.6f, -0.2f, -1f), Quaternion.Euler(0f, 90f, 0f)).Masonry(Vector3.zero, new Vector3(6.2f, 4.4f, 0.8f), 0.88f, 1.5f, random);
            shrine.At(Vector3.zero).Of(Surface.Pale).Block(new Vector3(-14.7f, 4.5f, -1f), new Vector3(7f, 0.6f, 6.8f), 0.08f);
            shrine.Of(Surface.Stone).Block(new Vector3(-11.7f, 3.75f, -1f), new Vector3(0.7f, 0.9f, 4.4f), 0.05f);
            shrine.Of(Surface.Pale).Block(new Vector3(-14.4f, -0.1f, -1f), new Vector3(6.4f, 0.26f, 4.4f), 0.02f);
            shrine.Create("Shrine", parent, true);
        }

        static void BuildRuins(Transform parent, System.Random random)
        {
            float R(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            var ruins = new MeshBuilder();
            // The broken wall that guards the east mirror.
            ruins.Masonry(Gate.WallCentre.ToUnity() + Vector3.down * 2f, Gate.WallSize.ToUnity() + Vector3.up * 0.2f, 0.9f, 1.4f, random);
            // The colossus: a tilted, half-buried head with closed eyes.
            var tilt = Quaternion.Euler(-10f, -66f, 7f);
            ruins.At(new Vector3(-17.4f, 0.2f, -18.6f), tilt).Of(Surface.Pale)
                .Block(new Vector3(0f, 2.75f, 0.15f), new Vector3(3f, 3.1f, 3.2f), 0.7f) // Skull.
                .Block(new Vector3(0f, 0.75f, 0f), new Vector3(2.3f, 2.4f, 2.9f), 0.6f) // Jaw.
                .Block(new Vector3(0f, 3.12f, -1.42f), new Vector3(2.3f, 0.3f, 0.5f), 0.12f) // Brow.
                .Block(new Vector3(0f, 2.3f, -1.62f), new Vector3(0.42f, 1.5f, 0.6f), 0.15f)
                .Block(new Vector3(0f, 1.62f, -1.66f), new Vector3(0.72f, 0.34f, 0.6f), 0.14f)
                .Block(new Vector3(-0.68f, 2.62f, -1.4f), new Vector3(0.74f, 0.42f, 0.36f), 0.16f)
                .Block(new Vector3(0.68f, 2.62f, -1.4f), new Vector3(0.74f, 0.42f, 0.36f), 0.16f)
                .Block(new Vector3(0f, 1.16f, -1.46f), new Vector3(0.95f, 0.17f, 0.3f), 0.08f)
                .Block(new Vector3(0f, 0.95f, -1.45f), new Vector3(0.78f, 0.19f, 0.3f), 0.08f);
            ruins.Of(Surface.Dark);
            foreach (var side in new[] { -1f, 1f }) ruins.Block(new Vector3(side * 0.68f, 2.47f, -1.56f), new Vector3(0.66f, 0.05f, 0.08f), 0.01f);
            // It wears the broken ring of the temple as a crown.
            ruins.Of(Surface.Stone).Ring(new Vector3(0f, 2.9f, 0.7f), 2.0f, 2.75f, 0.5f, 40, -118f, 74f);
            ruins.Of(Surface.Glaze).Ring(new Vector3(0f, 2.9f, 0.42f), 2.3f, 2.45f, 0.1f, 40, -116f, 72f);
            ruins.Of(Surface.Gold).Glyph("zenith", new Vector3(0f, 3.72f, -1.46f), 0.3f);
            // Column stumps and scattered stone.
            ruins.Of(Surface.Stone);
            foreach (var at in new[] { new Vector2(9f, -14f), new Vector2(13f, -18f), new Vector2(-9.5f, -11f), new Vector2(20f, -4f), new Vector2(-15f, 8f) })
                ruins.At(new Vector3(at.x, -0.3f, at.y), Quaternion.Euler(R(-4f, 4f), R(0f, 90f), R(-4f, 4f)))
                    .Lathe(Vector3.zero, 10, new Vector2(0.95f, 0f), new Vector2(0.95f, 0.4f), new Vector2(0.72f, 0.5f), new Vector2(0.66f, R(1.4f, 3.6f)), new Vector2(0f, R(3.3f, 3.6f)));
            for (var i = 0; i < 46; i++)
            {
                var side = random.Next(2) * 2 - 1;
                var x = side * R(6f, 23f);
                var z = R(-30f, 10f);
                if (Mathf.Abs(x) < 12f && z > -9f) continue; // Keep the square and its light clear.
                if (new Vector2(x + 14.5f, z + 1f).magnitude < 6f || new Vector2(x - 19f, z + 14f).magnitude < 5f) continue;
                var size = R(0.25f, 1f);
                ruins.At(new Vector3(x, Desert.Height(x, z) + size * 0.1f, z), Quaternion.Euler(R(-20f, 20f), R(0f, 360f), R(-20f, 20f)))
                    .Block(Vector3.zero, new Vector3(size * R(0.8f, 1.7f), size * R(0.5f, 0.9f), size), size * 0.12f);
            }
            ruins.Create("Ruins", parent, true);

            // Other rings on the horizon: this temple is one part of something much larger.
            var far = new MeshBuilder().Of(Surface.Stone);
            foreach (var (x, z, scale, turn) in new[] { (-170f, 260f, 1f, 20f), (60f, 380f, 1.7f, -8f), (250f, 190f, 0.8f, -50f) })
                far.At(new Vector3(x, 14f * scale, z), Quaternion.Euler(0f, turn, 5f)).Ring(Vector3.zero, 17f * scale, 23f * scale, 6f * scale, 30, 60f, 385f);
            far.Create("Horizon", parent);
        }
    }
}
