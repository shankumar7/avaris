using System;
using System.Collections;
using System.Collections.Generic;
using Avaris.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Avaris
{
    /// <summary>
    /// The player's body and eyes: walking, looking, stepping up to mechanisms and scripted shots. What a tap
    /// means is decided by <see cref="InteractionController"/>.
    /// </summary>
    public sealed class PlayerRig : MonoBehaviour
    {
        public enum Mode { Explore, Focused, Cinematic }

        public const float EyeHeight = 1.65f;
        const float BaseFov = 62f;
        /// <summary>
        /// Degrees for a swipe across the short side of the screen, at look speed 1. Up and down turn far less than left and right:
        /// thumbs move in arcs, and nobody wants to end up staring at the sky.
        /// </summary>
        const float TurnDegrees = 200f, TiltDegrees = 90f, FocusDegrees = 62f;
        /// <summary>What is higher than this is a wall.</summary>
        const float HighestStep = 0.42f;
        const float HighestLook = -60f, LowestLook = 70f;
        /// <summary>The view turns on a little after a quick swipe: from this speed on and at most this fast, in degrees a second.</summary>
        const float CoastFrom = 50f, CoastMost = 220f;
        const int WorldMask = 1;

        public Mode State { get; private set; } = Mode.Explore;
        public FocusStation Station { get; private set; }
        public Camera Camera { get; private set; }
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public bool IsWalking => route.Count > 0;
        /// <summary>Where the last way that was walked ends.</summary>
        public Vector3 Destination { get; private set; }
        public event Action FocusChanged;
        /// <summary>The on-screen stick, -1..1 each way.</summary>
        public Vector2 Stick;
        /// <summary>Nobody walks onto ground lower than this.</summary>
        public float WaterLine = float.NegativeInfinity;

        CharacterController body;
        readonly Queue<Vector3> route = new Queue<Vector3>();
        Action onArrival;
        Vector3? finalFace;
        Vector2? turnGoal;
        float speed, stride, bob, fall, setOut;
        /// <summary>The stick as the body follows it: it gathers pace and comes to rest instead of jumping.</summary>
        Vector2 pace;
        /// <summary>The player looks around while being walked, so the way must not turn the view.</summary>
        bool lookingAway;
        /// <summary>A finger that looks around is on the screen.</summary>
        bool lookHeld;
        /// <summary>Degrees a second the view was last turned by, and how long nobody has turned it.</summary>
        float coast, sinceLook;
        bool coasting;
        bool skip;

        Vector2 lookOffset;
        float zoom = 1f, blend, blendSeconds = 0.75f;
        Vector3 shotPosition;
        Quaternion shotRotation = Quaternion.identity;
        float shotFov = BaseFov;

        void Awake()
        {
            gameObject.layer = 2; // Ignore Raycast: neither taps nor light should stop at the player.
            body = gameObject.AddComponent<CharacterController>();
            body.height = 1.7f;
            body.radius = 0.35f;
            body.center = new Vector3(0f, 0.92f, 0f);
            body.stepOffset = 0.35f;
            body.slopeLimit = 50f;
            var eyes = new GameObject("Camera") { tag = "MainCamera" };
            Camera = eyes.AddComponent<Camera>();
            Camera.nearClipPlane = 0.05f;
            Camera.farClipPlane = 900f;
            Avaris.Look.ConfigureCamera(Camera); // In full: Look is also a method here.
            eyes.AddComponent<AudioListener>();
        }

        void OnDestroy()
        {
            if (Camera) Destroy(Camera.gameObject);
        }

        public PlayerSave Capture()
        {
            var p = transform.position;
            return new PlayerSave { X = p.x, Y = p.y, Z = p.z, Yaw = Yaw, Pitch = Pitch };
        }

        public void Teleport(Vector3 position, float yaw, float pitch = 0f)
        {
            Stop();
            body.enabled = false;
            transform.position = OnGround(position);
            body.enabled = true;
            Yaw = yaw;
            Pitch = pitch;
            coasting = false;
        }

        // --- Looking

        public void Look(Vector2 pixels)
        {
            // Dragging moves the world with the finger, so the view turns the other way.
            var swipe = pixels / Mathf.Min(Screen.width, Screen.height) * Preferences.Sensitivity;
            if (Preferences.InvertY) swipe.y = -swipe.y;
            if (State == Mode.Focused)
            {
                lookOffset += new Vector2(-swipe.x, swipe.y) * FocusDegrees;
                lookOffset.x = Mathf.Clamp(lookOffset.x, -Station.LookLimit.x, Station.LookLimit.x);
                lookOffset.y = Mathf.Clamp(lookOffset.y, -Station.LookLimit.y, Station.LookLimit.y);
            }
            else if (State == Mode.Explore)
            {
                var seconds = Mathf.Max(Time.unscaledDeltaTime, 0.001f);
                // A quick swipe turns further than a slow one of the same length: quick to turn round, slow to aim.
                var quick = Mathf.Clamp01((Mathf.Abs(swipe.x) / seconds - 0.7f) / 2.3f);
                var turn = -swipe.x * TurnDegrees * (1f + 0.5f * quick);
                // A swipe that is meant to go sideways hardly tilts the view.
                var upright = Mathf.Min(1f, 1.4f * Mathf.Abs(swipe.y) / Mathf.Max(swipe.magnitude, 0.00001f));
                Yaw += turn;
                Pitch = Mathf.Clamp(Pitch + swipe.y * TiltDegrees * upright, HighestLook, LowestLook);
                coast = Mathf.Lerp(coast, turn / seconds, 0.5f);
                coasting = false;
                sinceLook = 0f;
                turnGoal = null;
                finalFace = null;
                lookingAway = true;
            }
        }

        /// <summary>A finger came down that may look around. It also stops the view where it is.</summary>
        public void LookBegin()
        {
            lookHeld = true;
            coasting = false;
            coast = 0f;
        }

        public void LookEnd()
        {
            lookHeld = false;
            coasting = State == Mode.Explore && sinceLook < 0.06f && Mathf.Abs(coast) > CoastFrom && !Preferences.ReducedMotion;
            coast = Mathf.Clamp(coast, -CoastMost, CoastMost);
        }

        void SettleView()
        {
            sinceLook += Time.deltaTime;
            if (coasting)
            {
                Yaw += coast * Time.deltaTime;
                coast *= Mathf.Exp(-9f * Time.deltaTime);
                coasting = Mathf.Abs(coast) > 4f;
            }
            // Whoever walks wants to see the way: the view comes back from the sky or the floor by itself.
            if (Preferences.LevelView && !lookHeld && sinceLook > 0.4f && (pace != Vector2.zero || IsWalking))
                Pitch = Mathf.Lerp(Pitch, Mathf.Clamp(Pitch, -6f, 12f), 1f - Mathf.Exp(-2.5f * Time.deltaTime));
        }

        public void Zoom(float factor)
        {
            if (State == Mode.Focused) zoom = Mathf.Clamp(zoom * factor, 1f, 2.2f);
        }

        // --- Walking

        public void Walk(IEnumerable<Vector3> points, Vector3? face, Action arrived = null)
        {
            if (State != Mode.Explore) return;
            route.Clear();
            var length = 0f;
            var from = transform.position;
            foreach (var point in points)
            {
                route.Enqueue(point);
                length += Vector3.Distance(from, point);
                from = point;
            }
            Destination = from;
            speed = Mathf.Lerp(3.4f, 5.4f, (length - 8f) / 20f) * Preferences.WalkSpeed;
            setOut = 0.25f;
            pace = Vector2.zero;
            lookingAway = false;
            coasting = false;
            finalFace = face;
            onArrival = arrived;
            turnGoal = null;
        }

        public void Stop()
        {
            route.Clear();
            onArrival = null;
            turnGoal = null;
            pace = Vector2.zero;
        }

        void Update()
        {
            if (State == Mode.Explore)
            {
                var keys = Vector2.ClampMagnitude(ReadMoveKeys() + Stick, 1f);
                if (keys != Vector2.zero && (IsWalking || turnGoal != null)) Stop();
                pace = Vector2.Lerp(pace, keys, 1f - Mathf.Exp((keys == Vector2.zero ? -16f : -9f) * Time.deltaTime));
                if (keys == Vector2.zero && pace.magnitude < 0.06f) pace = Vector2.zero;
                if (pace != Vector2.zero) WalkFreely(pace);
                else if (IsWalking) FollowRoute();
                else TurnTowardGoal();
                SettleView();
            }
        }

        static Vector2 ReadMoveKeys()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return Vector2.zero;
            float Axis(Key more, Key less) => (keyboard[more].isPressed ? 1f : 0f) - (keyboard[less].isPressed ? 1f : 0f);
            return Vector2.ClampMagnitude(new Vector2(Axis(Key.D, Key.A), Axis(Key.W, Key.S)), 1f);
        }

        void WalkFreely(Vector2 input)
        {
            var move = Quaternion.Euler(0f, Yaw, 0f) * new Vector3(input.x, 0f, input.y) * (4f * Preferences.WalkSpeed);
            fall = body.isGrounded ? -1f : fall - 14f * Time.deltaTime;
            var before = transform.position;
            // Beyond the dunes there is nothing to see, so the desert gently ends.
            var next = transform.position + move * Time.deltaTime;
            if (Mathf.Abs(next.x) > 42f && Mathf.Abs(next.x) > Mathf.Abs(before.x)) move.x = 0f;
            if (Mathf.Abs(next.z + 5f) > 48f && Mathf.Abs(next.z + 5f) > Mathf.Abs(before.z + 5f)) move.z = 0f;
            var stood = IsStanding;
            move = StayOnGround(move, stood);
            body.Move((move + Vector3.up * fall) * Time.deltaTime);
            if (stood && !GroundBelow(Vector3.zero))
            {
                // Over a gap between two planks the feet stay up. Past an edge, where sliding along a railing can lead, there is no step.
                body.enabled = false;
                transform.position = IsStanding ? new Vector3(transform.position.x, Mathf.Max(transform.position.y, before.y), transform.position.z) : before;
                body.enabled = true;
                fall = -1f;
            }
            CountSteps((transform.position - before).Flat().magnitude);
        }

        bool GroundBelow(Vector3 aside) => Physics.Raycast(transform.position + aside + Vector3.up, Vector3.down, out var here, 1.8f, WorldMask, QueryTriggerInteraction.Ignore) && here.point.y > WaterLine;

        /// <summary>Looks a little to every side too: a gap between two planks is not an edge.</summary>
        bool IsStanding => GroundBelow(Vector3.zero) || GroundBelow(Vector3.forward * 0.12f) || GroundBelow(Vector3.back * 0.12f) || GroundBelow(Vector3.left * 0.12f) || GroundBelow(Vector3.right * 0.12f);

        /// <summary>Nobody walks off an edge by accident: a step without ground slides along it, or is not taken.</summary>
        Vector3 StayOnGround(Vector3 move, bool stood)
        {
            bool Ground(Vector3 step) => step == Vector3.zero || Physics.Raycast(transform.position + step.normalized * 0.3f + Vector3.up, Vector3.down, out var hit, 1.8f, WorldMask, QueryTriggerInteraction.Ignore) && hit.point.y > WaterLine && hit.point.y < transform.position.y + HighestStep;
            if (Ground(move) || !stood) return move;
            Vector3 alongX = new Vector3(move.x, 0f, 0f), alongZ = new Vector3(0f, 0f, move.z);
            if (Mathf.Abs(move.x) > Mathf.Abs(move.z) && Ground(alongX)) return alongX;
            if (Ground(alongZ)) return alongZ;
            return Ground(alongX) ? alongX : Vector3.zero;
        }

        void FollowRoute()
        {
            var offset = (route.Peek() - transform.position).Flat();
            var distance = offset.magnitude;
            setOut = Mathf.MoveTowards(setOut, 1f, Time.deltaTime * 2.5f);
            var travel = speed * setOut * Time.deltaTime;
            if (route.Count == 1) travel *= Mathf.Clamp(distance / 0.9f, 0.25f, 1f); // Ease into the last step.
            // Waypoint lines are clear by design, so the body moves directly and cannot snag.
            body.enabled = false;
            if (distance <= Mathf.Max(travel, 0.02f))
            {
                transform.position = OnGround(new Vector3(route.Peek().x, transform.position.y, route.Peek().z));
                route.Dequeue();
            }
            else
            {
                transform.position = OnGround(transform.position + offset / distance * travel);
                CountSteps(travel);
                if (!lookingAway) Yaw = Mathf.MoveTowardsAngle(Yaw, Heading(offset), 130f * Time.deltaTime * Mathf.Clamp01(distance));
            }
            body.enabled = true;
            if (route.Count > 0) return;
            if (finalFace is Vector3 face)
            {
                var direction = face - (transform.position + Vector3.up * EyeHeight);
                turnGoal = new Vector2(Heading(direction), -Mathf.Atan2(direction.y, direction.Flat().magnitude) * Mathf.Rad2Deg);
            }
            var arrived = onArrival;
            onArrival = null;
            arrived?.Invoke();
        }

        void TurnTowardGoal()
        {
            if (!(turnGoal is Vector2 goal)) return;
            var ease = Preferences.ReducedMotion ? 1f : 1f - Mathf.Exp(-4f * Time.deltaTime);
            Yaw = Mathf.LerpAngle(Yaw, goal.x, ease);
            Pitch = Mathf.Lerp(Pitch, goal.y, ease);
            if (Mathf.Abs(Mathf.DeltaAngle(Yaw, goal.x)) + Mathf.Abs(Pitch - goal.y) < 0.2f) turnGoal = null;
        }

        static float Heading(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

        Vector3 OnGround(Vector3 at)
        {
            if (Physics.Raycast(at + Vector3.up * 1.2f, Vector3.down, out var hit, 8f, WorldMask, QueryTriggerInteraction.Ignore))
                at.y = hit.point.y;
            return at;
        }

        void CountSteps(float distance)
        {
            const float Stride = 1.55f;
            var before = Mathf.FloorToInt(stride / Stride);
            stride += distance;
            bob = Preferences.ReducedMotion ? 0f : Mathf.Sin(stride / Stride * Mathf.PI * 2f) * 0.022f;
            if (Mathf.FloorToInt(stride / Stride) != before) Sounds.Play(Sound.Step, transform.position, 0.25f);
        }

        // --- Mechanisms

        public void Focus(FocusStation station)
        {
            if (State == Mode.Cinematic || Station == station) return;
            Stop();
            FreezeView();
            Station = station;
            State = Mode.Focused;
            coasting = false;
            lookOffset = Vector2.zero;
            zoom = 1f;
            FocusChanged?.Invoke();
        }

        public void Unfocus()
        {
            if (State != Mode.Focused) return;
            FreezeView();
            Yaw = Camera.transform.eulerAngles.y;
            Pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, Camera.transform.eulerAngles.x), -35f, 35f);
            Station = null;
            State = Mode.Explore;
            FocusChanged?.Invoke();
        }

        /// <summary>The next view fades in from wherever the camera is now.</summary>
        void FreezeView(float seconds = 0.75f)
        {
            shotPosition = Camera.transform.position;
            shotRotation = Camera.transform.rotation;
            shotFov = Camera.fieldOfView;
            blend = 1f;
            blendSeconds = Preferences.ReducedMotion ? 0.01f : seconds;
        }

        // --- Scripted shots

        public struct Shot
        {
            public Vector3 From, To, LookFrom, LookTo;
            public float Seconds, Fov;
        }

        public void Skip() => skip = true;

        /// <summary>Plays shots, then hands the view back. With reduced motion each shot is a still.</summary>
        public IEnumerator Play(params Shot[] shots)
        {
            if (State == Mode.Focused) Unfocus();
            Stop();
            State = Mode.Cinematic;
            FocusChanged?.Invoke();
            skip = false;
            foreach (var shot in shots)
            {
                var still = Preferences.ReducedMotion;
                var length = still ? Mathf.Min(shot.Seconds, 2.2f) : shot.Seconds;
                for (var time = 0f; time < length && !skip; time += Time.deltaTime)
                {
                    var t = still ? 1f : Mathf.SmoothStep(0f, 1f, time / length);
                    var position = Vector3.Lerp(shot.From, shot.To, t);
                    Camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(Vector3.Lerp(shot.LookFrom, shot.LookTo, t) - position));
                    Camera.fieldOfView = shot.Fov > 0f ? shot.Fov : BaseFov;
                    yield return null;
                }
            }
            FreezeView(skip ? 0.3f : 1.1f);
            State = Mode.Explore;
            FocusChanged?.Invoke();
        }

        /// <summary>Looks at a place and back, to show a consequence elsewhere.</summary>
        public IEnumerator Glance(Vector3 from, Vector3 toward, float seconds, Vector3 drift = default, float fov = 50f) =>
            Play(new Shot { From = from, To = from + drift, LookFrom = toward, LookTo = toward, Seconds = seconds, Fov = fov });

        void LateUpdate()
        {
            if (State == Mode.Cinematic) return;
            var position = transform.position + Vector3.up * (EyeHeight + bob);
            var rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            var fov = BaseFov;
            if (State == Mode.Focused)
            {
                position = Station.EyePosition;
                rotation = Station.EyeRotation * Quaternion.Euler(lookOffset.y, lookOffset.x, 0f);
                fov = Station.FieldOfView / zoom;
            }
            blend = Mathf.MoveTowards(blend, 0f, Time.deltaTime / blendSeconds);
            var t = Mathf.SmoothStep(0f, 1f, blend);
            Camera.transform.SetPositionAndRotation(Vector3.Lerp(position, shotPosition, t), Quaternion.Slerp(rotation, shotRotation, t));
            Camera.fieldOfView = Mathf.Lerp(fov, shotFov, t);
        }
    }
}
