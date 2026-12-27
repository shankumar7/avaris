using System;
using System.Collections;
using Avaris.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace Avaris
{
    /// <summary>
    /// Looks up the newest version. This is the only time the game uses the network; it downloads one small text file,
    /// sends nothing of its own, and stays silent when there is no connection.
    /// </summary>
    public static class UpdateCheck
    {
        const string LastKey = "avaris.update_day", SkippedKey = "avaris.update_skipped";
        const ulong LargestFile = 20000;

        static string Platform => Application.platform == RuntimePlatform.IPhonePlayer ? "ios" : Application.platform == RuntimePlatform.OSXPlayer ? "mac" : "android";
        static int Today => (int)(DateTime.UtcNow - new DateTime(2025, 1, 1)).TotalDays;

        public static bool IsDue => Preferences.CheckUpdates && PlayerPrefs.GetInt(LastKey, 0) != Today;

        public static void Skip(UpdateNotice notice)
        {
            PlayerPrefs.SetString(SkippedKey, notice.Version.ToString());
            PlayerPrefs.SetInt(LastKey, Today);
        }

        public static bool IsSkipped(UpdateNotice notice) => PlayerPrefs.GetString(SkippedKey, "") == notice.Version.ToString();

        /// <param name="done">Whether an answer came, and the notice when it speaks of a newer version.</param>
        public static IEnumerator Ask(Action<bool, UpdateNotice> done)
        {
            using (var request = UnityWebRequest.Get(UpdateNotice.Address))
            {
                request.timeout = 8;
                request.redirectLimit = 0;
                yield return request.SendWebRequest();
                var notice = request.result == UnityWebRequest.Result.Success && request.downloadedBytes <= LargestFile
                    ? UpdateNotice.Parse(request.downloadHandler.text, Platform) : null;
                var newer = notice != null && notice.IsNewerThan(Catalog.Version);
                // Enough for today, unless there was no answer or a new version waits: the menu has to show it after every start.
                if (notice != null && (!newer || IsSkipped(notice))) PlayerPrefs.SetInt(LastKey, Today);
                done(notice != null, newer ? notice : null);
            }
        }
    }
}
