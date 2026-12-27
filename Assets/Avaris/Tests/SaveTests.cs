using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Avaris.Core.Tests
{
    public class SaveTests
    {
        string directory;
        SaveStore store;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "avaris-test-" + Guid.NewGuid().ToString("N"));
            store = new SaveStore(directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [Test]
        public void Everything_round_trips()
        {
            var journey = new Journey(store, 1);
            journey.Give("sun_lens");
            journey.Learn("stela");
            journey.ReadHint("1-1", "hours", 2);
            journey.AddTime("1-1", 12.5);
            journey.Level("1-1").Player = new PlayerSave { X = 1.5f, Yaw = -90 };
            journey.Save();
            Assert.AreEqual(LoadStatus.Ok, store.Read(1, out var data));
            Assert.IsTrue(data.Inventory.Contains("sun_lens") && data.Artifacts.Contains("sun_lens") && data.Stories.Contains("stela"));
            Assert.AreEqual(2, data.Hints["hours"]);
            Assert.AreEqual(12.5, data.Playtime);
            Assert.AreEqual(1.5f, data.Levels["1-1"].Player.X);
            Assert.AreEqual(new[] { "1-1" }, data.Unlocked.ToArray());
        }

        [TestCase("")]
        [TestCase("{ not json")]
        [TestCase("[]")]
        [TestCase("{\"format\":\"avaris-save\",\"version\":1,\"checksum\":\"0\",\"payload\":\"{}\"}")]
        [TestCase("{\"format\":\"avaris-save\",\"version\":[],\"payload\":{}}")]
        [TestCase("{\"format\":\"avaris-save\",\"version\":99999999999,\"checksum\":\"0\",\"payload\":\"{}\"}")]
        public void A_damaged_file_falls_back_to_the_backup(string damage)
        {
            store.Write(0, new SaveData { Playtime = 1 });
            store.Write(0, new SaveData { Playtime = 2 });
            File.WriteAllText(store.PathOf(0), damage);
            Assert.AreEqual(LoadStatus.Damaged, SaveCodec.Decode(damage, out _));
            Assert.AreEqual(LoadStatus.Recovered, store.Read(0, out var data));
            Assert.AreEqual(1, data.Playtime);
            Assert.DoesNotThrow(() => store.Latest());
            // Saving over the damage must not replace the good backup with it.
            store.Write(0, data);
            File.WriteAllText(store.PathOf(0), damage);
            Assert.AreEqual(LoadStatus.Recovered, store.Read(0, out _));
        }

        [Test]
        public void A_save_from_a_newer_version_is_reported_and_left_alone()
        {
            store.Write(0, new SaveData());
            store.Write(0, new SaveData());
            var text = File.ReadAllText(store.PathOf(0)).Replace("\"version\": 1", "\"version\": 99");
            File.WriteAllText(store.PathOf(0), text);
            Assert.AreEqual(LoadStatus.FromNewerVersion, store.Read(0, out _));
            Assert.AreEqual(text, File.ReadAllText(store.PathOf(0)));
        }

        [Test]
        public void Empty_slots_and_the_latest_slot()
        {
            Assert.AreEqual(-1, store.Latest());
            Assert.AreEqual(LoadStatus.Empty, store.Read(2, out _));
            store.Write(2, new SaveData { UpdatedUtc = 50 });
            store.Write(0, new SaveData { UpdatedUtc = 20 });
            Assert.AreEqual(2, store.Latest());
            store.Erase(2);
            Assert.AreEqual(0, store.Latest());
        }

        [Test]
        public void Older_saves_without_newer_fields_get_defaults()
        {
            var text = SaveCodec.Encode(new SaveData());
            var payload = "{\"Level\":\"1-1\",\"Hints\":null,\"SomethingRemoved\":3}";
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var sum = BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
                text = new Newtonsoft.Json.Linq.JObject { ["format"] = "avaris-save", ["version"] = 1, ["checksum"] = sum, ["payload"] = payload }.ToString();
            }
            Assert.AreEqual(LoadStatus.Ok, SaveCodec.Decode(text, out var data));
            Assert.IsNotNull(data.Hints);
            Assert.IsTrue(data.Unlocked.Contains("1-1"));
        }

        [Test]
        public void Finishing_a_level_records_it_and_clears_the_machinery()
        {
            var journey = new Journey(store, 0);
            foreach (var item in Catalog.Items) journey.Give(item.Id);
            foreach (var story in Catalog.Stories) journey.Learn(story.Id);
            Assert.AreEqual(0.5f, journey.Completion("1-1"), 1e-5);
            journey.CompleteLevel("1-1");
            Assert.AreEqual(1f, journey.Completion("1-1"), 1e-5);
            // Discoveries of unfinished levels count half each.
            Assert.AreEqual((1f + (LevelRules.All.Count(l => l.Id.StartsWith("1-")) - 1) * 0.5f) / 6f, journey.ChapterCompletion(0), 1e-5);
            Assert.IsTrue(journey.Data.Unlocked.Contains("1-2"));
            Assert.AreEqual("1-2", journey.Data.Level);
            Assert.IsTrue(journey.CanEnter("1-2"));
            Assert.IsFalse(journey.CanEnter("1-3"), "still behind the second level");
            Assert.IsTrue(journey.Data.Inventory.All(item => Catalog.FindItem(item).Level != "1-1"));
            Assert.IsNotEmpty(journey.Data.Artifacts);
            Assert.IsTrue(journey.Data.Achievements.Contains("thorough") && journey.Data.Achievements.Contains("unaided"));
            Assert.AreEqual(2, journey.CompleteLevel("1-1").Times);
        }

        [Test]
        public void Continue_never_leads_to_a_level_that_does_not_exist()
        {
            var journey = new Journey(store, 0);
            foreach (var level in LevelRules.All) journey.CompleteLevel(level.Id);
            Assert.AreEqual(LevelRules.All.Last().Id, journey.Data.Level);
            Assert.IsFalse(journey.CanEnter(Catalog.NextLevel(journey.Data.Level)));
        }

        [Test]
        public void Four_memories_earn_an_achievement_once()
        {
            var journey = new Journey(store, 0);
            var memories = Catalog.Stories.Where(s => s.IsMemory).Select(s => s.Id).ToList();
            foreach (var memory in memories.Take(3)) journey.Learn(memory);
            Assert.IsFalse(journey.Data.Achievements.Contains("rememberer"));
            journey.Learn(memories[3]);
            Assert.IsTrue(journey.Data.Achievements.Contains("rememberer"));
            journey.Data.Achievements.Remove("rememberer");
            journey.Learn(memories[4]);
            Assert.IsTrue(journey.Data.Achievements.Contains("rememberer"));
        }

        [Test]
        public void A_level_can_be_finished_without_any_collectible()
        {
            var journey = new Journey(store, 0);
            journey.ReadHint("1-1", "dial", 1);
            journey.ReadHint("1-1", "dial", 1);
            Assert.AreEqual(1, journey.CompleteLevel("1-1").Hints, "rereading a hint is not counted twice");
            Assert.IsFalse(journey.Data.Achievements.Contains("unaided"));
        }

        [Test]
        public void Hints_survive_a_restart_and_clear_only_when_the_level_is_finished()
        {
            var journey = new Journey(store, 0);
            journey.ReadHint("1-1", GateOfAwakening.Hours, 1);
            journey.ReadHint("1-1", GateOfAwakening.Hours, 2);
            journey.ReadHint("1-1", GateOfAwakening.Hours, 3);
            journey.ReadHint("1-2", WeighingHall.Bolt, 1);

            journey.RestartLevel("1-1");
            Assert.AreEqual(3, journey.Level("1-1").Hints);
            Assert.AreEqual(3, journey.Data.Hints[GateOfAwakening.Hours]);

            var first = journey.CompleteLevel("1-1");
            Assert.AreEqual(3, first.Hints);
            Assert.IsFalse(journey.Data.Achievements.Contains("unaided"));
            Assert.IsFalse(journey.Data.Hints.ContainsKey(GateOfAwakening.Hours), "first hint is closed again on replay");
            Assert.IsFalse(journey.Data.Levels.ContainsKey("1-1"));
            Assert.AreEqual(1, journey.Data.Hints[WeighingHall.Bolt], "other levels keep their hints");

            var replay = journey.CompleteLevel("1-1");
            Assert.AreEqual(0, replay.Hints);
            Assert.IsTrue(journey.Data.Achievements.Contains("unaided"));
        }

        [Test]
        public void Endings_follow_choice_and_discovery()
        {
            var all = Catalog.Stories;
            var everything = all.Select(s => s.Id).ToList();
            Assert.AreEqual(Ending.Ember, Endings.Evaluate(FinalChoice.Carry, everything, all));
            Assert.AreEqual(Ending.Daybreak, Endings.Evaluate(FinalChoice.Carry, new string[0], all));
            Assert.AreEqual(Ending.LongNight, Endings.Evaluate(FinalChoice.Keep, everything, all));
            Assert.AreEqual(Ending.Daybreak, Endings.Evaluate(FinalChoice.Wake, everything, all));
        }

        [Test]
        public void Catalog_is_consistent()
        {
            Assert.AreEqual(5, Catalog.Chapters.Length);
            Assert.IsTrue(Catalog.Chapters.All(c => c.Levels.Length == 6));
            Assert.AreEqual("2-1", Catalog.NextLevel("1-6"));
            Assert.IsNull(Catalog.NextLevel("5-6"));
            Assert.IsNull(Catalog.NextLevel("9-9"));
            Assert.AreEqual("The Gate of Awakening", Catalog.LevelTitle("1-1"));
            var signs = Catalog.Chapters.Select(c => c.Glyph).Concat(Catalog.Items.Select(i => i.Glyph)).Concat(Catalog.Achievements.Select(a => a.Glyph));
            Assert.AreEqual(Catalog.Playable.OrderBy(i => i), LevelRules.All.Select(l => l.Id).OrderBy(i => i), "every playable level has rules");
            Assert.AreEqual(Catalog.Stories.Length, Catalog.Stories.Select(s => s.Id).Distinct().Count());
            foreach (var sign in signs) Assert.Contains(sign, Glyphs.All.ToList());
        }

        [Test]
        public void Unknown_items_in_a_save_survive_restart_and_completion()
        {
            var journey = new Journey(store, 0);
            journey.Data.Inventory.Add("future_relic");
            journey.Give("sun_lens");
            journey.RestartLevel("1-1");
            Assert.IsTrue(journey.Data.Inventory.Contains("future_relic"));
            Assert.IsFalse(journey.Data.Inventory.Contains("sun_lens"));
            journey.CompleteLevel("1-1");
            Assert.IsTrue(journey.Data.Inventory.Contains("future_relic"));
        }
    }
}
