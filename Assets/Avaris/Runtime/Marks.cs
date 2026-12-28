using System;
using System.Collections.Generic;
using UnityEngine;

namespace Avaris
{
    /// <summary>A ring on the ground that shows where a tap leads. It closes and is gone.</summary>
    public sealed class GroundMark : MonoBehaviour
    {
        const float Seconds = 0.9f;
        float left;

        public static GroundMark Create(Transform parent)
        {
            var ring = new MeshBuilder().At(Vector3.zero, Quaternion.Euler(90f, 0f, 0f)).Of(Surface.Light).Ring(Vector3.zero, 0.42f, 0.5f, 0.02f, 28).Create("Ground mark", parent);
            var mark = ring.AddComponent<GroundMark>();
            ring.SetActive(false);
            return mark;
        }

        public void Show(Vector3 at)
        {
            var ground = Physics.Raycast(at + Vector3.up, Vector3.down, out var hit, 3f, 1, QueryTriggerInteraction.Ignore) ? hit.point : at;
            transform.position = ground + Vector3.up * 0.03f;
            left = Seconds;
            Shape();
            gameObject.SetActive(true);
        }

        void Update()
        {
            left -= Time.deltaTime;
            if (left <= 0f) gameObject.SetActive(false);
            else Shape();
        }

        void Shape() => transform.localScale = Vector3.one * (Preferences.ReducedMotion ? 1f : 0.35f + 0.65f * left / Seconds);
    }

    /// <summary>A thin upright line of light over something that has not been found, to be seen from far away.</summary>
    public sealed class FoundLine : MonoBehaviour
    {
        const float Every = 0.4f;
        LineRenderer line;
        Func<bool> done;
        float wait;

        public static FoundLine Create(Transform parent)
        {
            var mark = new GameObject("Found line").AddComponent<FoundLine>();
            mark.transform.SetParent(parent, false);
            mark.line = mark.gameObject.AddComponent<LineRenderer>();
            mark.line.sharedMaterial = Palette.Current.beam;
            mark.line.widthMultiplier = 0.16f;
            mark.line.startColor = new Color(1f, 0.86f, 0.55f, 0.9f);
            mark.line.endColor = new Color(1f, 0.86f, 0.55f, 0.15f);
            mark.line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mark.line.positionCount = 2;
            return mark;
        }

        /// <param name="found">Asked now and then: whether the line has done its work.</param>
        public void Show(Vector3 at, Func<bool> found)
        {
            done = found;
            wait = Every;
            // It begins above the thing itself, so that it does not stand in front of what there is to read.
            line.SetPosition(0, at + Vector3.up * 0.9f);
            line.SetPosition(1, at + Vector3.up * 30f);
            gameObject.SetActive(true);
        }

        void Update()
        {
            wait -= Time.deltaTime;
            if (wait > 0f) return;
            wait = Every;
            if (done()) gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// For players who find it hard to see what can be moved: a small mark on everything that a tap would reach from
    /// here. Things that are hidden on purpose stay hidden.
    /// </summary>
    public sealed class TouchMarkers : MonoBehaviour
    {
        const float Far = 15f, Every = 0.3f;

        readonly List<Interactable> found = new List<Interactable>();
        readonly List<Vector2> points = new List<Vector2>();
        LevelScene level;
        Hud hud;
        float wait;
        bool showing;

        public void Begin(LevelScene newLevel, Hud newHud)
        {
            level = newLevel;
            hud = newHud;
        }

        void Update()
        {
            var player = level.Player;
            if (!Preferences.Markers || !level.Interaction.Active || player.State == PlayerRig.Mode.Cinematic)
            {
                if (showing) Clear();
                return;
            }
            wait -= Time.unscaledDeltaTime;
            if (wait <= 0f)
            {
                wait = Every;
                Look(player);
            }
            points.Clear();
            foreach (var part in found)
                if (part && OnScreen(player.Camera, part, out var at)) points.Add(at);
            hud.ShowMarks(points);
            showing = points.Count > 0;
        }

        void OnDestroy()
        {
            if (hud != null) Clear();
        }

        void Clear()
        {
            found.Clear();
            points.Clear();
            hud.ShowMarks(points);
            showing = false;
        }

        void Look(PlayerRig player)
        {
            found.Clear();
            foreach (var part in level.GetComponentsInChildren<Interactable>())
            {
                if (part is Pickup || part.Locked || part.Station != player.Station || part == player.Station) continue;
                if (part is FocusStation && player.State == PlayerRig.Mode.Focused) continue;
                if (Vector3.Distance(part.transform.position, player.Camera.transform.position) > Far) continue;
                // Only what a finger would really reach: nothing behind a wall.
                if (OnScreen(player.Camera, part, out var at) && level.Interaction.Pick(at, out var hit, out _) && hit == part) found.Add(part);
            }
        }

        static bool OnScreen(Camera camera, Interactable part, out Vector2 at)
        {
            var point = camera.WorldToScreenPoint(part.transform.position);
            at = point;
            return point.z > 0.2f && point.x > 0f && point.y > 0f && point.x < Screen.width && point.y < Screen.height;
        }
    }
}
