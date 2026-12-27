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
        public List<string> List(int slot, string level) => Files($"{slot}_{level}_*.jpg")
            .Where(f => TryNumber(f, slot, level, out _))
            .OrderBy(f => f, StringComparer.Ordinal).ToList();

        /// <returns>False when the level already has as many as it may, or the device refuses.</returns>
        public bool Add(int slot, string level, byte[] picture)
        {
            var known = List(slot, level);
            if (known.Count >= PerLevel) return false;
            var number = known.Count == 0 ? 0 : known.Max(f => TryNumber(f, slot, level, out var n) ? n : -1) + 1;
            return Try(() =>
            {
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, $"{slot}_{level}_{number:D6}.jpg"), picture);
            });
        }

        static bool TryNumber(string path, int slot, string level, out int number)
        {
            number = 0;
            var prefix = $"{slot}_{level}_";
            var name = Path.GetFileNameWithoutExtension(path);
            if (!name.StartsWith(prefix, StringComparison.Ordinal)) return false;
            var digits = name.Substring(prefix.Length);
            return digits.Length > 0 && digits.All(char.IsDigit) && int.TryParse(digits, out number) && number >= 0;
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
