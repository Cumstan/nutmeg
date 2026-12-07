using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Krakatuk
{
    /// <summary>Hover grows the button, press squashes it, release springs back. Unscaled time (works in pause).</summary>
    public sealed class UiHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        RectTransform visual;
        Selectable selectable;
        bool hover, down;
        float scale = 1f, velocity;

        public void Init(RectTransform target, Selectable owner)
        {
            visual = target;
            selectable = owner;
        }

        public void OnPointerEnter(PointerEventData e) => hover = true;
        public void OnPointerExit(PointerEventData e) { hover = false; down = false; }
        public void OnPointerDown(PointerEventData e) => down = true;
        public void OnPointerUp(PointerEventData e) => down = false;

        void OnDisable()
        {
            hover = down = false;
            scale = 1f;
            velocity = 0f;
            if (visual != null) visual.localScale = Vector3.one;
        }

        void Update()
        {
            bool active = selectable == null || selectable.interactable;
            float target = !active ? 1f : down ? 0.94f : hover ? 1.06f : 1f;
            // Critically-damped-ish spring: a little overshoot reads as "bouncy".
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            velocity += (target - scale) * 320f * dt;
            velocity *= Mathf.Exp(-22f * dt);
            scale += velocity * dt;
            visual.localScale = new Vector3(scale, scale, 1f);
        }
    }

    /// <summary>Snowflakes drifting down a UI layer. Unscaled time, so it keeps falling in pause.</summary>
    public sealed class UiSnow : MonoBehaviour
    {
        RectTransform area;
        RectTransform[] flakes;
        float[] speed, sway, phase;

        public static UiSnow Create(Transform parent, int count, float alpha = 0.8f)
        {
            var go = new GameObject("Snow", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var snow = go.AddComponent<UiSnow>();
            snow.Build(count, alpha);
            return snow;
        }

        void Build(int count, float alpha)
        {
            area = (RectTransform)transform;
            flakes = new RectTransform[count];
            speed = new float[count];
            sway = new float[count];
            phase = new float[count];
            for (int i = 0; i < count; i++)
            {
                float size = Random.Range(6f, 18f);
                var img = Ui.Icon("Flake", transform, Shapes.Circle, Vector2.zero, size);
                img.color = new Color(1f, 1f, 1f, alpha * Random.Range(0.4f, 1f));
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
                rt.anchoredPosition = new Vector2(Random.Range(0f, 1920f), Random.Range(0f, 1200f));
                flakes[i] = rt;
                speed[i] = Random.Range(40f, 110f) * (size / 12f);
                sway[i] = Random.Range(10f, 40f);
                phase[i] = Random.Range(0f, 6.28f);
            }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float t = Time.unscaledTime;
            var size = area.rect.size;
            for (int i = 0; i < flakes.Length; i++)
            {
                var p = flakes[i].anchoredPosition;
                p.y -= speed[i] * dt;
                p.x += Mathf.Sin(t * 0.9f + phase[i]) * sway[i] * dt;
                if (p.y < -20f) { p.y = size.y + 20f; p.x = Random.Range(0f, size.x); }
                flakes[i].anchoredPosition = p;
            }
        }
    }
}
