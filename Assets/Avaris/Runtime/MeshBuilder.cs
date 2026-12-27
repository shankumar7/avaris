using System.Collections.Generic;
using System.Linq;
using Avaris.Core;
using UnityEngine;

namespace Avaris
{
    public enum Surface { Stone, Dark, Gold, Glaze, Pale, Sand, Glow, Light, Mirror, Moss, Bark, Leaf, Water }

    /// <summary>
    /// Builds the game's original geometry from code. Faces are flat shaded and textured in metres. Every face is
    /// given an outward direction and winds itself accordingly. Shapes that have a front show it to -Z (south).
    /// </summary>
    public sealed class MeshBuilder
    {
        const float TextureMetres = 3.2f;

        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly SortedDictionary<Surface, List<int>> triangles = new SortedDictionary<Surface, List<int>>();

        /// <summary>Applied to everything added while set.</summary>
        public Matrix4x4 Matrix = Matrix4x4.identity;
        public Surface Surface = Surface.Stone;

        public MeshBuilder At(Vector3 position, Quaternion? rotation = null)
        {
            Matrix = Matrix4x4.TRS(position, rotation ?? Quaternion.identity, Vector3.one);
            return this;
        }

        public MeshBuilder Of(Surface surface)
        {
            Surface = surface;
            return this;
        }

        /// <summary>Creates a visible object from what was built. Solid objects also block the player and taps.</summary>
        public GameObject Create(string name, Transform parent, bool solid = false, Vector3 position = default)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = triangles.Count;
            var index = 0;
            foreach (var list in triangles.Values) mesh.SetTriangles(list, index++);
            mesh.RecalculateTangents();
            var target = new GameObject(name);
            target.transform.SetParent(parent, false);
            target.transform.localPosition = position;
            target.AddComponent<MeshFilter>().sharedMesh = mesh;
            target.AddComponent<MeshRenderer>().sharedMaterials = triangles.Keys.Select(Palette.Get).ToArray();
            if (solid) target.AddComponent<MeshCollider>().sharedMesh = mesh;
            return target;
        }

        /// <summary>
        /// The same shape upside down below a still water surface, for anything that would show in it. Real geometry
        /// under a clear sheet costs a phone far less than drawing the whole view a second time.
        /// </summary>
        /// <param name="position">Where <see cref="Create"/> put the shape itself.</param>
        public GameObject Reflect(string name, Transform parent, float waterline, Vector3 position = default)
        {
            Vector3 Turned(Vector3 v) => new Vector3(v.x, -v.y, v.z);
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices.Select(Turned).ToList());
            mesh.SetNormals(normals.Select(Turned).ToList());
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = triangles.Count;
            var index = 0;
            // Mirrored corners run the other way round.
            foreach (var list in triangles.Values) mesh.SetTriangles(Enumerable.Reverse(list).ToList(), index++);
            mesh.RecalculateTangents();
            var target = new GameObject(name);
            target.transform.SetParent(parent, false);
            target.transform.localPosition = new Vector3(position.x, 2f * waterline - position.y, position.z);
            target.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = target.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = triangles.Keys.Select(Palette.GetReflected).ToArray();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return target;
        }

        // --- Faces

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            a = Matrix.MultiplyPoint3x4(a);
            b = Matrix.MultiplyPoint3x4(b);
            c = Matrix.MultiplyPoint3x4(c);
            var normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(normal, Matrix.MultiplyVector(outward)) < 0f)
            {
                (b, c) = (c, b);
                normal = -normal;
            }
            normal.Normalize();
            var u = Vector3.Cross(Mathf.Abs(normal.y) < 0.75f ? Vector3.up : Vector3.forward, normal).normalized;
            var v = Vector3.Cross(normal, u);
            if (!triangles.TryGetValue(Surface, out var list)) triangles[Surface] = list = new List<int>();
            foreach (var point in new[] { a, b, c })
            {
                list.Add(vertices.Count);
                vertices.Add(point);
                normals.Add(normal);
                uvs.Add(new Vector2(Vector3.Dot(point, u), Vector3.Dot(point, v)) / TextureMetres);
            }
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            Triangle(a, b, c, outward);
            Triangle(a, c, d, outward);
        }

        // --- Solids

        /// <summary>A box with chamfered edges.</summary>
        public MeshBuilder Block(Vector3 centre, Vector3 size, float bevel = 0.05f)
        {
            var h = size * 0.5f;
            bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.6f);
            Vector3 P(int i, float vi, int j, float vj, int k, float vk)
            {
                var p = Vector3.zero;
                p[i] = vi;
                p[j] = vj;
                p[k] = vk;
                return centre + p;
            }
            for (var k = 0; k < 3; k++)
            {
                int i = (k + 1) % 3, j = (k + 2) % 3;
                float bi = h[i] - bevel, bj = h[j] - bevel, bk = h[k] - bevel;
                for (var side = -1; side <= 1; side += 2)
                    Quad(P(i, -bi, j, -bj, k, side * h[k]), P(i, bi, j, -bj, k, side * h[k]),
                        P(i, bi, j, bj, k, side * h[k]), P(i, -bi, j, bj, k, side * h[k]), P(i, 0, j, 0, k, side) - centre);
                if (bevel <= 0f) continue; // Sharp edges cost a quarter of the triangles. For small things in number.
                for (var si = -1; si <= 1; si += 2)
                    for (var sj = -1; sj <= 1; sj += 2)
                        Quad(P(i, si * h[i], j, sj * bj, k, -bk), P(i, si * h[i], j, sj * bj, k, bk),
                            P(i, si * bi, j, sj * h[j], k, bk), P(i, si * bi, j, sj * h[j], k, -bk), P(i, si, j, sj, k, 0) - centre);
            }
            for (var corner = 0; corner < 8 && bevel > 0f; corner++)
            {
                var s = new Vector3((corner & 1) * 2 - 1, (corner & 2) - 1, (corner & 4) / 2 - 1);
                Vector3 C(float x, float y, float z) => centre + Vector3.Scale(s, new Vector3(x, y, z));
                Triangle(C(h.x, h.y - bevel, h.z - bevel), C(h.x - bevel, h.y, h.z - bevel), C(h.x - bevel, h.y - bevel, h.z), s);
            }
            return this;
        }

        /// <summary>A wall of courses with staggered joints. Origin at the bottom centre.</summary>
        public MeshBuilder Masonry(Vector3 bottom, Vector3 size, float courseHeight, float blockLength, System.Random random,
            float batter = 0f)
        {
            var courses = Mathf.Max(1, Mathf.RoundToInt(size.y / courseHeight));
            var height = size.y / courses;
            float R(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            for (var course = 0; course < courses; course++)
            {
                var shrink = batter * course;
                var width = size.x - shrink * 2f;
                var depth = size.z - shrink * 2f;
                var count = Mathf.Max(1, Mathf.RoundToInt(width / blockLength));
                var cuts = Enumerable.Range(0, count + 1)
                    .Select(i => i == 0 || i == count ? i : i + R(-0.24f, 0.24f)).Select(i => i / count * width - width * 0.5f).ToArray();
                // A core behind the joints. Without it the sun shines right through them.
                Block(bottom + Vector3.up * (height * (course + 0.5f)), new Vector3(width - 0.03f, course == courses - 1 ? height - 0.03f : height, depth * 0.6f), 0f);
                for (var i = 0; i < count; i++)
                    Block(bottom + new Vector3((cuts[i] + cuts[i + 1]) * 0.5f, height * (course + 0.5f), 0f),
                        new Vector3(cuts[i + 1] - cuts[i] - 0.012f, height - 0.012f, depth + R(-0.05f, 0.05f)), R(0.03f, 0.08f));
            }
            return this;
        }

        /// <summary>Surface of revolution around Y from (radius, height) pairs, bottom to top.</summary>
        public MeshBuilder Lathe(Vector3 centre, int sides, params Vector2[] profile)
        {
            for (var i = 0; i < profile.Length - 1; i++)
                for (var s = 0; s < sides; s++)
                {
                    var d0 = Around(s, sides);
                    var d1 = Around(s + 1, sides);
                    Vector2 low = profile[i], high = profile[i + 1];
                    // For horizontal parts, "outward" is up when the radius shrinks and down when it grows.
                    var outward = (d0 + d1) * (high.y - low.y) + Vector3.up * (low.x - high.x) * 2f;
                    Quad(centre + d0 * low.x + Vector3.up * low.y, centre + d1 * low.x + Vector3.up * low.y,
                        centre + d1 * high.x + Vector3.up * high.y, centre + d0 * high.x + Vector3.up * high.y, outward);
                }
            return this;
        }

        static Vector3 Around(int step, int sides)
        {
            var angle = step * Mathf.PI * 2f / sides;
            return new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
        }

        /// <summary>A solid annulus standing in the XY plane. Degrees run clockwise from the top as the player sees it.</summary>
        public MeshBuilder Ring(Vector3 centre, float inner, float outer, float depth, int segments = 48, float from = 0f, float to = 360f)
        {
            var bevel = Mathf.Min(0.06f, (outer - inner) * 0.2f, depth * 0.3f);
            var half = depth * 0.5f;
            var section = new[]
            {
                new Vector2(inner + bevel, -half), new Vector2(outer - bevel, -half), new Vector2(outer, -half + bevel),
                new Vector2(outer, half - bevel), new Vector2(outer - bevel, half), new Vector2(inner + bevel, half),
                new Vector2(inner, half - bevel), new Vector2(inner, -half + bevel),
            };
            var middle = new Vector2((inner + outer) * 0.5f, 0f);
            Vector3 Point(Vector2 p, Vector3 d) => centre + d * p.x + Vector3.forward * p.y;
            for (var s = 0; s < segments; s++)
            {
                var d0 = Clock(Mathf.Lerp(from, to, (float)s / segments));
                var d1 = Clock(Mathf.Lerp(from, to, (float)(s + 1) / segments));
                for (var e = 0; e < section.Length; e++)
                {
                    Vector2 p = section[e], q = section[(e + 1) % section.Length];
                    var away = (p + q) * 0.5f - middle;
                    // The section is wide and shallow or narrow and deep, so scale before comparing directions.
                    var outward = (d0 + d1) * (away.x / (outer - inner)) + Vector3.forward * (away.y / depth * 2f);
                    if (e == 0) outward = Vector3.back;
                    else if (e == 4) outward = Vector3.forward;
                    else if (e == 2) outward = d0 + d1;
                    else if (e == 6) outward = -(d0 + d1);
                    Quad(Point(p, d0), Point(q, d0), Point(q, d1), Point(p, d1), outward);
                }
            }
            if (Mathf.Abs(to - from) >= 359.9f) return this;
            foreach (var (angle, sign) in new[] { (from, -1f), (to, 1f) })
            {
                var d = Clock(angle);
                var outward = new Vector3(d.y, -d.x, 0f) * sign;
                for (var e = 1; e < section.Length - 1; e++)
                    Triangle(Point(section[0], d), Point(section[e], d), Point(section[e + 1], d), outward);
            }
            return this;
        }

        /// <summary>Direction of a clock angle in the XY plane, as seen by someone facing north.</summary>
        public static Vector3 Clock(float degrees)
        {
            var angle = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0f);
        }

        /// <summary>A flat disc facing -Z.</summary>
        public MeshBuilder Disc(Vector3 centre, float radius, int sides = 40)
        {
            for (var s = 0; s < sides; s++)
                Triangle(centre, centre + Clock(360f * s / sides) * radius, centre + Clock(360f * (s + 1) / sides) * radius, Vector3.back);
            return this;
        }

        /// <summary>A sign as raised inlay in the XY plane, facing -Z.</summary>
        public MeshBuilder Glyph(string id, Vector3 centre, float size, float turn = 0f, float width = 0.14f, float raise = 0.012f)
        {
            var spin = Quaternion.AngleAxis(-turn, Vector3.forward);
            Vector3 Place(Vector2 p) => centre + spin * new Vector3(p.x, p.y, 0f) + Vector3.back * raise;
            foreach (var stroke in Glyphs.Strokes(id))
            {
                var points = stroke.Points.Select(p => new Vector2(p.X, p.Y) * size).ToArray();
                if (stroke.DotRadius > 0f)
                {
                    for (var s = 0; s < 10; s++)
                    {
                        Vector2 a = Clock(36f * s), b = Clock(36f * (s + 1));
                        Triangle(Place(points[0]), Place(points[0] + a * stroke.DotRadius * size),
                            Place(points[0] + b * stroke.DotRadius * size), Vector3.back);
                    }
                    continue;
                }
                for (var i = 0; i < points.Length - 1; i++)
                {
                    var along = (points[i + 1] - points[i]).normalized * (width * size * 0.5f);
                    var side = new Vector2(-along.y, along.x);
                    // Each piece runs on a little, which closes the outside of the bends.
                    Vector2 a = points[i] - along * 0.35f, b = points[i + 1] + along * 0.35f;
                    Quad(Place(a + side), Place(b + side), Place(b - side), Place(a - side), Vector3.back);
                }
            }
            return this;
        }
    }
}
