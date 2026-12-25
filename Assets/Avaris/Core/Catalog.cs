using System.Collections.Generic;
using System.Linq;

namespace Avaris.Core
{
    public sealed class Chapter { public string Title, Glyph; public string[] Levels; }
    public sealed class Item { public string Id, Title, Glyph, Level, Text; }
    public sealed class Story { public string Id, Title, Level, Text; public bool IsMemory; }
    public sealed class Achievement { public string Id, Title, Glyph, Text; }

    /// <summary>Static game data. Adding content here is enough for it to appear in menus and statistics.</summary>
    public static class Catalog
    {
        public const string Title = "AVARIS";
        public const string Subtitle = "The Forgotten Civilization";

        public static readonly Chapter[] Chapters =
        {
            new Chapter { Title = "The Lost Sands", Glyph = "dawn", Levels = new[] { "The Gate of Awakening", "The Weighing Hall",
                "Street of Shadows", "The Granary of Hours", "The Buried Colossus", "Meridian" } },
            new Chapter { Title = "The Silent Forest", Glyph = "seed", Levels = new[] { "Root and Lintel", "The Turning Bridge",
                "Still Water", "The Quiet Mill", "Canopy Choir", "The Last Sluice" } },
            new Chapter { Title = "The Frozen Kingdom", Glyph = "star", Levels = new[] { "Whiteout Stair", "The Prism Vault",
                "Cold Engine", "Observatory of the Downward Count", "Parallax", "Glass Heart" } },
            new Chapter { Title = "Beyond the Clouds", Glyph = "twin", Levels = new[] { "First Island", "Which Way Is Down",
                "The Folded Temple", "Carrier", "Two Rooms", "Zenith" } },
            new Chapter { Title = "The Forgotten Core", Glyph = "spiral", Levels = new[] { "Descent", "The Schedule", "Quorum",
                "The Waker's Room", "Five Engines", "Sunrise" } },
        };

        /// <summary>Levels that exist. Everything else is shown as not yet uncovered.</summary>
        public static readonly HashSet<string> Playable = new HashSet<string> { "1-1" };

        public static readonly Item[] Items =
        {
            new Item { Id = "sun_lens", Title = "Sun Lens", Glyph = "eye", Level = "1-1",
                Text = "Warm on one side only. It bends light toward whoever holds it." },
            new Item { Id = "unlit_lamp", Title = "The Unlit Lamp", Glyph = "lamp", Level = "1-1",
                Text = "A clay lamp, never burned. It was made for someone who had not arrived yet." },
        };

        public static readonly Story[] Stories =
        {
            new Story { Id = "stela", Title = "The Four Hours", Level = "1-1",
                Text = "Four hours hold up the day.\nTurn each to face the traveller, and the door will know you are not the wind." },
            new Story { Id = "colossus", Title = "The Measurer", Level = "1-1",
                Text = "She counted the sunlight every morning of her life.\nEach morning there was a little less to count." },
            new Story { Id = "shrine", Title = "The Weighing Room", Level = "1-1",
                Text = "We did not kneel to the sun.\nWe weighed it." },
            new Story { Id = "sanctum", Title = "Above the Threshold", Level = "1-1",
                Text = "We did not die. We did not leave.\nWhat does the sun do, when it goes?" },
            new Story { Id = "shadowless", Title = "First Memory: Shadowless", Level = "1-1", IsMemory = true,
                Text = "The square is full, and nobody is speaking. At noon they step forward one at a time.\n"
                    + "Their shadows stay where they were.\nYou remember this from the inside. You were standing in the line." },
        };

        public static readonly Achievement[] Achievements =
        {
            new Achievement { Id = "first_turn", Title = "Stone Remembers", Glyph = "dawn", Text = "Solve the first mechanism." },
            new Achievement { Id = "borrowed_sun", Title = "Borrowed Sun", Glyph = "zenith", Text = "Bring light to the crystal." },
            new Achievement { Id = "gate_open", Title = "Awakening", Glyph = "gate", Text = "Open the first gate." },
            new Achievement { Id = "listener", Title = "Listener", Glyph = "twin", Text = "Answer the singing stones." },
            new Achievement { Id = "unaided", Title = "Unaided", Glyph = "eye", Text = "Pass the first gate without a hint." },
            new Achievement { Id = "thorough", Title = "Nothing Overlooked", Glyph = "star", Text = "Find everything at the first gate." },
        };

        public static Item FindItem(string id) => Items.First(i => i.Id == id);
        public static Story FindStory(string id) => Stories.First(s => s.Id == id);
        public static string LevelId(int chapter, int level) => $"{chapter + 1}-{level + 1}";

        public static string LevelTitle(string id)
        {
            var parts = id.Split('-');
            return Chapters[int.Parse(parts[0]) - 1].Levels[int.Parse(parts[1]) - 1];
        }

        /// <summary>The level after this one, or null after the last.</summary>
        public static string NextLevel(string id)
        {
            var ids = Chapters.SelectMany((c, chapter) => c.Levels.Select((_, level) => LevelId(chapter, level))).ToList();
            var next = ids.IndexOf(id) + 1;
            return next < ids.Count ? ids[next] : null;
        }
    }

    public enum FinalChoice { Wake, Keep, Carry }
    public enum Ending { Daybreak, LongNight, Ember }

    /// <summary>Decides which ending a journey earns.</summary>
    public static class Endings
    {
        public const float InscriptionShare = 0.8f;

        public static Ending Evaluate(FinalChoice choice, ICollection<string> known, IReadOnlyCollection<Story> all)
        {
            if (choice == FinalChoice.Keep) return Ending.LongNight;
            return choice == FinalChoice.Carry && CanCarry(known, all) ? Ending.Ember : Ending.Daybreak;
        }

        /// <summary>The third choice is only offered to someone who listened.</summary>
        public static bool CanCarry(ICollection<string> known, IReadOnlyCollection<Story> all)
        {
            var inscriptions = all.Where(s => !s.IsMemory).ToList();
            return all.Where(s => s.IsMemory).All(s => known.Contains(s.Id))
                && inscriptions.Count(s => known.Contains(s.Id)) >= InscriptionShare * inscriptions.Count;
        }
    }
}
