using UnityEngine;

namespace Avaris
{
    /// <summary>Takes the picture for reflections once everything around it has been built.</summary>
    public sealed class ReflectOnce : MonoBehaviour
    {
        void Start() => GetComponent<ReflectionProbe>().RenderProbe();
    }

    /// <summary>The ground, the horizon and the light that every level of the first chapter stands in.</summary>
    public static class Desert
    {
        public static float Height(float x, float z)
        {
            // Flat where people built, open dunes beyond.
            var outside = new Vector2(Mathf.Max(Mathf.Abs(x) - 24f, 0f), Mathf.Max(Mathf.Abs(z + 5f) - 27f, 0f)).magnitude;
            var wild = Mathf.SmoothStep(0f, 1f, outside / 45f);
            var warp = Mathf.PerlinNoise(x * 0.008f + 40f, z * 0.008f + 7f) * 60f;
            // Crests are slightly rounded: the ground mesh is too coarse out there to draw a sharp line.
            var fold = Mathf.PerlinNoise((x + warp) * 0.009f + 100f, z * 0.013f + 50f) * 2f - 1f;
            var ridge = 1.1f - Mathf.Sqrt(fold * fold + 0.012f);
            var ripple = (Mathf.PerlinNoise(x * 0.11f + 9f, z * 0.11f + 3f) - 0.5f) * 0.18f;
            var start = 1.7f * Mathf.Exp(-(x * x + (z + 42f) * (z + 42f)) / 50f);
            return -0.09f + ripple + wild * (ridge * ridge * 13f - 1.5f) + start;
        }

        public static void Build(Transform parent) => Ground(parent, Surface.Sand, Height);

        /// <summary>Land as far as the haze, with this height at every place.</summary>
        /// <param name="gaps">Where there is no ground at all (x and z), for still water with a reflection below it.</param>
        public static void Ground(Transform parent, Surface surface, System.Func<float, float, float> height, params Rect[] gaps)
        {
            // Rings about a metre apart where people walk, wider and with fewer corners toward the haze.
            var middle = new Vector3(0f, 0f, -8f);
            var vertices = new System.Collections.Generic.List<Vector3> { middle + Vector3.up * height(middle.x, middle.z) };
            var triangles = new System.Collections.Generic.List<int>();
            int inner = 0, before = 1;
            for (var radius = 1.1f; radius < 600f; radius += 1.1f + Mathf.Max(0f, radius - 48f) * 0.15f)
            {
                var around = radius < 3.5f ? 20 : radius < 7f ? 40 : radius < 14f || radius > 75f ? 80 : 160;
                var outer = vertices.Count;
                for (var i = 0; i < around; i++)
                {
                    var angle = i * Mathf.PI * 2f / around;
                    var x = middle.x + Mathf.Sin(angle) * radius;
                    var z = middle.z + Mathf.Cos(angle) * radius;
                    vertices.Add(new Vector3(x, height(x, z), z));
                }
                // Close the band between two rings, whatever their numbers of corners.
                for (int i = 0, j = 0; i < before || j < around;)
                {
                    if ((j + 1) * before <= (i + 1) * around)
                    {
                        triangles.AddRange(new[] { inner + i % before, outer + j, outer + (j + 1) % around });
                        j++;
                    }
                    else
                    {
                        if (before > 1) triangles.AddRange(new[] { inner + i, outer + j % around, inner + (i + 1) % before });
                        i++;
                    }
                }
                (inner, before) = (outer, around);
            }
            foreach (var gap in gaps) triangles = CutOut(vertices, triangles, gap);
            var uvs = new Vector2[vertices.Count];
            for (var i = 0; i < uvs.Length; i++) uvs[i] = new Vector2(vertices[i].x, vertices[i].z) / 5f;
            var mesh = new Mesh { name = "Ground", vertices = vertices.ToArray(), uv = uvs };
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            var ground = new GameObject("Ground");
            ground.transform.SetParent(parent, false);
            ground.AddComponent<MeshFilter>().sharedMesh = mesh;
            ground.AddComponent<MeshRenderer>().sharedMaterial = Palette.Get(surface);
            ground.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        /// <summary>The same surface with a straight-edged hole in it.</summary>
        static System.Collections.Generic.List<int> CutOut(System.Collections.Generic.List<Vector3> vertices, System.Collections.Generic.List<int> triangles, Rect gap)
        {
            var made = new System.Collections.Generic.Dictionary<(int, int), int>();
            // The part of a convex piece on one side of a line across it.
            System.Collections.Generic.List<int> Side(System.Collections.Generic.List<int> piece, int axis, float limit, bool below)
            {
                var part = new System.Collections.Generic.List<int>();
                float Past(int v) => (vertices[v][axis] - limit) * (below ? 1f : -1f);
                for (var i = 0; i < piece.Count; i++)
                {
                    int a = piece[i], b = piece[(i + 1) % piece.Count];
                    float pa = Past(a), pb = Past(b);
                    if (pa <= 0f) part.Add(a);
                    if (pa * pb >= 0f) continue;
                    var edge = (System.Math.Min(a, b), System.Math.Max(a, b));
                    // Neighbours share the new corner, unless the same edge is cut twice.
                    if (!made.TryGetValue(edge, out var cut) || Mathf.Abs(vertices[cut][axis] - limit) > 0.0001f)
                    {
                        cut = vertices.Count;
                        vertices.Add(Vector3.Lerp(vertices[a], vertices[b], pa / (pa - pb)));
                        made[edge] = cut;
                    }
                    part.Add(cut);
                }
                return part;
            }

            var kept = new System.Collections.Generic.List<int>();
            void Keep(System.Collections.Generic.List<int> piece)
            {
                for (var i = 2; i < piece.Count; i++) kept.AddRange(new[] { piece[0], piece[i - 1], piece[i] });
            }
            for (var i = 0; i < triangles.Count; i += 3)
            {
                var rest = triangles.GetRange(i, 3);
                if (rest.TrueForAll(v => vertices[v].x <= gap.xMin) || rest.TrueForAll(v => vertices[v].x >= gap.xMax) || rest.TrueForAll(v => vertices[v].z <= gap.yMin) || rest.TrueForAll(v => vertices[v].z >= gap.yMax))
                {
                    kept.AddRange(rest);
                    continue;
                }
                foreach (var (axis, limit, below) in new[] { (0, gap.xMin, true), (0, gap.xMax, false), (2, gap.yMin, true), (2, gap.yMax, false) })
                {
                    Keep(Side(rest, axis, limit, below));
                    rest = Side(rest, axis, limit, !below);
                }
            }
            return kept;
        }

        // Golden, as the desert has been from the start: warm haze and warm shade.
        // Sun and strength, ambient sky, vertical faces, ground bounce, then haze and its density.
        public static readonly Look.Daylight Gate     = new Look.Daylight(0xFFD69E, 1.90f, 0x6B8C9E, 0x8C7861, 0x704C2E, 0xE6BD8A, 0.0042f);
        public static readonly Look.Daylight Hall     = new Look.Daylight(0xFFEBC7, 1.90f, 0x6B8C9E, 0x8C7861, 0x704C2E, 0xE6BD8A, 0.0042f);
        public static readonly Look.Daylight Street   = new Look.Daylight(0xFFB878, 1.90f, 0x606A93, 0x836661, 0x5E3E31, 0xD4977A, 0.0042f);
        public static readonly Look.Daylight Granary  = new Look.Daylight(0xFFA875, 1.60f, 0x5C5C8F, 0x805E61, 0x573833, 0xCC8773, 0.0042f);
        public static readonly Look.Daylight Colossus = new Look.Daylight(0xFFDEB2, 2.10f, 0x67809A, 0x897161, 0x6A472F, 0xDFAF84, 0.0042f);
        public static readonly Look.Daylight Meridian = new Look.Daylight(0xFFE0B2, 2.10f, 0x69859C, 0x8A7461, 0x6C492F, 0xE2B586, 0.0042f);

        public static Light Light(Transform parent, Vector3 direction, Look.Daylight light)
        {
            var sun = Look.Apply(parent, Look.Desert, direction, light);
            Air.Attach(parent, Air.Kind.Desert);
            return sun;
        }
    }
}
