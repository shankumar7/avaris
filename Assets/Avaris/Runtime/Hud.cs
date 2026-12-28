using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Avaris.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Avaris
{
    /// <summary>Draws an Avarian sign as an icon, from the same strokes that are carved in the world.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlyphGraphic : MaskableGraphic
    {
        string glyph;

        public string Glyph
        {
            set
            {
                glyph = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (string.IsNullOrEmpty(glyph)) return;
            var rect = rectTransform.rect;
            var scale = Mathf.Min(rect.width, rect.height) * 0.5f;
            Vector2 Place(System.Numerics.Vector2 p) => rect.center + new Vector2(p.X, p.Y) * scale;
            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
            {
                var first = mesh.currentVertCount;
                foreach (var corner in new[] { a, b, c, d }) mesh.AddVert(corner, color, Vector2.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first, first + 2, first + 3);
            }
            foreach (var stroke in Glyphs.Strokes(glyph))
            {
                if (stroke.DotRadius > 0f)
                {
                    var centre = Place(stroke.Points[0]);
                    var r = stroke.DotRadius * scale;
                    Quad(centre + Vector2.left * r, centre + Vector2.up * r, centre + Vector2.right * r, centre + Vector2.down * r);
                    continue;
                }
                for (var i = 0; i < stroke.Points.Length - 1; i++)
                {
                    Vector2 a = Place(stroke.Points[i]), b = Place(stroke.Points[i + 1]);
                    var along = (b - a).normalized * (scale * 0.06f);
                    var side = new Vector2(-along.y, along.x);
                    Quad(a - along + side, b + along + side, b + along - side, a - along - side);
                }
            }
        }
    }

    /// <summary>
    /// A stick for walking. It appears faintly in the lower left corner and answers to the finger that touched it,
    /// whatever the other fingers do.
    /// </summary>
    public sealed class Joystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, ICancelHandler
    {
        const float Reach = 74f, Rest = 0.14f;

        public Vector2 Value { get; private set; }

        /// <summary>The corner that belongs to the stick. A thumb that misses the ring moves the stick there, and nothing in the world is tapped.</summary>
        const float Corner = 310f, Radius = 104f, Home = 150f;

        RectTransform zone, area, knob;
        CanvasGroup group;
        int? finger;

        public static Joystick Create(Transform parent)
        {
            RectTransform Circle(string label, Transform under, Vector2 centre, float radius, string glyph, float alpha)
            {
                var rect = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(under, false);
                rect.anchorMin = rect.anchorMax = under == parent ? Vector2.zero : Vector2.one * 0.5f;
                rect.sizeDelta = Vector2.one * radius * 2f;
                rect.anchoredPosition = centre;
                var graphic = rect.gameObject.AddComponent<GlyphGraphic>();
                graphic.Glyph = glyph;
                graphic.color = new Color(0.97f, 0.92f, 0.82f, alpha);
                graphic.raycastTarget = false;
                return rect;
            }
            var zone = new GameObject("Joystick", typeof(RectTransform)).GetComponent<RectTransform>();
            zone.SetParent(parent, false);
            zone.sizeDelta = Vector2.one * Corner;
            zone.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.004f); // Takes the finger. Unseen, but not left out by the canvas.
            var area = Circle("Ring", zone, Vector2.zero, Radius, "ring", 0.75f);
            var stick = zone.gameObject.AddComponent<Joystick>();
            stick.zone = zone;
            stick.area = area;
            stick.group = area.gameObject.AddComponent<CanvasGroup>();
            stick.group.blocksRaycasts = false;
            stick.knob = Circle("Knob", area, Vector2.zero, 40f, "knob", 1f);
            stick.Settle();
            return stick;
        }

        /// <summary>Puts the stick into its corner, left or right, with nobody holding it.</summary>
        public void Settle()
        {
            var right = Preferences.StickOnRight;
            zone.anchorMin = zone.anchorMax = new Vector2(right ? 1f : 0f, 0f);
            zone.anchoredPosition = new Vector2(right ? -Corner : Corner, Corner) * 0.5f;
            Release();
        }

        /// <summary>Where the ring rests, from the middle of the corner.</summary>
        static Vector2 Rested => new Vector2(Preferences.StickOnRight ? Corner * 0.5f - Home : Home - Corner * 0.5f, Home - Corner * 0.5f);

        public void OnPointerDown(PointerEventData touch)
        {
            if (finger != null) return;
            finger = touch.pointerId;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(zone, touch.position, touch.pressEventCamera, out var point);
            if ((point - Rested).magnitude > Radius)
            {
                // Beside the ring: the ring comes to the thumb, as far as it stays in its corner.
                const float Room = Corner * 0.5f - Radius;
                area.anchoredPosition = new Vector2(Mathf.Clamp(point.x, -Room, Room), Mathf.Clamp(point.y, -Room, Room));
            }
            OnDrag(touch);
        }

        public void OnDrag(PointerEventData touch)
        {
            if (finger != touch.pointerId) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, touch.position, touch.pressEventCamera, out var point);
            Move(Vector2.ClampMagnitude(point / Reach, 1f));
        }

        public void OnPointerUp(PointerEventData touch)
        {
            if (finger == touch.pointerId) Release();
        }

        public void OnCancel(BaseEventData _) => Release();

        void OnApplicationPause(bool paused)
        {
            if (paused) Release();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) Release();
        }

        /// <summary>Hiding the stick, for example by opening a panel, also lets go of it.</summary>
        void OnDisable() => Release();

        void Release()
        {
            finger = null;
            area.anchoredPosition = Rested;
            Move(Vector2.zero);
        }

        /// <summary>A thumb that points nearly straight up or down means straight ahead or back.</summary>
        static Vector2 Straighten(Vector2 value)
        {
            var aside = Mathf.Abs(value.x) - 0.2f * Mathf.Abs(value.y);
            return new Vector2(aside <= 0f ? 0f : Mathf.Sign(value.x) * Mathf.Min(Mathf.Abs(value.x), aside * 1.25f), value.y);
        }

        void Move(Vector2 value)
        {
            Value = value.magnitude < Rest ? Vector2.zero : Straighten(value);
            knob.anchoredPosition = value * Reach;
            group.alpha = finger != null ? 0.85f : 0.4f;
        }
    }

    /// <summary>The whole interface: quiet corner buttons, captions, and one kind of panel for every menu.</summary>
    public sealed class Hud : MonoBehaviour
    {
        static readonly Color Ink = new Color(0.97f, 0.92f, 0.82f);
        static readonly Color Panel = new Color(0.055f, 0.05f, 0.063f, 0.82f);

        public event Action BackPressed, HintPressed, PausePressed, NotesPressed, PicturePressed;
        public bool PanelOpen => panel != null;

        /// <summary>The on-screen stick, -1..1 each way. Zero while it is hidden.</summary>
        public Vector2 Stick => stick.isActiveAndEnabled ? stick.Value : Vector2.zero;

        public bool ClueOpen => clueWanted;

        RectTransform safe, inventory, marks, clueBox, nextBox;
        Text clueWords, nextWords;
        float clueTop;
        bool clueWanted, nextWanted, controls;
        Coroutine nextRoutine;
        readonly List<GlyphGraphic> markPool = new List<GlyphGraphic>();
        Canvas canvas;
        Action back;
        Joystick stick;
        bool walking;
        GameObject backButton, hintButton, pauseButton, notesButton, pictureButton, panel, shade;
        Text caption;
        CanvasGroup captionGroup;
        RectTransform captionBox, captionPlate;
        Rect shownSafeArea;
        float shownSafeWidth;
        float inventoryWidth;
        readonly List<string> inventoryItems = new List<string>();
        Coroutine captionRoutine;

        public static Hud Create(Transform parent)
        {
            var root = new GameObject("Interface");
            root.transform.SetParent(parent, false);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 1f;
            root.AddComponent<GraphicRaycaster>();
            if (EventSystem.current == null)
            {
                var events = new GameObject("Event System").AddComponent<EventSystem>();
                events.transform.SetParent(parent, false);
                events.gameObject.AddComponent<InputSystemUIInputModule>();
            }
            var hud = root.AddComponent<Hud>();
            hud.canvas = canvas;
            hud.Build();
            return hud;
        }

        void Build()
        {
            marks = Box("Marks", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safe = Box("Safe area", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            pauseButton = IconButton("pause", new Vector2(1f, 1f), new Vector2(-52f, -52f), () => PausePressed?.Invoke());
            hintButton = IconButton("hint", new Vector2(1f, 1f), new Vector2(-132f, -52f), () => HintPressed?.Invoke());
            notesButton = IconButton("notes", new Vector2(1f, 1f), new Vector2(-212f, -52f), () => NotesPressed?.Invoke());
            pictureButton = IconButton("picture", new Vector2(1f, 1f), new Vector2(-292f, -52f), () => PicturePressed?.Invoke());
            backButton = IconButton("back", new Vector2(0f, 1f), new Vector2(52f, -52f), () => BackPressed?.Invoke());
            inventory = Box("Inventory", safe, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-428f, 28f), new Vector2(-28f, 92f));
            stick = Joystick.Create(safe);
            Preferences.Changed += OnPreferences;

            var box = Box("Caption", safe, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-370f, 30f), new Vector2(370f, 180f));
            captionBox = box;
            captionGroup = box.gameObject.AddComponent<CanvasGroup>();
            captionGroup.blocksRaycasts = false;
            captionPlate = Box("Plate", box, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            var plate = captionPlate.gameObject.AddComponent<Image>();
            plate.color = new Color(Panel.r, Panel.g, Panel.b, 0.58f); // Words have to be readable on bright sand.
            plate.raycastTarget = false;
            caption = Label(box, "", 25, Palette.Current.body, TextAnchor.LowerCenter);
            caption.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.85f);
            captionGroup.alpha = 0f;
            clueBox = Box("Clue", safe, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            nextBox = Box("What comes next", safe, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            ShowPlayControls(false, false);
        }

        void Update()
        {
            if (Screen.width == 0) return;
            var changed = false;
            if (Screen.safeArea != shownSafeArea)
            {
                shownSafeArea = Screen.safeArea;
                safe.anchorMin = new Vector2(shownSafeArea.xMin / Screen.width, shownSafeArea.yMin / Screen.height);
                safe.anchorMax = new Vector2(shownSafeArea.xMax / Screen.width, shownSafeArea.yMax / Screen.height);
                changed = true;
            }
            if (Mathf.Abs(safe.rect.width - shownSafeWidth) > 0.5f) changed = true;
            if (!changed) return;
            shownSafeWidth = safe.rect.width;
            LayoutInventory();
            PlaceCaption();
            PlaceNext();
        }

        public void ShowPlayControls(bool playing, bool focused)
        {
            controls = playing;
            nextBox.gameObject.SetActive(playing && nextWanted);
            pauseButton.SetActive(playing);
            hintButton.SetActive(playing);
            notesButton.SetActive(playing);
            pictureButton.SetActive(playing);
            backButton.SetActive(focused);
            inventory.gameObject.SetActive(playing);
            walking = playing && !focused;
            ShowStick();
        }

        void ShowStick()
        {
            stick.gameObject.SetActive(walking && Preferences.Joystick);
            PlaceCaption();
        }

        bool stickWasRight = Preferences.StickOnRight;

        void OnPreferences()
        {
            if (stickWasRight != Preferences.StickOnRight)
            {
                stickWasRight = Preferences.StickOnRight;
                stick.Settle();
                LayoutInventory(); // It takes the other corner.
            }
            ShowStick();
        }

        void OnDestroy() => Preferences.Changed -= OnPreferences;

        public void ShowInventory(IEnumerable<string> items)
        {
            inventoryItems.Clear();
            if (items != null)
                foreach (var id in items)
                    if (Catalog.TryFindItem(id) != null) inventoryItems.Add(id);
            LayoutInventory();
            PlaceCaption();
        }

        void LayoutInventory()
        {
            foreach (Transform child in inventory) Destroy(child.gameObject);
            var count = inventoryItems.Count;
            if (count == 0)
            {
                inventoryWidth = 0f;
                Place(inventory, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 28f), new Vector2(-28f, 92f));
                return;
            }
            const float rightMargin = 28f, stickReserve = 316f;
            const float fullSize = 64f, minSize = 44f, fullGap = 8f, minGap = 4f;
            var room = safe.rect.width > 0f ? safe.rect.width : 1280f;
            var maxWidth = Mathf.Max(minSize, room - rightMargin - stickReserve);
            var size = fullSize;
            var gap = fullGap;
            if (count * size + (count - 1) * gap > maxWidth)
                gap = count > 1 ? Mathf.Max(minGap, (maxWidth - count * size) / (count - 1)) : 0f;
            if (count * size + (count - 1) * gap > maxWidth)
            {
                gap = count > 1 ? minGap : 0f;
                size = Mathf.Max(minSize, (maxWidth - (count - 1) * gap) / count);
            }
            inventoryWidth = count * size + (count - 1) * gap;
            var corner = new Vector2(Preferences.StickOnRight ? 0f : 1f, 0f);
            var from = Preferences.StickOnRight ? rightMargin : -rightMargin - inventoryWidth;
            Place(inventory, corner, corner, new Vector2(from, 28f), new Vector2(from + inventoryWidth, 28f + size));
            var margin = Mathf.Round(size * 0.2f);
            var x = -size;
            foreach (var id in inventoryItems)
            {
                var item = Catalog.FindItem(id);
                var slot = MakeButton(inventory, () => Caption($"{item.Title}. {item.Text}", 5f), new Color(0f, 0f, 0f, 0.35f));
                Place(slot, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(x, 0f), new Vector2(x + size, size));
                AddGlyph(slot, item.Glyph, margin);
                x -= size + gap;
            }
        }

        // --- Text over the world

        public void Caption(string text, float seconds = 4f)
        {
            if (text.StartsWith("[") && !Preferences.Captions) return;
            if (captionRoutine != null) StopCoroutine(captionRoutine);
            captionRoutine = StartCoroutine(ShowCaption(text, seconds));
        }

        /// <summary>An inscription stays up as long as it takes to read.</summary>
        public void Reading(string title, string text) => Caption($"<b>{title}</b>\n{text}", 4f + text.Length * 0.055f);

        /// <summary>A control lesson, shown once per playthrough of the level.</summary>
        public void Lesson(LevelSave save, string id, string text)
        {
            if (save.Flags.Add("lesson_" + id)) Caption(text, 6f);
        }

        public void ClearCaption()
        {
            if (captionRoutine != null) StopCoroutine(captionRoutine);
            captionGroup.alpha = 0f;
        }

        /// <summary>Hides everything while a picture is taken, and flashes softly afterwards.</summary>
        public void Flash() => StartCoroutine(Fade(Preferences.ReducedMotion ? 0.25f : 0.6f, 0f, 0.35f));

        /// <summary>Marks at these places on the screen, in pixels.</summary>
        public void ShowMarks(IReadOnlyList<Vector2> points)
        {
            while (markPool.Count < points.Count)
            {
                var mark = Box("Mark", marks, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero).gameObject.AddComponent<GlyphGraphic>();
                mark.Glyph = "mark";
                mark.color = new Color(1f, 0.86f, 0.45f);
                mark.raycastTarget = false;
                mark.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.9f);
                mark.rectTransform.sizeDelta = Vector2.one * 26f;
                markPool.Add(mark);
            }
            for (var i = 0; i < markPool.Count; i++)
            {
                markPool[i].gameObject.SetActive(i < points.Count);
                if (i < points.Count) markPool[i].rectTransform.anchoredPosition = points[i] / canvas.scaleFactor;
            }
        }

        IEnumerator ShowCaption(string text, float seconds)
        {
            caption.fontSize = Mathf.RoundToInt(25 * Preferences.TextScale);
            caption.text = text;
            PlaceCaption();
            for (; captionGroup.alpha < 1f; captionGroup.alpha += Time.unscaledDeltaTime * 3f) yield return null;
            yield return new WaitForSecondsRealtime(seconds);
            for (; captionGroup.alpha > 0f; captionGroup.alpha -= Time.unscaledDeltaTime * 1.5f) yield return null;
        }

        // --- Clues

        /// <summary>
        /// A strip along the bottom, while the level goes on behind it: a clue is there to be compared with what it speaks of.
        /// </summary>
        public void ShowClue(string title, string text, Option[] options)
        {
            foreach (Transform child in clueBox) Destroy(child.gameObject);
            clueWanted = true;
            var plate = clueBox.gameObject.GetComponent<Image>();
            if (plate == null) plate = clueBox.gameObject.AddComponent<Image>(); // Also stops touches reaching the world.
            plate.color = Panel;
            var edge = Box("Edge", clueBox, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -2f), Vector2.zero).gameObject.AddComponent<Image>();
            edge.color = new Color(0.84f, 0.62f, 0.27f, 0.55f);
            edge.raycastTarget = false;
            var x = -10f;
            for (var i = options.Length - 1; i >= 0; i--)
            {
                var button = MakeButton(clueBox, options[i].Action, new Color(1f, 1f, 1f, 0.07f));
                Place(button, Vector2.one, Vector2.one, new Vector2(x - ClueButton, -ClueHead + 4f), new Vector2(x, -8f));
                var label = Label(button, options[i].Label, 21, Palette.Current.body, TextAnchor.MiddleCenter);
                Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(6f, 0f), new Vector2(-6f, 0f));
                if (!options[i].IsBack) label.color = new Color(0.93f, 0.75f, 0.42f);
                Fit(label);
                x -= ClueButton + 8f;
            }
            var heading = Label(clueBox, title, 22, Palette.Current.body, TextAnchor.MiddleLeft);
            heading.color = new Color(0.93f, 0.75f, 0.42f);
            Place(heading.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(20f, -ClueHead + 4f), new Vector2(x - 4f, -8f));
            Fit(heading);
            clueWords = Label(clueBox, text, 22, Palette.Current.body, TextAnchor.UpperLeft);
            PlaceCaption();
        }

        /// <summary>Other words in the strip that is open.</summary>
        public void ChangeClue(string text)
        {
            if (!clueWanted || clueWords == null) return;
            clueWords.text = text;
            PlaceCaption();
        }

        public void HideClue()
        {
            clueWanted = false;
            clueWords = null;
            PlaceCaption();
        }

        const float ClueHead = 58f, ClueButton = 112f, ClueTallest = 230f;

        /// <summary>Between the stick and the artifacts, or above them where that is too narrow.</summary>
        void PlaceClue()
        {
            clueTop = 0f;
            clueBox.gameObject.SetActive(controls && clueWanted);
            if (!controls || !clueWanted) return;
            const float margin = 24f, stickRight = 262f, widest = 780f, narrowest = 560f;
            var room = safe.rect.width > 0f ? safe.rect.width : 1280f;
            var stickSide = stick.gameObject.activeSelf ? stickRight : margin;
            var itemSide = inventoryWidth > 0f ? 28f + inventoryWidth + 16f : margin;
            var beside = room - stickSide - itemSide >= narrowest;
            if (!beside) itemSide = margin;
            float left = Preferences.StickOnRight ? itemSide : stickSide, right = Preferences.StickOnRight ? stickSide : itemSide;
            var spare = Mathf.Max(0f, room - left - right - widest) * 0.5f;
            left += spare;
            right += spare;
            var low = beside ? 24f : 112f;
            // The width first: how high the words stand depends on it.
            Place(clueBox, Vector2.zero, Vector2.zero, new Vector2(left, low), new Vector2(room - right, low + ClueTallest));
            Place(clueWords.rectTransform, Vector2.zero, Vector2.one, new Vector2(20f, 14f), new Vector2(-20f, -ClueHead - 4f));
            clueWords.resizeTextForBestFit = false;
            var height = clueWords.preferredHeight + ClueHead + 22f;
            if (height > ClueTallest)
            {
                height = ClueTallest;
                Fit(clueWords);
            }
            Place(clueBox, Vector2.zero, Vector2.zero, new Vector2(left, low), new Vector2(room - right, low + height));
            clueTop = low + height;
        }

        /// <summary>A note at the top that says what comes next. A tap on it asks for the rest.</summary>
        public void ShowNext(string title, string text, float seconds, Action tapped)
        {
            HideNext();
            nextWanted = true;
            var button = MakeButton(nextBox, () =>
            {
                HideNext();
                tapped();
            }, new Color(Panel.r, Panel.g, Panel.b, 0.72f));
            var icon = Box("Icon", button, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, -20f), new Vector2(54f, 20f));
            AddGlyph(icon, "hint", 4f);
            nextWords = Label(button, $"<b>Next: {title}</b>\n{text}", 20, Palette.Current.body, TextAnchor.MiddleLeft);
            PlaceNext();
            nextBox.gameObject.SetActive(controls);
            nextRoutine = StartCoroutine(LetNextGo(seconds));
        }

        public void HideNext()
        {
            if (nextRoutine != null) StopCoroutine(nextRoutine);
            nextRoutine = null;
            nextWanted = false;
            nextWords = null;
            foreach (Transform child in nextBox) Destroy(child.gameObject);
            nextBox.gameObject.SetActive(false);
        }

        IEnumerator LetNextGo(float seconds)
        {
            // Only time in which it can be seen counts.
            for (var t = 0f; t < seconds; t += Time.deltaTime) yield return null;
            HideNext();
        }

        /// <summary>Between the buttons at the top, or below them on a narrow screen.</summary>
        void PlaceNext()
        {
            if (nextWords == null) return;
            var room = safe.rect.width > 0f ? safe.rect.width : 1280f;
            var between = room - 2f * 340f;
            var wide = Mathf.Min(620f, between >= 460f ? between : room - 48f);
            var top = between >= 460f ? -18f : -100f;
            Place(nextBox, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-wide * 0.5f, top - 120f), new Vector2(wide * 0.5f, top));
            Place(nextWords.rectTransform, Vector2.zero, Vector2.one, new Vector2(66f, 0f), new Vector2(-16f, 0f));
            var height = Mathf.Clamp(nextWords.preferredHeight + 22f, 64f, 150f);
            Place(nextBox, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-wide * 0.5f, top - height), new Vector2(wide * 0.5f, top));
        }

        /// <summary>
        /// At the bottom between the stick and the artifacts, or above them on a screen too narrow for that,
        /// with a plate behind that is no larger than the words.
        /// </summary>
        void PlaceCaption()
        {
            PlaceClue();
            const float width = 740f, narrowest = 600f, platePad = 22f, margin = 28f, stickRight = 254f;
            var room = safe.rect.width > 0f ? safe.rect.width : 1280f;
            var stickOn = stick.gameObject.activeSelf;
            var leftCorner = (stickOn ? stickRight : margin) + platePad;
            var rightCorner = (inventory.gameObject.activeSelf && inventoryWidth > 0f ? margin + inventoryWidth : margin) + platePad;
            // Rather a little narrower beside the stick than high above it, in the middle of the view.
            var wide = Mathf.Min(width, room - 2f * leftCorner);
            var beside = wide >= narrowest;
            if (!beside) wide = Mathf.Min(width, room - 48f);
            var low = !beside ? stickOn ? 266f : 112f : room - 2f * rightCorner >= wide ? 30f : 112f;
            if (clueTop > 0f) low = Mathf.Max(low, clueTop + 26f);
            Place(captionBox, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-wide * 0.5f, low), new Vector2(wide * 0.5f, low + 150f));
            var words = new Vector2(Mathf.Min(caption.preferredWidth, wide), caption.preferredHeight);
            Place(captionPlate, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-words.x * 0.5f - platePad, -12f), new Vector2(words.x * 0.5f + platePad, words.y + 10f));
        }

        // --- Panels

        public struct Option
        {
            /// <summary>What it says. Anything after a tab is its present value, shown quietly at the right.</summary>
            public string Label;
            public Action Action;
            /// <summary>Set for a slider from 0 to 1 instead of a button.</summary>
            public Action<float> Slide;
            public float Value;
            /// <summary>Also chosen by the Android back button and Escape.</summary>
            public bool IsBack;

            public Option(string label, Action action = null)
            {
                Label = label;
                Action = action;
                Slide = null;
                Value = 0f;
                IsBack = false;
            }

            public static Option Back(string label, Action action) => new Option(label, action) { IsBack = true };

            public static Option Slider(string label, float value, Action<float> slide) => new Option(label) { Slide = slide, Value = value };
        }

        /// <summary>Does what the panel's way back does. A panel without one stays: a choice has to be made.</summary>
        public void GoBack() => back?.Invoke();

        /// <summary>Replaces whatever panel is open. Options without an action are shown as unavailable.</summary>
        public void Open(string title, string body, params Option[] options) => Open(null, title, body, options);

        /// <summary>The same with a picture beside the text.</summary>
        public void Open(Texture picture, string title, string body, params Option[] options)
        {
            Close();
            foreach (var option in options)
                if (option.IsBack) back = option.Action;
            var rect = Box("Panel", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            panel = rect.gameObject;
            panel.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.28f); // Also stops touches reaching the world.
            var card = Box("Card", rect, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(620f, 0f));
            card.gameObject.AddComponent<Image>().color = Panel;
            var whole = ((RectTransform)transform).rect;
            var inset = safe.anchorMin.x * whole.width;
            var rightInset = (1f - safe.anchorMax.x) * whole.width;
            var bottomInset = safe.anchorMin.y * 720f;
            var topInset = (1f - safe.anchorMax.y) * 720f;
            if (picture != null)
            {
                var frame = Box("Picture", rect, Vector2.zero, Vector2.one, new Vector2(620f + 24f, 24f + bottomInset), new Vector2(-24f - rightInset, -24f - topInset));
                var image = Box("Image", frame, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<RawImage>();
                image.texture = picture;
                image.raycastTarget = false;
                var fitter = image.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio = picture.width / (float)picture.height;
            }

            var edge = Box("Edge", card, new Vector2(1f, 0f), Vector2.one, new Vector2(-2f, 0f), Vector2.zero).gameObject.AddComponent<Image>();
            edge.color = new Color(0.84f, 0.62f, 0.27f, 0.55f);
            edge.raycastTarget = false;

            var first = title == Catalog.Title; // The name of the game stands larger than the name of a page.
            var top = (first ? -146f : -122f) - topInset;
            var heading = Label(card, title, first ? 72 : 44, Palette.Current.display, TextAnchor.MiddleLeft);
            Place(heading.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(56f + inset, top + 6f), new Vector2(-32f, -34f - topInset));
            Fit(heading);
            // Rows shrink a little rather than leave the screen, but stay a comfortable touch size.
            var room = 720f + top - 24f - bottomInset;
            var row = Mathf.Clamp(room / Mathf.Max(options.Length, 1), 46f, 62f);
            if (!string.IsNullOrEmpty(body))
            {
                var words = Label(card, body, 22, Palette.Current.body, TextAnchor.UpperLeft);
                words.color = new Color(Ink.r, Ink.g, Ink.b, 0.86f);
                var width = 620f - 88f - inset;
                var settings = words.GetGenerationSettings(new Vector2(width, 0f));
                var height = words.cachedTextGeneratorForLayout.GetPreferredHeight(body, settings) / words.pixelsPerUnit + 8f;
                row = Mathf.Clamp((room - height - 18f) / Mathf.Max(options.Length, 1), 46f, 62f);
                var space = room - row * options.Length - 18f;
                if (height <= space + 1f) Place(words.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(56f + inset, top - height), new Vector2(-32f, top));
                else
                {
                    // Too long for the card: the words scroll, and are narrower to leave room for the bar.
                    var scrollSettings = words.GetGenerationSettings(new Vector2(width - ScrollBarRoom, 0f));
                    var scrollHeight = words.cachedTextGeneratorForLayout.GetPreferredHeight(body, scrollSettings) / words.pixelsPerUnit + 8f;
                    AddScroll(card, words.rectTransform, scrollHeight, new Vector2(56f + inset, top - space), new Vector2(-32f, top));
                    height = space;
                }
                top -= height + 18f;
            }
            foreach (var option in options)
            {
                if (option.Slide != null)
                {
                    var line = Box("Slider", card, new Vector2(0f, 1f), Vector2.one, new Vector2(40f + inset, top - row + 6f), new Vector2(-32f, top));
                    AddSlider(line, option);
                    top -= row;
                    continue;
                }
                var button = MakeButton(card, option.Action, new Color(1f, 1f, 1f, 0.045f));
                Place(button, new Vector2(0f, 1f), Vector2.one, new Vector2(40f + inset, top - row + 6f), new Vector2(-32f, top));
                var parts = option.Label.Split('\t');
                var label = Label(button, parts[0], 24, Palette.Current.body, TextAnchor.MiddleLeft);
                var split = 1f;
                if (parts.Length > 1)
                {
                    var value = Label(button, parts[1], 21, Palette.Current.body, TextAnchor.MiddleRight);
                    // Each side gets the room its words need.
                    split = Mathf.Clamp(label.preferredWidth / (label.preferredWidth + value.preferredWidth), 0.25f, 0.75f);
                    Place(value.rectTransform, new Vector2(split, 0f), Vector2.one, new Vector2(8f, 0f), new Vector2(-16f, 0f));
                    value.color = option.Action == null ? new Color(Ink.r, Ink.g, Ink.b, 0.38f) : new Color(0.93f, 0.75f, 0.42f);
                    Fit(value);
                }
                Place(label.rectTransform, Vector2.zero, new Vector2(split, 1f), new Vector2(16f, 0f), new Vector2(split < 1f ? 0f : -12f, 0f));
                Fit(label);
                if (option.Action == null) label.color = new Color(Ink.r, Ink.g, Ink.b, 0.38f);
                top -= row;
            }
        }

        public void Close()
        {
            if (panel != null) Destroy(panel);
            panel = null;
            back = null;
        }

        public IEnumerator Fade(float from, float to, float seconds)
        {
            if (shade == null)
            {
                shade = Box("Shade", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
                shade.AddComponent<Image>();
            }
            shade.transform.SetAsLastSibling();
            var image = shade.GetComponent<Image>();
            image.raycastTarget = true;
            for (var t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                image.color = new Color(0.055f, 0.05f, 0.063f, Mathf.Lerp(from, to, t / seconds));
                yield return null;
            }
            image.color = new Color(0.055f, 0.05f, 0.063f, to);
            image.raycastTarget = to > 0f;
        }

        // --- Parts

        static RectTransform Box(string label, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rect = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Place(rect, anchorMin, anchorMax, offsetMin, offsetMax);
            return rect;
        }

        static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        static Text Label(Transform parent, string text, int size, Font font, TextAnchor anchor)
        {
            var label = Box("Text", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = Mathf.RoundToInt(size * Preferences.TextScale);
            label.text = text;
            label.color = Ink;
            label.alignment = anchor;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.lineSpacing = 1.1f;
            label.raycastTarget = false;
            return label;
        }

        /// <summary>Long words in large text get smaller instead of spilling over their neighbours.</summary>
        static void Fit(Text label)
        {
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = label.fontSize;
            label.verticalOverflow = VerticalWrapMode.Truncate;
        }

        static RectTransform MakeButton(Transform parent, Action action, Color background)
        {
            var rect = Box("Button", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            rect.gameObject.AddComponent<Image>().color = background;
            var button = rect.gameObject.AddComponent<Button>();
            button.interactable = action != null;
            if (action != null) button.onClick.AddListener(() =>
            {
                PointerGestures.InterfaceUsed();
                action();
            });
            return rect;
        }

        const float ScrollBarRoom = 18f;

        static void AddScroll(RectTransform card, RectTransform words, float height, Vector2 low, Vector2 high)
        {
            var window = Box("Scroll", card, new Vector2(0f, 1f), Vector2.one, low, high);
            window.gameObject.AddComponent<Image>().color = Color.clear; // Takes the finger between the lines.
            window.gameObject.AddComponent<RectMask2D>();
            words.SetParent(window, false);
            words.pivot = new Vector2(0.5f, 1f);
            Place(words, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -height), new Vector2(-ScrollBarRoom, 0f));
            var track = Box("Track", window, new Vector2(1f, 0f), Vector2.one, new Vector2(-6f, 0f), Vector2.zero);
            track.gameObject.AddComponent<Image>().color = new Color(Ink.r, Ink.g, Ink.b, 0.12f);
            var handle = Box("Handle", track, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            handle.gameObject.AddComponent<Image>().color = new Color(0.84f, 0.62f, 0.27f);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            var scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = window;
            scroll.content = words;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            scroll.verticalScrollbar = bar;
            scroll.verticalNormalizedPosition = 1f;
        }

        static void AddSlider(RectTransform line, Option option)
        {
            line.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.045f);
            var words = Label(line, option.Label, 24, Palette.Current.body, TextAnchor.MiddleLeft);
            Place(words.rectTransform, Vector2.zero, new Vector2(0.36f, 1f), new Vector2(16f, 0f), Vector2.zero);
            var number = Label(line, "", 22, Palette.Current.body, TextAnchor.MiddleRight);
            Place(number.rectTransform, new Vector2(0.86f, 0f), Vector2.one, Vector2.zero, new Vector2(-14f, 0f));
            // The touch area is the full height of the row; only the bar inside it is thin.
            var area = Box("Track", line, new Vector2(0.38f, 0f), new Vector2(0.84f, 1f), Vector2.zero, Vector2.zero);
            area.gameObject.AddComponent<Image>().color = Color.clear;
            var bar = Box("Bar", area, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -3f), new Vector2(0f, 3f));
            bar.gameObject.AddComponent<Image>().color = new Color(Ink.r, Ink.g, Ink.b, 0.22f);
            // The slider stretches this to the full height of its parent, hence the bar and not the track.
            var fill = Box("Fill", bar, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fill.gameObject.AddComponent<Image>().color = new Color(0.84f, 0.62f, 0.27f);
            var knob = Box("Knob", area, Vector2.zero, new Vector2(0f, 1f), new Vector2(-9f, 12f), new Vector2(9f, -12f));
            var face = knob.gameObject.AddComponent<Image>();
            face.color = Ink;
            var slider = area.gameObject.AddComponent<Slider>();
            slider.targetGraphic = face;
            slider.fillRect = fill;
            slider.handleRect = knob;
            slider.value = option.Value;
            number.text = option.Value.ToString("P0");
            slider.onValueChanged.AddListener(value =>
            {
                number.text = value.ToString("P0");
                option.Slide(value);
            });
        }

        static void AddGlyph(Transform parent, string glyph, float margin)
        {
            var icon = Box("Glyph", parent, Vector2.zero, Vector2.one, Vector2.one * margin, Vector2.one * -margin).gameObject.AddComponent<GlyphGraphic>();
            icon.Glyph = glyph;
            icon.color = Ink;
            icon.raycastTarget = false;
        }

        GameObject IconButton(string glyph, Vector2 corner, Vector2 centre, Action action)
        {
            var rect = MakeButton(safe, action, new Color(0f, 0f, 0f, 0.22f));
            Place(rect, corner, corner, centre - Vector2.one * 32f, centre + Vector2.one * 32f);
            AddGlyph(rect, glyph, 18f);
            return rect.gameObject;
        }
    }
}
