using System;
using UnityEngine;

namespace Avaris
{
    /// <summary>Player preferences. Kept apart from save slots, so they survive a new game.</summary>
    public static class Preferences
    {
        public static event Action Changed;

        /// <summary>Everything. The three below are shares of it.</summary>
        public static float Volume { get => Get("volume", 0.9f); set => Set("volume", value); }
        public static float Music { get => Get("music", 0.6f); set => Set("music", value); }
        public static float Effects { get => Get("effects", 0.9f); set => Set("effects", value); }
        public static float Ambience { get => Get("ambience", 0.7f); set => Set("ambience", value); }
        /// <summary>Shows a stick for free walking. Tapping the ground works either way.</summary>
        public static bool Joystick { get => Get("joystick", Application.isMobilePlatform ? 1f : 0f) > 0f; set => Set("joystick", value ? 1f : 0f); }
        public static float Sensitivity { get => Get("sensitivity", 1f); set => Set("sensitivity", value); }
        public static float TextScale { get => Get("text", 1f); set => Set("text", value); }
        public static bool ReducedMotion { get => Get("reduced_motion", 0f) > 0f; set => Set("reduced_motion", value ? 1f : 0f); }
        public static bool InvertY { get => Get("invert_y", 0f) > 0f; set => Set("invert_y", value ? 1f : 0f); }
        public static bool Captions { get => Get("captions", 1f) > 0f; set => Set("captions", value ? 1f : 0f); }
        /// <summary>0 low, 1 medium, 2 high. Changes render scale, shadows and frame rate.</summary>
        public static int Quality { get => (int)Get("quality", 1f); set => Set("quality", value); }

        static float Get(string key, float fallback) => PlayerPrefs.GetFloat("avaris." + key, fallback);

        static void Set(string key, float value)
        {
            PlayerPrefs.SetFloat("avaris." + key, value);
            PlayerPrefs.Save();
            Apply();
            Changed?.Invoke();
        }

        public static void Apply()
        {
            AudioListener.volume = Volume;
            QualitySettings.SetQualityLevel(Mathf.Clamp(Quality, 0, QualitySettings.names.Length - 1), true);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Quality == 0 ? 30 : 60;
        }
    }
}
