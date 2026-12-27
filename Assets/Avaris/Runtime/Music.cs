using UnityEngine;

namespace Avaris
{
    /// <summary>The pieces in Palette.music, in this order. Made by Tools/generate_music.py.</summary>
    public enum Track { Gate, Hall, Street, Granary, Colossus, Meridian, Root, Bridge, Water, Mill, Choir, Sluice }

    /// <summary>Plays one looping piece and fades between pieces, also while the game is paused.</summary>
    public sealed class Music : MonoBehaviour
    {
        const float FadeSeconds = 3f;

        readonly AudioSource[] sources = new AudioSource[2];
        readonly float[] fade = new float[2];
        int current;

        void Awake()
        {
            for (var i = 0; i < 2; i++)
            {
                sources[i] = gameObject.AddComponent<AudioSource>();
                sources[i].loop = true;
                sources[i].playOnAwake = false;
                sources[i].volume = 0f;
                sources[i].priority = 0;
            }
        }

        public void Play(Track track)
        {
            var clips = Palette.Current.music;
            if ((int)track >= clips.Length || clips[(int)track] == null) return;
            var clip = clips[(int)track];
            if (sources[current].clip == clip) return;
            current = 1 - current;
            if (sources[current].clip == clip) return; // Still fading out: let it come back where it is.
            sources[current].clip = clip;
            fade[current] = 0f;
            sources[current].Play();
        }

        void Update()
        {
            for (var i = 0; i < 2; i++)
            {
                fade[i] = Mathf.MoveTowards(fade[i], i == current ? 1f : 0f, Time.unscaledDeltaTime / FadeSeconds);
                sources[i].volume = fade[i] * Preferences.Music;
                if (fade[i] > 0f || i == current || sources[i].clip == null) continue;
                sources[i].Stop();
                sources[i].clip = null;
            }
        }
    }
}
