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
        public const string Version = "0.3.2";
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
        public static readonly HashSet<string> Playable = new HashSet<string> { "1-1", "1-2", "1-3", "1-4", "1-5", "1-6", "2-1", "2-2", "2-3", "2-4", "2-5", "2-6" };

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
            new Item { Id = "tied_twig", Title = "The Tied Twig", Glyph = "twin", Level = "2-1",
                Text = "Two young branches bound together so that they would grow as one. The cord is still there. The tree is not." },
            new Item { Id = "lamp_oil", Title = "The Sixteenth Measure", Glyph = "lamp", Level = "2-2",
                Text = "A small flask, full. Someone carried it across and never said that there had been more." },
            new Item { Id = "skipping_stone", Title = "The Stone That Was Not Thrown", Glyph = "ring", Level = "2-3",
                Text = "Flat and round, perfect for skipping. Someone carried it here, looked at the water, and put it down again." },
            new Item { Id = "folded_apron", Title = "The Folded Apron", Glyph = "seed", Level = "2-4",
                Text = "Washed, dried and folded. The creases are still sharp." },
            new Item { Id = "labelled_feather", Title = "The Labelled Feather", Glyph = "dawn", Level = "2-5",
                Text = "A small label is tied to it, with a day and an hour. The bird was let go exactly then." },
            new Item { Id = "fifth_wedge", Title = "The Fifth Wedge", Glyph = "mountain", Level = "2-6",
                Text = "New oak, never used. There are only four hooks. Someone made one more, in case the one who came after would need it." },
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

            new Story { Id = "forest_edge", Title = "At the Edge of the Trees", Level = "2-1",
                Text = "We did not flee. We put out the fires and swept the floors,\nand the last one through each door closed it." },
            new Story { Id = "seed_rule", Title = "The Fair Forks", Level = "2-1",
                Text = "Each fork sends one seed to this side and the next to the other.\nNobody here was ever chosen twice running." },
            new Story { Id = "seed_marks", Title = "When to Stop", Level = "2-1",
                Text = "When every fork leans toward its gold, stop.\nOne seed more is one too many." },
            new Story { Id = "sluice_rule", Title = "Closing the Water", Level = "2-1",
                Text = "We closed the water from the spring down, gate after gate,\nso that nobody had to shut it on a neighbour who was still drinking." },
            new Story { Id = "court_rule", Title = "The Root Court", Level = "2-1",
                Text = "A stump keeps its years in rings.\nIn every row and in every line stand one, two, three and four, and none of them twice." },
            new Story { Id = "court_sight", Title = "The Stones at the Edge", Level = "2-1",
                Text = "Each stone wears one notch for every stump that it can see.\nThe tall hide the short behind them. It is not unkind. It is only height." },
            new Story { Id = "log_rule", Title = "Two Families on a Log", Level = "2-1",
                Text = "Neither would turn back, and the log was narrow.\nThey stepped, and stepped over one another, and in the end all of them arrived." },
            new Story { Id = "last_gate", Title = "Seventh Memory: The Last Gate", Level = "2-1", IsMemory = true,
                Text = "You are the last one at the water. You close the lowest gate and keep your hand on it until you cannot hear the stream.\n"
                    + "Nobody asked you to wait. It is not in the order of work." },

            new Story { Id = "lake_order", Title = "The Order of Work", Level = "2-2",
                Text = "First the hearths. Then the water. Then the mill, and the songs.\nThe bridges last, because someone has to walk home." },
            new Story { Id = "pond_rule", Title = "A Children's Game", Level = "2-2",
                Text = "Begin on the gold one. End on the pale one.\nMiss no stone, and wake no stone twice." },
            new Story { Id = "deck_rule", Title = "The Carpenter", Level = "2-2",
                Text = "Six planks, and not one of them straight. That was all the forest would give us.\nIt was enough. It is always exactly enough, if you turn things." },
            new Story { Id = "bridge_rule", Title = "The Keeper of the Bridges", Level = "2-2",
                Text = "A wheel turns the posts whose signs it wears, each by a quarter, the way the sun goes.\nI never built a bridge that could not be undone." },
            new Story { Id = "bridge_wind", Title = "Carved in a Handrail", Level = "2-2",
                Text = "Whoever is last, leave them turned toward the south.\nThere will be someone. There is always someone." },
            new Story { Id = "lamp_rule", Title = "Four Walkers", Level = "2-2",
                Text = "One is quick. One needs two measures of oil to cross, one needs five, and the old one eight.\nThe bridge holds two, nobody walks without the lamp, and the lamp holds fifteen." },
            new Story { Id = "carried_lamp", Title = "Eighth Memory: The Lamp", Level = "2-2", IsMemory = true,
                Text = "You carry the lamp back across for the ones who are slow. Each time, fewer are waiting on the other side.\n"
                    + "The last time you go back for nobody. You simply go back." },

            new Story { Id = "water_order", Title = "The Last Work at the Pool", Level = "2-3",
                Text = "We took down the lamps and counted the boats.\nThe water we left as it was. It is keeping something for us." },
            new Story { Id = "half_rule", Title = "Half Is Enough", Level = "2-3",
                Text = "Carve the upper half. The water carves the other.\nFour stones, four figures, and no figure twice. The order on the wall is only the order in which we thought of them." },
            new Story { Id = "knot_rule", Title = "To Still a Pool", Level = "2-3",
                Text = "Each knot carries four stones round, the way the sun goes.\nTurn them until the lower half answers the upper, as water answers its bank." },
            new Story { Id = "double_rule", Title = "Carved Into the Quay", Level = "2-3",
                Text = "It steps when you step. It comes when you come, and it goes when you go. Where it has no stone, it waits.\nNobody ever crossed here without meeting it halfway." },
            new Story { Id = "lamps_rule", Title = "Four Lamps", Level = "2-3",
                Text = "Four lamps hang in this hall.\nDo not look up." },
            new Story { Id = "double_note", Title = "In Another Hand", Level = "2-3",
                Text = "The children asked who it was. We said it was only the light.\nThat was true. It is true of all of us now." },
            new Story { Id = "leaning_over", Title = "Ninth Memory: The Reflection", Level = "2-3", IsMemory = true,
                Text = "You lean over the water, and someone leans up to you. You both know that one of you will stay.\n"
                    + "You only disagree about which." },

            new Story { Id = "mill_door", Title = "On the Mill Door", Level = "2-4",
                Text = "The last flour was baked and shared out on the same day.\nWe swept the stones twice. The second time there was nothing to sweep." },
            new Story { Id = "weir_rule", Title = "Shares", Level = "2-4",
                Text = "Sixteen measures come down. A weir sends them left, or right, or half each way.\nEvery trough is owed what its mark says. Nobody is owed more." },
            new Story { Id = "wheel_rule", Title = "Two That Touch", Level = "2-4",
                Text = "Two wheels that touch turn against each other. Three that all touch do not turn at all.\nWe left seven on the shelf. Seven is enough." },
            new Story { Id = "count_rule", Title = "The Long Count", Level = "2-4",
                Text = "Wheels of five, of six and of seven teeth. The crank turns them all, except the one that is lifted.\nWhen their marks stood at the top together, the miller went home." },
            new Story { Id = "drum_rule", Title = "The Drum", Level = "2-4",
                Text = "Five pegs, and then the same five again, until the cart is home.\nA wall does not stop the drum. It only stops the cart." },
            new Story { Id = "drum_note", Title = "To Whoever Starts It", Level = "2-4",
                Text = "If you hear it running, do not be afraid, and do not hurry.\nIt was stopped by hand. A hand can start it." },
            new Story { Id = "last_loaf", Title = "Tenth Memory: The Last Loaf", Level = "2-4", IsMemory = true,
                Text = "Everyone takes one loaf from the table. When all have gone there is one left over, and nobody comes back for it.\n"
                    + "It is still warm when you understand that they counted you." },

            new Story { Id = "choir_order", Title = "The Ninth Evening", Level = "2-5",
                Text = "The order of work says: the songs stop on the ninth evening.\nWe stopped on the ninth evening. Nobody was tired." },
            new Story { Id = "leaf_rule", Title = "Five Leaves", Level = "2-5",
                Text = "Light goes where all five let it through, and nowhere else.\nTurn them until it falls on the gold marks, and on nothing besides." },
            new Story { Id = "hang_rule", Title = "The Hanging Choir", Level = "2-5",
                Text = "The long arm makes a small bird heavy.\nSeven birds, of one to seven measures. Where both sides pull alike, a beam forgets that it is carrying anything." },
            new Story { Id = "round_rule", Title = "The Round", Level = "2-5",
                Text = "Five songs in sixteen beats. No two may sing at once, and no beat may be silent.\nThe oldest begins. The others find their place around it." },
            new Story { Id = "round_note", Title = "Scratched Below", Level = "2-5",
                Text = "It was made so that every voice can rest while another holds the song.\nWe will need that. It is going to be a long night." },
            new Story { Id = "echo_rule", Title = "Answering", Level = "2-5",
                Text = "A bird sings if exactly one of its neighbours sang the beat before. To two at once it does not listen.\nLet some begin. On the fourth beat all nine should answer." },
            new Story { Id = "last_verse", Title = "Eleventh Memory: The Last Verse", Level = "2-5", IsMemory = true,
                Text = "You stop singing, to hear whether the others go on. They go on for a while.\n"
                    + "Then it is quiet, and you understand that each of them had stopped to listen for you." },

            new Story { Id = "sluice_order", Title = "The Order of Work, Complete", Level = "2-6",
                Text = "Hearths: cold. Water: shut. Mill: stopped. Songs: sung.\nBeside every line stands a mark, made by a calm hand. The last line has none. It says: bridges." },
            new Story { Id = "hearth_rule", Title = "Ten Houses", Level = "2-6",
                Text = "Every house kept one fire of its own, close against one of its walls. No two fires ever touched, not even at a corner.\nThe stones at the edge remember how many burned in each line." },
            new Story { Id = "gate_rule", Title = "Still Water", Level = "2-6",
                Text = "A gate moves only while everything that feeds it is shut. We have four wedges.\nWhen the last gate holds, take the others back. Whoever opens this again will want them." },
            new Story { Id = "map_rule", Title = "The Keeper's Map", Level = "2-6",
                Text = "A post says how many planks end at it. Two at most lie side by side, and none cross.\nFrom every post there was a way to every other. We never let that change." },
            new Story { Id = "map_note", Title = "To the One Behind Us", Level = "2-6",
                Text = "We took up all the bridges but did not burn them.\nWe could not agree whether you should follow. So we left you the planks." },
            new Story { Id = "ember_rule", Title = "The Last Ember", Level = "2-6",
                Text = "An ember that leaps over another puts it out.\nGo on until one is left, and carry that one." },
            new Story { Id = "cold_note", Title = "On the Far Side", Level = "2-6",
                Text = "It is colder from here on. We measured it for two hundred years, and it was always as cold as we had expected.\nThat was the worst of it." },
            new Story { Id = "last_line", Title = "Twelfth Memory: The Last Line", Level = "2-6", IsMemory = true,
                Text = "You read the list aloud, and they answer one after another. Cold. Shut. Stopped. Sung.\n"
                    + "At the last line nobody answers. You look up, and see that it is yours." },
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
            new Achievement { Id = "level_2_1", Title = "In Good Order", Glyph = "seed", Text = "Pass Root and Lintel." },
            new Achievement { Id = "level_2_2", Title = "Undone and Done", Glyph = "water", Text = "Cross the turning bridges." },
            new Achievement { Id = "level_2_3", Title = "Face to Face", Glyph = "eye", Text = "Meet the other walker on the still water." },
            new Achievement { Id = "level_2_4", Title = "Daily Bread", Glyph = "spiral", Text = "Set the quiet mill going." },
            new Achievement { Id = "level_2_5", Title = "Sixteen Beats", Glyph = "star", Text = "Bring the canopy choir together." },
            new Achievement { Id = "level_2_6", Title = "The Last Line", Glyph = "water", Text = "Finish the Silent Forest." },
            new Achievement { Id = "rememberer", Title = "Rememberer", Glyph = "spiral", Text = "Recover four memories." },
        };

        public static Item FindItem(string id) => Items.First(i => i.Id == id);
        public static Item TryFindItem(string id) => Items.FirstOrDefault(i => i.Id == id);
        public static Story FindStory(string id) => Stories.First(s => s.Id == id);
        public static string LevelId(int chapter, int level) => $"{chapter + 1}-{level + 1}";

        public static string LevelTitle(string id)
        {
            var parts = id.Split('-');
            return Chapters[int.Parse(parts[0]) - 1].Levels[int.Parse(parts[1]) - 1];
        }

        /// <summary>The level after this one, or null after the last or for an unknown level.</summary>
        public static string NextLevel(string id)
        {
            var ids = Chapters.SelectMany((c, chapter) => c.Levels.Select((_, level) => LevelId(chapter, level))).ToList();
            var index = ids.IndexOf(id);
            return index >= 0 && index + 1 < ids.Count ? ids[index + 1] : null;
        }
    }

    public enum FinalChoice { Wake, Keep, Carry }
    public enum Ending { Daybreak, LongNight, Ember }

    /// <summary>Decides which ending a journey earns.</summary>
    public static class Endings
    {
        public const int InscriptionSharePercent = 80;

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
                && inscriptions.Count(s => known.Contains(s.Id)) * 100 >= InscriptionSharePercent * inscriptions.Count;
        }
    }
}
