using UnityEngine;
using UnityEngine.Rendering;

namespace Avaris
{
    /// <summary>
    /// Soft flat dark patches under free-standing things. Uses one shared 2-triangle quad, one procedural radial
    /// texture, and one material cloned from Palette.shadow so phone cost stays negligible and nothing flickers.
    /// </summary>
    public static class ContactShadow
    {
        public static readonly Color Tint = new Color(0.07f, 0.05f, 0.03f, 0.42f);
        public const float HeightOffset = 0.02f;
        const int TextureSize = 128;

        static Mesh quad;
        static Texture2D radial;
        static Material material;

        public static GameObject Place(Transform parent, Vector3 groundPosition, float radiusX, float radiusZ, float opacityScale = 1f)
        {
            var go = new GameObject("Contact shadow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = groundPosition + Vector3.up * HeightOffset;
            go.transform.localScale = new Vector3(radiusX * 2f, 1f, radiusZ * 2f);
            go.AddComponent<MeshFilter>().sharedMesh = SharedQuad();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = SharedMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (Mathf.Abs(opacityScale - 1f) > 0.01f)
            {
                var block = new MaterialPropertyBlock();
                var tinted = Tint;
                tinted.a *= opacityScale;
                block.SetColor("_BaseColor", tinted);
                renderer.SetPropertyBlock(block);
            }
            return go;
        }

        static Mesh SharedQuad()
        {
            if (quad != null) return quad;
            quad = new Mesh
            {
                name = "Contact shadow quad",
                vertices = new[]
                {
                    new Vector3(-0.5f, 0f, -0.5f),
                    new Vector3(-0.5f, 0f,  0.5f),
                    new Vector3( 0.5f, 0f,  0.5f),
                    new Vector3( 0.5f, 0f, -0.5f),
                },
                normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
                uv = new[]
                {
                    new Vector2(0f, 0f),
                    new Vector2(0f, 1f),
                    new Vector2(1f, 1f),
                    new Vector2(1f, 0f),
                },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            quad.RecalculateBounds();
            return quad;
        }

        static Texture2D SharedTexture()
        {
            if (radial != null) return radial;
            radial = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                name = "Contact shadow radial",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color32[TextureSize * TextureSize];
            for (var y = 0; y < TextureSize; y++)
            {
                var v = (y + 0.5f) / TextureSize * 2f - 1f;
                for (var x = 0; x < TextureSize; x++)
                {
                    var u = (x + 0.5f) / TextureSize * 2f - 1f;
                    var dist = Mathf.Sqrt(u * u + v * v);
                    var alpha = 1f - Mathf.SmoothStep(0.18f, 1f, dist);
                    alpha *= alpha;
                    pixels[y * TextureSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
                }
            }
            radial.SetPixels32(pixels);
            radial.Apply(false, true);
            return radial;
        }

        static Material SharedMaterial()
        {
            if (material != null) return material;
            material = new Material(Palette.Current.shadow) { name = "Contact shadow (runtime)" };
            material.SetTexture("_BaseMap", SharedTexture());
            material.SetColor("_BaseColor", Tint);
            return material;
        }
    }

    /// <summary>Lays a patch on whatever is really there, ground or paving, once the whole level stands.</summary>
    public sealed class SettleOnGround : MonoBehaviour
    {
        /// <summary>Where to look, seen from the patch.</summary>
        public Vector3 Beside;

        void Start()
        {
            Physics.SyncTransforms();
            var from = transform.position + Beside + Vector3.up * 0.9f;
            if (!Physics.Raycast(from, Vector3.down, out var hit, 3f, 1, QueryTriggerInteraction.Ignore)) return;
            transform.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
            transform.position = new Vector3(transform.position.x, hit.point.y + ContactShadow.HeightOffset, transform.position.z);
        }
    }
}
