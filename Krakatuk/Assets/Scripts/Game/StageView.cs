using Krakatuk.Core;
using UnityEngine;

namespace Krakatuk
{
    /// <summary>
    /// World-space stage: one or two nutcrackers, each with its own gauge. Visual only.
    /// Two-nutcracker levels shrink both figures and put a control label under each.
    /// </summary>
    public sealed class StageView
    {
        public const float TwoLaneHalfWidth = 7.6f;   // ScreenFit keeps this much width visible

        readonly Transform root;
        readonly NutcrackerView[] views = new NutcrackerView[2];
        readonly TextMesh[] labels = new TextMesh[2];
        int laneCount = 1;

        public StageView(Transform parent, Font font)
        {
            root = new GameObject("Stage").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < 2; i++)
            {
                views[i] = new NutcrackerView(root, "Nutcracker" + i);
                labels[i] = MakeLabel(font, "Keys" + i);
            }
            SetVisible(false);
        }

        public int LaneCount => laneCount;

        public void Configure(int lanes)
        {
            laneCount = lanes;
            if (lanes == 1)
            {
                views[0].Place(Vector2.zero, 1f);
                views[1].SetVisible(false);
            }
            else
            {
                views[0].Place(new Vector2(-3.75f, 0.4f), 0.62f);
                views[1].Place(new Vector2(3.95f, 0.4f), 0.62f);
                views[1].SetVisible(true);
            }
            for (int i = 0; i < 2; i++)
            {
                labels[i].gameObject.SetActive(lanes == 2);
                labels[i].transform.localPosition = new Vector3(i == 0 ? -4.4f : 3.3f, -3.7f, 0f);
            }
            RefreshLabels();
        }

        public void RefreshLabels()
        {
            bool touch = Application.isMobilePlatform;
            labels[0].text = Loc.T(touch ? "keys_left_touch" : "keys_left");
            labels[1].text = Loc.T(touch ? "keys_right_touch" : "keys_right");
        }

        public void SetVisible(bool visible) => root.gameObject.SetActive(visible);

        public Vector2 NutPos(int lane) => views[lane].NutWorld;

        public void Slam(int lane) => views[lane].Slam();

        public void NutDone(int lane, string id, bool cracked) => views[lane].NutDone(id, cracked);

        public void Wince(int lane) => views[lane].Wince();

        public void ApplySkin() { foreach (var v in views) v.ApplySkin(); }

        public void SetTutorial(bool on)
        {
            foreach (var v in views) v.Tutorial = on;
        }

        public void NewNut()
        {
            for (int i = 0; i < laneCount; i++) views[i].NewNut();
        }

        public void Render(GameSession s)
        {
            for (int i = 0; i < laneCount; i++) views[i].Render(s.Lanes[i]);
        }

        TextMesh MakeLabel(Font font, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var tm = go.AddComponent<TextMesh>();
            tm.font = font;
            tm.fontSize = 64;
            tm.characterSize = 0.06f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = Ui.Cream;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            mr.sortingOrder = 6;
            go.SetActive(false);
            return tm;
        }
    }

    /// <summary>One nutcracker (head + jaw split at the teeth), the nut in its mouth, its gauge, timer and hit pips.</summary>
    public sealed class NutcrackerView
    {
        // Local layout (single-nutcracker level uses scale 1 at the origin).
        const float FigureX = -2.2f, CutY = -0.2f;          // head-only nutcracker: cut = mouth line
        const float OpenDrop = 1.3f, ClosedDrop = 0.1f;     // jaw gap at gauge 0 / 1
        const float MouthWidth = 2.1f;
        const float NutSize = 0.8f;
        const float GaugeX = 4.5f, GaugeBottom = -3f, GaugeHeight = 6f, GaugeWidth = 0.6f;
        const float SlamSeconds = 0.14f, PopSeconds = 0.28f, PopDelay = 0.22f, GhostSeconds = 0.45f;

        static readonly Color GaugeBg = new(0.23f, 0.14f, 0.09f);
        static readonly Color GaugeWood = new(0.42f, 0.24f, 0.13f);
        static readonly Color GaugeWoodDark = new(0.22f, 0.11f, 0.06f);
        static readonly Color ZoneEdge = new(0.9f, 1f, 0.85f);
        const float TimerWidth = 1.8f;
        float timerY = GaugeBottom - 1.0f, timerH = 0.18f;
        static Sprite pressureRamp;

        /// <summary>Gauge well: cool and dark at the bottom, hot red near the top (too much pressure).</summary>
        static Sprite PressureRamp
        {
            get
            {
                if (pressureRamp != null) return pressureRamp;
                const int h = 64;
                var tex = new Texture2D(1, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var cold = new Color(0.16f, 0.12f, 0.14f);
                var warm = new Color(0.36f, 0.2f, 0.1f);
                var hot = new Color(0.55f, 0.12f, 0.1f);
                for (int y = 0; y < h; y++)
                {
                    float t = y / (h - 1f);
                    tex.SetPixel(0, y, t < 0.6f ? Color.Lerp(cold, warm, t / 0.6f) : Color.Lerp(warm, hot, (t - 0.6f) / 0.4f));
                }
                tex.Apply();
                return pressureRamp = Sprite.Create(tex, new Rect(0, 0, 1, h), new Vector2(0.5f, 0.5f), h);
            }
        }
        static readonly Color GaugeRim = new(0.91f, 0.7f, 0.23f);
        static readonly Color Zone = new(0.3f, 0.75f, 0.35f);
        static readonly Color ZoneHot = new(0.55f, 1f, 0.55f);
        static readonly Color Needle = new(0.98f, 0.92f, 0.75f);
        static readonly Color Mouth = new(0.3f, 0.07f, 0.07f);
        static readonly Color MouthRim = new(0.17f, 0.08f, 0.04f);   // the sprites' outline colour
        const float MouthRimWidth = 0.08f;
        static readonly Vector2 NutLocal = new(FigureX, CutY - OpenDrop / 2f);

        readonly Transform root;
        readonly SpriteRenderer head, jaw, mouth, mouthFrame, nut, ghost, zone, timer, flash, zoneGlow, fill, zoneTop, zoneBottom;
        readonly Transform needle;
        float flashStart = -10f, winceStart = -10f;

        /// <summary>Level 1 tutorial: the green zone glows as the needle approaches it.</summary>
        public bool Tutorial { get; set; }
        readonly SpriteRenderer[] pips = new SpriteRenderer[4];
        float slamUntil, popStart = -10f, ghostStart = -10f;
        Vector3 ghostBaseScale;

        public NutcrackerView(Transform parent, string name)
        {
            root = new GameObject(name).transform;
            root.SetParent(parent, false);

            var glow = Shapes.Disc("Glow", root, new Color(1f, 0.75f, 0.35f, 0.07f), 9f, new Vector2(FigureX, CutY + 1.5f), -5);
            glow.transform.localScale = new Vector3(9f, 9f, 1f);

            head = MakeSprite("Head", Skins.Head(Skins.Current), new Vector2(FigureX, CutY), 2);
            jaw = MakeSprite("Jaw", Skins.Jaw(Skins.Current), new Vector2(FigureX, CutY - OpenDrop), 1);
            ApplySkin();
            mouthFrame = Shapes.Rect("MouthFrame", root, MouthRim, new Vector2(MouthWidth + 2f * MouthRimWidth, OpenDrop), NutLocal, -2);
            mouth = Shapes.Rect("Mouth", root, Mouth, new Vector2(MouthWidth, OpenDrop), NutLocal, -1);
            if (Art.Get("mouth_inside") is { } inside)   // one dark painted interior for every skin
            {
                mouth.sprite = inside;
                mouth.color = Color.white;
                mouthUnit = new Vector2(1f / inside.bounds.size.x, 1f / inside.bounds.size.y);
            }
            if (head.sprite == null)   // no art yet: greybox blocks
            {
                head.sprite = jaw.sprite = Shapes.Square;
                head.color = jaw.color = new Color(0.55f, 0.15f, 0.12f);
                head.transform.localScale = new Vector3(2.6f, 3f, 1f);
                jaw.transform.localScale = new Vector3(2.6f, 5f, 1f);
            }

            nut = MakeSprite("Nut", Shapes.Circle, NutLocal, 0);   // behind the teeth: they bite into it
            ghost = MakeSprite("CrackedGhost", Shapes.Circle, NutLocal, 5);
            ghost.enabled = false;
            flash = MakeSprite("StarFlash", Art.Get("ui_star") ?? Shapes.Circle, NutLocal, 6);
            flash.enabled = false;

            // Gauge: an antique brass thermometer on a carved wooden plank.
            var mid = new Vector2(GaugeX, GaugeBottom + GaugeHeight / 2f);
            var frameArt = Art.Get("ui_gauge_frame");
            if (frameArt != null)
            {
                // Painted brass frame: its window (34–66 % × 15–87 % of the art) is stretched over the gauge well.
                var frame = new GameObject("GaugeFrame").AddComponent<SpriteRenderer>();
                frame.transform.SetParent(root, false);
                frame.sprite = frameArt;
                frame.sortingOrder = 4;
                var size = frameArt.bounds.size;
                float fw = GaugeWidth / 0.314f, fh = GaugeHeight / 0.718f;
                frame.transform.localScale = new Vector3(fw / size.x, fh / size.y, 1f);
                frame.transform.localPosition = mid + new Vector2(0f, (0.513f - 0.5f) * fh);
                Shapes.Rect("GaugeShadow", root, new Color(0f, 0f, 0f, 0.3f), new Vector2(fw * 0.9f, fh * 0.97f), mid + new Vector2(0.14f, -0.1f), -4);
            }
            else
            {
                Shapes.Rect("GaugeShadow", root, new Color(0f, 0f, 0f, 0.35f), new Vector2(GaugeWidth + 0.8f, GaugeHeight + 1.1f), mid + new Vector2(0.14f, -0.16f), -4);
                Shapes.Rect("GaugePlank", root, GaugeWood, new Vector2(GaugeWidth + 0.8f, GaugeHeight + 1.1f), mid, -3);
                Shapes.Rect("GaugePlankEdge", root, GaugeWoodDark, new Vector2(GaugeWidth + 0.62f, GaugeHeight + 0.92f), mid, -3).sortingOrder = -2;
                Shapes.Rect("GaugePlankInner", root, GaugeWood, new Vector2(GaugeWidth + 0.5f, GaugeHeight + 0.8f), mid, -1);
                foreach (float y in new[] { GaugeBottom - 0.3f, GaugeBottom + GaugeHeight + 0.3f })
                    foreach (float dx in new[] { -0.5f, 0.5f })
                        Shapes.Disc("Nail", root, GaugeRim, 0.12f, new Vector2(GaugeX + dx * (GaugeWidth + 0.5f) * 0.8f, y), 0);
                Shapes.Rect("GaugeRim", root, GaugeRim, new Vector2(GaugeWidth + 0.2f, GaugeHeight + 0.2f), mid, 0);
                Shapes.Disc("CapTop", root, GaugeRim, GaugeWidth + 0.34f, new Vector2(GaugeX, GaugeBottom + GaugeHeight), 0);
                Shapes.Disc("CapBottom", root, GaugeRim, GaugeWidth + 0.5f, new Vector2(GaugeX, GaugeBottom), 0);
                Shapes.Disc("Bulb", root, new Color(0.75f, 0.2f, 0.16f), GaugeWidth + 0.22f, new Vector2(GaugeX, GaugeBottom), 1);
                Shapes.Disc("BulbShine", root, new Color(1f, 1f, 1f, 0.35f), 0.16f, new Vector2(GaugeX - 0.12f, GaugeBottom + 0.12f), 4);
                Shapes.Disc("Jewel", root, new Color(0.8f, 0.12f, 0.15f), 0.2f, new Vector2(GaugeX, GaugeBottom + GaugeHeight + 0.08f), 4);
            }
            var bg = Shapes.Rect("GaugeBg", root, Color.white, new Vector2(GaugeWidth, GaugeHeight), mid, 1);
            bg.sprite = PressureRamp;
            bg.transform.localScale = new Vector3(GaugeWidth / PressureRamp.bounds.size.x, GaugeHeight / PressureRamp.bounds.size.y, 1f);
            fill = Shapes.Rect("Fill", root, new Color(1f, 0.78f, 0.35f, 0.35f), new Vector2(GaugeWidth, 0f), new Vector2(GaugeX, GaugeBottom), 2);
            zoneGlow = Shapes.Rect("ZoneGlow", root, new Color(0.6f, 1f, 0.6f, 0f), new Vector2(GaugeWidth + 1f, 1f), new Vector2(GaugeX, 0f), -1);
            zone = Shapes.Rect("Zone", root, Zone, new Vector2(GaugeWidth, 1f), new Vector2(GaugeX, 0f), 3);
            zoneTop = Shapes.Rect("ZoneTop", root, ZoneEdge, new Vector2(GaugeWidth + 0.24f, 0.06f), new Vector2(GaugeX, 0f), 4);
            zoneBottom = Shapes.Rect("ZoneBottom", root, ZoneEdge, new Vector2(GaugeWidth + 0.24f, 0.06f), new Vector2(GaugeX, 0f), 4);
            for (int i = 1; i < 10; i++)
            {
                bool major = i % 5 == 0;
                float len = major ? 0.3f : 0.16f;
                Shapes.Rect("Tick" + i, root, new Color(0.2f, 0.1f, 0.05f, 0.8f), new Vector2(len, major ? 0.05f : 0.03f),
                            new Vector2(GaugeX + GaugeWidth / 2f - len / 2f, GaugeBottom + GaugeHeight * i / 10f), 4);
            }
            Shapes.Rect("Glass", root, new Color(1f, 1f, 1f, 0.16f), new Vector2(0.09f, GaugeHeight - 0.3f),
                        mid + new Vector2(-GaugeWidth / 2f + 0.12f, 0f), 4);

            needle = new GameObject("Needle").transform;
            needle.SetParent(root, false);
            needle.localPosition = new Vector2(GaugeX, GaugeBottom);
            if (Art.Get("ui_gauge_needle") is { } needleArt)
            {
                // Painted gold pointer: tip at the gauge's right wall, jewel outside.
                float len = GaugeWidth + 1.1f, k = len / needleArt.bounds.size.x;
                var sr = new GameObject("NeedleArt").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(needle, false);
                sr.sprite = needleArt;
                sr.sortingOrder = 6;
                sr.transform.localScale = new Vector3(k, k, 1f);
                sr.transform.localPosition = new Vector2(-GaugeWidth / 2f - 0.1f + len / 2f, 0f);
            }
            else
            {
            Shapes.Rect("NeedleShadow", needle, new Color(0f, 0f, 0f, 0.35f), new Vector2(GaugeWidth + 0.5f, 0.14f), new Vector2(0.25f, -0.06f), 5);
            Shapes.Rect("NeedleBar", needle, Needle, new Vector2(GaugeWidth + 0.5f, 0.12f), new Vector2(0.2f, 0f), 6);
            var tip = Shapes.Tri("NeedleTip", needle, Needle, new Vector2(0.34f, 0.3f), new Vector2(-GaugeWidth / 2f - 0.15f, 0f), 6);
            tip.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);   // points left, into the gauge
            Shapes.Disc("NeedleRim", needle, GaugeRim, 0.34f, new Vector2(GaugeWidth / 2f + 0.48f, 0f), 6);
            Shapes.Disc("NeedleJewel", needle, new Color(0.8f, 0.12f, 0.15f), 0.22f, new Vector2(GaugeWidth / 2f + 0.48f, 0f), 7);
            }

            if (Art.Get("ui_timer_frame") is { } timerArt)
            {
                // Painted bar: its slot is 12–92.5 % × 37–62 % of the art; the gauge frame reaches lower, so the bar sits lower too.
                timerY = GaugeBottom - 1.5f;
                float tw = TimerWidth / 0.805f, k = tw / timerArt.bounds.size.x;
                timerH = timerArt.bounds.size.y * k * 0.243f;
                var bar = new GameObject("TimerFrame").AddComponent<SpriteRenderer>();
                bar.transform.SetParent(root, false);
                bar.sprite = timerArt;
                bar.sortingOrder = 3;
                bar.transform.localScale = new Vector3(k, k, 1f);
                bar.transform.localPosition = new Vector2(GaugeX - (0.5225f - 0.5f) * tw, timerY + (0.4955f - 0.5f) * timerArt.bounds.size.y * k);
                Shapes.Rect("TimerSlot", root, GaugeBg, new Vector2(TimerWidth, timerH), new Vector2(GaugeX, timerY), 1);
                if (Art.Get("ui_timer_icon") is { } icon)
                {
                    var ic = new GameObject("TimerIcon").AddComponent<SpriteRenderer>();
                    ic.transform.SetParent(root, false);
                    ic.sprite = icon;
                    ic.sortingOrder = 4;
                    float ik = 0.6f / icon.bounds.size.y;
                    ic.transform.localScale = new Vector3(ik, ik, 1f);
                    ic.transform.localPosition = new Vector2(GaugeX - tw / 2f - 0.25f, timerY);
                }
            }
            else
            {
                var tpos = new Vector2(GaugeX, timerY);
                Shapes.Rect("TimerWood", root, GaugeWoodDark, new Vector2(TimerWidth + 0.34f, 0.42f), tpos, -1);
                Shapes.Rect("TimerRim", root, GaugeRim, new Vector2(TimerWidth + 0.14f, 0.28f), tpos, 0);
                Shapes.Rect("TimerSlot", root, GaugeBg, new Vector2(TimerWidth, 0.18f), tpos, 1);
            }
            timer = Shapes.Rect("Timer", root, Needle, new Vector2(TimerWidth, timerH), new Vector2(GaugeX, timerY), 2);
            float pipY = GaugeBottom + GaugeHeight + (frameArt != null ? 1.75f : 0.45f);   // above the painted frame's holly
            for (int i = 0; i < pips.Length; i++)
                pips[i] = Shapes.Disc("Pip" + i, root, GaugeRim, 0.28f,
                                      new Vector2(GaugeX - 0.54f + i * 0.36f, pipY), 5);
        }

        public Vector2 NutWorld => root.TransformPoint(NutLocal);

        public void Place(Vector2 pos, float scale)
        {
            root.localPosition = pos;
            root.localScale = new Vector3(scale, scale, 1f);
            SetVisible(true);
        }

        public void SetVisible(bool visible) => root.gameObject.SetActive(visible);

        /// <summary>Current skin: its own sprites if any, otherwise a tint over the base art.</summary>
        public void ApplySkin()
        {
            string id = Skins.Current;
            if (Skins.Head(id) is not { } h || Skins.Jaw(id) is not { } j) return;
            head.sprite = h;
            jaw.sprite = j;
            head.color = jaw.color = Skins.Tint(id);
            mouthWidth = MouthWidth * Skins.Mouth(id);
        }

        float mouthWidth = MouthWidth;
        Vector2 mouthUnit = Vector2.one;

        public void Slam() => slamUntil = Time.time + SlamSeconds;

        /// <summary>Show the cracked version of the nut flying off, then pop the next nut in.</summary>
        public void NutDone(string id, bool cracked)
        {
            if (cracked)
            {
                flashStart = Time.time;
                var look = Art.Look(id);
                ghost.sprite = Art.CrackedSprite(id);
                ghost.color = look.Tint;
                ghostBaseScale = Vector3.one * NutSize * look.Scale;
                ghostStart = Time.time;
                ghost.enabled = true;
            }
            popStart = Time.time + (cracked ? PopDelay : 0f);
        }

        public void NewNut() => popStart = Time.time;

        public void Wince() => winceStart = Time.time;

        public void Render(Lane lane)
        {
            var spec = lane.Current;
            var meter = lane.Meter;
            float value = spec == null ? 0f : meter.Value;

            // Gauge
            zone.enabled = spec != null && !spec.IsDecoy;
            if (zone.enabled)
            {
                float zMin = meter.ZoneMin, zMax = meter.ZoneMax;
                zone.transform.localPosition = new Vector2(GaugeX, GaugeBottom + GaugeHeight * (zMin + zMax) / 2f);
                zone.transform.localScale = new Vector3(GaugeWidth, GaugeHeight * (zMax - zMin), 1f);
                zoneTop.transform.localPosition = new Vector2(GaugeX, GaugeBottom + GaugeHeight * zMax);
                zoneBottom.transform.localPosition = new Vector2(GaugeX, GaugeBottom + GaugeHeight * zMin);
                bool inZone = meter.IsHeld && value >= zMin && value <= zMax;
                float pulse = inZone ? 0.5f + 0.5f * Mathf.Sin(Time.time * 25f) : 0f;
                zone.color = Color.Lerp(Zone, ZoneHot, inZone ? 0.6f + 0.4f * pulse : 0f);

                // Tutorial halo: grows as the needle closes in, strongest inside the zone.
                float near = Tutorial && meter.IsHeld ? Mathf.Clamp01(1f - Mathf.Max(0f, zMin - value) / 0.15f) : 0f;
                if (value > zMax) near = 0f;
                zoneGlow.transform.localPosition = zone.transform.localPosition;
                zoneGlow.transform.localScale = new Vector3(GaugeWidth + 1f, GaugeHeight * (zMax - zMin) + 0.5f, 1f);
                zoneGlow.color = new Color(0.6f, 1f, 0.6f, near * (0.35f + 0.2f * Mathf.Sin(Time.time * 14f)));
            }
            zoneGlow.enabled = zone.enabled && Tutorial;
            zoneTop.enabled = zoneBottom.enabled = zone.enabled;
            fill.transform.localScale = new Vector3(GaugeWidth, GaugeHeight * value, 1f);
            fill.transform.localPosition = new Vector2(GaugeX, GaugeBottom + GaugeHeight * value / 2f);
            needle.transform.localPosition = new Vector2(GaugeX, GaugeBottom + GaugeHeight * value);

            // Good bite: a gold star bursts from the nut. Bad bite: the head jolts.
            float ft = (Time.time - flashStart) / 0.45f;
            flash.enabled = ft >= 0f && ft < 1f;
            if (flash.enabled)
            {
                float k = 1f - (1f - ft) * (1f - ft);
                flash.transform.localScale = Vector3.one * Mathf.Lerp(0.4f, 2.4f, k) / Mathf.Max(0.01f, flash.sprite.bounds.size.y);
                flash.transform.localRotation = Quaternion.Euler(0f, 0f, 120f * k);
                flash.color = new Color(1f, 0.92f, 0.55f, 1f - ft);
            }
            float wt = Time.time - winceStart;
            float wince = wt < 0.5f ? Mathf.Sin(wt * 45f) * (1f - wt / 0.5f) * 4f : 0f;
            head.transform.localRotation = jaw.transform.localRotation = Quaternion.Euler(0f, 0f, wince);

            // Jaw + mouth
            float drop = Time.time < slamUntil ? 0f : Mathf.Lerp(OpenDrop, ClosedDrop, value);
            jaw.transform.localPosition = new Vector2(FigureX, CutY - drop);
            mouth.transform.localPosition = new Vector2(FigureX, CutY - drop / 2f);
            mouth.transform.localScale = new Vector3(mouthWidth * mouthUnit.x, drop * mouthUnit.y, 1f);
            mouthFrame.transform.localPosition = mouth.transform.localPosition;
            mouthFrame.transform.localScale = new Vector3(mouthWidth + 2f * MouthRimWidth, drop, 1f);

            // Nut: squashed by the gauge, pops in after the previous one
            nut.enabled = spec != null;
            if (spec != null)
            {
                var look = Art.Look(spec.Id);
                nut.sprite = Art.NutSprite(spec.Id);
                nut.color = look.Tint;
                float pop = EaseOutBack(Mathf.Clamp01((Time.time - popStart) / PopSeconds));
                float size = NutSize * look.Scale * pop * (nut.sprite == Shapes.Circle ? 1.3f : 1f);
                // The nut sits between the teeth: centred in the gap, flattened once the gap is
                // smaller than the nut (a little overlap so the teeth bite into the shell).
                float natural = Mathf.Max(0.01f, size * nut.sprite.bounds.size.y);
                float squash = Mathf.Clamp(drop * 1.12f / natural, 0.42f, 1f);
                float bulge = 1f + (1f - squash) * 0.75f;
                nut.transform.localScale = new Vector3(size * bulge, size * squash, 1f);
                nut.transform.localPosition = new Vector2(FigureX, CutY - drop / 2f);
            }

            // Cracked ghost: drifts up, grows, fades
            if (ghost.enabled)
            {
                float t = (Time.time - ghostStart) / GhostSeconds;
                if (t >= 1f) ghost.enabled = false;
                else
                {
                    ghost.transform.localPosition = NutLocal + new Vector2(0f, t * 0.8f);
                    ghost.transform.localScale = ghostBaseScale * (1f + 0.3f * t);
                    var c = ghost.color;
                    c.a = 1f - t * t;
                    ghost.color = c;
                }
            }

            // Timer and hit pips
            bool timed = spec != null && spec.TimeLimit > 0f;
            timer.enabled = timed;
            if (timed)
            {
                float t = Mathf.Clamp01(lane.TimeLeft / spec.TimeLimit);
                timer.transform.localScale = new Vector3(TimerWidth * t, timerH, 1f);
                timer.transform.localPosition = new Vector2(GaugeX - TimerWidth * (1f - t) / 2f, timerY);
                timer.color = Color.Lerp(new Color(0.9f, 0.3f, 0.2f), Needle, t);
            }
            int need = spec != null && spec.HitsRequired > 1 ? spec.HitsRequired : 0;
            for (int i = 0; i < pips.Length; i++)
            {
                pips[i].enabled = i < need;
                pips[i].color = i < lane.Hits ? GaugeRim : new Color(1f, 1f, 1f, 0.25f);
            }
        }

        SpriteRenderer MakeSprite(string name, Sprite sprite, Vector2 pos, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        // Overshoots past 1 and settles: 0 → ~1.1 → 1.
        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
