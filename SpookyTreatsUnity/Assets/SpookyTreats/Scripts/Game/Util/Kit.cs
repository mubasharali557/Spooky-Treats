using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpookyTreats.Game
{
    /// <summary>Factory helpers that build the uGUI hierarchy in code.</summary>
    public static class Kit
    {
        public static ArtLibrary Art;
        public static Font Font;

        public static readonly Color TextCream = new Color(1f, 0.96f, 0.85f);
        public static readonly Color Orange = new Color(1f, 0.62f, 0.12f);
        public static readonly Color OutlineDark = new Color(0.16f, 0.05f, 0.24f);
        public static readonly Color GoldTop = new Color(1f, 0.95f, 0.62f);
        public static readonly Color GoldBottom = new Color(1f, 0.55f, 0.08f);

        public static RectTransform Rect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image Image(string name, Transform parent, Sprite sprite, Color? color = null, bool sliced = false, bool raycast = false)
        {
            RectTransform rt = Rect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color ?? Color.white;
            img.raycastTarget = raycast;
            if (sliced)
            {
                img.type = UnityEngine.UI.Image.Type.Sliced;
                img.fillCenter = true;
            }
            else
            {
                img.preserveAspect = false;
            }
            return img;
        }

        /// <summary>Bold label with optional vertical gradient, outline and drop shadow.</summary>
        public static Text Text(string name, Transform parent, string text, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter, float outline = 4f, Color? outlineColor = null,
            Color? gradientTop = null, Color? gradientBottom = null, bool shadow = true)
        {
            RectTransform rt = Rect(name, parent);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            // The display font is already heavy; only the built-in fallback font needs bold.
            t.fontStyle = Font != null && Font.name.Contains("Lilita") ? FontStyle.Normal : FontStyle.Bold;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = false;
            t.color = color;
            if (gradientTop.HasValue && gradientBottom.HasValue)
            {
                t.color = Color.white;
                UIGradient g = rt.gameObject.AddComponent<UIGradient>();
                g.Top = gradientTop.Value;
                g.Bottom = gradientBottom.Value;
            }
            if (outline > 0f)
            {
                Outline o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = outlineColor ?? OutlineDark;
                o.effectDistance = new Vector2(outline, -outline);
                o.useGraphicAlpha = true;
            }
            if (shadow)
            {
                Shadow s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0f, 0f, 0f, 0.55f);
                s.effectDistance = new Vector2(0f, -Mathf.Max(3f, size * 0.07f));
            }
            rt.sizeDelta = new Vector2(Mathf.Max(100f, size * Mathf.Max(1, text.Length) * 0.7f), size * 1.3f);
            return t;
        }

        /// <summary>Generic button: background image + press/hover feedback + click sound.</summary>
        public static Button Button(string name, Transform parent, Sprite sprite, Vector2 size, Action onClick, bool sliced = false)
        {
            Image img = Image(name, parent, sprite, null, sliced, true);
            img.rectTransform.sizeDelta = size;
            Button b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.None;
            Navigation nav = new Navigation();
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            img.gameObject.AddComponent<ButtonFx>();
            if (onClick != null) b.onClick.AddListener(() => onClick());
            return b;
        }

        /// <summary>Gem button with a big gold label (the reference's PLAY button style).</summary>
        public static Button GemButton(Transform parent, Sprite gem, string label, Vector2 size, Action onClick, int fontSize = 0)
        {
            Button b = Button("Btn_" + label, parent, gem, size, onClick, true);
            Text t = Text("Label", b.transform, label, fontSize > 0 ? fontSize : Mathf.RoundToInt(size.y * 0.42f), Color.white,
                TextAnchor.MiddleCenter, 4f, new Color(0.29f, 0.1f, 0.02f), GoldTop, GoldBottom);
            t.rectTransform.Stretch(0, 6, 0, 0);
            return b;
        }

        /// <summary>Round wooden button carrying an icon.</summary>
        public static Button IconButton(Transform parent, Sprite icon, float size, Action onClick)
        {
            Button b = Button("IconBtn_" + (icon != null ? icon.name : "x"), parent, Art.RoundButton, new Vector2(size, size), onClick);
            Image i = Image("Icon", b.transform, icon);
            i.rectTransform.Stretch(size * 0.2f, size * 0.2f, size * 0.2f, size * 0.18f);
            return b;
        }

        /// <summary>ON / OFF switch: a green ON gem or an orange OFF gem that flips when tapped.</summary>
        public static Button Switch(Transform parent, bool on, Action<bool> onToggle)
        {
            bool state = on;
            Button b = null;
            b = GemButton(parent, on ? Art.GemGreen : Art.GemOrange, on ? "ON" : "OFF", new Vector2(220, 104), () =>
            {
                state = !state;
                ((Image)b.targetGraphic).sprite = state ? Art.GemGreen : Art.GemOrange;
                b.GetComponentInChildren<Text>().text = state ? "ON" : "OFF";
                onToggle(state);
            }, 46);
            return b;
        }

        /// <summary>Horizontal 0..1 slider: stone trough, orange fill, gold knob. Drag or tap anywhere on it.</summary>
        public static Slider Slider(Transform parent, float value, Action<float> onChange)
        {
            RectTransform root = Rect("Slider", parent);
            root.sizeDelta = new Vector2(520, 90);
            Image back = Image("Back", root, Art.BarBack, null, true, true);
            back.rectTransform.Stretch(0, 18, 0, 18);
            RectTransform fillArea = Rect("FillArea", root).Stretch(12, 28, 12, 28);
            Image fill = Image("Fill", fillArea, Art.BarFillOrange, null, true);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(value, 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            RectTransform handleArea = Rect("HandleArea", root).Stretch(40, 0, 40, 0);
            Image handle = Image("Handle", handleArea, Art.RoundButton, null, false, true);
            handle.rectTransform.anchorMin = new Vector2(value, 0f);
            handle.rectTransform.anchorMax = new Vector2(value, 1f);
            handle.rectTransform.sizeDelta = new Vector2(90, 0);
            Image star = Image("Star", handle.transform, Art.StarOn);
            star.rectTransform.Stretch(18, 18, 18, 18);

            Slider s = root.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.transition = Selectable.Transition.None;
            s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue = 0f;
            s.maxValue = 1f;
            s.wholeNumbers = false;
            s.SetValueWithoutNotify(value);
            s.onValueChanged.AddListener(v => onChange(v));
            return s;
        }

        public static void SetIcon(Button b, Sprite icon)
        {
            Transform t = b.transform.Find("Icon");
            if (t != null) t.GetComponent<Image>().sprite = icon;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        public static string Num(int v) { return v.ToString("N0"); }

        public static Color TreatColor(int color)
        {
            if (color < 0 || color >= CandyPainter.Theme.Length) return new Color(1f, 0.9f, 0.6f);
            return CandyPainter.Theme[color];
        }
    }

    /// <summary>Squash on press, swell on hover, click sound. Works for any Selectable.</summary>
    public class ButtonFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public bool Breathe;
        public bool Silent;
        bool pressed, hover;
        float scale = 1f;
        Selectable sel;

        void Awake() { sel = GetComponent<Selectable>(); }

        public void OnPointerDown(PointerEventData e) { pressed = true; }
        public void OnPointerUp(PointerEventData e) { pressed = false; }
        public void OnPointerEnter(PointerEventData e) { hover = true; }
        public void OnPointerExit(PointerEventData e) { hover = false; pressed = false; }

        public void OnPointerClick(PointerEventData e)
        {
            if (Silent || (sel != null && !sel.interactable)) return;
            if (GameApp.I != null && GameApp.I.Audio != null) GameApp.I.Audio.Play(Sfx.Button);
        }

        void OnDisable()
        {
            pressed = hover = false;
            scale = 1f;
            transform.localScale = Vector3.one;
        }

        void Update()
        {
            bool enabledSel = sel == null || sel.interactable;
            float target = !enabledSel ? 1f : pressed ? 0.9f : hover ? 1.06f : 1f;
            if (Breathe && !pressed && !GameApp.LowFx) target *= 1f + Mathf.Sin(Time.unscaledTime * 3.2f) * 0.035f;
            // Settled: leave the transform alone (writing it every frame would rebuild the canvas every frame).
            if (Mathf.Abs(scale - target) < 0.0005f) return;
            scale = Mathf.Lerp(scale, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 18f));
            if (Mathf.Abs(scale - target) < 0.0005f) scale = target;
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }

    /// <summary>Vertical colour gradient for any uGUI graphic (used for the candy-coloured titles).</summary>
    public class UIGradient : BaseMeshEffect
    {
        public Color Top = Color.white;
        public Color Bottom = Color.black;
        static readonly List<UIVertex> verts = new List<UIVertex>();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            verts.Clear();
            vh.GetUIVertexStream(verts);
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < verts.Count; i++)
            {
                float y = verts[i].position.y;
                if (y < min) min = y;
                if (y > max) max = y;
            }
            float h = Mathf.Max(0.001f, max - min);
            for (int i = 0; i < verts.Count; i++)
            {
                UIVertex v = verts[i];
                Color c = Color.Lerp(Bottom, Top, (v.position.y - min) / h);
                Color baseC = v.color;
                v.color = c * baseC;
                verts[i] = v;
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(verts);
        }
    }

    /// <summary>Keeps a RectTransform inside the device safe area (notches, rounded corners).</summary>
    public class SafeAreaFitter : MonoBehaviour
    {
        Rect last;
        Canvas canvas;
        RectTransform rt;

        void Awake()
        {
            rt = (RectTransform)transform;
            canvas = GetComponentInParent<Canvas>();
        }

        void Update()
        {
            if (canvas == null) return;
            Rect safe = Screen.safeArea;
            if (safe == last) return;
            last = safe;
            float scale = Mathf.Max(0.0001f, canvas.scaleFactor);
            float bottom = safe.yMin / scale;
            float top = (Screen.height - safe.yMax) / scale;
            rt.offsetMin = new Vector2(rt.offsetMin.x, bottom);
            rt.offsetMax = new Vector2(rt.offsetMax.x, -top);
        }
    }
}
