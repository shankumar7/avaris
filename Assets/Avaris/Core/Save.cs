using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Avaris.Core
{
    public sealed class PuzzleSave
    {
        public bool Solved;
        public Dictionary<string, int[]> State = new Dictionary<string, int[]>();
    }

    public sealed class PlayerSave { public float X, Y, Z, Yaw, Pitch; }

    /// <summary>A level in progress.</summary>
    public sealed class LevelSave
    {
        public Dictionary<string, PuzzleSave> Puzzles = new Dictionary<string, PuzzleSave>();
        public HashSet<string> Flags = new HashSet<string>();
        public PlayerSave Player;
        public double Seconds;
        public int Hints;
    }

    /// <summary>The last time a level was finished, and the best of all times. Older saves have no best yet.</summary>
    public sealed class LevelResult
    {
        public double Seconds;
        public int Hints;
        public int Times;
        public double BestSeconds;
        public int FewestHints = -1;

        public double Quickest => BestSeconds > 0 ? BestSeconds : Seconds;
        public int LeastHelp => FewestHints >= 0 ? FewestHints : Hints;
    }

    /// <summary>One save slot. Fields added later simply keep their default in older saves.</summary>
    public sealed class SaveData
    {
        public string Level = "1-1";
        public HashSet<string> Unlocked = new HashSet<string> { "1-1" };
        public Dictionary<string, LevelResult> Completed = new Dictionary<string, LevelResult>();
        public Dictionary<string, LevelSave> Levels = new Dictionary<string, LevelSave>();
        public HashSet<string> Inventory = new HashSet<string>();
        public HashSet<string> Artifacts = new HashSet<string>();
        public HashSet<string> Stories = new HashSet<string>();
        public HashSet<string> Achievements = new HashSet<string>();
        public HashSet<string> Lessons = new HashSet<string>();
        public Dictionary<string, int> Hints = new Dictionary<string, int>();
        public double Playtime;
        public long UpdatedUtc;
    }

    public enum LoadStatus { Ok, Recovered, Empty, Damaged, FromNewerVersion }

    /// <summary>Save text format: a versioned envelope whose checksum covers the exact payload bytes.</summary>
    public static class SaveCodec
    {
        public const string Format = "avaris-save";
        public const int Version = 1;

        static readonly JsonSerializerSettings Json = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore, // A null in the file keeps the default value.
            ObjectCreationHandling = ObjectCreationHandling.Replace,
        };

        public static string Encode(SaveData data)
        {
            var payload = JsonConvert.SerializeObject(data, Json);
            return new JObject
            {
                ["format"] = Format, ["version"] = Version, ["checksum"] = Checksum(payload), ["payload"] = payload,
            }.ToString(Formatting.Indented);
        }

        public static LoadStatus Decode(string text, out SaveData data)
        {
            data = null;
            try
            {
                var envelope = JObject.Parse(text);
                var payload = (string)envelope["payload"];
                if ((string)envelope["format"] != Format || payload == null) return LoadStatus.Damaged;
                if ((int)envelope["version"] > Version) return LoadStatus.FromNewerVersion;
                if ((string)envelope["checksum"] != Checksum(payload)) return LoadStatus.Damaged;
                // When Version grows, upgrade the JObject one version at a time here, before binding.
                data = JsonConvert.DeserializeObject<SaveData>(payload, Json);
                return data == null ? LoadStatus.Damaged : LoadStatus.Ok;
            }
            catch (Exception e) when (e is JsonException || e is ArgumentException || e is FormatException || e is InvalidCastException || e is OverflowException)
            {
                return LoadStatus.Damaged;
            }
        }

        static string Checksum(string text)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant();
        }
    }

    /// <summary>
    /// Save slots on disk. Each write goes to a temporary file first and the previous good save is kept, so
    /// neither a crash nor a damaged file loses the game.
    /// </summary>
    public sealed class SaveStore
    {
        public const int Slots = 3;
        readonly string directory;

        public SaveStore(string directory) => this.directory = directory;

        public string PathOf(int slot) => Path.Combine(directory, $"slot_{slot}.json");
        string BackupOf(int slot) => PathOf(slot) + ".bak";

        public void Write(int slot, SaveData data)
        {
            Directory.CreateDirectory(directory);
            var target = PathOf(slot);
            var temporary = target + ".tmp";
            File.WriteAllText(temporary, SaveCodec.Encode(data));
            // Only a file that still decodes may replace the backup.
            if (ReadFile(target, out _) == LoadStatus.Ok) File.Copy(target, BackupOf(slot), true);
            try
            {
                if (File.Exists(target)) File.Replace(temporary, target, null);
                else File.Move(temporary, target);
            }
            catch (Exception e) when (e is IOException || e is PlatformNotSupportedException || e is UnauthorizedAccessException)
            {
                // Some file systems cannot swap files. Copying is not atomic, but the backup is already in place.
                File.Copy(temporary, target, true);
                File.Delete(temporary);
            }
        }

        /// <summary>Falls back to the backup when the main file is unusable, and reports Recovered.</summary>
        public LoadStatus Read(int slot, out SaveData data)
        {
            var status = ReadFile(PathOf(slot), out data);
            // A save from a newer version is intact. Falling back would silently discard progress.
            if (status == LoadStatus.Ok || status == LoadStatus.FromNewerVersion) return status;
            return ReadFile(BackupOf(slot), out data) == LoadStatus.Ok ? LoadStatus.Recovered : status;
        }

        public void Erase(int slot)
        {
            // On the first start there is not even a folder, and deleting from a missing folder is an error.
            foreach (var path in new[] { PathOf(slot), BackupOf(slot) })
                if (File.Exists(path)) File.Delete(path);
        }

        /// <summary>The slot written most recently, or -1.</summary>
        public int Latest()
        {
            var best = -1;
            var time = long.MinValue;
            for (var slot = 0; slot < Slots; slot++)
            {
                if (Read(slot, out var data) > LoadStatus.Recovered || data.UpdatedUtc <= time) continue;
                best = slot;
                time = data.UpdatedUtc;
            }
            return best;
        }

        static LoadStatus ReadFile(string path, out SaveData data)
        {
            data = null;
            try
            {
                return File.Exists(path) ? SaveCodec.Decode(File.ReadAllText(path), out data) : LoadStatus.Empty;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return LoadStatus.Damaged;
            }
        }
    }
}
