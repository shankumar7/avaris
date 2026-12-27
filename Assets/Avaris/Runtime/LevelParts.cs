using System;
using System.Collections;
using System.Linq;
using Avaris.Core;
using UnityEngine;

namespace Avaris
{
    /// <summary>Mechanisms and furniture that more than one level uses.</summary>
    public abstract partial class LevelScene
    {
        /// <summary>A place on a wall or plinth with its own right, up and front, so parts can be laid out as if they faced south.</summary>
        protected readonly struct Spot
        {
            public readonly Vector3 Centre;
            public readonly Quaternion Facing;

            /// <param name="front">The way the spot looks, for example Vector3.back for something facing south.</param>
            public Spot(Vector3 centre, Vector3 front)
            {
                Centre = centre;
                Facing = Quaternion.LookRotation(-front); // Shapes show their front to -Z.
            }

            public Vector3 At(float x, float y, float z = 0f) => Centre + Facing * new Vector3(x, y, z);
        }

        protected FocusStation AddStation(string label, Vector3 position, Vector3 size, Vector3 eye, Vector3 toward, string waypoint, float fov = 50f)
        {
            var station = Interactable.Create<FocusStation>(label, transform, position, size);
            station.SetView(eye, toward);
            station.FieldOfView = fov;
            station.Approach = Graph[waypoint];
            return station;
        }

        /// <summary>A station in front of a spot. Sizes are as seen from the front.</summary>
        protected FocusStation AddStation(string label, Spot spot, Vector2 size, float distance, string waypoint, float fov = 50f)
        {
            var station = AddStation(label, spot.Centre, new Vector3(size.x, size.y, 0.9f), spot.At(0f, 0f, -distance), spot.Centre, waypoint, fov);
            station.transform.localRotation = spot.Facing;
            return station;
        }

        protected void LockWith(Puzzle puzzle, Interactable part)
        {
            void Lock() => part.Locked = !puzzle.AcceptsInput;
            puzzle.Restored += Lock;
            puzzle.AvailabilityChanged += Lock;
            puzzle.SolvedNow += Lock;
        }

        /// <summary>While a puzzle is solved, neither the station nor any part used from it can be hit. Colliders are disabled rather than objects, so settling parts finish moving.</summary>
        protected void RetireWith(Puzzle puzzle, FocusStation station)
        {
            void Apply()
            {
                var open = !puzzle.Solved;
                if (station.GetComponent<Collider>() is Collider own) own.enabled = open;
                foreach (var part in GetComponentsInChildren<Interactable>(true))
                    if (part.Station == station && part.GetComponent<Collider>() is Collider box)
                        box.enabled = open;
            }
            puzzle.Restored += Apply;
            puzzle.SolvedNow += Apply;
        }

        /// <summary>Connects a turning part to one entry of a puzzle's state, in both directions.</summary>
        protected void Bind(Puzzle puzzle, StepMechanism part, string key, int index = 0)
        {
            part.Stepped += step =>
            {
                var list = puzzle.GetList(key);
                list[index] = step;
                puzzle.Set(key, list);
            };
            puzzle.Restored += () => part.Jump(puzzle.GetList(key)[index]);
            LockWith(puzzle, part);
        }

        // --- Things to read

        protected void AddInscription(string story, Vector3 position, Vector3 size, Vector3 eye, Vector3 toward, string waypoint) =>
            ReadAt(AddStation($"Inscription {story}", position, size, eye, toward, waypoint), story);

        void ReadAt(FocusStation station, string story) => Player.FocusChanged += () =>
        {
            if (Player.Station == station) ReadStory(story);
        };

        protected void ReadStory(string id)
        {
            var story = Catalog.FindStory(id);
            Journey.Learn(id);
            Hud.Reading(story.Title, story.Text);
        }

        /// <summary>A plaque on a wall, or on its own foot. Its signs and notches are part of the clue.</summary>
        protected FocusStation AddTablet(string story, Vector3 centre, Vector3 front, string waypoint, string[] signs, int notches = 0, bool standing = false)
        {
            var spot = new Spot(centre, front);
            var wide = Mathf.Max(1.25f, signs.Length * 0.44f + 0.3f);
            var shape = new MeshBuilder().At(centre, spot.Facing).Of(Surface.Pale).Block(Vector3.zero, new Vector3(wide, 1.15f, 0.22f), 0.05f)
                .Of(Surface.Gold).Block(new Vector3(0f, 0.46f, -0.12f), new Vector3(wide - 0.24f, 0.035f, 0.03f), 0.005f);
            for (var i = 0; i < signs.Length; i++)
                shape.Of(Surface.Dark).Glyph(signs[i], new Vector3((i - (signs.Length - 1) * 0.5f) * 0.44f, notches > 0 ? 0.12f : 0f, -0.11f), signs.Length > 1 ? 0.17f : 0.26f);
            for (var i = 0; i < notches; i++)
                shape.Of(Surface.Dark).Block(new Vector3((i - (notches - 1) * 0.5f) * 0.14f, signs.Length > 0 ? -0.36f : 0f, -0.12f), new Vector3(0.05f, signs.Length > 0 ? 0.2f : 0.5f, 0.03f), 0.005f);
            if (standing)
            {
                shape.Of(Surface.Stone).Block(new Vector3(0f, -0.57f - centre.y * 0.5f, 0.02f), new Vector3(wide * 0.6f, centre.y, 0.34f), 0.05f);
                // Looks for the ground just in front of the foot, where the tablet itself is not in the way.
                ContactShadow.Place(transform, new Vector3(centre.x, 0f, centre.z), wide * 0.55f, 0.45f, 0.85f)
                    .AddComponent<SettleOnGround>().Beside = spot.Facing * Vector3.back * 0.34f;
            }
            shape.Create($"Tablet {story}", transform, true);
            var station = AddStation($"Inscription {story}", spot, new Vector2(wide + 0.3f, 1.6f), 2.5f, waypoint);
            ReadAt(station, story);
            return station;
        }

        // --- Mechanisms

        /// <param name="carrier">What the mark is fixed to, when that can move away.</param>
        protected void AddReset(Puzzle puzzle, FocusStation station, Vector3 at, Quaternion facing, Transform carrier = null)
        {
            new MeshBuilder().At(Vector3.zero, facing).Of(Surface.Gold).Ring(Vector3.zero, 0.09f, 0.16f, 0.06f, 20, 30f, 330f).Create("Reset mark", carrier ? carrier : transform, false, carrier ? carrier.InverseTransformPoint(at) : at);
            var reset = Interactable.Create<Interactable>($"Reset {puzzle.Id}", transform, at, Vector3.one * 0.55f);
            reset.Station = station;
            reset.Used += puzzle.Reset;
            LockWith(puzzle, reset);
        }

        /// <summary>A frame of sliding blocks on a wall. The golden one has to leave through the gap on the right.</summary>
        protected FocusStation BuildFrame(Puzzle puzzle, SlidingBlocks rules, Spot spot, float cell, string waypoint, bool jars = false)
        {
            var side = rules.Size * cell;
            var station = AddStation(puzzle.Definition.Title, spot, new Vector2(side + 0.8f, side + 0.8f), side * 1.32f + 0.6f, waypoint, 46f);
            var exit = (rules.Blocks[0].Line + 0.5f - rules.Size * 0.5f) * cell;
            var frame = new MeshBuilder().At(spot.Centre, spot.Facing).Of(Surface.Dark).Block(new Vector3(0f, 0f, 0.2f), new Vector3(side, side, 0.1f), 0.01f).Of(Surface.Stone);
            foreach (var sign in new[] { -1f, 1f })
                frame.Block(new Vector3(0f, sign * (side * 0.5f + 0.12f), 0f), new Vector3(side + 0.48f, 0.24f, 0.5f), 0.04f);
            frame.Block(new Vector3(-side * 0.5f - 0.12f, 0f, 0f), new Vector3(0.24f, side, 0.5f), 0.04f);
            // The right side is open at the row of the golden block.
            var below = exit - cell * 0.5f + side * 0.5f;
            var above = side * 0.5f - exit - cell * 0.5f;
            if (below > 0.01f) frame.Block(new Vector3(side * 0.5f + 0.12f, -side * 0.5f + below * 0.5f, 0f), new Vector3(0.24f, below, 0.5f), 0.04f);
            if (above > 0.01f) frame.Block(new Vector3(side * 0.5f + 0.12f, side * 0.5f - above * 0.5f, 0f), new Vector3(0.24f, above, 0.5f), 0.04f);
            frame.Of(Surface.Gold);
            foreach (var sign in new[] { -1f, 1f })
                frame.Block(new Vector3(side * 0.5f + 0.13f, exit + sign * cell * 0.5f, -0.2f), new Vector3(0.22f, 0.04f, 0.14f), 0.01f);
            frame.Create($"Frame {puzzle.Id}", transform, true);

            for (var i = 0; i < rules.Blocks.Length; i++)
            {
                var index = i;
                var block = rules.Blocks[i];
                var length = block.Length * cell;
                var size = block.Upright ? new Vector3(cell, length, 0.34f) : new Vector3(length, cell, 0.34f);
                var part = Interactable.Create<SlideMechanism>($"Block {puzzle.Id} {i + 1}", transform, Vector3.zero, size);
                part.transform.localRotation = spot.Facing;
                part.Station = station;
                part.Axis = spot.Facing * (block.Upright ? Vector3.up : Vector3.right) * cell;
                part.Range = () => rules.Range(puzzle.GetList("blocks"), index);
                var drawn = size - new Vector3(0.05f, 0.05f, 0f);
                var shape = new MeshBuilder().Of(i == 0 ? Surface.Gold : i % 3 == 0 ? Surface.Pale : Surface.Stone).Block(Vector3.zero, drawn, jars ? 0.13f : 0.05f);
                if (jars)
                    // A band of glaze near one end makes a jar of the block.
                    shape.Of(Surface.Glaze).Block((block.Upright ? Vector3.up : Vector3.left) * (length * 0.5f - 0.17f), drawn + (block.Upright ? new Vector3(0.01f, 0f, 0.01f) : new Vector3(0f, 0.01f, 0.01f))
                        - (block.Upright ? Vector3.up * (drawn.y - 0.07f) : Vector3.right * (drawn.x - 0.07f)), 0.01f);
                else if (i == 0) shape.Of(Surface.Dark).Block(new Vector3(0f, 0f, -0.17f), new Vector3(length * 0.6f, 0.05f, 0.03f), 0.01f);
                shape.Create("Shape", part.transform);
                part.Present = value =>
                {
                    var along = (value + block.Length * 0.5f - rules.Size * 0.5f) * cell;
                    var across = (block.Line + 0.5f - rules.Size * 0.5f) * cell;
                    part.transform.localPosition = block.Upright ? spot.At(across, along, -0.03f) : spot.At(along, across, -0.03f);
                };
                part.Stepped += step =>
                {
                    var state = puzzle.GetList("blocks");
                    state[index] = step;
                    puzzle.Set("blocks", state);
                };
                puzzle.Restored += () => part.Jump(puzzle.GetList("blocks")[index]);
                LockWith(puzzle, part);
            }
            AddReset(puzzle, station, spot.At(-side * 0.5f - 0.52f, side * 0.5f - 0.1f, -0.1f), spot.Facing);
            return station;
        }

        /// <summary>A row of drums that each show one of several signs.</summary>
        protected FocusStation BuildSigns(Puzzle puzzle, string key, string[] signs, Spot spot, string waypoint)
        {
            const float Spacing = 1.12f, Apothem = 0.4f;
            var seats = puzzle.GetList(key).Length;
            var wide = seats * Spacing;
            var station = AddStation(puzzle.Definition.Title, spot, new Vector2(wide + 0.6f, 2f), wide * 0.72f + 1.2f, waypoint, 48f);
            var faces = signs.Length;
            var radius = Apothem / Mathf.Cos(Mathf.PI / faces);
            var shelf = new MeshBuilder().At(spot.Centre, spot.Facing).Of(Surface.Stone).Block(new Vector3(0f, -0.7f, 0.1f), new Vector3(wide + 0.4f, 0.3f, 1.3f), 0.05f)
                .Block(new Vector3(0f, 0.7f, 0.1f), new Vector3(wide + 0.4f, 0.26f, 1.3f), 0.05f).Of(Surface.Dark).Block(new Vector3(0f, 0f, 0.66f), new Vector3(wide, 1.2f, 0.1f), 0.01f)
                // Dusk is carved at the west end and dawn at the east end, to say which way to read.
                .Of(Surface.Gold).Glyph("dusk", new Vector3(-wide * 0.5f + 0.12f, 0.7f, -0.56f), 0.1f).Glyph("dawn", new Vector3(wide * 0.5f - 0.12f, 0.7f, -0.56f), 0.1f);
            // Posts in front leave a window for one sign per drum.
            for (var post = 0; post <= seats; post++)
                shelf.Of(Surface.Stone).Block(new Vector3((post - seats * 0.5f) * Spacing, 0f, -0.5f), new Vector3(Spacing - 0.62f, 1.3f, 0.12f), 0.03f);
            for (var seat = 0; seat < seats; seat++)
            {
                var x = (seat - (seats - 1) * 0.5f) * Spacing;
                shelf.Of(Surface.Gold).Block(new Vector3(x, -0.52f, -0.5f), new Vector3(0.3f, 0.04f, 0.06f), 0.01f);
                // A face of the drum, not an edge, has to look south, also when the number of faces is odd.
                var drum = new MeshBuilder().At(Vector3.zero, Quaternion.AngleAxis(180f + 180f / faces, Vector3.up)).Of(Surface.Pale)
                    .Lathe(Vector3.zero, faces, new Vector2(0f, -0.5f), new Vector2(radius - 0.04f, -0.5f), new Vector2(radius, -0.46f), new Vector2(radius, 0.46f), new Vector2(radius - 0.04f, 0.5f), new Vector2(0f, 0.5f));
                for (var face = 0; face < faces; face++)
                    drum.At(Vector3.zero, Quaternion.AngleAxis(-360f / faces * face, Vector3.up)).Of(Surface.Dark).Glyph(signs[face], new Vector3(0f, 0f, -Apothem), 0.2f);
                var turning = drum.Create("Drum", transform, false, spot.At(x, 0f)).transform;
                var part = Interactable.Create<StepMechanism>($"Turn sign {seat + 1}", transform, spot.At(x, 0f), new Vector3(1.05f, 1.2f, 1.05f));
                part.transform.localRotation = spot.Facing;
                part.Steps = faces;
                part.Radius = Apothem;
                part.Station = station;
                part.Present = value => turning.localRotation = spot.Facing * Quaternion.AngleAxis(360f / faces * value, Vector3.up);
                Bind(puzzle, part, key, seat);
            }
            shelf.Create($"Shelf {puzzle.Id}", transform, true);
            return station;
        }

        /// <summary>Rings on a slab. Each can be turned, and each shows eight signs.</summary>
        protected StepMechanism[] BuildRings(Transform slab, Vector3 centre, FocusStation station, float[] radii, float band, Func<int, int, string> shows, float sign)
        {
            var parts = new StepMechanism[radii.Length];
            for (var ring = 0; ring < radii.Length; ring++)
            {
                var outer = radii[ring];
                var inner = outer - band;
                var shape = new MeshBuilder().Of(ring % 2 == 0 ? Surface.Stone : Surface.Pale).Ring(Vector3.zero, inner, outer, 0.2f, 48).Of(Surface.Dark);
                for (var slot = 0; slot < 8; slot++)
                    shape.Glyph(shows(ring, slot), MeshBuilder.Clock(45f * slot) * (inner + band * 0.5f) + Vector3.back * 0.1f, sign, 45f * slot, 0.17f);
                var turning = shape.Create($"Ring {ring + 1}", slab, false, new Vector3(0f, 0f, -0.42f - ring * 0.03f)).transform;
                var part = Interactable.Create<StepMechanism>($"Turn ring {ring + 1}", transform,
                    centre + Vector3.back * (0.15f + ring * 0.12f), new Vector3(outer * 2f, outer * 2f, 0.1f));
                part.HowToTurn = StepMechanism.Grip.Disc;
                part.Pivot = turning;
                part.Reaches = outer + 0.12f + ring * 0.12f; // The collider stands a little in front of the ring.
                part.Station = station;
                // Slot s sits at 45s degrees clockwise, so turning 45s degrees back brings it to the top.
                part.Present = value => turning.localRotation = Quaternion.AngleAxis(45f * value, Vector3.forward);
                parts[ring] = part;
            }
            return parts;
        }

        /// <summary>A hollow behind a slab. Solving the optional puzzle opens it and shows a memory.</summary>
        protected void BuildNiche(string puzzle, string memory, Vector3 at, Vector3 front, string waypoint, FocusStation station = null)
        {
            var spot = new Spot(at, front);
            var slab = new MeshBuilder().At(Vector3.zero, spot.Facing).Of(Surface.Stone).Block(Vector3.zero, new Vector3(1.3f, 1.3f, 0.25f), 0.05f)
                .Create("Niche slab", transform, true, spot.At(0f, 1.4f, 0.05f)).transform;
            AddDoor(puzzle, slab, Vector3.down * 1.45f, 1.8f);
            new MeshBuilder().At(Vector3.zero, spot.Facing).Of(Surface.Stone).Block(new Vector3(0f, 1.1f, 0.9f), new Vector3(2f, 2.7f, 0.4f), 0.08f)
                .Block(new Vector3(0f, 0.3f, 0.35f), new Vector3(1.5f, 0.9f, 0.9f), 0.05f)
                .Block(new Vector3(-0.85f, 1.1f, 0.35f), new Vector3(0.4f, 2.7f, 0.9f), 0.06f).Block(new Vector3(0.85f, 1.1f, 0.35f), new Vector3(0.4f, 2.7f, 0.9f), 0.06f)
                .Block(new Vector3(0f, 2.3f, 0.35f), new Vector3(2.2f, 0.4f, 1f), 0.06f)
                .Of(Surface.Glow).Glyph("twin", new Vector3(0f, 1.45f, 0.69f), 0.36f)
                .Create("Niche", transform, true, at);
            var touch = Interactable.Create<Interactable>("Memory", transform, spot.At(0f, 1.45f, 0.5f), new Vector3(1.1f, 1.1f, 1.1f));
            touch.Station = station;
            touch.Approach = Graph[waypoint];
            // Within reach from its own waypoint, wherever that is.
            touch.Reach = Mathf.Max(4.6f, Vector3.Distance(touch.transform.position, Graph[waypoint].Position.ToUnity() + Vector3.up * 1.2f) + 0.5f);
            touch.Used += () => ReadStory(memory);
            void Show() => touch.gameObject.SetActive(Puzzles.IsSolved(puzzle));
            Puzzles[puzzle].Restored += Show;
            Puzzles[puzzle].SolvedNow += Show;
        }

        /// <summary>A small thing to find, kept in the collection.</summary>
        protected void AddArtifact(string item, Vector3 at, MeshBuilder shape, string waypoint)
        {
            var holder = new GameObject($"Place of {item}").transform;
            holder.SetParent(transform, false);
            holder.localPosition = at;
            var found = Pickup.Create(item, holder, Vector3.zero, shape, Journey, Hud);
            ContactShadow.Place(found.transform, Vector3.zero, 0.46f, 0.46f, 0.7f);
            found.Approach = Graph[waypoint];
            found.gameObject.SetActive(!Save.Flags.Contains(item));
            found.Used += () => Save.Flags.Add(item);
        }

        // --- Light

        protected LineRenderer Beam(string label, float width)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = Palette.Current.beam;
            line.widthMultiplier = width;
            line.startColor = line.endColor = new Color(1f, 0.82f, 0.5f, 0.75f);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.enabled = false;
            return line;
        }

        /// <summary>For drawing only: the beam ends where it meets a wall. The rules do not depend on the scene.</summary>
        protected static System.Numerics.Vector3? StopAtStone(System.Numerics.Vector3 from, System.Numerics.Vector3 to)
        {
            Vector3 a = from.ToUnity(), b = to.ToUnity();
            var direction = (b - a).normalized;
            // Start and stop short, so a device's own frame does not count.
            var length = Vector3.Distance(a, b) - 2.4f;
            return length > 0f && Physics.Raycast(a + direction * 1.2f, direction, out var hit, length, 1, QueryTriggerInteraction.Ignore)
                ? hit.point.ToCore() : (System.Numerics.Vector3?)null;
        }

        /// <summary>Lets a value drift to where it should be, or puts it there at once.</summary>
        protected static float Ease(float value, float goal, float rate) => Mathf.Lerp(value, goal, 1f - Mathf.Exp(-rate * Time.deltaTime));
    }

    /// <summary>An object the player keeps.</summary>
    public sealed class Pickup : Interactable
    {
        string item;
        Journey journey;
        Hud hud;

        public static Pickup Create(string item, Transform parent, Vector3 position, MeshBuilder shape, Journey journey, Hud hud)
        {
            var pickup = Create<Pickup>(item, parent, position, Vector3.one * 0.8f);
            shape.Create("Shape", pickup.transform);
            pickup.item = item;
            pickup.journey = journey;
            pickup.hud = hud;
            return pickup;
        }

        protected override void OnTap()
        {
            journey.Give(item);
            Sounds.Play(Sound.Pickup, transform.position);
            var found = Catalog.FindItem(item);
            hud.Caption($"{found.Title}. {found.Text}", 5f);
            gameObject.SetActive(false);
            RaiseUsed();
        }
    }

    /// <summary>Slow turning and floating, for things held up by nothing.</summary>
    public sealed class Drift : MonoBehaviour
    {
        Vector3 rest;

        void Start() => rest = transform.localPosition;

        void Update()
        {
            if (Preferences.ReducedMotion) return;
            transform.localPosition = rest + Vector3.up * (Mathf.Sin(Time.time * 0.8f) * 0.08f);
            transform.Rotate(0f, 9f * Time.deltaTime, 0f);
        }
    }
}
