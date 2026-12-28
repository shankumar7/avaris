using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Avaris.Core;
using UnityEngine;

namespace Avaris
{
    /// <summary>
    /// What all levels share: the player, saving, inscriptions, doors and the portal. A level adds its place and its
    /// mechanisms. The rules stay in the core.
    /// </summary>
    public abstract partial class LevelScene : MonoBehaviour
    {
        public event Action Completed;

        public abstract string Id { get; }
        /// <summary>Which piece of music belongs here.</summary>
        public abstract Track Music { get; }

        public LevelRules Rules { get; private set; }
        public PuzzleSet Puzzles { get; private set; }
        public WaypointGraph Graph { get; private set; }
        public PlayerRig Player { get; private set; }
        public InteractionController Interaction { get; private set; }

        protected Journey Journey { get; private set; }
        protected Hud Hud { get; private set; }
        protected LevelSave Save => Journey.Level(Id);

        readonly Dictionary<string, List<Door>> doors = new Dictionary<string, List<Door>>();
        bool finished, unstored;
        float autosave;

        public static LevelScene Create(string id)
        {
            var place = new GameObject("Level " + id);
            switch (id)
            {
                case GateOfAwakening.LevelId: return place.AddComponent<GateLevel>();
                case WeighingHall.LevelId: return place.AddComponent<HallLevel>();
                case StreetOfShadows.LevelId: return place.AddComponent<StreetLevel>();
                case GranaryOfHours.LevelId: return place.AddComponent<GranaryLevel>();
                case BuriedColossus.LevelId: return place.AddComponent<ColossusLevel>();
                case Meridian.LevelId: return place.AddComponent<MeridianLevel>();
                case RootAndLintel.LevelId: return place.AddComponent<RootLevel>();
                case TurningBridge.LevelId: return place.AddComponent<BridgeLevel>();
                case StillWater.LevelId: return place.AddComponent<WaterLevel>();
                case QuietMill.LevelId: return place.AddComponent<MillLevel>();
                case CanopyChoir.LevelId: return place.AddComponent<ChoirLevel>();
                case LastSluice.LevelId: return place.AddComponent<SluiceLevel>();
                default: throw new ArgumentException($"There is no level {id}");
            }
        }

        public void Begin(Journey newJourney, Hud newHud)
        {
            Journey = newJourney;
            Hud = newHud;
            Rules = LevelRules.Find(Id);
            Puzzles = Rules.CreatePuzzles();
            Graph = Rules.CreateWaypoints();

            Player = new GameObject("Player").AddComponent<PlayerRig>();
            Player.transform.SetParent(transform, false);
            Interaction = gameObject.AddComponent<InteractionController>();
            Interaction.Player = Player;
            Interaction.Graph = Graph;
            Sounds.StartWind(Player.Camera.gameObject);
            Build();
            Interaction.Walking += GroundMark.Create(transform).Show;
            Interaction.NoWay += () =>
            {
                Sounds.Play(Sound.Knock, Player.transform.position, 0.4f);
                Hud.Caption("No way leads there now.", 1.8f);
            };
            Interaction.WantsTwoTaps += thing => Hud.Caption(thing ? "Tap it twice to walk there." : "Tap the ground twice to walk there.", 2.2f);
            gameObject.AddComponent<TouchMarkers>().Begin(this, Hud);

            Puzzles.Restore(Save.Puzzles);
            foreach (var pair in doors)
                foreach (var door in pair.Value)
                    if (Puzzles.IsSolved(pair.Key)) door.StandOpen();
            ShowRestoredWorld();
            Journey.StoryLearned += OnFound;
            Journey.ItemGained += OnFound;
            foreach (var puzzle in Puzzles.All) puzzle.SolvedNow += () => OnSolved(puzzle);

            Physics.SyncTransforms();
            if (Save.Player is PlayerSave at) Player.Teleport(new Vector3(at.X, at.Y, at.Z), at.Yaw, at.Pitch);
            else
            {
                Player.Teleport(Graph["start"].Position.ToUnity(), 0f);
                StartCoroutine(Introduction());
            }
        }

        protected abstract void Build();
        protected abstract IEnumerator Introduction();
        /// <summary>Jumps everything that is not a door to where the solved puzzles have left it.</summary>
        protected virtual void ShowRestoredWorld() { }
        /// <summary>Shows what solving a puzzle does. Its doors are opened by <see cref="OpenDoors"/>.</summary>
        protected abstract IEnumerator Consequence(string puzzle);
        /// <summary>Called every frame while the level is being played.</summary>
        protected virtual void Animate() { }

        /// <summary>The puzzle a hint should be about: an unsolved optional one close by, or the next on the way.</summary>
        public Puzzle PuzzleForHint()
        {
            foreach (var optional in Rules.OptionalAt)
                if (!Puzzles.IsSolved(optional.Key) && Vector3.Distance(Player.transform.position, Graph[optional.Value].Position.ToUnity()) < 3.6f)
                    return Puzzles[optional.Key];
            return Puzzles.Current;
        }

        // --- Saving

        public void StoreState()
        {
            if (finished) return;
            Save.Puzzles = Puzzles.Capture();
            Save.Player = Player.Capture();
            var stored = Journey.Save();
            if (!stored && !unstored) Hud.Caption("Your progress could not be stored. Is this device full? You can play on.", 6f);
            unstored = !stored;
        }

        /// <summary>The level is about to be thrown away and must not write to the save any more.</summary>
        public void Retire()
        {
            finished = true;
            Forget();
        }

        void OnDestroy() => Forget();

        void Forget()
        {
            if (Journey == null) return;
            Journey.StoryLearned -= OnFound;
            Journey.ItemGained -= OnFound;
        }

        void Update()
        {
            if (finished || Player == null) return;
            if (Time.timeScale <= 0f) return; // Paused.
            Animate();
            // The first frame after the app was in the background can claim to have lasted hours.
            var seconds = Mathf.Min(Time.unscaledDeltaTime, 0.5f);
            Journey.AddTime(Id, seconds);
            autosave += seconds;
            CatchFall();
            WatchPortal();
            if (finished) return;
            if (autosave < 20f || Player.State == PlayerRig.Mode.Cinematic) return;
            autosave = 0f;
            StoreState();
        }

        /// <summary>Should anyone ever get below the world, they are put back beside where they fell.</summary>
        void CatchFall()
        {
            var at = Player.transform.position;
            if (at.y > Graph.All.Min(p => p.Position.Y) - 5f) return;
            Player.Teleport(Graph.Nearest(at.ToCore()).Position.ToUnity(), Player.Yaw);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && Journey != null) StoreState();
        }

        void OnApplicationQuit()
        {
            if (Journey != null) StoreState();
        }

        // --- Consequences

        /// <summary>A solved puzzle has shown what it does, and this one is the next on the way.</summary>
        public event Action<Puzzle> ComesNext;

        void OnSolved(Puzzle puzzle)
        {
            Sounds.Play(Sound.Solved, Player.transform.position);
            StoreState();
            StartCoroutine(Follow(puzzle.Id));
        }

        IEnumerator Follow(string puzzle)
        {
            yield return new WaitForSeconds(0.9f); // Let the last stone settle first.
            yield return Consequence(puzzle);
            StoreState();
            if (finished) yield break;
            if (Puzzles.Current is Puzzle next) ComesNext?.Invoke(next);
            else GateChanged?.Invoke();
        }

        /// <summary>A slab that moves away when a puzzle is solved, and the places that become reachable.</summary>
        protected sealed class Door
        {
            public Transform Slab;
            public Vector3 Offset;
            public float Seconds;
            public Waypoint[] Beyond;

            public void Reveal()
            {
                foreach (var point in Beyond) point.Open = true;
            }

            public void StandOpen()
            {
                Slab.localPosition += Offset;
                Reveal();
            }
        }

        protected void AddDoor(string puzzle, Transform slab, Vector3 offset, float seconds, params string[] beyond)
        {
            if (!doors.TryGetValue(puzzle, out var list)) doors[puzzle] = list = new List<Door>();
            list.Add(new Door { Slab = slab, Offset = offset, Seconds = seconds, Beyond = beyond.Select(id => Graph[id]).ToArray() });
        }

        protected void OpenDoors(string puzzle)
        {
            foreach (var door in doors[puzzle])
            {
                door.Reveal();
                StartCoroutine(Slide(door.Slab, door.Offset, door.Seconds));
            }
        }

        protected static IEnumerator Slide(Transform part, Vector3 offset, float seconds)
        {
            var from = part.localPosition;
            Sounds.Play(Sound.Slide, part.position);
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                part.localPosition = from + offset * Mathf.SmoothStep(0f, 1f, t / seconds);
                yield return null;
            }
            part.localPosition = from + offset;
            Sounds.Play(Sound.Thud, part.position);
        }

        // --- Leaving

        protected Transform Portal { get; private set; }
        GameObject portalSurface;
        Light portalGlow;
        Interactable portalTouch;
        bool lit;
        /// <summary>Stood away from the ring since the last time in it. Whoever starts inside is not sent away at once.</summary>
        bool cameFromOutside;

        /// <summary>Someone wants to go through the ring while something here has not been found yet.</summary>
        public event Action GateRefused;
        /// <summary>The ring has been lit, or more was found since. It opens when nothing is missing.</summary>
        public event Action GateChanged;

        /// <summary>A standing ring. It is dark until <see cref="LightPortal"/>.</summary>
        protected void BuildPortal(Vector3 centre, float sillDrop = 2.15f)
        {
            Portal = new GameObject("Portal").transform;
            Portal.SetParent(transform, false);
            Portal.localPosition = centre;
            var sillHeight = Mathf.Max(0.24f, sillDrop - 1.92f);
            var sillY = -sillDrop + sillHeight * 0.5f;
            new MeshBuilder().Of(Surface.Pale).Ring(Vector3.zero, 1.6f, 2.05f, 0.5f, 40)
                .Of(Surface.Stone).Block(new Vector3(0f, sillY, 0f), new Vector3(2.8f, sillHeight, 0.9f), 0.04f)
                .Of(Surface.Gold).Ring(new Vector3(0f, 0f, -0.24f), 1.6f, 1.68f, 0.06f, 40)
                .Create("Portal ring", Portal, true);
            ContactShadow.Place(Portal, new Vector3(0f, -sillDrop, 0f), 2.3f, 1.1f);
            portalSurface = new MeshBuilder().Of(Surface.Glow).Disc(Vector3.zero, 1.62f).Create("Portal surface", Portal);
            PortalVisual.Attach(portalSurface);
            var glow = portalGlow = new GameObject("Portal light").AddComponent<Light>();
            glow.transform.SetParent(portalSurface.transform, false);
            glow.transform.localPosition = Vector3.back * 1.2f;
            glow.type = LightType.Point;
            glow.color = new Color(0.45f, 0.95f, 0.9f);
            glow.range = 11f;
            glow.intensity = BrightestGlow;
            portalTouch = Interactable.Create<Interactable>("Enter portal", transform, centre, new Vector3(4f, 4.4f, 0.8f));
            portalTouch.Approach = Graph["portal"];
            portalTouch.Reach = 4.5f;
            portalTouch.Used += Enter;
            LightPortal(false);
        }

        protected void LightPortal(bool lit)
        {
            this.lit = lit;
            Graph["portal"].Open = lit;
            FillPortal();
            portalSurface.SetActive(lit);
            portalTouch.gameObject.SetActive(lit);
        }

        const float BrightestGlow = 9f;

        /// <summary>A small light at first. Everything that is found makes it larger, and it fills the ring when nothing is missing.</summary>
        void FillPortal()
        {
            var (found, total) = Journey.Discoveries(Id);
            var share = total == 0 ? 1f : (float)found / total;
            var fill = share >= 1f ? 1f : 0.35f + 0.4f * share;
            portalSurface.GetComponent<PortalVisual>().Fill = fill;
            portalGlow.intensity = BrightestGlow * fill * fill;
        }

        void OnFound(string _)
        {
            FillPortal();
            if (lit) GateChanged?.Invoke();
        }

        const float PortalReach = 1.4f;

        /// <summary>Walking into the ring is the same as tapping it.</summary>
        void WatchPortal()
        {
            var away = Player.transform.position - Portal.position;
            if (Mathf.Abs(away.x) > 1.75f || Mathf.Abs(away.z) > PortalReach || Mathf.Abs(away.y) > 4f) cameFromOutside = true;
            else if (cameFromOutside && lit && Player.State == PlayerRig.Mode.Explore)
            {
                cameFromOutside = false;
                // The ring can be walked round. Whoever comes back through it, or is on the way to something else, is not held up.
                var goesAway = away.z > 0f || Player.IsWalking && Player.Destination.z < Portal.position.z - PortalReach;
                if (goesAway && Journey.Missing(Id).Count > 0) return;
                Player.Stop();
                Enter();
            }
        }

        void Enter()
        {
            if (Journey.Missing(Id).Count > 0) GateRefused?.Invoke();
            else StartCoroutine(Leave());
        }

        // --- Finding what is missing

        /// <summary>The next thing to look for: what can be reached now comes first.</summary>
        public Discovery NextMissing()
        {
            var missing = Journey.Missing(Id);
            return missing.FirstOrDefault(d => Interaction.CanReach(PlaceOf(d))) ?? missing.FirstOrDefault();
        }

        public bool IsOpened(Discovery discovery) => discovery.Is == Discovery.Kind.Memory && Puzzles.IsSolved(discovery.Puzzle);

        /// <summary>Where to stand for it. An opened memory may lie elsewhere than its puzzle.</summary>
        Waypoint PlaceOf(Discovery discovery) => IsOpened(discovery) ? Part("Memory")?.Approach ?? Graph[discovery.Waypoint] : Graph[discovery.Waypoint];

        Interactable Part(string part) => GetComponentsInChildren<Interactable>(true).FirstOrDefault(p => p.gameObject.name == part);

        /// <summary>The thing itself. A memory that is still closed in has none, and its puzzle stands for it.</summary>
        Interactable PartOf(Discovery discovery) => discovery.Is switch
        {
            Discovery.Kind.Memory => IsOpened(discovery) ? Part("Memory") : null,
            Discovery.Kind.Thing => Part(discovery.Id),
            _ => Part($"Inscription {discovery.Id}"),
        };

        FoundLine line;

        /// <summary>A line of light over the place, until it is found.</summary>
        public void PointAt(Discovery discovery)
        {
            var part = PartOf(discovery);
            var at = part ? part.transform.position : Graph[discovery.Waypoint].Position.ToUnity();
            if (line == null) line = FoundLine.Create(transform);
            line.Show(at, () => Journey.Missing(Id).All(d => d.Id != discovery.Id) || discovery.Is == Discovery.Kind.Memory && part == null && IsOpened(discovery));
        }

        /// <summary>Walks there and turns to the thing itself, which may lie beside or behind what the place is for.</summary>
        /// <returns>False when no way leads there now.</returns>
        public bool WalkTo(Discovery discovery)
        {
            var part = PartOf(discovery);
            return Interaction.LeadTo(PlaceOf(discovery), part ? part.transform.position : (Vector3?)null);
        }

        public void WalkToGate() => Interaction.LeadTo(Graph["portal"]);

        IEnumerator Leave()
        {
            if (finished) yield break;
            StoreState();
            finished = true;
            Interaction.Active = false;
            Sounds.Play(Sound.Portal, Portal.position);
            var eye = Player.Camera.transform.position;
            var centre = Portal.position;
            yield return Player.Play(new PlayerRig.Shot { From = eye, To = centre + Vector3.back * 0.3f, LookFrom = centre, LookTo = centre + Vector3.forward, Seconds = 2.2f, Fov = 66f });
            Completed?.Invoke();
        }
    }
}
