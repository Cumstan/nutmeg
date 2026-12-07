using Krakatuk.Core;
using UnityEngine;

namespace Krakatuk
{
    /// <summary>World-space greybox: nutcracker jaws, nut, pressure gauge, nut timer.</summary>
    public sealed class StageView
    {
        // Layout in world units (ortho size 5 → 10 units tall).
        const float GaugeX = 4.5f, GaugeBottom = -3f, GaugeHeight = 6f, GaugeWidth = 0.6f;
        const float JawOpenY = -2.3f, JawClosedY = -0.9f;

        static readonly Color Wood = new(0.55f, 0.15f, 0.12f);
        static readonly Color GaugeBg = new(0.2f, 0.12f, 0.1f);
        static readonly Color Zone = new(0.3f, 0.75f, 0.35f);
        static readonly Color Needle = new(0.98f, 0.92f, 0.75f);

        static readonly Color[] NutColors =
        {
            new(0.75f, 0.55f, 0.3f), new(0.55f, 0.38f, 0.2f), new(0.85f, 0.72f, 0.5f),
            new(0.45f, 0.3f, 0.2f), new(0.95f, 0.75f, 0.2f),
        };

        readonly Transform root;
        readonly SpriteRenderer lowerJaw, nut, zone, needle, timer;
        readonly Transform nutTf;
        readonly Vector3 nutBaseScale;

        public StageView(Transform parent)
        {
            root = new GameObject("Stage").transform;
            root.SetParent(parent, false);

            Shapes.Rect("Body", root, Wood * 0.8f, new Vector2(3.2f, 7f), new Vector2(-1f, 0.5f), 0);
            Shapes.Rect("UpperJaw", root, Wood, new Vector2(2.6f, 0.9f), new Vector2(-1f, 1.2f), 2);
            lowerJaw = Shapes.Rect("LowerJaw", root, Wood, new Vector2(2.6f, 0.9f), new Vector2(-1f, JawOpenY), 2);
            nut = Shapes.Disc("Nut", root, NutColors[0], 1.6f, new Vector2(-1f, 0f), 1);
            nutTf = nut.transform;
            nutBaseScale = nutTf.localScale;

            Shapes.Rect("GaugeBg", root, GaugeBg, new Vector2(GaugeWidth, GaugeHeight),
                        new Vector2(GaugeX, GaugeBottom + GaugeHeight / 2f), 0);
            zone = Shapes.Rect("Zone", root, Zone, new Vector2(GaugeWidth, 1f), new Vector2(GaugeX, 0f), 1);
            needle = Shapes.Rect("Needle", root, Needle, new Vector2(GaugeWidth + 0.4f, 0.08f),
                                 new Vector2(GaugeX, GaugeBottom), 2);

            timer = Shapes.Rect("Timer", root, Needle, new Vector2(3f, 0.15f), new Vector2(-1f, -3.6f), 1);
            SetVisible(false);
        }

        public void SetVisible(bool visible) => root.gameObject.SetActive(visible);

        public void Render(GameSession s)
        {
            var meter = s.Meter;
            var nutSpec = s.CurrentNut;

            float zMin = meter.ZoneMin, zMax = meter.ZoneMax;
            zone.transform.localPosition = new Vector2(GaugeX, GaugeBottom + GaugeHeight * (zMin + zMax) / 2f);
            zone.transform.localScale = new Vector3(GaugeWidth, GaugeHeight * (zMax - zMin), 1f);
            needle.transform.localPosition = new Vector2(GaugeX, GaugeBottom + GaugeHeight * meter.Value);

            float y = Mathf.Lerp(JawOpenY, JawClosedY, meter.Value);
            lowerJaw.transform.localPosition = new Vector2(-1f, y);

            nut.color = NutColors[NutColorIndex(nutSpec.Id)];
            float squash = 1f - 0.15f * meter.Value;
            nutTf.localScale = new Vector3(nutBaseScale.x * (2f - squash), nutBaseScale.y * squash, 1f);
            float bossScale = nutSpec.IsBoss ? 1.3f : 1f;
            nutTf.localScale *= bossScale;

            bool timed = nutSpec.TimeLimit > 0f;
            timer.enabled = timed;
            if (timed)
            {
                float t = Mathf.Clamp01(s.NutTimeLeft / nutSpec.TimeLimit);
                timer.transform.localScale = new Vector3(3f * t, 0.15f, 1f);
                timer.color = Color.Lerp(new Color(0.9f, 0.3f, 0.2f), Needle, t);
            }
        }

        static int NutColorIndex(string id) => id switch
        {
            "hazel" => 0, "walnut" => 1, "almond" => 2, "coconut" => 3, _ => 4,
        };
    }
}
