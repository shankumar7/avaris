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

        public static void Build(Transform parent)
        {
            // Rings that widen with distance: detail near the player, few triangles far away.
            const int Around = 160, Rings = 84;
            var vertices = new Vector3[Around * Rings + 1];
            var uvs = new Vector2[vertices.Length];
            var triangles = new System.Collections.Generic.List<int>();
            var middle = new Vector3(0f, 0f, -8f);
            vertices[0] = middle + Vector3.up * Height(middle.x, middle.z);
            for (var r = 0; r < Rings; r++)
            {
                var radius = 1.1f * (r + 1) + Mathf.Pow(r / (float)Rings, 4f) * 520f;
                for (var a = 0; a < Around; a++)
                {
                    var angle = a * Mathf.PI * 2f / Around;
                    var x = middle.x + Mathf.Sin(angle) * radius;
                    var z = middle.z + Mathf.Cos(angle) * radius;
                    var index = 1 + r * Around + a;
                    vertices[index] = new Vector3(x, Height(x, z), z);
                    var next = 1 + r * Around + (a + 1) % Around;
                    if (r == 0) triangles.AddRange(new[] { 0, index, next });
                    else triangles.AddRange(new[] { index - Around, index, next, index - Around, next, next - Around });
                }
            }
            for (var i = 0; i < vertices.Length; i++) uvs[i] = new Vector2(vertices[i].x, vertices[i].z) / 5f;
            var mesh = new Mesh { name = "Desert", vertices = vertices, uv = uvs };
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            var desert = new GameObject("Desert");
            desert.transform.SetParent(parent, false);
            desert.AddComponent<MeshFilter>().sharedMesh = mesh;
            desert.AddComponent<MeshRenderer>().sharedMaterial = Palette.Get(Surface.Sand);
            desert.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        /// <summary>Sun, sky and haze. Returns the sun, so that a level can move it.</summary>
        public static Light Light(Transform parent, Vector3 direction, Color colour, float strength, float evening = 0f)
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(parent, false);
            sun.transform.rotation = Quaternion.LookRotation(direction);
            sun.type = LightType.Directional;
            sun.color = colour;
            sun.intensity = strength;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.42f, 0.55f, 0.62f), new Color(0.36f, 0.36f, 0.56f), evening);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.55f, 0.47f, 0.38f), new Color(0.50f, 0.37f, 0.38f), evening);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.44f, 0.30f, 0.18f), new Color(0.34f, 0.22f, 0.20f), evening);
            RenderSettings.skybox = Palette.Current.sky;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.Lerp(new Color(0.90f, 0.74f, 0.54f), new Color(0.80f, 0.53f, 0.45f), evening);
            RenderSettings.fogDensity = 0.0042f;
            // One picture of the surroundings, taken once, for the gold and the mirrors to reflect.
            var probe = new GameObject("Reflections").AddComponent<ReflectionProbe>();
            probe.transform.SetParent(parent, false);
            probe.transform.localPosition = new Vector3(0f, 3f, 0f);
            probe.size = new Vector3(400f, 120f, 400f);
            probe.resolution = 128;
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            probe.gameObject.AddComponent<ReflectOnce>();
            return sun;
        }
    }
}
