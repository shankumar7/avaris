using System;
using Avaris.Core;
using UnityEngine;

namespace Avaris
{
    /// <summary>What a mechanism needs to know about the finger moving it.</summary>
    public struct DragInfo
    {
        public Camera Camera;
        public Vector2 Position, Delta;
        /// <summary>Where the gesture first touched the mechanism.</summary>
        public Vector3 Grab;

        /// <summary>Pixels covered by one metre at a world point.</summary>
        public float PixelsPerMetre(Vector3 at)
        {
            var depth = Mathf.Max(Camera.WorldToViewportPoint(at).z, 0.1f);
            return Camera.pixelHeight / (2f * depth * Mathf.Tan(Camera.fieldOfView * 0.5f * Mathf.Deg2Rad));
        }
    }

    /// <summary>
    /// Anything the player can touch. Its collider is a trigger on its own layer and somewhat larger than what is
    /// drawn, so that small targets are comfortable for a finger.
    /// </summary>
    public class Interactable : MonoBehaviour
    {
        public const int Layer = 8;

        public float Reach = 3.6f;
        /// <summary>When set, a tap brings the camera to this station first and the part is used from there.</summary>
        public FocusStation Station;
        public Waypoint Approach;
        public bool Locked;
        public event Action Used;

        public virtual bool CanDrag => false;

        public static T Create<T>(string name, Transform parent, Vector3 position, Vector3 size) where T : Interactable
        {
            var target = new GameObject(name) { layer = Layer };
            target.transform.SetParent(parent, false);
            target.transform.localPosition = position;
            var box = target.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = true;
            return target.AddComponent<T>();
        }

        public void Tap()
        {
            if (Locked) Refuse();
            else OnTap();
        }

        protected virtual void OnTap() => RaiseUsed();
        protected void RaiseUsed() => Used?.Invoke();

        /// <summary>A locked mechanism answers with a dull knock instead of silence.</summary>
        protected virtual void Refuse() => Sounds.Play(Sound.Knock, transform.position, 0.5f);

        public virtual void DragBegin(DragInfo drag) { }
        public virtual void Drag(DragInfo drag) { }
        public virtual void DragEnd() { }
    }

    /// <summary>A close view of a mechanism. Its own collider is the "step closer" target.</summary>
    public sealed class FocusStation : Interactable
    {
        public Vector3 EyePosition;
        public Quaternion EyeRotation;
        public float FieldOfView = 50f;
        /// <summary>Can be looked at from anywhere it is seen, without walking there.</summary>
        public bool FromAfar;
        public Vector2 LookLimit = new Vector2(16f, 10f);

        public void SetView(Vector3 from, Vector3 toward)
        {
            EyePosition = from;
            EyeRotation = Quaternion.LookRotation(toward - from);
        }
    }

    /// <summary>
    /// A part that rests on notches: a ring, a drum, a mirror. It follows the finger freely, ticks past each notch
    /// and settles on the nearest when released. A tap moves it one notch, so dragging is never required.
    /// </summary>
    public sealed class StepMechanism : Interactable
    {
        public enum Grip { Drum, Disc }

        public int Steps = 8;
        public Grip HowToTurn = Grip.Drum;
        /// <summary>Radius of the surface being dragged. Keeps the stone under the finger.</summary>
        public float Radius = 0.7f;
        /// <summary>Centre of a disc grip.</summary>
        public Transform Pivot;
        /// <summary>How far a disc really reaches. Its collider is square, and the corners belong to whatever lies around it.</summary>
        public float Reaches = float.PositiveInfinity;
        /// <summary>For discs whose steps count with the clock instead of against it.</summary>
        public bool Clockwise;
        /// <summary>Shows a possibly fractional step.</summary>
        public Action<float> Present;
        public event Action<int> Stepped;

        public int Step { get; private set; }
        /// <summary>The position shown right now, between notches while moving.</summary>
        public float Value { get; private set; }

        float target, shake;
        int lastNotch;
        bool dragging, settling;

        public override bool CanDrag => true;

        /// <summary>Moves without telling anyone. Used when loading and resetting.</summary>
        public void Jump(int step)
        {
            Step = lastNotch = Normal(step);
            Value = target = Step;
            dragging = settling = false;
            Present?.Invoke(Value);
        }

        /// <summary>Turns to a step by the short way without telling anyone, for parts moved by other parts.</summary>
        public void Glide(int step)
        {
            var by = Normal(step - Step);
            if (by == 0) return;
            if (by > Steps / 2) by -= Steps;
            // A part that settles comes back to 0..Steps, so count from where it is going now.
            target = Mathf.RoundToInt(target) + by;
            Step = Normal(step);
            settling = true;
        }

        protected override void OnTap() => Commit(Mathf.RoundToInt(target) + 1);

        protected override void Refuse()
        {
            base.Refuse();
            shake = 1f;
        }

        public override void DragBegin(DragInfo drag)
        {
            if (Locked) Refuse();
            else dragging = true;
        }

        public override void Drag(DragInfo drag)
        {
            if (!dragging) return;
            float radians;
            if (HowToTurn == Grip.Drum)
            {
                // Dragging right carries the near surface right, which is counter-clockwise from above.
                radians = -drag.Delta.x / (drag.PixelsPerMetre(drag.Grab) * Radius);
            }
            else
            {
                Vector2 centre = drag.Camera.WorldToScreenPoint(Pivot.position);
                var now = drag.Position - centre;
                radians = now.magnitude < 8f ? 0f : Vector2.SignedAngle(now - drag.Delta, now) * Mathf.Deg2Rad;
                if (Clockwise) radians = -radians;
            }
            Value += radians * Steps / (Mathf.PI * 2f);
            target = Value;
            Tick();
            Present?.Invoke(Value);
        }

        public override void DragEnd()
        {
            if (!dragging) return;
            dragging = false;
            Commit(Mathf.RoundToInt(Value));
        }

        void Commit(int notch)
        {
            var before = Step;
            Step = Normal(notch);
            target = notch;
            settling = true;
            if (Step == before) return;
            RaiseUsed();
            Stepped?.Invoke(Step);
        }

        void Update()
        {
            if (!settling && shake <= 0f) return;
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 3f);
            if (settling && !dragging)
            {
                Value = Mathf.Lerp(Value, target, 1f - Mathf.Exp(-9f * Time.deltaTime));
                Tick();
                if (Mathf.Abs(Value - target) < 0.004f)
                {
                    settling = false;
                    Value = target = lastNotch = Step;
                    Sounds.Play(Sound.Settle, transform.position, 0.5f);
                }
            }
            Present?.Invoke(Value + Mathf.Sin(shake * 38f) * shake * 0.035f);
        }

        void Tick()
        {
            var notch = Mathf.RoundToInt(Value);
            if (notch == lastNotch) return;
            lastNotch = notch;
            Sounds.Play(Sound.Tick, transform.position, 0.6f);
        }

        int Normal(int step) => (step % Steps + Steps) % Steps;
    }

    /// <summary>
    /// A part that slides along a straight groove with notches, as far as its neighbours allow. A tap moves it one
    /// notch and turns round at the end, so dragging is never required.
    /// </summary>
    public sealed class SlideMechanism : Interactable
    {
        /// <summary>One notch, in world space.</summary>
        public Vector3 Axis;
        /// <summary>How far it can go from where it stands now.</summary>
        public Func<(int low, int high)> Range;
        public Action<float> Present;
        public event Action<int> Stepped;

        public int Step { get; private set; }
        public float Value { get; private set; }

        int direction = 1;
        float shake;
        bool dragging, settling;

        public override bool CanDrag => true;

        public void Jump(int step)
        {
            Step = step;
            Value = step;
            dragging = settling = false;
            Present?.Invoke(Value);
        }

        protected override void OnTap()
        {
            var (low, high) = Range();
            if (low == high)
            {
                Refuse();
                return;
            }
            if (Step + direction < low || Step + direction > high) direction = -direction;
            Commit(Step + direction);
        }

        protected override void Refuse()
        {
            base.Refuse();
            shake = 1f;
        }

        public override void DragBegin(DragInfo drag)
        {
            if (Locked) Refuse();
            else dragging = true;
        }

        public override void Drag(DragInfo drag)
        {
            if (!dragging) return;
            Vector2 along = drag.Camera.WorldToScreenPoint(drag.Grab + Axis) - drag.Camera.WorldToScreenPoint(drag.Grab);
            if (along.sqrMagnitude < 1f) return;
            var (low, high) = Range();
            var before = Mathf.RoundToInt(Value);
            Value = Mathf.Clamp(Value + Vector2.Dot(drag.Delta, along) / along.sqrMagnitude, low, high);
            if (Mathf.RoundToInt(Value) != before) Sounds.Play(Sound.Tick, transform.position, 0.6f);
            Present?.Invoke(Value);
        }

        public override void DragEnd()
        {
            if (!dragging) return;
            dragging = false;
            Commit(Mathf.RoundToInt(Value));
        }

        void Commit(int step)
        {
            var before = Step;
            Step = step;
            settling = true;
            if (Step == before) return;
            RaiseUsed();
            Stepped?.Invoke(Step);
        }

        void Update()
        {
            if (!settling && shake <= 0f) return;
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 3f);
            if (settling && !dragging)
            {
                Value = Mathf.Lerp(Value, Step, 1f - Mathf.Exp(-11f * Time.deltaTime));
                if (Mathf.Abs(Value - Step) < 0.004f)
                {
                    settling = false;
                    Value = Step;
                    Sounds.Play(Sound.Settle, transform.position, 0.5f);
                }
            }
            Present?.Invoke(Value + Mathf.Sin(shake * 38f) * shake * 0.03f);
        }
    }

    /// <summary>A loose piece on a flat surface. It goes wherever the finger takes it; a tap does something else to it.</summary>
    public sealed class CarryMechanism : Interactable
    {
        /// <summary>A point on the surface, and the way it faces.</summary>
        public Vector3 SurfacePoint, SurfaceFront;
        public event Action Lifted;
        /// <summary>The finger moved it. The argument is where its origin is now, on the surface.</summary>
        public event Action<Vector3> Moved;
        public event Action<Vector3> Dropped;

        Vector3 offset, at;
        bool dragging;

        public override bool CanDrag => true;

        public override void DragBegin(DragInfo drag)
        {
            if (Locked || !Find(drag, out var point))
            {
                Refuse();
                return;
            }
            dragging = true;
            // The piece keeps the place under the finger by which it was taken.
            offset = Flatten(transform.position) - Flatten(drag.Grab);
            at = Flatten(point) + offset;
            Lifted?.Invoke();
        }

        public override void Drag(DragInfo drag)
        {
            if (!dragging || !Find(drag, out var point)) return;
            at = point + offset;
            Moved?.Invoke(at);
        }

        public override void DragEnd()
        {
            if (!dragging) return;
            dragging = false;
            Dropped?.Invoke(at);
        }

        Vector3 Flatten(Vector3 point) => point - SurfaceFront * Vector3.Dot(point - SurfacePoint, SurfaceFront);

        bool Find(DragInfo drag, out Vector3 point)
        {
            var ray = drag.Camera.ScreenPointToRay(new Vector3(drag.Position.x, drag.Position.y, 0f));
            var toward = Vector3.Dot(ray.direction, SurfaceFront);
            var distance = toward > -0.05f ? -1f : Vector3.Dot(SurfacePoint - ray.origin, SurfaceFront) / toward;
            point = ray.origin + ray.direction * distance;
            return distance > 0f;
        }
    }

    /// <summary>A lever that is pulled down, by tap or drag, and swings back.</summary>
    public sealed class LeverMechanism : Interactable
    {
        const float Trigger = 0.8f;

        public Transform Arm;
        public float Throw = 65f;
        public event Action Pulled;

        float pull;
        bool dragging, falling, fired;

        public override bool CanDrag => true;

        protected override void OnTap()
        {
            if (falling || pull > 0.2f) return;
            falling = true;
            fired = false;
        }

        public override void DragBegin(DragInfo drag)
        {
            if (Locked)
            {
                Refuse();
                return;
            }
            dragging = true;
            falling = fired = false;
        }

        public override void Drag(DragInfo drag)
        {
            if (dragging) SetPull(pull - drag.Delta.y / (drag.PixelsPerMetre(Arm.position) * 0.55f));
        }

        public override void DragEnd() => dragging = false;

        void Update()
        {
            if (dragging) return;
            if (falling)
            {
                SetPull(pull + Time.deltaTime * 3.4f);
                if (pull >= 1f) falling = false;
            }
            else if (pull > 0f) SetPull(pull - Time.deltaTime * 1.5f);
        }

        void SetPull(float value)
        {
            pull = Mathf.Clamp01(value);
            Arm.localRotation = Quaternion.AngleAxis(-pull * Throw, Vector3.right);
            if (pull < Trigger || fired || Locked) return;
            fired = true;
            Sounds.Play(Sound.Lever, transform.position);
            RaiseUsed();
            Pulled?.Invoke();
        }
    }
}
