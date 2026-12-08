using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Krakatuk
{
    /// <summary>Builds uGUI elements from code. Font: Inter (OFL 1.1, covers Kazakh Cyrillic).</summary>
    public static class Ui
    {
        // The built-in LegacyRuntime font renders nothing on WebGL, so ship a real TTF.
        static Font font;
        public static Font MainFont => font ??= Resources.Load<Font>("Fonts/Inter-SemiBold")
                                            ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        static Font titleFont;
        /// <summary>Festive display font (Lobster, OFL 1.1): ru/kk/en letters, no symbol glyphs (♥ ◆ ●).</summary>
        public static Font TitleFont => titleFont ??= Resources.Load<Font>("Fonts/Lobster-Regular") ?? MainFont;

        static Font noticeFont;
        /// <summary>Yeseva One: festive but readable. Pop-ups, banners and HUD numbers. No U+2212, see Notice().</summary>
        public static Font NoticeFont => noticeFont ??= Resources.Load<Font>("Fonts/YesevaOne-Regular") ?? TitleFont;

        /// <summary>Yeseva has no minus sign; swap it for an en dash.</summary>
        public static string Notice(string s)
        {
            if (s == null) return null;
            s = s.Replace('\u2212', '\u2013');
            // No \u2665 \u2248 \u2194 \u25c6 in Yeseva either: the boost icons in the HUD carry that meaning.
            foreach (var g in new[] { "\u2665", "\u2248", "\u2194", "\u25c6" }) s = s.Replace(g + " ", "").Replace(g, "");
            return s;
        }

        public static readonly Color Cream = new(0.95f, 0.9f, 0.78f);
        public static readonly Color Paper = new(0.97f, 0.92f, 0.82f);
        public static readonly Color Ink = new(0.23f, 0.14f, 0.09f);
        public static readonly Color DeepRed = new(0.5f, 0.07f, 0.1f);
        public static readonly Color Gold = new(0.91f, 0.7f, 0.23f);
        public static readonly Color Red = new(0.7f, 0.13f, 0.16f);
        public static readonly Color Shade = new(0.08f, 0.04f, 0.05f, 0.85f);

        public static Canvas Canvas(Transform parent)
        {
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(parent, false);
            }
            return canvas;
        }

        public static RectTransform Panel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            Stretch(rt);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = color.a > 0f;
            return rt;
        }

        public static Text Title(string name, Transform parent, int size, Color color,
                                 TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box)
        {
            var t = Label(name, parent, size, color, align, anchor, pos, box);
            t.font = TitleFont;
            var shadow = t.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.25f, 0.05f, 0.05f, 0.8f);
            shadow.effectDistance = new Vector2(3f, -4f);
            return t;
        }

        public static Text Label(string name, Transform parent, int size, Color color,
                                 TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            var t = go.GetComponent<Text>();
            t.font = MainFont;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            go.GetComponent<Outline>().effectColor = new Color(0, 0, 0, 0.6f);
            return t;
        }

        static Sprite rounded;
        /// <summary>White rounded rectangle, 9-sliced: panels and buttons get soft corners.</summary>
        public static Sprite Rounded => rounded ??= MakeRounded(64, 22);

        static Sprite MakeRounded(int px, int radius)
        {
            var tex = new Texture2D(px, px, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[px * px];
            for (int y = 0; y < px; y++)
            for (int x = 0; x < px; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(radius - (x + 0.5f), x + 0.5f - (px - radius)));
                float dy = Mathf.Max(0f, Mathf.Max(radius - (y + 0.5f), y + 0.5f - (px - radius)));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                pixels[y * px + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(radius - d + 0.5f) * 255));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, px, px), new Vector2(0.5f, 0.5f), 100f, 0,
                                 SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        /// <summary>Rounded box: a dark outline, a gold border and the fill.</summary>
        public static Image Box(string name, Transform parent, Vector2 pos, Vector2 size, Color fill,
                                Color border, float borderWidth = 6f, Vector2? anchor = null)
        {
            var outline = RoundedImage(name, parent, pos, size, new Color(0.12f, 0.05f, 0.04f, 0.9f), anchor);
            var gold = RoundedImage("Border", outline.transform, Vector2.zero, size - Vector2.one * 4f, border);
            var inner = RoundedImage("Fill", gold.transform, Vector2.zero, size - Vector2.one * (4f + 2f * borderWidth), fill);
            outline.raycastTarget = false;
            gold.raycastTarget = false;
            inner.raycastTarget = false;
            return inner;
        }

        public static Image RoundedImage(string name, Transform parent, Vector2 pos, Vector2 size, Color color, Vector2? anchor = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor ?? new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = Rounded;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.6f;
            img.color = color;
            return img;
        }

        public static Image Icon(string name, Transform parent, Sprite sprite, Vector2 pos, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = Vector2.one * size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Single-line text field on a cream rounded plate.</summary>
        public static InputField Input(string name, Transform parent, Vector2 pos, Vector2 size, int fontSize, int limit, out Text placeholder)
        {
            var c = new Vector2(0.5f, 0.5f);
            var plate = RoundedImage(name, parent, pos, size, new Color(1f, 0.97f, 0.9f));
            plate.raycastTarget = true;
            var text = Label("Text", plate.transform, fontSize, Ink, TextAnchor.MiddleCenter, c, Vector2.zero, size - new Vector2(40f, 8f));
            text.GetComponent<Outline>().enabled = false;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            placeholder = Label("Placeholder", plate.transform, fontSize, new Color(0.3f, 0.2f, 0.15f, 0.45f), TextAnchor.MiddleCenter, c, Vector2.zero, size - new Vector2(40f, 8f));
            placeholder.GetComponent<Outline>().enabled = false;
            var input = plate.gameObject.AddComponent<InputField>();
            input.targetGraphic = plate;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.characterLimit = limit;
            input.lineType = InputField.LineType.SingleLine;
            return input;
        }

        /// <summary>Festive button: shadow, gold rim, red fill with a gloss strip, Lobster label, hover/press bounce.</summary>
        public static Button Button(string name, Transform parent, Vector2 pos, Vector2 size,
                                    out Text label, System.Action onClick, bool primary = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var hit = go.GetComponent<Image>();
            hit.color = Color.clear;   // invisible hit area; the visuals live in a child that scales

            var visual = new GameObject("Visual", typeof(RectTransform)).transform as RectTransform;
            visual.SetParent(rt, false);
            visual.anchorMin = visual.anchorMax = visual.pivot = new Vector2(0.5f, 0.5f);
            visual.sizeDelta = size;

            RoundedImage("Shadow", visual, new Vector2(0f, -7f), size, new Color(0f, 0f, 0f, 0.45f)).raycastTarget = false;
            var fill = Box("Face", visual, Vector2.zero, size, primary ? Red : DeepRed, Gold, 5f);
            var gloss = RoundedImage("Gloss", fill.transform, new Vector2(0f, size.y * 0.2f),
                                     new Vector2(size.x - 40f, size.y * 0.28f), new Color(1f, 1f, 1f, 0.12f));
            gloss.raycastTarget = false;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = fill;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.15f, 1.05f, 1f);
            colors.pressedColor = new Color(0.8f, 0.65f, 0.65f);
            colors.disabledColor = new Color(0.55f, 0.5f, 0.5f, 0.85f);
            colors.colorMultiplier = 1.2f;
            btn.colors = colors;
            btn.onClick.AddListener(() => onClick());
            go.AddComponent<UiHover>().Init(visual, btn);

            label = Label("Label", visual, 44, Cream, TextAnchor.MiddleCenter,
                          new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), size - new Vector2(30f, 0f));
            label.font = TitleFont;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 18;
            // Cap by height so the fit picks one line at a smaller size over two big lines.
            label.resizeTextMaxSize = Mathf.Min(52, Mathf.RoundToInt(size.y * 0.42f));
            return btn;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
