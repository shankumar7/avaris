using System;
using System.Collections.Generic;
using System.Linq;
using Avaris.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Avaris
{
    /// <summary>Turns touches or the mouse into press, drag, release, tap and pinch. Input over the interface is ignored.</summary>
    public sealed class PointerGestures
    {
        const float TapSeconds = 0.45f;
        const float TapSlop = 0.018f; // Of the short screen side.

        public event Action<Vector2> Pressed, Tapped;
        public event Action<Vector2, Vector2> Dragged;
        public event Action Released;
        public event Action<float> Pinched;

        readonly List<RaycastResult> interfaceHits = new List<RaycastResult>();
        /// <summary>Fingers now on the screen, and whether each came down on the interface, for example on the stick.</summary>
        readonly Dictionary<int, bool> fingers = new Dictionary<int, bool>();
        bool mouseHeld, mouseOnInterface;
        bool active, moved, waitForRelease;
        Vector2 origin, last;
        float started, pinch;

        public void Poll()
        {
            var points = CurrentPoints();
            if (points.Count == 0)
            {
                waitForRelease = false;
                pinch = 0f;
                if (active) End(!moved && Time.unscaledTime - started <= TapSeconds);
                return;
            }
            if (points.Count >= 2)
            {
                // A second finger ends whatever the first one was doing.
                if (active) End(false);
                waitForRelease = true;
                var distance = Vector2.Distance(points[0], points[1]);
                if (pinch > 1f && distance > 1f) Pinched?.Invoke(distance / pinch);
                pinch = distance;
                return;
            }
            if (waitForRelease) return;
            var now = points[0];
            if (!active)
            {
                active = true;
                moved = false;
                origin = last = now;
                started = Time.unscaledTime;
                Pressed?.Invoke(now);
                return;
            }
            if (!moved && Vector2.Distance(now, origin) < TapSlop * Mathf.Min(Screen.width, Screen.height)) return;
            moved = true;
            if (now != last) Dragged?.Invoke(now, now - last);
            last = now;
        }

        public void Cancel()
        {
            if (active) End(false);
            waitForRelease = true;
        }

        void End(bool tap)
        {
            active = false;
            Released?.Invoke();
            if (tap) Tapped?.Invoke(origin);
        }

        List<Vector2> CurrentPoints()
        {
            var points = new List<Vector2>();
            if (Touchscreen.current != null)
            {
                var down = Touchscreen.current.touches.Where(t => t.press.isPressed).ToList();
                foreach (var gone in fingers.Keys.Except(down.Select(t => t.touchId.ReadValue())).ToList()) fingers.Remove(gone);
                foreach (var touch in down)
                {
                    var id = touch.touchId.ReadValue();
                    var position = touch.position.ReadValue();
                    if (!fingers.TryGetValue(id, out var onInterface)) fingers[id] = onInterface = IsOverInterface(position);
                    if (!onInterface) points.Add(position);
                }
            }
            var mouse = Mouse.current;
            if (fingers.Count > 0 || mouse == null) return points;
            var held = mouse.leftButton.isPressed || mouse.rightButton.isPressed;
            if (held && !mouseHeld) mouseOnInterface = IsOverInterface(mouse.position.ReadValue());
            mouseHeld = held;
            if (held && !mouseOnInterface) points.Add(mouse.position.ReadValue());
            var wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0f) Pinched?.Invoke(wheel > 0f ? 1.08f : 1f / 1.08f);
            return points;
        }

        bool IsOverInterface(Vector2 position)
        {
            if (EventSystem.current == null) return false;
            interfaceHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, interfaceHits);
            return interfaceHits.Count > 0;
        }
    }

    /// <summary>
    /// Decides what each gesture means. A gesture belongs to whatever was under the finger when it began: a drag
    /// that starts on a movable part moves that part, any other drag looks around.
    /// </summary>
    public sealed class InteractionController : MonoBehaviour
    {
        const int Mask = 1 | (1 << Interactable.Layer);
        /// <summary>A tap that misses looks this far around it, as a share of the short screen side.</summary>
        const float Forgiveness = 0.035f;

        public PlayerRig Player;
        public WaypointGraph Graph;
        public bool Active = true;
        /// <summary>A walk began, to this place.</summary>
        public event Action<Vector3> Walking;
        /// <summary>Something was tapped that no way leads to at the moment.</summary>
        public event Action NoWay;

        readonly PointerGestures gestures = new PointerGestures();
        Interactable held;
        Vector3 grab;
        bool draggingPart;

        void Awake()
        {
            gestures.Pressed += OnPressed;
            gestures.Dragged += OnDragged;
            gestures.Released += OnReleased;
            gestures.Tapped += OnTapped;
            gestures.Pinched += factor => Player.Zoom(factor);
        }

        void Update()
        {
            if (Active) gestures.Poll();
            else gestures.Cancel();
        }

        void OnPressed(Vector2 position)
        {
            held = null;
            draggingPart = false;
            if (Player.State == PlayerRig.Mode.Cinematic || !Pick(position, out var part, out grab)) return;
            if (part && part.CanDrag && CanUse(part)) held = part;
        }

        void OnDragged(Vector2 position, Vector2 delta)
        {
            if (Player.State == PlayerRig.Mode.Cinematic) return;
            if (held == null)
            {
                Player.Look(delta);
                return;
            }
            var drag = new DragInfo { Camera = Player.Camera, Position = position, Delta = delta, Grab = grab };
            if (!draggingPart) held.DragBegin(drag);
            draggingPart = true;
            held.Drag(drag);
        }

        void OnReleased()
        {
            if (draggingPart && held) held.DragEnd();
            held = null;
            draggingPart = false;
        }

        void OnTapped(Vector2 position)
        {
            if (Player.State == PlayerRig.Mode.Cinematic) Player.Skip();
            else if (Pick(position, out var part, out var point))
            {
                if (part) Activate(part);
                else if (Player.State == PlayerRig.Mode.Explore && Graph.Nearest(point.ToCore(), 6.5f) is Waypoint goal)
                    WalkTo(goal, goal.Face?.ToUnity());
            }
        }

        /// <summary>The full meaning of "tap this": walk closer, step up to it, or use it.</summary>
        public void Activate(Interactable part)
        {
            var station = part as FocusStation ?? (part.Station != Player.Station ? part.Station : null);
            if (station)
            {
                if (Player.State != PlayerRig.Mode.Explore) return;
                if (station.FromAfar) Player.Focus(station);
                else Approach(station, () => Player.Focus(station));
            }
            else if (CanUse(part)) part.Tap();
            else if (Player.State == PlayerRig.Mode.Explore) Approach(part, null);
        }

        public bool Pick(Vector2 position, out Interactable part, out Vector3 point)
        {
            var hit = Cast(position, out part, out point);
            if (part) return true;
            var reach = Forgiveness * Mathf.Min(Screen.width, Screen.height);
            for (var i = 0; i < 8; i++)
            {
                Cast(position + (Vector2)MeshBuilder.Clock(45f * i) * reach, out var near, out var nearPoint);
                if (!near) continue;
                part = near;
                point = nearPoint;
                return true;
            }
            return hit;
        }

        bool Cast(Vector2 position, out Interactable part, out Vector3 point)
        {
            part = null;
            point = default;
            var hits = Physics.RaycastAll(Player.Camera.ScreenPointToRay(position), 90f, Mask, QueryTriggerInteraction.Collide);
            foreach (var hit in hits.OrderBy(h => h.distance))
            {
                if (hit.collider.transform == Player.transform) continue;
                var found = hit.collider.GetComponent<Interactable>();
                // At a station, its own "step closer" volume must not hide the parts inside it.
                if (found is FocusStation && Player.State == PlayerRig.Mode.Focused) continue;
                part = found;
                point = hit.point;
                return true;
            }
            return false;
        }

        bool CanUse(Interactable part)
        {
            if (part.Station) return Player.Station == part.Station;
            return Player.State == PlayerRig.Mode.Explore
                && Vector3.Distance(part.transform.position, Player.transform.position + Vector3.up * 1.2f) <= part.Reach;
        }

        void Approach(Interactable part, Action then)
        {
            var goal = part.Approach ?? Graph.Nearest(part.transform.position.ToCore());
            if (goal == null || !goal.Open)
            {
                if (!Player.IsWalking && Player.State == PlayerRig.Mode.Explore) NoWay?.Invoke();
                return;
            }
            if (then != null && (goal.Position.ToUnity() - Player.transform.position).Flat().magnitude < 1.2f) then();
            else WalkTo(goal, part.transform.position, then);
        }

        /// <summary>
        /// Where to join the walkable lines. After walking freely the closest point may be behind a wall, so points
        /// with a clear way come first.
        /// </summary>
        Waypoint NearestInSight()
        {
            var from = Player.transform.position;
            Waypoint best = null;
            var bestDistance = float.PositiveInfinity;
            foreach (var point in Graph.All)
            {
                var way = point.Position.ToUnity() - from;
                var distance = way.Flat().magnitude + Mathf.Abs(way.y) * 2f;
                if (!point.Open || distance >= bestDistance) continue;
                var eye = from + Vector3.up;
                if (distance > 0.5f && Physics.Raycast(eye, point.Position.ToUnity() + Vector3.up - eye, out _, way.magnitude, 1, QueryTriggerInteraction.Ignore)) continue;
                best = point;
                bestDistance = distance;
            }
            return best ?? Graph.Nearest(from.ToCore());
        }

        void WalkTo(Waypoint goal, Vector3? face, Action then = null)
        {
            var points = Graph.Route(NearestInSight(), goal).Select(p => p.Position.ToUnity()).ToList();
            if (points.Count == 0)
            {
                if (!Player.IsWalking && Player.State == PlayerRig.Mode.Explore) NoWay?.Invoke();
                return;
            }
            if (points.Count > 1)
            {
                // Do not step back to a point the player has already passed on the way.
                var leg = (points[1] - points[0]).Flat();
                var along = (Player.transform.position - points[0]).Flat();
                var progress = Vector3.Dot(along, leg) / leg.sqrMagnitude;
                if (progress > 0f && (along - leg * progress).magnitude < 0.8f) points.RemoveAt(0);
            }
            Player.Walk(points, face, then);
            Walking?.Invoke(goal.Position.ToUnity());
        }
    }
}
