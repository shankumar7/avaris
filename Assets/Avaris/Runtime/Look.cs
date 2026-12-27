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
        /// <summary>Light before post-processing, including on Low. Colours are RGB hex values.</summary>
        public readonly struct Daylight
        {
            public readonly Color Sun, Sky, Equator, Ground, Haze;
            public readonly float Strength, Density;

            public Daylight(int sun, float strength, int sky, int equator, int ground, int haze, float density)
            {
                Sun = Rgb(sun);
                Strength = strength;
                Sky = Rgb(sky);
                Equator = Rgb(equator);
                Ground = Rgb(ground);
                Haze = Rgb(haze);
                Density = density;
            }

            static Color Rgb(int rgb) => new Color32((byte)(rgb >> 16), (byte)((rgb >> 8) & 255), (byte)(rgb & 255), 255);
        }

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

        // Keep the grade close to neutral. The sun and ambient colours already separate warm and cool surfaces.
        public static readonly Settings Desert = new Settings(
            postExposure: 0f,
            contrast: 4f,
            saturation: 3f,
            colorFilter: new Color(1f, 0.99f, 0.985f),
            bloomThreshold: 1.08f,
            bloomIntensity: 0.16f,
            bloomScatter: 0.55f,
            vignetteIntensity: 0.11f,
            vignetteSmoothness: 0.45f);

        public static readonly Settings Forest = new Settings(
            postExposure: 0.10f,
            contrast: 3f,
            saturation: 2f,
            colorFilter: new Color(0.99f, 1f, 0.995f),
            bloomThreshold: 1.08f,
            bloomIntensity: 0.15f,
            bloomScatter: 0.55f,
            vignetteIntensity: 0.12f,
            vignetteSmoothness: 0.45f);

        /// <summary>One directional light and one reflection capture per level. Puzzles can turn the sun.</summary>
        public static Light Apply(Transform parent, Settings settings, Vector3 direction, Daylight light)
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(parent, false);
            sun.transform.rotation = Quaternion.LookRotation(direction);
            sun.type = LightType.Directional;
            sun.color = light.Sun;
            sun.intensity = light.Strength;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = light.Sky;
            RenderSettings.ambientEquatorColor = light.Equator;
            RenderSettings.ambientGroundColor = light.Ground;
            RenderSettings.fog = true;
            RenderSettings.fogColor = light.Haze;
            RenderSettings.fogDensity = light.Density;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            // One picture of the surroundings, taken once, for the gold and the mirrors to reflect.
            var probe = new GameObject("Reflections").AddComponent<ReflectionProbe>();
            probe.transform.SetParent(parent, false);
            probe.transform.localPosition = new Vector3(0f, 3f, 0f);
            probe.size = new Vector3(400f, 120f, 400f);
            probe.resolution = 128;
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            probe.gameObject.AddComponent<ReflectOnce>();

            var holder = new GameObject("Look");
            holder.transform.SetParent(parent, false);
            var volume = holder.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;
            var owned = holder.AddComponent<LookVolume>();
            volume.sharedProfile = owned.Build(settings);
            // Carry the haze to the horizon. Keep the procedural scattering tint close to neutral.
            var sky = RenderSettings.skybox;
            sky.SetColor("_GroundColor", light.Haze);
            sky.SetColor("_SkyTint", Color.Lerp(Color.gray, light.Sky, 0.32f));
            return sun;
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

    /// <summary>Owns the level’s colour grade and its copy of the procedural sky.</summary>
    public sealed class LookVolume : MonoBehaviour
    {
        VolumeProfile profile;
        Material sky;

        public VolumeProfile Build(Look.Settings s)
        {
            sky = Palette.Current.CreateSky();
            RenderSettings.skybox = sky;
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
            // The next level may already have installed its sky.
            if (RenderSettings.skybox == sky) RenderSettings.skybox = null;
            if (sky != null) Destroy(sky);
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
