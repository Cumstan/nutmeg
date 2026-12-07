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

        public static readonly Color Cream = new(0.95f, 0.9f, 0.78f);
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

        public static Button Button(string name, Transform parent, Vector2 pos, Vector2 size,
                                    out Text label, System.Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = Red;
            var btn = go.GetComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(1f, 0.85f, 0.85f);
            colors.pressedColor = new Color(0.8f, 0.6f, 0.6f);
            btn.colors = colors;
            btn.onClick.AddListener(() => onClick());

            label = Label("Label", go.transform, 44, Cream, TextAnchor.MiddleCenter,
                          new Vector2(0.5f, 0.5f), Vector2.zero, size);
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
