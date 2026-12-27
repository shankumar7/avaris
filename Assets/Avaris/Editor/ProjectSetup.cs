using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Avaris.Editor
{
    /// <summary>
    /// Creates everything Unity itself has to write: the render pipeline, materials, the scene and player settings.
    /// Safe to run again; existing assets are updated in place. Also callable from the command line with
    /// -executeMethod Avaris.Editor.ProjectSetup.Run and Avaris.Editor.ProjectSetup.BuildAndroid.
    /// </summary>
    public static class ProjectSetup
    {
        const string Root = "Assets/Avaris";
        const string Settings = Root + "/Settings";
        const string ScenePath = Root + "/Main.unity";

        [MenuItem("Avaris/Set Up Project")]
        public static void Run()
        {
            foreach (var folder in new[] { "Settings", "Art/Materials", "Resources" }) Directory.CreateDirectory($"{Root}/{folder}");
            AssetDatabase.Refresh();
            CreatePipeline();
            CreatePalette();
            CreateScene();
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
            Debug.Log("Avaris is set up. Open Assets/Avaris/Main.unity and press Play.");
        }

        /// <summary>Settings by their class name. On a fresh checkout, as in a cloud build, their files may not exist yet.</summary>
        static Object SettingsOf(string type) => Unsupported.GetSerializedAssetInterfaceSingleton(type);

        static T LoadOrCreate<T>(string path, System.Func<T> create) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>Three quality levels, each with its own pipeline asset. The names are what Preferences.Quality indexes.</summary>
        static void CreatePipeline()
        {
            var names = new[] { "Low", "Medium", "High" };
            var quality = new SerializedObject(SettingsOf("QualitySettings"));
            var levels = quality.FindProperty("m_QualitySettings");
            levels.arraySize = names.Length;
            var postProcess = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            if (postProcess == null)
            {
                var found = AssetDatabase.FindAssets("t:PostProcessData");
                if (found.Length > 0) postProcess = AssetDatabase.LoadAssetAtPath<PostProcessData>(AssetDatabase.GUIDToAssetPath(found[0]));
            }
            if (postProcess == null) Debug.LogWarning("URP PostProcessData asset was not found; post-processing will stay off.");
            for (var i = 0; i < names.Length; i++)
            {
                var renderer = LoadOrCreate($"{Settings}/{names[i]} Renderer.asset", ScriptableObject.CreateInstance<UniversalRendererData>);
                renderer.postProcessData = i > 0 ? postProcess : null;
                EditorUtility.SetDirty(renderer);
                var pipeline = LoadOrCreate($"{Settings}/{names[i]} Pipeline.asset", () => UniversalRenderPipelineAsset.Create(renderer));
                pipeline.renderScale = new[] { 0.7f, 0.85f, 1f }[i];
                pipeline.msaaSampleCount = new[] { 1, 2, 4 }[i];
                pipeline.shadowDistance = new[] { 30f, 50f, 75f }[i];
                // Medium stays LDR to save mobile memory and bandwidth; High uses HDR so emissive light blooms above 1.0.
                pipeline.supportsHDR = i == 2;
                EditorUtility.SetDirty(pipeline);
                var level = levels.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("name").stringValue = names[i];
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = pipeline;
                level.FindPropertyRelative("vSyncCount").intValue = 0;
                if (level.FindPropertyRelative("realtimeReflectionProbes") is SerializedProperty probes) probes.boolValue = true;
                if (i == 1) GraphicsSettings.defaultRenderPipeline = pipeline;
            }
            quality.FindProperty("m_CurrentQuality").intValue = 1;
            var defaults = quality.FindProperty("m_PerPlatformDefaultQuality");
            for (var i = 0; i < defaults.arraySize; i++) defaults.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = 1;
            quality.ApplyModifiedPropertiesWithoutUndo();
        }

        static void CreatePalette()
        {
            // Data is for textures that hold numbers and not colours: 0.5 has to stay 0.5 in linear space.
            Texture2D Texture(string name, bool normal = false, bool data = false)
            {
                var path = $"{Root}/Art/Textures/{name}.png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (importer.textureType != type || importer.wrapMode != TextureWrapMode.Repeat || !normal && importer.sRGBTexture == data)
                {
                    importer.textureType = type;
                    importer.wrapMode = TextureWrapMode.Repeat;
                    if (!normal) importer.sRGBTexture = !data;
                    importer.anisoLevel = 4;
                    importer.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }

            var stoneNormal = Texture("stone_normal", true);
            var sandNormal = Texture("sand_normal", true);
            var stoneDetail = Texture("stone_detail", data: true);
            var sandDetail = Texture("sand_detail", data: true);
            var barkNormal = Texture("bark_normal", true);
            var barkDetail = Texture("bark_detail", data: true);
            var mossNormal = Texture("moss_normal", true);
            var mossDetail = Texture("moss_detail", data: true);
            var waterNormal = Texture("water_normal", true);
            var goldNormal = Texture("gold_normal", true);
            var lit = Shader.Find("Universal Render Pipeline/Lit");

            Material Make(Surface surface, string color, float smoothness, float metallic = 0f, Texture2D normal = null, float glow = 0f,
                Texture2D detail = null, Vector2? tiling = null)
            {
                var material = LoadOrCreate($"{Root}/Art/Materials/{surface}.mat", () => new Material(lit));
                ColorUtility.TryParseHtmlString(color, out var parsed);
                material.shader = lit;
                material.SetColor("_BaseColor", parsed);
                material.SetFloat("_Smoothness", smoothness);
                material.SetFloat("_Metallic", metallic);
                // URP transforms the normal UVs with _BaseMap, then applies detail scale on top.
                // Keep the light and dark marks on the same ridges as their normals.
                material.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
                if (normal != null)
                {
                    material.SetTexture("_BumpMap", normal);
                    material.EnableKeyword("_NORMALMAP");
                }
                if (detail != null)
                {
                    material.SetTexture("_DetailAlbedoMap", detail);
                    material.SetTextureScale("_DetailAlbedoMap", Vector2.one);
                    material.SetFloat("_DetailAlbedoMapScale", 1f);
                    material.EnableKeyword("_DETAIL_MULX2");
                }
                else
                {
                    material.SetTexture("_DetailAlbedoMap", null);
                    material.DisableKeyword("_DETAIL_MULX2");
                }
                if (glow > 0f)
                {
                    material.SetColor("_EmissionColor", parsed.linear * glow);
                    material.EnableKeyword("_EMISSION");
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                return material;
            }

            var palette = LoadOrCreate($"{Root}/Resources/{Palette.ResourceName}.asset", ScriptableObject.CreateInstance<Palette>);
            // In the order of the Surface enum.
            palette.surfaces = new[]
            {
                Make(Surface.Stone, "#C8925C", 0.12f, 0f, stoneNormal, 0f, stoneDetail, new Vector2(1.2f, 1.2f)),
                Make(Surface.Dark, "#493B36", 0.22f, 0f, stoneNormal, 0f, stoneDetail, new Vector2(1.4f, 1.4f)),
                // Keep a diffuse contribution on marks that face away from the sun.
                Make(Surface.Gold, "#E7AF43", 0.69f, 0.68f, goldNormal, tiling: new Vector2(2f, 2f)),
                Make(Surface.Glaze, "#1F8C86", 0.72f, 0f, stoneNormal),
                Make(Surface.Pale, "#E2C39A", 0.12f, 0f, stoneNormal, 0f, stoneDetail, new Vector2(1.1f, 1.1f)),
                Make(Surface.Sand, "#E2AC70", 0.04f, 0f, sandNormal, 0f, sandDetail),
                Make(Surface.Glow, "#5CF0DE", 0.5f, 0f, null, 1.6f),
                Make(Surface.Light, "#FFD489", 0.6f, 0f, null, 1.4f),
                Make(Surface.Mirror, "#E9DFC8", 0.93f, 1f),
                Make(Surface.Moss, "#668448", 0.05f, 0f, mossNormal, 0f, mossDetail, new Vector2(1.6f, 1.6f)),
                Make(Surface.Bark, "#916344", 0.18f, 0f, barkNormal, 0f, barkDetail, new Vector2(1.55f, 1.0f)),
                Make(Surface.Leaf, "#3F6B34", 0.12f),
                Make(Surface.Water, "#205960", 0.87f, 0f, waterNormal),
            };
            palette.reflected = palette.surfaces.Select((surface, index) =>
            {
                var material = LoadOrCreate($"{Root}/Art/Materials/{(Surface)index} reflected.mat", () => new Material(lit));
                material.shader = lit;
                material.CopyPropertiesFromMaterial(surface);
                material.SetColor("_BaseColor", surface.GetColor("_BaseColor") * new Color(0.82f, 0.9f, 0.9f, 1f));
                // The reflection lies below the ground, which would otherwise put all of it in the shade.
                material.SetFloat("_ReceiveShadows", 0f);
                material.EnableKeyword("_RECEIVE_SHADOWS_OFF");
                EditorUtility.SetDirty(material);
                return material;
            }).ToArray();
            palette.beam = LoadOrCreate($"{Root}/Art/Materials/Beam.mat", () => new Material(Shader.Find("Sprites/Default")));
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            var shadow = LoadOrCreate($"{Root}/Art/Materials/ContactShadow.mat", () => new Material(unlit));
            shadow.shader = unlit;
            shadow.SetColor("_BaseColor", ContactShadow.Tint);
            shadow.SetFloat("_Surface", 1f);
            shadow.SetFloat("_Blend", 0f);
            shadow.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            shadow.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            shadow.SetInt("_ZWrite", 0);
            shadow.DisableKeyword("_ALPHATEST_ON");
            shadow.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            shadow.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(shadow);
            palette.shadow = shadow;
            var noise = Texture("noise", data: true);
            palette.noise = noise;
            var portal = LoadOrCreate($"{Root}/Art/Materials/PortalVeil.mat", () => new Material(unlit));
            portal.shader = unlit;
            portal.SetTexture("_BaseMap", noise);
            portal.SetColor("_BaseColor", PortalVisual.VeilColor);
            portal.SetFloat("_Surface", 1f);
            portal.SetFloat("_Blend", 0f);
            portal.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            portal.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            portal.SetInt("_ZWrite", 0);
            portal.DisableKeyword("_ALPHATEST_ON");
            portal.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            portal.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(portal);
            palette.portal = portal;
            var particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? unlit;
            var particle = LoadOrCreate($"{Root}/Art/Materials/AirParticle.mat", () => new Material(particleShader));
            particle.shader = particleShader;
            particle.SetFloat("_Surface", 1f);
            particle.SetFloat("_Blend", 0f);
            particle.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            particle.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            particle.SetInt("_ZWrite", 0);
            particle.DisableKeyword("_ALPHATEST_ON");
            particle.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            particle.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(particle);
            palette.particle = particle;
            var sky = LoadOrCreate($"{Root}/Art/Materials/Sky.mat", () => new Material(Shader.Find("Skybox/Procedural")));
            sky.SetColor("_SkyTint", new Color(0.44f, 0.5f, 0.5f));
            sky.SetColor("_GroundColor", new Color(0.86f, 0.68f, 0.46f));
            sky.SetFloat("_AtmosphereThickness", 1.25f);
            sky.SetFloat("_Exposure", 1.1f);
            sky.SetFloat("_SunSize", 0.05f);
            EditorUtility.SetDirty(sky);
            palette.sky = sky;
            // In the order of the Track enum.
            palette.music = new[] { "gate", "hall", "street", "granary", "colossus", "meridian", "root", "bridge", "water", "mill", "choir", "sluice" }.Select(name =>
            {
                var path = $"{Root}/Art/Music/{name}.ogg";
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                var sample = importer.defaultSampleSettings;
                if (sample.loadType != AudioClipLoadType.Streaming)
                {
                    sample.loadType = AudioClipLoadType.Streaming;
                    sample.compressionFormat = AudioCompressionFormat.Vorbis;
                    sample.quality = 0.5f;
                    importer.defaultSampleSettings = sample;
                    importer.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }).ToArray();
            palette.display = AssetDatabase.LoadAssetAtPath<Font>($"{Root}/Art/Fonts/Marcellus-Regular.ttf");
            palette.body = AssetDatabase.LoadAssetAtPath<Font>($"{Root}/Art/Fonts/Jost-Variable.ttf");
            EditorUtility.SetDirty(palette);
        }

        static void CreateScene()
        {
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("Game").AddComponent<Game>();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void ConfigurePlayer()
        {
            // The game reads touches through the Input System package. Unity applies this after an editor restart.
            var project = new SerializedObject(SettingsOf("PlayerSettings"));
            var input = project.FindProperty("activeInputHandler");
            if (input.intValue != 1)
            {
                input.intValue = 1;
                project.ApplyModifiedPropertiesWithoutUndo();
                Debug.LogWarning("Input was switched to the Input System package. Restart the editor once before pressing Play.");
            }
            PlayerSettings.companyName = "Avaris";
            PlayerSettings.productName = Core.Catalog.Title;
            PlayerSettings.bundleVersion = Core.Catalog.Version;
            // Android installs an update over the old version only when this number has grown.
            var version = new System.Version(Core.Catalog.Version);
            PlayerSettings.Android.bundleVersionCode = version.Major * 10000 + version.Minor * 100 + version.Build;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            foreach (var target in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS })
            {
                PlayerSettings.SetApplicationIdentifier(target, "com.shankumar7.avaris");
                PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
            }
            // On a Mac: the whole screen, or a window of any size, for processors by Apple and by Intel.
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.shankumar7.avaris");
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            EditorUserBuildSettings.SetPlatformSettings("OSXUniversal", "Architecture", "x64ARM64");
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Art/Icon/icon.png") }, IconKind.Any);
        }

        [MenuItem("Avaris/Build Android APK")]
        public static void BuildAndroid()
        {
            Directory.CreateDirectory("Builds");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = "Builds/Avaris.apk", target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android,
            });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException($"Android build: {report.summary.result}");
            Debug.Log($"Built {report.summary.outputPath}, {report.summary.totalSize / 1048576} MB");
        }
    }
}
