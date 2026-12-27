using System;
using UnityEngine;

namespace Avaris
{
    /// <summary>How the ground answers to taps. With <see cref="Off"/> only things lead anywhere, with two taps, and the stick does the rest.</summary>
    public enum WalkTaps { Two, One, Off }

    /// <summary>Player preferences. Kept apart from save slots, so they survive a new game.</summary>
    public static class Preferences
    {
        public static event Action Changed;

        /// <summary>Everything. The three below are shares of it.</summary>
        public static float Volume { get => Get("volume", 0.9f); set => Set("volume", value); }
        public static float Music { get => Get("music", 0.6f); set => Set("music", value); }
        public static float Effects { get => Get("effects", 0.9f); set => Set("effects", value); }
        public static float Ambience { get => Get("ambience", 0.7f); set => Set("ambience", value); }
        /// <summary>Shows a stick for free walking.</summary>
        public static bool Joystick { get => Get("joystick", Application.isMobilePlatform ? 1f : 0f) > 0f; set => Set("joystick", value ? 1f : 0f); }
        /// <summary>For the other thumb. What the player carries is then shown on the left.</summary>
        public static bool StickOnRight { get => Get("stick_right", 0f) > 0f; set => Set("stick_right", value ? 1f : 0f); }
        /// <summary>What it takes to be walked somewhere. Two taps at first, because single ones happen by accident.</summary>
        public static WalkTaps Walking { get => (WalkTaps)Mathf.Clamp((int)Get("walking", 0f), 0, 2); set => Set("walking", (int)value); }
        /// <summary>A factor on every pace, with the stick or without.</summary>
        public static float WalkSpeed { get => Get("walk_speed", 1f); set => Set("walk_speed", value); }
        public static float Sensitivity { get => Get("sensitivity", 1f); set => Set("sensitivity", value); }
        /// <summary>While walking, the view comes back to the way by itself after somebody looked up or down.</summary>
        public static bool LevelView { get => Get("level_view", 1f) > 0f; set => Set("level_view", value ? 1f : 0f); }
        public static float TextScale { get => Get("text", 1f); set => Set("text", value); }
        public static bool ReducedMotion { get => Get("reduced_motion", 0f) > 0f; set => Set("reduced_motion", value ? 1f : 0f); }
        public static bool InvertY { get => Get("invert_y", 0f) > 0f; set => Set("invert_y", value ? 1f : 0f); }
        public static bool Captions { get => Get("captions", 1f) > 0f; set => Set("captions", value ? 1f : 0f); }
        /// <summary>0 low, 1 medium, 2 high. Changes render scale, shadows and frame rate.</summary>
        public static int Quality { get => (int)Get("quality", 1f); set => Set("quality", value); }

        /// <summary>Puts a small mark on everything that answers to a touch from here.</summary>
        public static bool Markers { get => Get("markers", 0f) > 0f; set => Set("markers", value ? 1f : 0f); }
        /// <summary>Says after every solved puzzle which one comes next, with the beginning of its clue.</summary>
        public static bool NextClue { get => Get("next_clue", 1f) > 0f; set => Set("next_clue", value ? 1f : 0f); }
        /// <summary>Keeps the screen lit in a level, where thinking looks like doing nothing.</summary>
        public static bool KeepAwake { get => Get("keep_awake", 1f) > 0f; set => Set("keep_awake", value ? 1f : 0f); }
        /// <summary>Asks for the newest version once a day, when there is a connection.</summary>
        public static bool CheckUpdates { get => Get("check_updates", 1f) > 0f; set => Set("check_updates", value ? 1f : 0f); }

        /// <summary>Writes to the device. Not done on every change: a moving slider changes sixty times a second.</summary>
        public static void Store() => PlayerPrefs.Save();

        static float Get(string key, float fallback) => PlayerPrefs.GetFloat("avaris." + key, fallback);

        static void Set(string key, float value)
        {
            PlayerPrefs.SetFloat("avaris." + key, value);
            Apply();
            Changed?.Invoke();
        }

        public static void Apply()
        {
            AudioListener.volume = Volume;
            // Switching reloads render targets and textures, so only when it really changes.
            var level = Mathf.Clamp(Quality, 0, QualitySettings.names.Length - 1);
            if (QualitySettings.GetQualityLevel() != level) QualitySettings.SetQualityLevel(level, true);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Quality == 0 ? 30 : 60;
        }
    }
}
