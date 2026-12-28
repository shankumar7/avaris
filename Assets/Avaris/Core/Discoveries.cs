using System;
using System.Collections.Generic;
using System.Linq;

namespace Avaris.Core
{
    /// <summary>
    /// Everything that can be found in a level, and where. The gate of a level opens when all of it is found, so nothing here
    /// may be hard to come by: each has three clues, and the last one shows the place.
    /// </summary>
    public sealed class Discovery
    {
        public enum Kind { Writing, Thing, Memory }

        public string Id, Title, Level, Waypoint, Where;
        public Kind Is;
        /// <summary>For a memory: the puzzle that opens it, and what it is called.</summary>
        public string Puzzle, PuzzleTitle;

        /// <param name="opened">For a memory: whether its puzzle is solved already.</param>
        public string[] Clues(bool opened)
        {
            const string Shown = "A line of light stands there now. It can be seen from far away, and goes out when you have found it.";
            switch (Is)
            {
                case Kind.Writing: return new[] { $"Something here has not been read yet: “{Title}”.", Where, $"{Where} {Shown}" };
                case Kind.Thing: return new[] { "Something small lies here that can be picked up.", Where, $"{Where} {Shown}" };
                default:
                    if (opened) return new[] { "A stone slab has moved away. Something shines in the hollow behind it.", "Touch the shining sign in the hollow.", $"Touch the shining sign in the hollow. {Shown}" };
                    return new[] { $"A memory is closed in behind a stone slab. A puzzle opens it: “{PuzzleTitle}”.", Where, $"{Where} {Shown} Stand in front of the puzzle and ask for a clue again: then it is about solving it." };
            }
        }
    }

    public static class Discoveries
    {
        static Discovery[] all;

        /// <summary>Left and right are meant as one sees them when coming in. Made when first asked for, like <see cref="LevelRules.All"/>.</summary>
        public static Discovery[] All => all ??= Make().ToArray();

        public static IEnumerable<Discovery> In(string level) => All.Where(d => d.Level == level);

        static IEnumerable<Discovery> Make()
        {
            Discovery At(string id, string waypoint, string where)
            {
                var story = Catalog.Stories.FirstOrDefault(s => s.Id == id);
                if (story == null)
                {
                    var item = Catalog.FindItem(id);
                    return new Discovery { Id = id, Title = item.Title, Level = item.Level, Waypoint = waypoint, Where = where, Is = Discovery.Kind.Thing };
                }
                var found = new Discovery { Id = id, Title = story.Title, Level = story.Level, Waypoint = waypoint, Where = where };
                if (!story.IsMemory) return found;
                var rules = LevelRules.Find(story.Level);
                found.Is = Discovery.Kind.Memory;
                found.Puzzle = rules.OptionalAt.Keys.Single();
                found.PuzzleTitle = rules.CreatePuzzles()[found.Puzzle].Definition.Title;
                return found;
            }

            // 1-1
            yield return At("stela", "stela", "The slab that lies in the sand on the left of the path, right where you came in.");
            yield return At("shrine", "shrine_door", "The small house on the left of the square has a tablet beside the way in.");
            yield return At("sun_lens", "square_west", "The weights in the small house lift the lid of the round stone on the left of the square.");
            yield return At("colossus", "colossus", "The great fallen head on the left, before the square, has writing on it. Walk up to its face.");
            yield return At("unlit_lamp", "behind_colossus", "Go round behind the great fallen head on the left. A small lamp lies in the sand.");
            yield return At("shadowless", "stones", "Five standing stones to the right of the path, a little away from it, before the square.");
            yield return At("sanctum", "sanctum", "Go through the great door. The writing is on the wall to the left, just before the ring of light.");
            // 1-2
            yield return At("hall_door", "welcome", "On the wall to the left of the first door, outside.");
            yield return At("hall_needle", "hall_west", "On the left wall of the hall with the great scales.");
            yield return At("hall_sum", "hall_east", "On the right wall of the hall with the great scales.");
            yield return At("hall_hollow", "alcove", "Behind the great scales, on the right of the back wall.");
            yield return At("hollow_weight", "alcove", "On the floor behind the great scales, in the corner on the right.");
            yield return At("hall_order", "order", "In the room behind the hall, on the right wall.");
            yield return At("counted", "niche", "In the last room, on the right. Four small seeds are carved in places nobody weighs: some of them are outside, before the hall.");
            // 1-3
            yield return At("street_lamps", "start", "The standing tablet on the left, right where the street begins.");
            yield return At("street_spiral", "lamps_middle", "On the house on the left, between the first and the second pair of lamps.");
            yield return At("street_twins", "lamps_north", "On the house on the right, between the second and the third pair of lamps.");
            yield return At("street_game", "lamps_north", "Scratched low on a wall on the right side of the street, near the last pair of lamps.");
            yield return At("street_hour", "court", "A standing tablet on the right, where the street opens into the court.");
            yield return At("street_star", "garden", "In the garden, far to the left of the court.");
            yield return At("street_eye", "east_wall", "By the wall far to the right of the court.");
            yield return At("door_key", "west_wall", "On the ground in the far left corner of the court, by the wall.");
            yield return At("procession", "lamps_north", "The doors on both sides of the street can be knocked on. The order is scratched low on a wall on the right, near the last pair of lamps.");
            // 1-4
            yield return At("riddle_seed", "riddle_seed", "The standing tablet with one notch, on the left soon after you came in.");
            yield return At("riddle_water", "riddle_water", "The tablet with two notches, by the round towers on the right.");
            yield return At("seed_jar", "silo", "On the sand behind the round towers, far to the right.");
            yield return At("grain_even", "hoppers", "The standing tablet to the right of the hoppers, in front of the first gate.");
            yield return At("grain_channels", "west", "The tablet on the far left, near the channels.");
            yield return At("riddle_star", "riddle_star", "The tablet with three notches, in the far left corner of the yard.");
            yield return At("riddle_gate", "riddle_gate", "The tablet with four notches, in the far right corner of the yard.");
            yield return At("grain_rings", "rings", "On the back wall, to the right of the three rings.");
            yield return At("last_harvest", "jars", "The shelf with the stacked jars, on the right side of the yard.");
            // 1-5
            yield return At("gaze_rule", "desk", "The standing tablet to the right of the desk, near where you came in.");
            yield return At("gaze_first", "hand", "The tablet with one notch, on the left, before the great hand.");
            yield return At("fist_rule", "hand", "The tablet beside the great hand on the left.");
            yield return At("gaze_third", "hand", "It lies in the great hand on the left. The hand has to be open.");
            yield return At("gaze_second", "yard", "The tablet with two notches, to the right of the statue's foot.");
            yield return At("hand_numbers", "other_hand", "The tablet beside the great hand on the right.");
            yield return At("hand_question", "figures_east", "The standing tablet on the far right, near the front.");
            yield return At("measuring_cord", "behind", "Walk round the statue on the left side. It lies in the sand behind it.");
            yield return At("heart_rule", "chamber", "Inside the statue, on the left wall of the chamber.");
            yield return At("dissent", "other_hand", "The great hand on the right wants a number of raised fingers. Count the small figures on the walls.");
            // 1-6
            yield return At("clock_light", "plaza", "The standing tablet on the right, where the round place begins.");
            yield return At("clock_truth", "plaza", "On the foot of the great needle, in the middle of the place.");
            yield return At("clock_wheels", "engine", "The tablet in front of the wheels, on the left.");
            yield return At("clock_teeth", "engine", "The tablet behind the wheels, on the left.");
            yield return At("watch_names", "watch1", "The tablet on the right, beside the first of the small stones that stand in a half circle.");
            yield return At("short_hand", "watch1", "On the ground beside the first small stone of the half circle, on the right.");
            yield return At("watch_early", "watch3", "Outside the half circle of small stones, at the back on the right.");
            yield return At("watch_late", "watch6", "Outside the half circle of small stones, at the back on the left.");
            yield return At("held_noon", "picture", "The broken picture on the wall on the right.");
            // 2-1
            yield return At("forest_edge", "path", "The standing tablet on the right of the path, where the trees begin.");
            yield return At("tied_twig", "hollow", "On the ground beside the hollow trunk, to the right of the path.");
            yield return At("seed_rule", "seeds", "The tablet before the board with the forks, on the left.");
            yield return At("seed_marks", "seeds", "The tablet behind the board with the forks, on the left.");
            yield return At("sluice_rule", "sluices", "The tablet by the sluices, on the right of the clearing behind the curtain of roots.");
            yield return At("log_rule", "log", "The tablet behind the log, on the left of the clearing.");
            yield return At("court_rule", "court_west", "The tablet with four notches, on the left of the root court.");
            yield return At("court_sight", "court_east", "The tablet with two notches, on the right of the root court.");
            yield return At("last_gate", "log", "The log with the hollows, on the left of the clearing.");
            // 2-2
            yield return At("lake_order", "path", "The standing tablet on the right of the path, before the wall.");
            yield return At("pond_rule", "pond", "The tablet with one notch by the pond, on the left before the wall.");
            yield return At("lamp_rule", "lamp", "The tablet with four notches, on the right before the wall.");
            yield return At("deck_rule", "deck", "The tablet by the frame with the planks, on the right behind the gate.");
            yield return At("lamp_oil", "willow", "Under the willow, on the left behind the gate.");
            yield return At("bridge_rule", "shore", "The tablet on the right, at the shore where the bridges begin.");
            yield return At("bridge_wind", "island_north", "On the last island, at the back on the right, just before the ring of light.");
            yield return At("carried_lamp", "lamp", "The board with the four walkers, on the right before the wall.");
            // 2-3
            yield return At("water_order", "path", "The standing tablet on the right of the path, near where you came in.");
            yield return At("half_rule", "pool", "The tablet by the small pool, on the left before the wall.");
            yield return At("skipping_stone", "glade", "In the small clearing on the right before the wall, on a stone.");
            yield return At("knot_rule", "knots", "The tablet by the frame with the knots, on the right behind the gate.");
            yield return At("lamps_rule", "lamps", "The tablet with four notches, on the right near the water.");
            yield return At("double_rule", "shore", "The tablet to the left of the middle, right at the water.");
            yield return At("double_note", "west_quay", "The tablet on the far left of the quay.");
            yield return At("leaning_over", "lamps", "The four lamps in the hall on the right, near the water. Look for them in the reflection.");
            // 2-4
            yield return At("weir_rule", "weirs", "The tablet by the weirs, on the left before the mill.");
            yield return At("folded_apron", "glade", "On a bench in the small clearing, on the right before the mill.");
            yield return At("mill_door", "gate", "The standing tablet to the right of the mill door, outside.");
            yield return At("wheel_rule", "wheels", "In the mill, on the front wall to the left of the door. Turn round when you are inside.");
            yield return At("count_rule", "shelf", "In the mill, on the right wall.");
            yield return At("drum_rule", "drum", "Behind the mill, on the right. Go out by the back door.");
            yield return At("drum_note", "yard_west", "In the yard behind the mill, on the left.");
            yield return At("last_loaf", "count", "The three wheels with a crank, in the mill in the corner to the right of the door.");
            // 2-5
            yield return At("choir_order", "start", "The tablet with nine notches, on the right where you came in.");
            yield return At("leaf_rule", "landing", "The tablet with five notches, on the left of the first platform.");
            yield return At("labelled_feather", "nest", "Cross the small bridge on the right of the first platform. It lies in the great nest.");
            yield return At("hang_rule", "hall", "The tablet with seven notches, on the right of the second platform.");
            yield return At("echo_rule", "echo", "The tablet with four notches, on the small platform to the left of the second one.");
            yield return At("round_rule", "round_south", "The tablet with five notches, on the right of the third platform.");
            yield return At("round_note", "round_west", "At the back of the third platform, on the left.");
            yield return At("last_verse", "echo", "The nine birds on the small platform, to the left of the second one.");
            // 2-6
            yield return At("sluice_order", "start", "The standing tablet on the right, where you came in.");
            yield return At("fifth_wedge", "well", "On the edge of the well, on the right of the road.");
            yield return At("hearth_rule", "hearths", "The tablet by the plan of the ten houses, on the left of the square.");
            yield return At("ember_rule", "embers", "The tablet by the embers, on the right of the square.");
            yield return At("gate_rule", "gates", "In the works behind the gatehouse, on the left.");
            yield return At("map_rule", "map", "The tablet by the keeper's map, on the left across the ford.");
            yield return At("map_note", "court_east", "The tablet on the right, across the ford.");
            yield return At("cold_note", "far_side", "The last tablet, on the right behind the long bridge.");
            yield return At("last_line", "embers", "The table with the embers, on the right of the square.");
        }
    }
}
