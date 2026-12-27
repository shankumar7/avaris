using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Avaris.Core
{
    /// <summary>
    /// Pictures the player takes of clues, as files beside the saves. Each belongs to a save slot and a level.
    /// Losing one is no disaster, so a device that refuses to store it only means that there is no picture.
    /// </summary>
    public sealed class PictureStore
    {
        public const int PerLevel = 8;
        readonly string directory;

        public PictureStore(string directory) => this.directory = directory;

        /// <summary>Oldest first.</summary>
        public List<string> List(int slot, string level) => Files($"{slot}_{level}_*.jpg").OrderBy(f => f, StringComparer.Ordinal).ToList();

        /// <returns>False when the level already has as many as it may, or the device refuses.</returns>
        public bool Add(int slot, string level, byte[] picture)
        {
            var known = List(slot, level);
            if (known.Count >= PerLevel) return false;
            var number = known.Count == 0 ? 0 : int.Parse(Path.GetFileNameWithoutExtension(known[known.Count - 1]).Split('_')[2]) + 1;
            return Try(() =>
            {
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, $"{slot}_{level}_{number:D6}.jpg"), picture);
            });
        }

        public byte[] Read(string path)
        {
            byte[] bytes = null;
            Try(() => bytes = File.ReadAllBytes(path));
            return bytes;
        }

        public void Remove(string path) => Try(() => File.Delete(path));

        public void Erase(int slot)
        {
            foreach (var file in Files($"{slot}_*.jpg")) Remove(file);
        }

        string[] Files(string pattern)
        {
            var files = Array.Empty<string>();
            if (Directory.Exists(directory)) Try(() => files = Directory.GetFiles(directory, pattern));
            return files;
        }

        static bool Try(Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
