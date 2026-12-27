using System;
using UnityEngine;

namespace Avaris
{
    /// <summary>
    /// Materials and fonts, made once by the menu Avaris / Set Up Project and stored in Resources so that builds
    /// contain the shaders they use.
    /// </summary>
    public sealed class Palette : ScriptableObject
    {
        public const string ResourceName = "AvarisPalette";

        public Material[] surfaces = Array.Empty<Material>();
        /// <summary>The same surfaces as still water shows them: a little darker, and never in the shadow of the ground above.</summary>
        public Material[] reflected = Array.Empty<Material>();
        public Material beam;
        public Material sky;
        public Material shadow;
        public Material portal;
        public Material particle;
        public Texture2D noise;
        /// <summary>In the order of <see cref="Track"/>.</summary>
        public AudioClip[] music = Array.Empty<AudioClip>();
        public Font display;
        public Font body;

        static Palette loaded;

        public static Palette Current
        {
            get
            {
                if (loaded == null) loaded = Resources.Load<Palette>(ResourceName);
                if (loaded == null) throw new InvalidOperationException("Run the menu Avaris / Set Up Project once before playing.");
                return loaded;
            }
        }

        /// <summary>Each level tints its own sky without changing the shared template.</summary>
        public Material CreateSky() => new Material(sky);

        public static Material Get(Surface surface) => Current.surfaces[(int)surface];
        public static Material GetReflected(Surface surface) => Current.reflected[(int)surface];
    }
}
