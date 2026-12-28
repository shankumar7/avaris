using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Avaris
{
    /// <summary>
    /// Layered motion, brighter rim and short swell for a lit portal. Uses only URP shaders that already ship with
    /// the project (Lit and Unlit) and moves their texture offsets.
    /// </summary>
    public sealed class PortalVisual : MonoBehaviour
    {
        public static readonly Vector2 LayerOneSpeed = new Vector2(0.032f, 0.021f);
        public static readonly Vector2 LayerTwoSpeed = new Vector2(-0.026f, 0.034f);
        public const float LayerOneScale = 1.15f;
        public const float LayerTwoScale = 1.65f;
        public const float VeilRotationSpeed = 4.5f;
        public const float RimPulseSpeed = 1.3f;
        public const float SwellSeconds = 0.85f;
        /// <summary>The noise takes away about half of this, and the veil some more.</summary>
        public const float CoreStrength = 4f;
        public static readonly Color CoreEmission = new Color(0.36f, 0.94f, 0.87f);
        public static readonly Color VeilColor = new Color(0.62f, 0.99f, 0.94f, 0.48f);
        public static readonly Color RimColor = new Color(0.75f, 1.0f, 0.96f);

        Material coreMaterial;
        Material veilMaterial;
        Material rimMaterial;
        Transform veil;
        float clock;
        float swell = SwellSeconds;
        float shown = 1f;

        /// <summary>How much of the ring the light fills, 0..1. It grows as more is found.</summary>
        public float Fill = 1f;

        public static void Attach(GameObject portalSurface)
        {
            if (portalSurface.GetComponent<PortalVisual>() != null) return;
            portalSurface.AddComponent<PortalVisual>().Build();
        }

        void Build()
        {
            var noise = Palette.Current.noise;
            var coreRenderer = GetComponent<MeshRenderer>();
            coreMaterial = new Material(coreRenderer.sharedMaterial) { name = "Portal core (runtime)" };
            coreMaterial.SetTexture("_BaseMap", noise);
            coreMaterial.SetTextureScale("_BaseMap", Vector2.one * LayerOneScale);
            coreMaterial.SetTexture("_EmissionMap", noise);
            coreMaterial.SetTextureScale("_EmissionMap", Vector2.one * LayerOneScale);
            coreMaterial.SetColor("_EmissionColor", CoreEmission.linear * CoreStrength);
            coreRenderer.sharedMaterial = coreMaterial;

            // Second translucent layer moving across the first.
            var veilObject = new MeshBuilder().Of(Surface.Glow).Disc(new Vector3(0f, 0f, -0.03f), 1.60f, 36)
                .Create("Portal veil", transform);
            veil = veilObject.transform;
            var veilRenderer = veilObject.GetComponent<MeshRenderer>();
            veilMaterial = new Material(Palette.Current.portal) { name = "Portal veil (runtime)" };
            veilMaterial.SetTexture("_BaseMap", noise);
            veilMaterial.SetTextureScale("_BaseMap", Vector2.one * LayerTwoScale);
            veilMaterial.SetColor("_BaseColor", VeilColor);
            veilRenderer.sharedMaterial = veilMaterial;
            veilRenderer.shadowCastingMode = ShadowCastingMode.Off;
            veilRenderer.receiveShadows = false;

            // Slightly brighter inner rim around the opening.
            var rimObject = new MeshBuilder().Of(Surface.Glow).Ring(new Vector3(0f, 0f, -0.04f), 1.48f, 1.63f, 0.03f, 36)
                .Create("Portal rim", transform);
            var rimRenderer = rimObject.GetComponent<MeshRenderer>();
            rimMaterial = new Material(coreRenderer.sharedMaterial) { name = "Portal rim (runtime)" };
            rimMaterial.SetTexture("_BaseMap", null);
            rimMaterial.SetTexture("_EmissionMap", null);
            rimMaterial.SetColor("_BaseColor", RimColor);
            rimMaterial.SetColor("_EmissionColor", RimColor.linear * 1.85f);
            rimRenderer.sharedMaterial = rimMaterial;
            rimRenderer.shadowCastingMode = ShadowCastingMode.Off;
            rimRenderer.receiveShadows = false;
        }

        void OnEnable()
        {
            swell = Preferences.ReducedMotion ? SwellSeconds : 0f;
            shown = Fill;
            transform.localScale = Vector3.one * (Preferences.ReducedMotion ? Fill : 0.86f * Fill);
        }

        void Update()
        {
            if (coreMaterial == null) return;
            if (!Preferences.ReducedMotion)
            {
                clock += Time.deltaTime;
                var o1 = LayerOneSpeed * clock;
                var o2 = LayerTwoSpeed * clock;
                coreMaterial.SetTextureOffset("_BaseMap", o1);
                coreMaterial.SetTextureOffset("_EmissionMap", o1);
                veilMaterial.SetTextureOffset("_BaseMap", o2);
                veil.localRotation = Quaternion.Euler(0f, 0f, clock * VeilRotationSpeed);
                var pulse = 1f + Mathf.Sin(clock * RimPulseSpeed) * 0.14f;
                rimMaterial.SetColor("_EmissionColor", RimColor.linear * (1.85f * pulse));
                shown = Mathf.MoveTowards(shown, Fill, Time.deltaTime * 0.5f);
                if (swell >= SwellSeconds) transform.localScale = Vector3.one * shown;
                else
                {
                    swell = Mathf.Min(swell + Time.deltaTime, SwellSeconds);
                    var t = swell / SwellSeconds;
                    var overshoot = 1f + Mathf.Sin(t * Mathf.PI) * 0.05f * (1f - t);
                    transform.localScale = Vector3.one * (Mathf.Lerp(0.86f, 1f, Mathf.SmoothStep(0f, 1f, t)) * overshoot * shown);
                }
            }
            else transform.localScale = Vector3.one * Fill;
        }

        void OnDestroy()
        {
            if (coreMaterial != null) Destroy(coreMaterial);
            if (veilMaterial != null) Destroy(veilMaterial);
            if (rimMaterial != null) Destroy(rimMaterial);
        }
    }

    /// <summary>
    /// Slow surface drift and a soft lighter edge where water meets land. Uses URP Lit and Unlit texture scrolling
    /// plus a tiny shoreline alpha texture sampled from the level's terrain height function.
    /// </summary>
    public sealed class WaterMotion : MonoBehaviour
    {
        public static readonly Vector2 NormalDriftSpeed = new Vector2(0.025f, 0.016f);
        public static readonly Vector2 VeilDriftSpeed = new Vector2(-0.018f, 0.022f);
        public static readonly Color VeilColor = new Color(0.68f, 0.84f, 0.80f, 0.14f);
        public static readonly Color ShoreColor = new Color(0.74f, 0.86f, 0.82f, 0.42f);
        public const float ShoreDepth = 0.38f;
        const int ShoreResolution = 64;

        Material waterMaterial;
        Material veilMaterial;
        Material shoreMaterial;
        Texture2D shoreTexture;
        Mesh shoreMesh;
        float clock;

        public static void Attach(GameObject waterObject, Vector3 centre, Vector2 size, Func<float, float, float> height)
        {
            var motion = waterObject.AddComponent<WaterMotion>();
            motion.Build(centre, size, height);
        }

        void Build(Vector3 centre, Vector2 size, Func<float, float, float> height)
        {
            var renderer = GetComponent<MeshRenderer>();
            waterMaterial = new Material(renderer.sharedMaterial) { name = "Water (runtime)" };
            // URP/Lit moves every map by the scale and offset of _BaseMap. Those of _BumpMap are never read.
            waterMaterial.SetTextureScale("_BaseMap", new Vector2(0.6f, 0.6f));
            renderer.sharedMaterial = waterMaterial;

            // Soft drifting surface shimmer.
            var sheet = new MeshBuilder().Of(Surface.Water);
            sheet.Quad(
                new Vector3(-size.x, 0f, -size.y) * 0.5f,
                new Vector3(-size.x, 0f, size.y) * 0.5f,
                new Vector3(size.x, 0f, size.y) * 0.5f,
                new Vector3(size.x, 0f, -size.y) * 0.5f,
                Vector3.up);
            var veilObject = sheet.Create("Water shimmer", transform, false, Vector3.up * 0.008f);
            var veilRenderer = veilObject.GetComponent<MeshRenderer>();
            veilMaterial = new Material(Palette.Current.portal) { name = "Water shimmer (runtime)" };
            veilMaterial.SetTexture("_BaseMap", Palette.Current.noise);
            veilMaterial.SetTextureScale("_BaseMap", new Vector2(0.55f, 0.55f));
            veilMaterial.SetColor("_BaseColor", VeilColor);
            veilRenderer.sharedMaterial = veilMaterial;
            veilRenderer.shadowCastingMode = ShadowCastingMode.Off;
            veilRenderer.receiveShadows = false;

            if (height == null) return;
            shoreTexture = BuildShoreTexture(centre, size, height);
            shoreMesh = new Mesh
            {
                name = "Water shore quad",
                vertices = new[]
                {
                    new Vector3(-size.x * 0.5f, 0f, -size.y * 0.5f),
                    new Vector3(-size.x * 0.5f, 0f,  size.y * 0.5f),
                    new Vector3( size.x * 0.5f, 0f,  size.y * 0.5f),
                    new Vector3( size.x * 0.5f, 0f, -size.y * 0.5f),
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
            shoreMesh.RecalculateBounds();
            var shoreObject = new GameObject("Water shore");
            shoreObject.transform.SetParent(transform, false);
            shoreObject.transform.localPosition = Vector3.up * 0.012f;
            shoreObject.AddComponent<MeshFilter>().sharedMesh = shoreMesh;
            var shoreRenderer = shoreObject.AddComponent<MeshRenderer>();
            shoreMaterial = new Material(Palette.Current.portal) { name = "Water shore (runtime)" };
            shoreMaterial.SetTexture("_BaseMap", shoreTexture);
            shoreMaterial.SetTextureScale("_BaseMap", Vector2.one);
            shoreMaterial.SetColor("_BaseColor", ShoreColor);
            shoreRenderer.sharedMaterial = shoreMaterial;
            shoreRenderer.shadowCastingMode = ShadowCastingMode.Off;
            shoreRenderer.receiveShadows = false;
        }

        static Texture2D BuildShoreTexture(Vector3 centre, Vector2 size, Func<float, float, float> height)
        {
            var texture = new Texture2D(ShoreResolution, ShoreResolution, TextureFormat.RGBA32, false)
            {
                name = "Shore edge",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color32[ShoreResolution * ShoreResolution];
            for (var y = 0; y < ShoreResolution; y++)
            {
                var v = (y + 0.5f) / ShoreResolution;
                var wz = centre.z + (v - 0.5f) * size.y;
                for (var x = 0; x < ShoreResolution; x++)
                {
                    var u = (x + 0.5f) / ShoreResolution;
                    var wx = centre.x + (u - 0.5f) * size.x;
                    var depth = centre.y - height(wx, wz);
                    var alpha = depth >= -0.05f && depth < ShoreDepth ? 1f - Mathf.SmoothStep(0f, ShoreDepth, Mathf.Max(0f, depth)) : 0f;
                    pixels[y * ShoreResolution + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        void Update()
        {
            if (waterMaterial == null || Preferences.ReducedMotion) return;
            clock += Time.deltaTime;
            waterMaterial.SetTextureOffset("_BaseMap", NormalDriftSpeed * clock);
            veilMaterial.SetTextureOffset("_BaseMap", VeilDriftSpeed * clock);
        }

        void OnDestroy()
        {
            if (waterMaterial != null) Destroy(waterMaterial);
            if (veilMaterial != null) Destroy(veilMaterial);
            if (shoreMaterial != null) Destroy(shoreMaterial);
            if (shoreTexture != null) Destroy(shoreTexture);
            if (shoreMesh != null) Destroy(shoreMesh);
        }
    }
    /// <summary>Water without a ripple: a clear dark tint over the reflection that lies below it.</summary>
    public sealed class StillSheet : MonoBehaviour
    {
        public static readonly Color Tint = new Color(0.05f, 0.17f, 0.18f, 0.5f);

        Material tint;

        void Awake()
        {
            var renderer = GetComponent<MeshRenderer>();
            tint = new Material(Palette.Current.portal) { name = "Still water (runtime)" };
            tint.SetTexture("_BaseMap", null);
            tint.SetColor("_BaseColor", Tint);
            renderer.sharedMaterial = tint;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        void OnDestroy()
        {
            if (tint != null) Destroy(tint);
        }
    }
}
