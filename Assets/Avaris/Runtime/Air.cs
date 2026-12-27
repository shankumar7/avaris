using UnityEngine;
using UnityEngine.Rendering;

namespace Avaris
{
    /// <summary>
    /// Quiet ambient air particles near the viewer: wind-blown sand in the desert, motes and occasional leaves in
    /// the forest, and dust along sunlight beams. Keeps total particles alive at or below 25 on Medium and 60 on
    /// High; Low shows none.
    /// </summary>
    public sealed class Air : MonoBehaviour
    {
        public enum Kind { Desert, Forest }

        // Budgets sum to <= 25 on Medium and <= 60 on High even when beam dust is active.
        public const int MediumAmbientMax = 18;
        public const int HighAmbientMax = 44;
        public const int MediumLeafMax = 7;
        public const int HighLeafMax = 16;
        public const int MediumBeamMax = 7;
        public const int HighBeamMax = 16;

        public static readonly Color SandColor = new Color(0.84f, 0.70f, 0.50f, 0.24f);
        public static readonly Color MoteColor = new Color(0.82f, 0.85f, 0.72f, 0.20f);
        public static readonly Color LeafColor = new Color(0.36f, 0.48f, 0.24f, 0.72f);
        public static readonly Color DustColor = new Color(0.95f, 0.85f, 0.68f, 0.26f);

        public const float ReducedMotionSpeed = 0.2f;

        Kind kind;
        ParticleSystem primary;
        ParticleSystem leaves;
        Material primaryMaterial;
        Material leafMaterial;
        Texture2D softTexture;
        Texture2D leafTexture;

        public static void Attach(Transform parent, Kind kind)
        {
            var existing = parent.Find("Air");
            if (existing != null)
            {
                existing.gameObject.SetActive(false);
                Destroy(existing.gameObject);
            }
            var holder = new GameObject("Air");
            holder.transform.SetParent(parent, false);
            var air = holder.AddComponent<Air>();
            air.Build(kind);
        }

        public static void AttachBeamDust(LineRenderer beam)
        {
            if (beam == null || beam.GetComponent<BeamDust>() != null) return;
            beam.gameObject.AddComponent<BeamDust>().Bind(beam);
        }

        void Build(Kind newKind)
        {
            kind = newKind;
            softTexture = MakeSoftDot();
            primaryMaterial = MakeMaterial(softTexture, "Air mote (runtime)");
            primary = CreateEmitter("Ambient", transform, primaryMaterial);
            var main = primary.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            var shape = primary.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            var velocity = primary.velocityOverLifetime;
            velocity.enabled = true;
            var fade = primary.colorOverLifetime;
            fade.enabled = true;
            fade.color = SoftFade();

            if (kind == Kind.Desert)
            {
                main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
                main.startColor = SandColor;
                shape.scale = new Vector3(22f, 5f, 22f);
                velocity.x = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
                velocity.y = new ParticleSystem.MinMaxCurve(-0.18f, 0.10f);
                velocity.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.5f);
            }
            else
            {
                main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.10f);
                main.startColor = MoteColor;
                shape.scale = new Vector3(18f, 6f, 18f);
                velocity.x = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
                velocity.y = new ParticleSystem.MinMaxCurve(-0.08f, 0.12f);
                velocity.z = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);

                leafTexture = MakeLeaf();
                leafMaterial = MakeMaterial(leafTexture, "Air leaf (runtime)");
                leaves = CreateEmitter("Leaves", transform, leafMaterial);
                var lMain = leaves.main;
                lMain.loop = true;
                lMain.playOnAwake = true;
                lMain.simulationSpace = ParticleSystemSimulationSpace.World;
                lMain.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
                lMain.startSpeed = 0f;
                lMain.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.19f);
                lMain.startColor = LeafColor;
                lMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                var lShape = leaves.shape;
                lShape.shapeType = ParticleSystemShapeType.Box;
                lShape.scale = new Vector3(20f, 1.5f, 20f);
                var lVel = leaves.velocityOverLifetime;
                lVel.enabled = true;
                lVel.x = new ParticleSystem.MinMaxCurve(-0.45f, 0.55f);
                lVel.y = new ParticleSystem.MinMaxCurve(-0.75f, -0.45f);
                lVel.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
                var lRot = leaves.rotationOverLifetime;
                lRot.enabled = true;
                lRot.z = new ParticleSystem.MinMaxCurve(-0.9f, 0.9f);
                var lFade = leaves.colorOverLifetime;
                lFade.enabled = true;
                lFade.color = SoftFade();
            }

            Preferences.Changed += ApplyQuality;
            ApplyQuality();
        }

        void Update()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var offset = kind == Kind.Forest ? Vector3.up * 4.2f : Vector3.up * 1.4f;
            transform.position = cam.transform.position + cam.transform.forward * 5f + offset;
        }

        void ApplyQuality()
        {
            var quality = QualitySettings.GetQualityLevel();
            var enabled = quality > 0;
            var speed = Preferences.ReducedMotion ? ReducedMotionSpeed : 1f;
            if (primary != null)
            {
                primary.gameObject.SetActive(enabled);
                if (enabled)
                {
                    var main = primary.main;
                    main.maxParticles = quality >= 2 ? HighAmbientMax : MediumAmbientMax;
                    main.simulationSpeed = speed;
                    var em = primary.emission;
                    em.rateOverTime = (quality >= 2 ? 6.5f : 3.0f) * (Preferences.ReducedMotion ? 0.5f : 1f);
                }
            }
            if (leaves != null)
            {
                leaves.gameObject.SetActive(enabled);
                if (enabled)
                {
                    var main = leaves.main;
                    main.maxParticles = quality >= 2 ? HighLeafMax : MediumLeafMax;
                    main.simulationSpeed = speed;
                    var em = leaves.emission;
                    em.rateOverTime = (quality >= 2 ? 1.4f : 0.7f) * (Preferences.ReducedMotion ? 0.5f : 1f);
                }
            }
        }

        void OnDestroy()
        {
            Preferences.Changed -= ApplyQuality;
            if (primaryMaterial != null) Destroy(primaryMaterial);
            if (leafMaterial != null) Destroy(leafMaterial);
            if (softTexture != null) Destroy(softTexture);
            if (leafTexture != null) Destroy(leafTexture);
        }

        internal static ParticleSystem CreateEmitter(string name, Transform parent, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        internal static Material MakeMaterial(Texture2D tex, string name)
        {
            var mat = new Material(Palette.Current.particle) { name = name };
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            return mat;
        }

        internal static Gradient SoftFade()
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        internal static Texture2D MakeSoftDot()
        {
            const int Size = 64;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[Size * Size];
            for (var y = 0; y < Size; y++)
            {
                var v = (y + 0.5f) / Size * 2f - 1f;
                for (var x = 0; x < Size; x++)
                {
                    var u = (x + 0.5f) / Size * 2f - 1f;
                    var a = 1f - Mathf.SmoothStep(0.0f, 1f, Mathf.Sqrt(u * u + v * v));
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        static Texture2D MakeLeaf()
        {
            const int Size = 64;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[Size * Size];
            for (var y = 0; y < Size; y++)
            {
                var v = (y + 0.5f) / Size * 2f - 1f;
                for (var x = 0; x < Size; x++)
                {
                    var u = (x + 0.5f) / Size * 2f - 1f;
                    // Pointed oval silhouette.
                    var halfWidth = Mathf.Max(0f, (1f - v * v) * 0.45f);
                    var a = halfWidth <= 0.001f ? 0f : 1f - Mathf.SmoothStep(halfWidth * 0.65f, halfWidth, Mathf.Abs(u));
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }
    }

    /// <summary>Quiet dust motes suspended along the first lit segment of a sunlight LineRenderer.</summary>
    public sealed class BeamDust : MonoBehaviour
    {
        LineRenderer beam;
        ParticleSystem dust;
        Material dustMaterial;
        Texture2D dot;

        public void Bind(LineRenderer target)
        {
            beam = target;
            dot = Air.MakeSoftDot();
            dustMaterial = Air.MakeMaterial(dot, "Beam dust (runtime)");
            dust = Air.CreateEmitter("Beam dust", transform, dustMaterial);
            var main = dust.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
            main.startColor = Air.DustColor;
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.45f, 0.45f, 2f);
            var vel = dust.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.04f, 0.08f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);
            var fade = dust.colorOverLifetime;
            fade.enabled = true;
            fade.color = Air.SoftFade();
            Preferences.Changed += ApplyQuality;
            ApplyQuality();
        }

        void Update()
        {
            if (dust == null || beam == null) return;
            var lit = QualitySettings.GetQualityLevel() > 0 && beam.enabled && beam.positionCount >= 2;
            var em = dust.emission;
            em.enabled = lit;
            if (!lit) return;
            var a = beam.GetPosition(0);
            var b = beam.GetPosition(1);
            var way = b - a;
            if (way.sqrMagnitude < 0.001f) return;
            var length = Mathf.Max(0.5f, way.magnitude);
            dust.transform.position = (a + b) * 0.5f;
            dust.transform.rotation = Quaternion.LookRotation(way);
            var shape = dust.shape;
            shape.scale = new Vector3(0.45f, 0.45f, Mathf.Min(length, 16f));
        }

        void ApplyQuality()
        {
            if (dust == null) return;
            var quality = QualitySettings.GetQualityLevel();
            var enabled = quality > 0;
            dust.gameObject.SetActive(enabled);
            if (!enabled) return;
            var main = dust.main;
            main.maxParticles = quality >= 2 ? Air.HighBeamMax : Air.MediumBeamMax;
            main.simulationSpeed = Preferences.ReducedMotion ? Air.ReducedMotionSpeed : 1f;
            var em = dust.emission;
            em.rateOverTime = (quality >= 2 ? 2.6f : 1.2f) * (Preferences.ReducedMotion ? 0.5f : 1f);
        }

        void OnDestroy()
        {
            Preferences.Changed -= ApplyQuality;
            if (dustMaterial != null) Destroy(dustMaterial);
            if (dot != null) Destroy(dot);
        }
    }
}
