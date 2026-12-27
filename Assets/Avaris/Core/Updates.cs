using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Avaris.Core
{
    /// <summary>What the public update file says about the newest version of the game.</summary>
    public sealed class UpdateNotice
    {
        /// <summary>A small public file. The game only reads it: nothing about the player or the device is sent.</summary>
        public const string Address = "https://raw.githubusercontent.com/shankumar7/avaris-updates/main/latest.json";

        const int LongestNotes = 700;

        public Version Version;
        public string Notes = "";
        /// <summary>Where to get it, or null when the file names no trusted place for this kind of device.</summary>
        public string Download;

        /// <param name="platform">"android" or "ios": which address to take from the file.</param>
        /// <returns>Null when the text is not a valid update file.</returns>
        public static UpdateNotice Parse(string text, string platform)
        {
            try
            {
                var file = JObject.Parse(text);
                if (!TryVersion((string)file["version"], out var version)) return null;
                var notes = ((string)file["notes"] ?? "").Replace("<", "").Replace(">", "").Trim();
                if (notes.Length > LongestNotes) notes = notes.Substring(0, LongestNotes) + "…";
                var download = (string)file[platform];
                return new UpdateNotice { Version = version, Notes = notes, Download = IsTrusted(download) ? download : null };
            }
            catch (Exception e) when (e is JsonException || e is ArgumentException || e is FormatException || e is InvalidCastException)
            {
                return null;
            }
        }

        public bool IsNewerThan(string current) => TryVersion(current, out var mine) && Version > mine;

        /// <summary>Three numbers. "0.2" counts as 0.2.0, so that both compare as equal.</summary>
        static bool TryVersion(string text, out Version version)
        {
            version = null;
            if (text == null || !Version.TryParse(text.Trim(), out var read)) return false;
            version = new Version(read.Major, read.Minor, Math.Max(read.Build, 0));
            return true;
        }

        /// <summary>
        /// Only the game's own pages and the two app stores. If someone changed the file, it still could not send
        /// players anywhere else.
        /// </summary>
        public static bool IsTrusted(string address)
        {
            if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort || uri.UserInfo.Length > 0) return false;
            switch (uri.Host)
            {
                case "github.com": return uri.AbsolutePath.StartsWith("/shankumar7/avaris", StringComparison.Ordinal);
                case "play.google.com": return uri.AbsolutePath == "/store/apps/details" && uri.Query == "?id=com.shankumar7.avaris";
                case "apps.apple.com": return uri.AbsolutePath.Contains("/app/avaris/");
                default: return false;
            }
        }
    }
}
