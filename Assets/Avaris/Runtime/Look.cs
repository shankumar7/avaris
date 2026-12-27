using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Avaris
{
    /// <summary>
    /// Post-processing looks for desert and forest scenes. Medium keeps supportsHDR = false to save phone memory and
    /// bandwidth, so Bloom's threshold stays above 1.0: High (HDR) blooms only bright Avarian light and sun glints,
    /// while Medium gets neutral tone mapping, gentle colour grading and vignette without washing out sunlit sand.
    /// Low turns post-processing off on both the renderer and the camera.
    /// </summary>
    public static class Look
    {
        public readonly struct Settings
        {
            public readonly float PostExposure;
            public readonly float Contrast;
            public readonly float Saturation;
            public readonly Color ColorFilter;
            public readonly float BloomThreshold;
            public readonly float BloomIntensity;
            public readonly float BloomScatter;
            public readonly float VignetteIntensity;
            public readonly float VignetteSmoothness;

            public Settings(float postExposure, float contrast, float saturation, Color colorFilter,
                float bloomThreshold, float bloomIntensity, float bloomScatter, float vignetteIntensity, float vignetteSmoothness)
            {
                PostExposure = postExposure;
                Contrast = contrast;
                Saturation = saturation;
                ColorFilter = colorFilter;
                BloomThreshold = bloomThreshold;
                BloomIntensity = bloomIntensity;
                BloomScatter = bloomScatter;
                VignetteIntensity = vignetteIntensity;
                VignetteSmoothness = vignetteSmoothness;
            }
        }

        public static readonly Settings Desert = new Settings(
            postExposure: 0.05f,
            contrast: 7f,
            saturation: 6f,
            colorFilter: new Color(1.0f, 0.985f, 0.955f),
            bloomThreshold: 1.08f,
            bloomIntensity: 0.22f,
            bloomScatter: 0.55f,
            vignetteIntensity: 0.16f,
            vignetteSmoothness: 0.45f);

        public static readonly Settings Forest = new Settings(
            postExposure: 0.08f,
            contrast: 6f,
            saturation: 4f,
            colorFilter: new Color(0.96f, 1.0f, 0.95f),
            bloomThreshold: 1.08f,
            bloomIntensity: 0.20f,
            bloomScatter: 0.55f,
            vignetteIntensity: 0.18f,
            vignetteSmoothness: 0.45f);

        /// <summary>Replaces any existing Look volume on this root so Forest can override Desert cleanly.</summary>
        public static void Apply(Transform parent, Settings settings)
        {
            var existing = parent.Find("Look");
            if (existing != null)
            {
                existing.gameObject.SetActive(false);
                Object.Destroy(existing.gameObject);
            }
            var holder = new GameObject("Look");
            holder.transform.SetParent(parent, false);
            var volume = holder.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;
            var owned = holder.AddComponent<LookVolume>();
            volume.sharedProfile = owned.Build(settings);
        }

        /// <summary>Enables post-processing on a camera for Medium and High quality, and follows live quality changes.</summary>
        public static void ConfigureCamera(Camera camera)
        {
            if (camera == null) return;
            var control = camera.GetComponent<LookCamera>();
            if (control == null) control = camera.gameObject.AddComponent<LookCamera>();
            control.Apply();
        }
    }

    /// <summary>Owns a runtime VolumeProfile and destroys it with its scene.</summary>
    public sealed class LookVolume : MonoBehaviour
    {
        VolumeProfile profile;

        public VolumeProfile Build(Look.Settings s)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(s.BloomThreshold);
            bloom.intensity.Override(s.BloomIntensity);
            bloom.scatter.Override(s.BloomScatter);
            bloom.highQualityFiltering.Override(false);

            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(s.PostExposure);
            color.contrast.Override(s.Contrast);
            color.saturation.Override(s.Saturation);
            color.colorFilter.Override(s.ColorFilter);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(s.VignetteIntensity);
            vignette.smoothness.Override(s.VignetteSmoothness);
            vignette.rounded.Override(false);
            return profile;
        }

        void OnDestroy()
        {
            if (profile == null) return;
            foreach (var component in profile.components)
                if (component != null) Destroy(component);
            Destroy(profile);
            profile = null;
        }
    }

    /// <summary>Keeps a camera's post-processing flag aligned with Preferences.Quality.</summary>
    public sealed class LookCamera : MonoBehaviour
    {
        UniversalAdditionalCameraData data;

        void Awake()
        {
            data = GetComponent<Camera>().GetUniversalAdditionalCameraData();
            Preferences.Changed += Apply;
            Apply();
        }

        void OnDestroy() => Preferences.Changed -= Apply;

        public void Apply()
        {
            if (data == null) data = GetComponent<Camera>().GetUniversalAdditionalCameraData();
            data.renderPostProcessing = QualitySettings.GetQualityLevel() > 0;
        }
    }
}
