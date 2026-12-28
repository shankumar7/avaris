using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Avaris.Core.Tests
{
    /// <summary>Updates, pictures and going on after an update.</summary>
    public class ReleaseTests
    {
        const string Page = "https://github.com/shankumar7/avaris-updates/releases/latest";
        string directory;

        [SetUp]
        public void SetUp() => directory = Path.Combine(Path.GetTempPath(), "avaris-test-" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [TestCase("0.2.1", "0.2.0", true)]
        [TestCase("0.10.0", "0.9.9", true)]
        [TestCase("0.2", "0.2.0", false)]
        [TestCase("0.2.0", "0.2", false)]
        [TestCase("0.1.9", "0.2.0", false)]
        public void Versions_compare_as_numbers(string offered, string mine, bool newer) =>
            Assert.AreEqual(newer, UpdateNotice.Parse($"{{\"version\":\"{offered}\"}}", "android").IsNewerThan(mine));

        [Test]
        public void An_update_file_gives_notes_and_the_address_for_this_device()
        {
            var text = $"{{\"version\":\"1.0.0\",\"notes\":\"<b>Water</b> \",\"android\":\"{Page}\"}}";
            var notice = UpdateNotice.Parse(text, "android");
            Assert.AreEqual(Page, notice.Download);
            Assert.AreEqual("bWater/b", notice.Notes, "nothing in the file can format the panel");
            Assert.IsNull(UpdateNotice.Parse(text, "ios").Download);
            Assert.Less(UpdateNotice.Parse($"{{\"version\":\"1.0\",\"notes\":\"{new string('a', 9000)}\"}}", "ios").Notes.Length, 800);
            var badAddress = UpdateNotice.Parse("{\"version\":\"1.0.0\",\"notes\":\"Fixes\",\"android\":{\"bad\":true}}", "android");
            Assert.IsNotNull(badAddress);
            Assert.AreEqual("Fixes", badAddress.Notes);
            Assert.IsNull(badAddress.Download);
        }

        [TestCase("")]
        [TestCase("<html>")]
        [TestCase("[]")]
        [TestCase("{}")]
        [TestCase("{\"version\":\"soon\"}")]
        [TestCase("{\"version\":{\"a\":1}}")]
        [TestCase("{\"version\":\"1.0\",\"notes\":[1]}")]
        public void Anything_else_is_no_update(string text) => Assert.IsNull(UpdateNotice.Parse(text, "android"));

        [TestCase(Page, true)]
        [TestCase("https://github.com/shankumar7/avaris", true)]
        [TestCase("https://github.com/shankumar7/avaris/releases/latest", true)]
        [TestCase("https://github.com/shankumar7/avaris-updates", true)]
        [TestCase("https://github.com/shankumar7/avaris-other/releases/latest", false)]
        [TestCase("https://github.com/shankumar7/avaris/%2f/evil", false)]
        [TestCase("https://github.com/shankumar7/avaris/releases%20latest", false)]
        [TestCase("https://apps.apple.com/app/avaris/id123456789", true)]
        [TestCase("https://apps.apple.com/us/app/avaris/id123456789", true)]
        [TestCase("https://apps.apple.com/us/app/avaris/id123456789/extra", false)]
        [TestCase("https://apps.apple.com/us/app/avaris/idabc", false)]
        [TestCase("https://apps.apple.com/usa/app/avaris/id123456789", false)]
        [TestCase("https://apps.apple.com/us/app/other/id1/app/avaris/id2", false)]
        [TestCase("https://play.google.com/store/apps/details?id=com.shankumar7.avaris", true)]
        [TestCase("https://play.google.com/store/apps/details?id=com.someone.else", false)]
        [TestCase("http://github.com/shankumar7/avaris", false)]
        [TestCase("https://github.com/someone/avaris", false)]
        [TestCase("https://github.com/shankumar7/avaris/../../someone/avaris", false)]
        [TestCase("https://github.com.example.com/shankumar7/avaris", false)]
        [TestCase("https://github.com@example.com/shankumar7/avaris", false)]
        [TestCase("file:///sdcard/avaris.apk", false)]
        [TestCase(null, false)]
        public void Only_the_games_own_pages_are_opened(string address, bool trusted) => Assert.AreEqual(trusted, UpdateNotice.IsTrusted(address));

        [Test]
        public void Update_download_is_the_checked_absolute_uri()
        {
            var notice = UpdateNotice.Parse("{\"version\":\"1.0.0\",\"ios\":\"  https://apps.apple.com/US/app/avaris/id123456  \"}", "ios");
            Assert.AreEqual("https://apps.apple.com/US/app/avaris/id123456", notice.Download);
            var trimmed = UpdateNotice.Parse("{\"version\":\"1.0.0\",\"android\":\" https://github.com/shankumar7/avaris \"}", "android");
            Assert.AreEqual("https://github.com/shankumar7/avaris", trimmed.Download);
        }

        static string InProject(params string[] path)
        {
            var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (folder != null && !Directory.Exists(Path.Combine(folder.FullName, "ProjectSettings"))) folder = folder.Parent;
            if (folder == null) Assert.Ignore("Not running inside the project.");
            return File.ReadAllText(Path.Combine(path.Prepend(folder.FullName).ToArray()));
        }

        [Test]
        public void The_version_in_the_project_settings_matches() =>
            StringAssert.Contains($"bundleVersion: {Catalog.Version}", InProject("ProjectSettings", "ProjectSettings.asset"));

        [TestCase("android")]
        [TestCase("ios")]
        public void The_published_update_file_can_be_read_and_never_runs_ahead(string platform)
        {
            var text = InProject("latest.json");
            var notice = UpdateNotice.Parse(text, platform);
            Assert.IsNotNull(notice, "every installed game reads this file");
            Assert.IsFalse(notice.IsNewerThan(Catalog.Version), "it announces only what this project can already build");
            Assert.AreEqual(text.Contains($"\"{platform}\""), notice.Download != null, "an address in it must be one the game opens");
            StringAssert.EndsWith("/avaris/main/latest.json", UpdateNotice.Address);
        }

        [Test]
        public void Everything_that_can_be_found_has_clues_and_a_way_there()
        {
            // The gate of a level opens only when nothing is missing, so a forgotten entry would close it for good.
            CollectionAssert.AreEquivalent(Catalog.Stories.Select(s => s.Id).Concat(Catalog.Items.Select(i => i.Id)), Discoveries.All.Select(d => d.Id));
            foreach (var rules in LevelRules.All)
            {
                var graph = rules.CreateWaypoints();
                foreach (var point in graph.All) point.Open = true;
                foreach (var found in Discoveries.In(rules.Id))
                {
                    Assert.IsNotNull(graph.All.FirstOrDefault(p => p.Id == found.Waypoint), found.Id);
                    foreach (var opened in new[] { false, true })
                    {
                        var clues = found.Clues(opened);
                        Assert.AreEqual(3, clues.Length, found.Id);
                        Assert.IsTrue(clues.All(c => c.Length > 8 && c.EndsWith(".")), found.Id);
                    }
                }
            }
        }

        [Test]
        public void From_the_last_island_there_is_always_a_way_back()
        {
            // Things may be missing on the shore when the ring of light is reached. Every state that play can lead to is tried.
            int[] State(int[] turns, int island) => turns.Append(TurningBridge.Reachable(turns, island).Min()).ToArray();
            IEnumerable<int[]> Next(int[] s)
            {
                var turns = s.Take(4).ToArray();
                return TurningBridge.Reachable(turns, s[4]).Where(i => TurningBridge.Levers[i].Length > 0).Select(i => State(TurningBridge.Pull(turns, i), i));
            }
            var seen = new Dictionary<string, int[]>();
            var open = new Queue<int[]>(new[] { State(TurningBridge.BridgesStart, TurningBridge.FirstIsland) });
            while (open.Count > 0)
            {
                var state = open.Dequeue();
                if (seen.ContainsKey(string.Join(",", state))) continue;
                seen[string.Join(",", state)] = state;
                foreach (var next in Next(state)) open.Enqueue(next);
            }
            var arrived = seen.Values.Where(s => TurningBridge.Reachable(s.Take(4).ToArray(), s[4]).Contains(TurningBridge.LastIsland)).ToList();
            Assert.IsNotEmpty(arrived);
            foreach (var state in arrived)
                Assert.IsNotNull(StateSearch.Shortest(state, s => TurningBridge.Reachable(s.Take(4).ToArray(), s[4]).Contains(TurningBridge.FirstIsland), s => Next(s).Select(n => (0, n))), string.Join(",", state));
            Assert.IsTrue(TurningBridge.CreatePuzzles()[TurningBridge.Bridges].Definition.StaysOpen);
        }

        [Test]
        public void What_is_missing_and_what_is_found_add_up()
        {
            foreach (var level in Catalog.Playable)
            {
                var journey = new Journey(new SaveStore(directory), 0);
                while (journey.Missing(level).Count > 0)
                {
                    var (found, total) = journey.Discoveries(level);
                    Assert.AreEqual(total - found, journey.Missing(level).Count);
                    var next = journey.Missing(level)[0];
                    if (next.Is == Discovery.Kind.Thing) journey.Give(next.Id);
                    else journey.Learn(next.Id);
                }
                Assert.AreEqual(journey.Discoveries(level).total, journey.Discoveries(level).found);
            }
        }

        [Test]
        public void Pictures_are_kept_per_slot_and_level_up_to_a_limit()
        {
            var store = new PictureStore(directory);
            Assert.IsEmpty(store.List(0, "1-1"));
            for (var i = 0; i < PictureStore.PerLevel; i++) Assert.IsTrue(store.Add(0, "1-1", new[] { (byte)i }));
            Assert.IsFalse(store.Add(0, "1-1", new byte[1]));
            Assert.IsTrue(store.Add(0, "1-2", new byte[1]) && store.Add(1, "1-1", new byte[1]));
            store.Remove(store.List(0, "1-1")[2]);
            Assert.IsTrue(store.Add(0, "1-1", new byte[] { 99 }));
            Assert.AreEqual(99, store.Read(store.List(0, "1-1").Last())[0], "the newest is last, also after removing one");
            store.Erase(0);
            Assert.IsEmpty(store.List(0, "1-1").Concat(store.List(0, "1-2")));
            Assert.AreEqual(1, store.List(1, "1-1").Count);
            Assert.IsNull(store.Read(Path.Combine(directory, "gone.jpg")));
        }

        [Test]
        public void Foreign_picture_files_are_ignored_and_kept()
        {
            Directory.CreateDirectory(directory);
            var foreign = Path.Combine(directory, "0_1-1_abc.jpg");
            File.WriteAllBytes(foreign, new byte[] { 7 });
            var store = new PictureStore(directory);
            Assert.IsEmpty(store.List(0, "1-1"));
            for (var i = 0; i < PictureStore.PerLevel; i++) Assert.IsTrue(store.Add(0, "1-1", new[] { (byte)i }));
            Assert.AreEqual(PictureStore.PerLevel, store.List(0, "1-1").Count);
            Assert.IsTrue(File.Exists(foreign));
            CollectionAssert.AreEqual(new byte[] { 7 }, File.ReadAllBytes(foreign));
        }

        [Test]
        public void A_slot_can_be_erased_before_anything_was_ever_saved() => Assert.DoesNotThrow(() => new SaveStore(directory).Erase(0));

        [Test]
        public void A_device_that_cannot_store_does_not_stop_the_game()
        {
            File.WriteAllText(directory, "a file where the folder should be");
            try
            {
                Assert.IsFalse(new Journey(new SaveStore(directory), 0).Save());
                Assert.IsFalse(new PictureStore(directory).Add(0, "1-1", new byte[1]));
            }
            finally
            {
                File.Delete(directory);
            }
        }

        [Test]
        public void Continue_goes_on_to_a_level_that_an_update_added()
        {
            var journey = new Journey(new SaveStore(directory), 0);
            Assert.AreEqual("1-1", journey.Resume());
            // As saved by a version in which 1-2 did not exist yet.
            journey.CompleteLevel("1-1");
            journey.Data.Level = "1-1";
            Assert.AreEqual("1-2", journey.Resume());
            // Someone in the middle of playing a finished level again stays there.
            journey.Data.Level = "1-1";
            journey.Level("1-1");
            Assert.AreEqual("1-1", journey.Resume());
        }

        [Test]
        public void Finishing_an_earlier_level_again_leads_to_the_first_unfinished_one()
        {
            var journey = new Journey(new SaveStore(directory), 0);
            foreach (var id in new[] { "1-1", "1-2", "1-3", "1-4", "1-5", "1-6", "2-1" }) journey.CompleteLevel(id);
            journey.CompleteLevel("1-1");
            Assert.AreEqual("2-2", journey.Data.Level);
            foreach (var id in new[] { "2-2", "2-3", "2-4", "2-5", "2-6" }) journey.CompleteLevel(id);
            journey.CompleteLevel("1-1");
            Assert.AreEqual("1-2", journey.Data.Level);
        }

        [Test]
        public void The_best_time_and_help_are_kept_when_a_level_is_played_again()
        {
            var journey = new Journey(new SaveStore(directory), 0);
            void Play(double seconds, int hints)
            {
                journey.AddTime("1-1", seconds);
                for (var i = 0; i < hints; i++) journey.Level("1-1").Hints++;
                journey.CompleteLevel("1-1");
            }
            Play(100, 0);
            Play(300, 2);
            var result = journey.Data.Completed["1-1"];
            Assert.AreEqual((300d, 100d, 2, 0, 2), (result.Seconds, result.Quickest, result.Hints, result.LeastHelp, result.Times));
            Assert.AreEqual((70d, 1), (new LevelResult { Seconds = 70, Hints = 1 }.Quickest, new LevelResult { Hints = 1 }.LeastHelp), "saves from before");
        }
    }
}
