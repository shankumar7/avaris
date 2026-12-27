#if UNITY_STANDALONE || UNITY_EDITOR
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using Avaris.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Avaris
{
    /// <summary>
    /// Films the game for trailers: plays <see cref="FilmClip"/>s and writes every picture to disk, however long each
    /// takes to draw. Only in desktop builds, and only when started with -film. See Tools/Film/README.md.
    /// </summary>
    [DefaultExecutionOrder(1000)] // After the player, who also places the camera.
    public sealed class Film : MonoBehaviour
    {
        public static bool Wanted => Argument("-film") != null;

        FilmClip clip;
        LevelScene level;
        Hud hud;
        string folder;
        float time;
        StreamWriter sounds;

        static string Argument(string name)
        {
            var all = Environment.GetCommandLineArgs();
            var at = Array.IndexOf(all, name);
            return at >= 0 && at + 1 < all.Length ? all[at + 1] : null;
        }

        void Start()
        {
            Application.runInBackground = true;
            Application.logMessageReceived += OnLog;
            Preferences.Quality = 2;
            Application.targetFrameRate = -1;
            Sounds.Played += OnSound;
            hud = Hud.Create(transform);
            foreach (var canvas in hud.GetComponentsInChildren<Canvas>(true)) canvas.enabled = false;
            StartCoroutine(Run());
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            Sounds.Played -= OnSound;
        }

        /// <summary>A film with an error in it is no use, so say so at once.</summary>
        static void OnLog(string text, string stack, LogType type)
        {
            if (type == LogType.Exception) Application.Quit(1);
        }

        IEnumerator Run()
        {
            var size = (Argument("-film-size") ?? "1920x1080").Split('x').Select(int.Parse).ToArray();
            var rate = int.Parse(Argument("-film-rate") ?? "30");
            var samples = int.Parse(Argument("-film-samples") ?? "4");
            // For a quick look: keeps only every so many pictures.
            var every = int.Parse(Argument("-film-every") ?? "1");
            // Every picture is worth the same time in the game, whatever it takes to draw.
            Time.captureFramerate = rate;
            var target = new RenderTexture(size[0], size[1], 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = samples };
            var unseen = new RenderTexture(64, 36, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var copy = new Texture2D(size[0], size[1], TextureFormat.RGB24, false);
            if (UniversalRenderPipeline.asset != null) UniversalRenderPipeline.asset.renderScale = 1f;
            var end = new WaitForEndOfFrame();

            foreach (var file in Argument("-film").Split(','))
            {
                clip = FilmClip.Parse(Path.GetFileNameWithoutExtension(file), File.ReadAllText(file));
                folder = Path.Combine(Argument("-film-out") ?? "film", clip.Name);
                Directory.CreateDirectory(folder);
                UnityEngine.Random.InitState(1);
                var journey = new Journey(new SaveStore(Path.Combine(folder, "saves")), 0, clip.CreateSave());
                level = LevelScene.Create(clip.Level);
                level.Begin(journey, hud);
                level.Interaction.Active = false;
                clip.Prepare(level);
                level.Player.Camera.targetTexture = unseen;
                for (time = -clip.Before; time < 0f; time += 1f / rate) yield return end;
                sounds = new StreamWriter(Path.Combine(folder, "sounds.txt"));
                var pictures = Mathf.RoundToInt(clip.Length * rate);
                for (var i = 0; i < pictures; i++)
                {
                    time = (float)i / rate;
                    clip.Play(level, time);
                    var kept = i % every == 0;
                    level.Player.Camera.targetTexture = kept ? target : unseen;
                    yield return end;
                    if (!kept) continue;
                    RenderTexture.active = target;
                    copy.ReadPixels(new Rect(0f, 0f, size[0], size[1]), 0, 0);
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(folder, $"{i:D5}.jpg"), copy.EncodeToJPG(97));
                }
                sounds.Dispose();
                sounds = null;
                Debug.Log($"Film: {clip.Name}, {pictures} pictures");
                level.Retire();
                level.Player.Camera.targetTexture = null;
                Destroy(level.gameObject);
                level = null;
                yield return null;
                yield return Resources.UnloadUnusedAssets();
            }
            Application.Quit(0);
        }

        void LateUpdate()
        {
            if (level != null) clip.Place(level.Player.Camera, Mathf.Max(time, 0f));
        }

        /// <summary>Notes what is heard and when, and keeps each sound once, so that the film can be given its sound later.</summary>
        void OnSound(AudioSource source)
        {
            if (sounds == null) return;
            var distance = Vector3.Distance(source.transform.position, level.Player.Camera.transform.position);
            sounds.WriteLine(string.Join(" ", source.clip.name, time.ToString("F3", CultureInfo.InvariantCulture), source.volume.ToString("F3", CultureInfo.InvariantCulture),
                source.pitch.ToString("F4", CultureInfo.InvariantCulture), distance.ToString("F2", CultureInfo.InvariantCulture)));
            var path = Path.Combine(folder, "..", source.clip.name + ".f32");
            if (File.Exists(path)) return;
            var samples = new float[source.clip.samples];
            source.clip.GetData(samples, 0);
            var bytes = new byte[samples.Length * 4];
            Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
            File.WriteAllBytes(path, bytes);
        }
    }
}
#endif
