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
        /// <summary>Raise this for every release: updates and the store compare it.</summary>
        public const string Version = "0.2.0";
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
        public static readonly HashSet<string> Playable = new HashSet<string> { "1-1", "1-2", "1-3", "1-4", "1-5", "1-6" };

        public static readonly Item[] Items =
        {
            new Item { Id = "sun_lens", Title = "Sun Lens", Glyph = "eye", Level = "1-1",
                Text = "Warm on one side only. It bends light toward whoever holds it." },
            new Item { Id = "unlit_lamp", Title = "The Unlit Lamp", Glyph = "lamp", Level = "1-1",
                Text = "A clay lamp, never burned. It was made for someone who had not arrived yet." },
            new Item { Id = "hollow_weight", Title = "The Hollow Weight", Glyph = "seed", Level = "1-2",
                Text = "A weight with nothing in it. Scratched inside: a name, and the words \"not to be counted\"." },
            new Item { Id = "door_key", Title = "A Key Without a Door", Glyph = "gate", Level = "1-3",
                Text = "Worn smooth by one hand. The street has no lock that it fits." },
            new Item { Id = "seed_jar", Title = "The Sealed Jar", Glyph = "water", Level = "1-4",
                Text = "Seed grain, still sealed. On the wax is a date that has not come yet." },
            new Item { Id = "measuring_cord", Title = "The Measurer's Cord", Glyph = "eye", Level = "1-5",
                Text = "One knot for each morning. Toward the end the knots stand closer together, as if to save cord." },
            new Item { Id = "short_hand", Title = "The Short Hand", Glyph = "dusk", Level = "1-6",
                Text = "The hand of a small clock. It is worn on the side that would touch if someone kept pushing it back." },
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

            new Story { Id = "hall_door", Title = "The Clerk's Door", Level = "1-2",
                Text = "The bolt is gold so that you may see it.\nIt is only a bolt. Everything else is in its way." },
            new Story { Id = "hall_needle", Title = "The Needle", Level = "1-2",
                Text = "The needle does not judge. It counts.\nOne mark, one measure. The gold is six, and it is always six." },
            new Story { Id = "hall_sum", Title = "An Old Sum", Level = "1-2",
                Text = "An eye and a water, laid together, weigh exactly one gate.\nOur children learned this before they learned to read." },
            new Story { Id = "hall_hollow", Title = "A Correction", Level = "1-2",
                Text = "The seed is hollow. It was filled with a name and then emptied.\nWeigh it if you must. Do not write it in the ledger." },
            new Story { Id = "hall_order", Title = "How to Write a Ledger", Level = "1-2",
                Text = "Write them as they weigh.\nThe lightest stands in the west, where the light goes." },
            new Story { Id = "counted", Title = "Second Memory: Counted", Level = "1-2", IsMemory = true,
                Text = "You step onto the pan. The clerk watches the needle and writes nothing.\n\"Again,\" you say. The needle does not move.\n"
                    + "Everyone else in the hall weighed something." },

            new Story { Id = "street_lamps", Title = "The Lamplighter's Rule", Level = "1-3",
                Text = "No lamp in this street burns alone.\nTouch one, and those it is joined to will answer." },
            new Story { Id = "street_hour", Title = "The Disc in the Court", Level = "1-3",
                Text = "There is one hour at which all three of them reach their places.\nWe kept it. Turn the sky back to it." },
            new Story { Id = "street_spiral", Title = "The House of the Spiral", Level = "1-3",
                Text = "Between the spiral's door and the seed's door there was always one door, and one family's noise." },
            new Story { Id = "street_star", Title = "The House of the Star", Level = "1-3",
                Text = "The star and the seed shared a wall.\nThe star shared its other wall with the eye." },
            new Story { Id = "street_eye", Title = "The House of the Eye", Level = "1-3",
                Text = "The spiral stood somewhere to the west of us and kept the evening sun for itself.\nWe never forgave them. We miss them." },
            new Story { Id = "street_twins", Title = "The House of the Twins", Level = "1-3",
                Text = "We asked to stand at the end of the row. They told us that the ends were taken." },
            new Story { Id = "street_game", Title = "Scratched Low on a Wall", Level = "1-3",
                Text = "WATER, GATE, MOUNTAIN, GATE, LAMP, AND RUN" },
            new Story { Id = "procession", Title = "Third Memory: The Walk Out", Level = "1-3", IsMemory = true,
                Text = "Everyone is walking toward the gate. Nobody carries anything.\nYou are the only one walking the other way,\n"
                    + "and the stones are still warm enough to take a footprint." },

            new Story { Id = "grain_even", Title = "Two Even Shares", Level = "1-4",
                Text = "Twelve measures. One half for the waking, one half for the sleeping.\nWe owned three vessels, and none of them held six." },
            new Story { Id = "grain_channels", Title = "The Builder's Boast", Level = "1-4",
                Text = "I wasted nothing. In my wall no channel ends in bare stone." },
            new Story { Id = "riddle_seed", Title = "One Notch", Level = "1-4",
                Text = "First we stored what can wait a thousand years in the dark\nand still know which way is up." },
            new Story { Id = "riddle_water", Title = "Two Notches", Level = "1-4",
                Text = "Next we stored what the first will ask for when it wakes.\nIt has no shape, so we gave it a jar's." },
            new Story { Id = "riddle_star", Title = "Three Notches", Level = "1-4",
                Text = "Next, something small and far away to count the nights by,\nin case the great one should not come back on time." },
            new Story { Id = "riddle_gate", Title = "Four Notches", Level = "1-4",
                Text = "Last we stored nothing at all, with a stone on either side of it,\nso that someone could come in." },
            new Story { Id = "grain_rings", Title = "Rings That Lean", Level = "1-4",
                Text = "The largest ring is the first thing we stored. The smallest is the last.\nNone of them has ever learned to turn alone." },
            new Story { Id = "last_harvest", Title = "Fourth Memory: The Last Harvest", Level = "1-4", IsMemory = true,
                Text = "They are sealing the jars. A woman presses her thumb into the wax and looks straight at you.\n"
                    + "\"You will be hungry,\" she says, \"for something. We could not agree on what.\"" },

            new Story { Id = "fist_rule", Title = "The Closed Hand", Level = "1-5",
                Text = "The thumb does as it likes. Any other finger will move only while the one beside it, toward the thumb, is closed,\nand every finger before that one is open." },
            new Story { Id = "gaze_rule", Title = "One Gaze", Level = "1-5",
                Text = "Each eye goes its own way. What she saw is where the two ways cross.\nShe kept it by closing her eyes." },
            new Story { Id = "gaze_first", Title = "First Look", Level = "1-5",
                Text = "First, each morning, she looked for what was still alive under the ground." },
            new Story { Id = "gaze_second", Title = "Second Look", Level = "1-5",
                Text = "Then she looked at what had never moved,\nto be sure that it was not she who had." },
            new Story { Id = "gaze_third", Title = "Held in the Hand", Level = "1-5",
                Text = "Last she looked where someone would come in.\nShe closed her hand on this, so that nobody would know she was waiting." },
            new Story { Id = "heart_rule", Title = "Two Chambers", Level = "1-5",
                Text = "Morning lives in the eastern chamber and evening in the western.\nNoon is where they cross. Nothing leaves one without passing through the other." },
            new Story { Id = "hand_numbers", Title = "Counting on One Hand", Level = "1-5",
                Text = "A raised thumb is one. Each finger after it is worth twice the last.\nWe counted to thirty-one and never needed the other hand." },
            new Story { Id = "hand_question", Title = "Unsigned", Level = "1-5",
                Text = "Some of us said no. We each left a small figure, low on a wall, where she would have to turn her head to see it.\nHer other hand still asks how many we were." },
            new Story { Id = "dissent", Title = "Fifth Memory: Those Who Said No", Level = "1-5", IsMemory = true,
                Text = "They are asked one at a time, and one at a time they say no. There are nineteen of them.\n"
                    + "You try to see their faces. You only hear the answers.\nEach of them has your voice." },

            new Story { Id = "clock_wheels", Title = "The First Wheel", Level = "1-6",
                Text = "The first wheel is a day. The last wheel is a watch, and there are eight in a day.\nWhile the first goes round once, let the last go round eight times." },
            new Story { Id = "clock_teeth", Title = "The Wheelwright", Level = "1-6",
                Text = "Each wheel wears its number. A wheel of twelve turns a wheel of three four times.\nBut they must touch: neither clash, nor leave a gap." },
            new Story { Id = "watch_names", Title = "The Row of Watches", Level = "1-6",
                Text = "Two dawns, two noons, two dusks and two nights.\nThe row begins in the east, and it begins in the dark." },
            new Story { Id = "watch_early", Title = "Of Dawn and Noon", Level = "1-6",
                Text = "Between the two dawns stands one stone.\nBetween the two noons stand two." },
            new Story { Id = "watch_late", Title = "Of Dusk and Night", Level = "1-6",
                Text = "Between the two dusks stand three stones.\nBetween the two nights stand four." },
            new Story { Id = "clock_light", Title = "The Long Way Round", Level = "1-6",
                Text = "The gate does not ask whether the light arrived.\nIt asks whether all five of them saw it pass." },
            new Story { Id = "clock_truth", Title = "On the Foot of the Needle", Level = "1-6",
                Text = "Travellers thought that it told the hour. It never did.\nIt tells how much is left." },
            new Story { Id = "held_noon", Title = "Sixth Memory: Held", Level = "1-6", IsMemory = true,
                Text = "Someone reaches up and holds the great hand still. For one breath nothing in the square has a shadow.\n"
                    + "\"When it moves again,\" they say, \"it will be because you let it.\"" },
        };

        public static readonly Achievement[] Achievements =
        {
            new Achievement { Id = "first_turn", Title = "Stone Remembers", Glyph = "dawn", Text = "Solve the first mechanism." },
            new Achievement { Id = "borrowed_sun", Title = "Borrowed Sun", Glyph = "zenith", Text = "Bring light to the crystal." },
            new Achievement { Id = "gate_open", Title = "Awakening", Glyph = "gate", Text = "Open the first gate." },
            new Achievement { Id = "listener", Title = "Listener", Glyph = "twin", Text = "Answer the singing stones." },
            new Achievement { Id = "unaided", Title = "Unaided", Glyph = "eye", Text = "Pass the first gate without a hint." },
            new Achievement { Id = "thorough", Title = "Nothing Overlooked", Glyph = "star", Text = "Find everything at the first gate." },
            new Achievement { Id = "level_1_2", Title = "Weighed", Glyph = "twin", Text = "Close the ledger of the Weighing Hall." },
            new Achievement { Id = "level_1_3", Title = "The Sky Turned Back", Glyph = "dusk", Text = "Pass the Street of Shadows." },
            new Achievement { Id = "level_1_4", Title = "Nothing Wasted", Glyph = "seed", Text = "Open the Granary of Hours." },
            new Achievement { Id = "level_1_5", Title = "Heart of Stone", Glyph = "eye", Text = "Pass through the Buried Colossus." },
            new Achievement { Id = "level_1_6", Title = "Noon", Glyph = "zenith", Text = "Finish the Lost Sands." },
            new Achievement { Id = "rememberer", Title = "Rememberer", Glyph = "spiral", Text = "Recover four memories." },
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
