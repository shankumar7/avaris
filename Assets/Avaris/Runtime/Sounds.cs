using System;
using System.Collections.Generic;
using UnityEngine;

namespace Avaris
{
    public enum Sound { Tick, Settle, Knock, Lever, Slide, Thud, Pickup, Solved, Step, Beam, Portal, Tone, Lamp, Pour }

    /// <summary>Every sound in the game, synthesised at start-up. Nothing is sampled from anywhere.</summary>
    public static class Sounds
    {
        const int Rate = 44100;
        /// <summary>A sound has just been started.</summary>
        public static event Action<AudioSource> Played;
        static readonly Dictionary<Sound, AudioClip> Clips = new Dictionary<Sound, AudioClip>();
        /// <summary>The five notes of the singing stones, as pitch ratios.</summary>
        static AudioClip wind;
        static readonly float[] Scale = { 1f, 9f / 8f, 5f / 4f, 3f / 2f, 5f / 3f };

        public static void Play(Sound sound, Vector3 at, float volume = 1f)
        {
            var source = Source(at, volume);
            source.clip = Clip(sound);
            source.pitch = sound == Sound.Tick || sound == Sound.Step ? UnityEngine.Random.Range(0.93f, 1.07f) : 1f;
            Run(source);
        }

        public static void PlayNote(int note, Vector3 at)
        {
            var source = Source(at, 0.9f);
            source.clip = Clip(Sound.Tone);
            source.pitch = Scale[note];
            Run(source);
        }

        /// <summary>Wind that never quite repeats: two slow swells over filtered noise.</summary>
        public static void StartWind(GameObject owner)
        {
            if (wind == null) wind = MakeWind();
            var source = owner.AddComponent<AudioSource>();
            source.clip = wind;
            source.loop = true;
            source.volume = Ambience.Level * Preferences.Ambience;
            source.Play();
            owner.AddComponent<Ambience>();
        }

        static AudioClip MakeWind()
        {
            const float Seconds = 16f;
            var noise = new System.Random(3);
            float low = 0f, lower = 0f;
            var samples = new float[(int)(Seconds * Rate)];
            for (var i = 0; i < samples.Length; i++)
            {
                var phase = Mathf.PI * 2f * i / samples.Length;
                var swell = 0.55f + 0.25f * Mathf.Sin(phase * 2f) + 0.2f * Mathf.Sin(phase * 5f + 1f);
                low += (float)(noise.NextDouble() * 2.0 - 1.0 - low) * (0.012f + 0.03f * swell);
                lower += (low - lower) * 0.05f;
                samples[i] = (low * 0.6f + lower) * swell * 1.6f;
            }
            // Crossfade the end into the start so that the loop has no click.
            const int Fade = Rate / 2;
            var looped = new float[samples.Length - Fade];
            for (var i = 0; i < looped.Length; i++)
                looped[i] = i < Fade ? Mathf.Lerp(samples[looped.Length + i], samples[i], (float)i / Fade) : samples[i];
            return ToClip("Wind", looped);
        }

        /// <summary>Follows the ambience setting while it is being changed.</summary>
        sealed class Ambience : MonoBehaviour
        {
            public const float Level = 0.7f;
            AudioSource source;

            void Start()
            {
                source = GetComponent<AudioSource>();
                Preferences.Changed += Apply;
                Apply();
            }

            void OnDestroy() => Preferences.Changed -= Apply;
            void Apply() => source.volume = Level * Preferences.Ambience;
        }

        static AudioSource Source(Vector3 at, float volume)
        {
            var source = new GameObject("Sound") { transform = { position = at } }.AddComponent<AudioSource>();
            source.spatialBlend = 0.75f;
            source.minDistance = 4f;
            source.maxDistance = 70f;
            source.volume = volume * Preferences.Effects;
            return source;
        }

        static void Run(AudioSource source)
        {
            source.Play();
            Played?.Invoke(source);
            UnityEngine.Object.Destroy(source.gameObject, source.clip.length / source.pitch + 0.1f);
        }

        static AudioClip Clip(Sound sound)
        {
            if (!Clips.TryGetValue(sound, out var clip) || clip == null) Clips[sound] = clip = Make(sound);
            return clip;
        }

        static AudioClip Make(Sound sound)
        {
            switch (sound)
            {
                case Sound.Tick: return Render(sound, 0.07f, t => Ping(t, 1900f, 90f) * 0.3f + Ping(t, 3100f, 140f) * 0.2f, 0.5f, 0.35f, 80f);
                case Sound.Settle: return Render(sound, 0.35f, t => Ping(t, 88f, 16f) * 0.7f, 0.5f, 0.12f, 22f);
                case Sound.Knock: return Render(sound, 0.25f, t => Ping(t, 130f, 24f) * 0.7f, 0.4f, 0.1f, 40f);
                case Sound.Lever: return Render(sound, 0.7f, t => Ping(t, 310f, 9f) * 0.22f + Ping(t, 743f, 14f) * 0.14f + Ping(t, 70f, 11f) * 0.6f, 0.5f, 0.3f, 30f);
                case Sound.Slide: return Render(sound, 2.6f, t => Mathf.Sin(t * 2f * Mathf.PI * 41f) * 0.16f * Swell(t, 2.6f), 1.5f, 0.05f, 0f, t => Swell(t, 2.6f));
                case Sound.Thud: return Render(sound, 1.2f, t => Ping(t, 46f, 5f) * 0.95f + Ping(t, 71f, 9f) * 0.4f, 0.7f, 0.05f, 9f);
                case Sound.Pickup: return Render(sound, 1.6f, t => Bell(t, 587f) * 0.35f + Bell(t - 0.11f, 880f) * 0.3f, 0f);
                case Sound.Solved: return Render(sound, 3.2f, t => Bell(t, 294f) * 0.3f + Bell(t - 0.16f, 440f) * 0.27f + Bell(t - 0.32f, 587f) * 0.25f + Bell(t - 0.55f, 740f) * 0.2f, 0f);
                case Sound.Step: return Render(sound, 0.16f, t => 0f, 0.8f, 0.14f, 34f);
                case Sound.Beam: return Render(sound, 1.8f, t => (Mathf.Sin(t * 2f * Mathf.PI * 220f) + Mathf.Sin(t * 2f * Mathf.PI * 331f)) * 0.16f * Swell(t, 1.8f), 0f);
                case Sound.Portal: return Render(sound, 3f, t => (Mathf.Sin(t * 2f * Mathf.PI * (110f + 40f * t)) + Mathf.Sin(t * 2f * Mathf.PI * (165f + 62f * t))) * 0.22f * Swell(t, 3f), 0.5f, 0.06f, 0f, t => Swell(t, 3f));
                case Sound.Lamp: return Render(sound, 0.9f, t => Bell(t, 523f) * 0.12f, 0.9f, 0.08f, 5f);
                case Sound.Pour: return Render(sound, 1.1f, t => 0f, 1.1f, 0.4f, 0f, t => Swell(t, 1.1f));
                case Sound.Tone: return Render(sound, 2.6f, t => Bell(t, 392f) * 0.6f, 0f);
                default: throw new ArgumentOutOfRangeException(nameof(sound));
            }
        }

        static float Ping(float t, float hertz, float decay) => Mathf.Sin(t * 2f * Mathf.PI * hertz) * Mathf.Exp(-t * decay);
        static float Swell(float t, float length) => Mathf.Sin(Mathf.Clamp01(t / length) * Mathf.PI);

        static float Bell(float t, float hertz) => t < 0f ? 0f
            : (Ping(t, hertz, 2.2f) + Ping(t, hertz * 2.76f, 5f) * 0.35f + Ping(t, hertz * 5.4f, 9f) * 0.15f) * Mathf.Clamp01(t * 200f);

        /// <param name="noise">Level of filtered noise mixed in; softness 0..1 is how much treble it keeps.</param>
        static AudioClip Render(Sound sound, float seconds, Func<float, float> tone, float noise, float softness = 0.2f, float decay = 0f,
            Func<float, float> envelope = null)
        {
            const float PeakLimit = 0.95f;
            var random = new System.Random((int)sound + 11);
            var samples = new float[(int)(seconds * Rate)];
            var filtered = 0f;
            var peak = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                var t = (float)i / Rate;
                filtered += ((float)random.NextDouble() * 2f - 1f - filtered) * softness;
                var level = envelope?.Invoke(t) ?? Mathf.Exp(-t * decay);
                var tail = Mathf.Clamp01((seconds - t) * 60f);
                var sample = (tone(t) + filtered * noise * level) * tail;
                samples[i] = sample;
                var abs = Mathf.Abs(sample);
                if (abs > peak) peak = abs;
            }
            if (peak > PeakLimit)
            {
                var scale = PeakLimit / peak;
                for (var i = 0; i < samples.Length; i++) samples[i] *= scale;
            }
            return ToClip(sound.ToString(), samples);
        }

        static AudioClip ToClip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
