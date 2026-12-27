using System;
using System.Text.RegularExpressions;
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
        static readonly Regex ApplePath = new Regex("^(/[a-zA-Z]{2})?/app/avaris/id[0-9]+$", RegexOptions.CultureInvariant);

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
                var download = file[platform]?.Type == JTokenType.String ? (string)file[platform] : null;
                return new UpdateNotice { Version = version, Notes = notes, Download = TryTrusted(download, out var trusted) ? trusted : null };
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
        public static bool IsTrusted(string address) => TryTrusted(address, out _);

        static bool TryTrusted(string address, out string trusted)
        {
            trusted = null;
            if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort || uri.UserInfo.Length > 0) return false;
            var path = uri.AbsolutePath;
            if (path.Contains("%")) return false;
            bool ok;
            switch (uri.Host)
            {
                case "github.com":
                    ok = path == "/shankumar7/avaris" || path.StartsWith("/shankumar7/avaris/", StringComparison.Ordinal)
                        || path == "/shankumar7/avaris-updates" || path.StartsWith("/shankumar7/avaris-updates/", StringComparison.Ordinal);
                    break;
                case "play.google.com":
                    ok = path == "/store/apps/details" && uri.Query == "?id=com.shankumar7.avaris";
                    break;
                case "apps.apple.com":
                    ok = ApplePath.IsMatch(path);
                    break;
                default:
                    ok = false;
                    break;
            }
            if (!ok) return false;
            trusted = uri.AbsoluteUri;
            return true;
        }
    }
}
