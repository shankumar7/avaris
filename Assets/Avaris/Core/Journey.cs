using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Avaris.Core
{
    /// <summary>The playthrough in progress: what the player holds, knows and has finished.</summary>
    public sealed class Journey
    {
        public readonly int Slot;
        public readonly SaveData Data;
        readonly SaveStore store;

        public event Action<string> ItemGained, ItemUsed, StoryLearned, AchievementUnlocked;

        public Journey(SaveStore store, int slot, SaveData data = null)
        {
            this.store = store;
            Slot = slot;
            Data = data ?? new SaveData();
        }

        /// <returns>False when the device would not store it, for example because it is full. Play goes on.</returns>
        public bool Save()
        {
            Data.UpdatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            try
            {
                store.Write(Slot, Data);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>
        /// Where "Continue" leads. Someone who had finished the last level when an update brings the next one goes on there.
        /// </summary>
        public string Resume()
        {
            if (Data.Completed.ContainsKey(Data.Level) && !Data.Levels.ContainsKey(Data.Level))
            {
                var next = Catalog.NextLevel(Data.Level);
                if (next != null && Catalog.Playable.Contains(next)) Data.Unlocked.Add(next);
                Data.Level = AfterLevel(Data.Level);
            }
            return Data.Level;
        }

        /// <summary>Where the journey goes on after a finished level: the first open unfinished level, else the next playable one, else stay.</summary>
        string AfterLevel(string id)
        {
            var ordered = Catalog.Chapters.SelectMany((c, chapter) => c.Levels.Select((_, level) => Catalog.LevelId(chapter, level)));
            var unfinished = ordered.FirstOrDefault(level => Catalog.Playable.Contains(level) && Data.Unlocked.Contains(level) && !Data.Completed.ContainsKey(level));
            if (unfinished != null) return unfinished;
            var next = Catalog.NextLevel(id);
            return next != null && Catalog.Playable.Contains(next) ? next : id;
        }

        // --- Level in progress

        public LevelSave Level(string id)
        {
            if (!Data.Levels.TryGetValue(id, out var level)) Data.Levels[id] = level = new LevelSave();
            return level;
        }

        /// <summary>Whether a level can be entered: it exists and the one before it has been finished.</summary>
        public bool CanEnter(string id) => Catalog.Playable.Contains(id) && Data.Unlocked.Contains(id);

        /// <summary>Starts a level over. Items used in it return to their places; discoveries and hints read stay.</summary>
        public void RestartLevel(string id)
        {
            var hints = Data.Levels.TryGetValue(id, out var existing) ? existing.Hints : 0;
            Data.Levels.Remove(id);
            if (hints > 0) Level(id).Hints = hints;
            Data.Inventory.RemoveWhere(item => Catalog.TryFindItem(item)?.Level == id);
        }

        public void AddTime(string id, double seconds)
        {
            Data.Playtime += seconds;
            Level(id).Seconds += seconds;
        }

        public LevelResult CompleteLevel(string id)
        {
            var level = Level(id);
            Data.Completed.TryGetValue(id, out var before);
            var result = new LevelResult
            {
                Seconds = level.Seconds, Hints = level.Hints, Times = (before?.Times ?? 0) + 1,
                BestSeconds = before == null ? level.Seconds : Math.Min(before.Quickest, level.Seconds),
                FewestHints = before == null ? level.Hints : Math.Min(before.LeastHelp, level.Hints),
            };
            Data.Completed[id] = result;
            if (id == "1-1" && result.Hints == 0) Unlock("unaided");
            if (id == "1-1" && Completion(id) >= 1f) Unlock("thorough");
            var finished = "level_" + id.Replace('-', '_');
            if (Catalog.Achievements.Any(a => a.Id == finished)) Unlock(finished);
            var next = Catalog.NextLevel(id);
            if (next != null) Data.Unlocked.Add(next);
            Data.Level = AfterLevel(id);
            RestartLevel(id); // Entering again later starts fresh.
            Data.Levels.Remove(id);
            var rules = LevelRules.All.FirstOrDefault(l => l.Id == id);
            if (rules != null)
                foreach (var puzzle in rules.CreatePuzzles().All)
                    Data.Hints.Remove(puzzle.Id);
            return result;
        }

        // --- Things found

        public bool Has(string item) => Data.Inventory.Contains(item);
        public bool Knows(string story) => Data.Stories.Contains(story);

        public void Give(string item)
        {
            Catalog.FindItem(item);
            Data.Inventory.Add(item);
            Data.Artifacts.Add(item);
            ItemGained?.Invoke(item);
        }

        public bool Use(string item)
        {
            if (!Data.Inventory.Remove(item)) return false;
            ItemUsed?.Invoke(item);
            return true;
        }

        public void Learn(string story)
        {
            Catalog.FindStory(story);
            if (!Data.Stories.Add(story)) return;
            StoryLearned?.Invoke(story);
            if (Catalog.Stories.Count(s => s.IsMemory && Knows(s.Id)) >= 4) Unlock("rememberer");
        }

        public void Unlock(string achievement)
        {
            if (Catalog.Achievements.All(a => a.Id != achievement)) throw new ArgumentException(achievement);
            if (Data.Achievements.Add(achievement)) AchievementUnlocked?.Invoke(achievement);
        }

        /// <summary>Counts each hint stage once, however often it is reread.</summary>
        public void ReadHint(string level, string puzzle, int stage)
        {
            Data.Hints.TryGetValue(puzzle, out var read);
            if (stage <= read) return;
            Data.Hints[puzzle] = stage;
            Level(level).Hints++;
        }

        // --- Statistics

        /// <summary>0..1. Finishing the level is half; its discoveries are the other half.</summary>
        public float Completion(string id)
        {
            var (found, total) = Discoveries(id);
            if (total == 0) return Data.Completed.ContainsKey(id) ? 1f : 0f;
            return (Data.Completed.ContainsKey(id) ? 0.5f : 0f) + 0.5f * found / total;
        }

        /// <summary>Artifacts and writings of a level: how many were found, and how many there are.</summary>
        public (int found, int total) Discoveries(string id)
        {
            var items = Catalog.Items.Where(i => i.Level == id).ToList();
            var stories = Catalog.Stories.Where(s => s.Level == id).ToList();
            return (items.Count(i => Data.Artifacts.Contains(i.Id)) + stories.Count(s => Knows(s.Id)), items.Count + stories.Count);
        }

        /// <summary>What has not been found in a level yet, in the order in which one comes past it.</summary>
        public List<Discovery> Missing(string id) => Avaris.Core.Discoveries.In(id).Where(d => d.Is == Discovery.Kind.Thing ? !Data.Artifacts.Contains(d.Id) : !Knows(d.Id)).ToList();

        public float ChapterCompletion(int chapter) =>
            Catalog.Chapters[chapter].Levels.Select((_, level) => Completion(Catalog.LevelId(chapter, level))).Average();
    }
}
