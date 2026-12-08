using System;
using System.Collections.Generic;
using Krakatuk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Krakatuk
{
    /// <summary>
    /// Full-screen story map: round markers joined by a dotted trail. When a level unlocks, the trail
    /// to it draws itself dot by dot and the new marker pops. A marker opens a preview card:
    /// record, stars, what is new in the chapter, and Play.
    /// </summary>
    public sealed class LevelMap
    {
        const string SeenKey = "map_seen";
        const float MarkerSize = 150f, DotSize = 16f, DotStep = 34f;
        static readonly Color Locked = new(0.55f, 0.5f, 0.46f);
        static readonly Color TrailOff = new(0.35f, 0.22f, 0.16f, 0.25f);
        static readonly Color TrailOn = new(0.78f, 0.15f, 0.16f);

        // Marker centres on the map sheet, left to right, winding up and down.
        static readonly Vector2[] Spots = { new(-690f, -230f), new(-230f, 120f), new(230f, -200f), new(690f, 150f) };
        static readonly string[] Emblems = { "nut_hazel", "mini_mouse", "nut_walnut", "room_tree" };

        readonly GameObject root, preview;
        readonly IReadOnlyList<LevelSpec> levels;
        readonly AudioService audio;
        readonly Action<int> onLevel;
        readonly Sprite starOn, starOff;
        readonly List<Marker> markers = new();
        readonly List<List<Image>> trails = new();   // trails[i] joins level i+1 and i+2
        readonly MapAnim anim;
        readonly Text header, back, pvChapter, pvName, pvBest, pvNewHead, pvNew, pvPlay, pvBack;
        readonly Image[] pvStars = new Image[3];
        readonly Image pvEmblem;
        readonly Button pvPlayButton;
        int previewLevel;

        sealed class Marker
        {
            public RectTransform Root;
            public Image Fill, Emblem;
            public Text Number;
            public Image[] Stars;
            public Button Button;
        }

        public LevelMap(Transform parent, IReadOnlyList<LevelSpec> levels, AudioService audio, Action<int> onLevel)
        {
            this.levels = levels;
            this.audio = audio;
            this.onLevel = onLevel;
            starOn = Art.Get("ui_star");
            starOff = Art.Get("ui_star_empty");
            var mid = new Vector2(0.5f, 0.5f);

            // Full screen: the whole screen is the map paper, framed by a gold rule and a dark vignette.
            var panel = Ui.Panel("Map", parent, Ui.Paper);
            root = panel.gameObject;
            var sheet = panel;
            // A painted map (map_bg, 16:9) replaces the plain paper when it exists; the stamps then step aside.
            if (Art.Get("map_bg") is { } mapArt)
            {
                var img = panel.GetComponent<Image>();
                img.sprite = mapArt;
                img.color = new Color(0.6f, 0.57f, 0.55f);   // dimmed, so the markers and the trail read on top
            }
            else Decorate(sheet);
            var ribbon = Ui.Box("Ribbon", panel, new Vector2(0f, 452f), new Vector2(620f, 116f), Ui.Red, Ui.Gold, 6f);
            header = Ui.Title("Header", ribbon.transform, 62, Ui.Cream, TextAnchor.MiddleCenter, mid, new Vector2(0f, 4f), new Vector2(590f, 106f));

            // Trails first, so the markers sit on top of them.
            for (int i = 0; i + 1 < levels.Count && i + 1 < Spots.Length; i++)
            {
                var dots = new List<Image>();
                Vector2 a = Spots[i], b = Spots[i + 1];
                Vector2 ctrl = (a + b) / 2f + Vector2.Perpendicular((b - a).normalized) * (i % 2 == 0 ? 140f : -140f);
                float len = Vector2.Distance(a, ctrl) + Vector2.Distance(ctrl, b);
                int n = Mathf.Max(4, Mathf.RoundToInt(len / DotStep));
                for (int k = 1; k < n; k++)
                {
                    float t = k / (float)n;
                    var p = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * ctrl + t * t * b;
                    // Leave the dots hidden under the markers out.
                    if (Vector2.Distance(p, a) < MarkerSize * 0.55f || Vector2.Distance(p, b) < MarkerSize * 0.55f) continue;
                    dots.Add(Ui.Icon("Dot", sheet, Shapes.Circle, p, DotSize));
                }
                trails.Add(dots);
            }

            for (int i = 0; i < levels.Count && i < Spots.Length; i++)
            {
                int number = levels[i].Number;
                var m = new Marker();
                var go = new GameObject("Marker" + number, typeof(RectTransform), typeof(Image), typeof(Button));
                m.Root = (RectTransform)go.transform;
                m.Root.SetParent(sheet, false);
                m.Root.anchoredPosition = Spots[i];
                m.Root.sizeDelta = Vector2.one * MarkerSize;
                var hit = go.GetComponent<Image>();
                hit.sprite = Shapes.Circle;
                hit.color = new Color(0.12f, 0.05f, 0.04f, 0.9f);          // dark outline
                Ui.Icon("Rim", m.Root, Shapes.Circle, Vector2.zero, MarkerSize - 8f).color = Ui.Gold;
                m.Fill = Ui.Icon("Fill", m.Root, Shapes.Circle, Vector2.zero, MarkerSize - 30f);
                m.Number = Ui.Title("Number", m.Root, 70, Ui.Cream, TextAnchor.MiddleCenter, mid, new Vector2(0f, 4f), Vector2.one * MarkerSize);
                m.Emblem = Ui.Icon("Emblem", m.Root, Art.Get(Emblems[i]) ?? Shapes.Circle, new Vector2(0f, MarkerSize * 0.78f), i == 3 ? 150f : 96f);
                m.Stars = new Image[3];
                for (int k = 0; k < 3; k++)
                    m.Stars[k] = Ui.Icon("Star" + k, m.Root, starOff ?? Shapes.Circle, new Vector2((k - 1) * 46f, -MarkerSize * 0.62f - (k == 1 ? 8f : 0f)), k == 1 ? 50f : 42f);
                m.Button = go.GetComponent<Button>();
                m.Button.targetGraphic = m.Fill;
                m.Button.onClick.AddListener(() => OpenPreview(number));
                markers.Add(m);
            }

            Ui.Button("Back", panel, new Vector2(-760f, 452f), new Vector2(280f, 86f), out back, Close, primary: false);
            UiSnow.Create(panel, 36, 0.5f);

            // ---- Preview card.
            var pv = Ui.Panel("Preview", panel, new Color(0.03f, 0.01f, 0.02f, 0.7f));
            preview = pv.gameObject;
            var cardFill = Ui.Box("Card", pv, Vector2.zero, new Vector2(860f, 700f), Ui.Paper, Ui.Gold, 10f);
            var card = (RectTransform)cardFill.transform.parent.parent;
            var pr = Ui.Box("Ribbon", card, new Vector2(0f, 330f), new Vector2(640f, 116f), Ui.Red, Ui.Gold, 6f);
            pvName = Ui.Title("Name", pr.transform, 58, Ui.Cream, TextAnchor.MiddleCenter, mid, new Vector2(0f, 4f), new Vector2(610f, 106f));
            pvChapter = Ui.Label("Chapter", card, 30, Ui.DeepRed, TextAnchor.MiddleCenter, mid, new Vector2(0f, 236f), new Vector2(700f, 44f));
            pvChapter.font = Ui.NoticeFont;
            pvChapter.GetComponent<Outline>().enabled = false;
            pvEmblem = Ui.Icon("Emblem", card, Shapes.Circle, new Vector2(-270f, 110f), 170f);
            for (int k = 0; k < 3; k++)
                pvStars[k] = Ui.Icon("Star" + k, card, starOff ?? Shapes.Circle, new Vector2(60f + (k - 1) * 96f, k == 1 ? 140f : 124f), k == 1 ? 96f : 80f);
            pvBest = Ui.Label("Best", card, 32, Ui.Ink, TextAnchor.MiddleCenter, mid, new Vector2(60f, 50f), new Vector2(460f, 44f));
            pvBest.GetComponent<Outline>().enabled = false;
            Ui.RoundedImage("NewBg", card, new Vector2(0f, -88f), new Vector2(760f, 170f), new Color(0.45f, 0.25f, 0.12f, 0.1f)).raycastTarget = false;
            pvNewHead = Ui.Label("NewHead", card, 28, Ui.DeepRed, TextAnchor.UpperLeft, mid, new Vector2(0f, -30f), new Vector2(700f, 40f));
            pvNewHead.font = Ui.NoticeFont;
            pvNewHead.GetComponent<Outline>().enabled = false;
            pvNew = Ui.Label("New", card, 30, Ui.Ink, TextAnchor.UpperLeft, mid, new Vector2(0f, -100f), new Vector2(700f, 100f));
            pvNew.GetComponent<Outline>().enabled = false;
            pvPlayButton = Ui.Button("Play", card, new Vector2(110f, -260f), new Vector2(400f, 104f), out pvPlay, () =>
            {
                Hide();
                onLevel(previewLevel);
            });
            Ui.Button("Close", card, new Vector2(-220f, -260f), new Vector2(240f, 88f), out pvBack, ClosePreview, primary: false);
            var pvAnim = preview.AddComponent<PauseAnim>();
            pvAnim.Init(card);
            preview.SetActive(false);

            anim = root.AddComponent<MapAnim>();
            anim.Init(this);
            root.SetActive(false);
            Loc.Changed += Refresh;
        }

        /// <summary>
        /// The paper's look: inner gold rule, dark edges, a garland along the top, faint stamps of
        /// the story's things (nuts, gifts, the mouse, the soldier) in the empty corners, and a compass.
        /// </summary>
        static void Decorate(RectTransform sheet)
        {
            var edge = new Color(0.35f, 0.18f, 0.1f, 0.22f);
            foreach (var (pos, size) in new[]
                     {
                         (new Vector2(0f, 525f), new Vector2(1920f, 40f)), (new Vector2(0f, -525f), new Vector2(1920f, 40f)),
                         (new Vector2(-945f, 0f), new Vector2(40f, 1080f)), (new Vector2(945f, 0f), new Vector2(40f, 1080f)),
                     })
                Ui.RoundedImage("Edge", sheet, pos, size, edge).raycastTarget = false;
            foreach (var (pos, size) in new[]
                     {
                         (new Vector2(0f, 500f), new Vector2(1840f, 4f)), (new Vector2(0f, -500f), new Vector2(1840f, 4f)),
                         (new Vector2(-920f, 0f), new Vector2(4f, 1000f)), (new Vector2(920f, 0f), new Vector2(4f, 1000f)),
                     })
            {
                var line = Ui.Icon("Line", sheet, Shapes.Square, pos, 1f);
                line.preserveAspect = false;
                line.rectTransform.sizeDelta = size;
            }
            foreach (Transform line in sheet)
                if (line.name == "Line") line.GetComponent<Image>().color = new Color(0.78f, 0.58f, 0.22f, 0.8f);

            if (Art.Get("room_garland") is { } garland)
            {
                var g = Ui.Icon("Garland", sheet, garland, new Vector2(0f, 470f), 200f);
                g.preserveAspect = false;
                g.rectTransform.sizeDelta = new Vector2(1920f, 190f);
                g.color = new Color(1f, 1f, 1f, 0.9f);
            }

            // Faint sepia stamps in the empty corners of the trail.
            var ink = new Color(0.45f, 0.28f, 0.16f, 0.16f);
            (string id, Vector2 pos, float size, float rot)[] stamps =
            {
                ("nut_walnut", new Vector2(-760f, 170f), 150f, -12f),
                ("mini_gift_pink", new Vector2(-430f, -360f), 140f, 8f),
                ("mini_soldier", new Vector2(10f, -380f), 190f, 0f),
                ("nut_almond", new Vector2(40f, 250f), 120f, 20f),
                ("mini_gift_gold", new Vector2(480f, -330f), 150f, -6f),
                ("mini_mouse", new Vector2(450f, 330f), 160f, 10f),
                ("nut_coconut", new Vector2(800f, -300f), 130f, 0f),
                ("room_star", new Vector2(-470f, 330f), 120f, 14f),
            };
            foreach (var (id, pos, size, rot) in stamps)
            {
                if (Art.Get(id) is not { } sprite) continue;
                var img = Ui.Icon("Stamp", sheet, sprite, pos, size);
                img.color = ink;
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rot);
            }

            // Compass rose, bottom right: four gold points.
            var compass = new Vector2(800f, -410f);
            for (int i = 0; i < 4; i++)
            {
                var point = Ui.Icon("Compass", sheet, Shapes.Triangle, compass, 1f);
                point.preserveAspect = false;
                point.rectTransform.sizeDelta = new Vector2(34f, 90f);
                point.rectTransform.pivot = new Vector2(0.5f, 0f);
                point.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i * 90f);
                point.color = i == 0 ? Ui.Red : new Color(0.78f, 0.58f, 0.22f);
            }
            Ui.Icon("CompassHub", sheet, Shapes.Circle, compass, 26f).color = Ui.Gold;
        }

        public bool Visible => root.activeSelf;

        public void Open()
        {
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            preview.SetActive(false);
            Refresh();
            // Draw the trails to every level unlocked since the map was last seen.
            int seen = Mathf.Clamp(PlayerPrefs.GetInt(SeenKey, 1), 1, levels.Count);
            int unlocked = Mathf.Min(Progress.Unlocked, levels.Count);
            anim.Play(seen, unlocked);
            if (unlocked > seen) PlayerPrefs.SetInt(SeenKey, unlocked);
        }

        /// <summary>Esc: close the preview first, then the map.</summary>
        public void Close()
        {
            audio.Play(Sfx.Click);
            if (preview.activeSelf) { preview.SetActive(false); return; }
            Hide();
        }

        public void Hide()
        {
            preview.SetActive(false);
            root.SetActive(false);
        }

        void ClosePreview()
        {
            audio.Play(Sfx.Click);
            preview.SetActive(false);
        }

        void OpenPreview(int number)
        {
            if (!Progress.IsUnlocked(number)) { audio.Play(Sfx.Under, 0f); anim.Shake(markers[number - 1].Root); return; }
            audio.Play(Sfx.Click);
            previewLevel = number;
            FillPreview();
            preview.SetActive(true);
            preview.transform.SetAsLastSibling();
            preview.GetComponent<PauseAnim>().Open();
        }

        void FillPreview()
        {
            if (previewLevel <= 0) return;
            var level = levels[previewLevel - 1];
            int best = Progress.Best(level.Number), stars = Progress.Stars(level.Number);
            pvName.text = Loc.T(level.NameKey);
            pvChapter.text = Ui.Notice(Loc.T("chapter", level.Number));
            pvEmblem.sprite = Art.Get(Emblems[previewLevel - 1]) ?? Shapes.Circle;
            for (int k = 0; k < 3; k++) pvStars[k].sprite = k < stars ? starOn ?? Shapes.Circle : starOff ?? Shapes.Circle;
            pvBest.text = best > 0 ? Loc.T("best", best) : Loc.T("not_played");
            pvNewHead.text = Loc.T("whats_new");
            pvNew.text = Loc.T("new_" + level.Number);
            pvPlay.text = Loc.T(best > 0 ? "replay" : "play");
            pvBack.text = Loc.T("back");
        }

        void Refresh()
        {
            header.text = Loc.T("map_title");
            back.text = Loc.T("back");
            int unlocked = Progress.Unlocked;
            for (int i = 0; i < markers.Count; i++)
            {
                var m = markers[i];
                int number = levels[i].Number, stars = Progress.Stars(number);
                bool open = number <= unlocked;
                m.Fill.color = open ? Ui.Red : Locked;
                m.Number.text = open ? number.ToString() : "?";
                m.Emblem.color = open ? Color.white : new Color(0.3f, 0.25f, 0.22f, 0.55f);
                for (int k = 0; k < 3; k++)
                {
                    m.Stars[k].sprite = k < stars ? starOn ?? Shapes.Circle : starOff ?? Shapes.Circle;
                    m.Stars[k].enabled = open;
                }
            }
            for (int i = 0; i < trails.Count; i++)
                foreach (var d in trails[i]) d.color = i + 2 <= unlocked ? TrailOn : TrailOff;
            FillPreview();
        }

        // ---- for MapAnim
        internal IReadOnlyList<Image> Trail(int i) => trails[i];
        internal int TrailCount => trails.Count;
        internal RectTransform MarkerRoot(int i) => markers[i].Root;
        internal int MarkerCount => markers.Count;
        internal static Color On => TrailOn;
        internal static Color Off => TrailOff;
        internal void Pop() => audio.Play(Sfx.Partial, 0f);
        internal void Tick() => audio.Play(Sfx.Click, 0f);
    }

    /// <summary>Trail reveal (dot by dot), new-marker pop, idle pulse on the newest marker, shake on locked.</summary>
    public sealed class MapAnim : MonoBehaviour
    {
        const float DotTime = 0.045f, StartDelay = 0.35f;
        LevelMap map;
        int revealFrom, revealTo;    // reveal trails revealFrom-1 .. revealTo-2 (0-based)
        float start;
        int shownDots;
        bool popped;
        RectTransform shaking;
        float shakeStart;

        public void Init(LevelMap m) => map = m;

        public void Play(int seen, int unlocked)
        {
            revealFrom = seen;
            revealTo = unlocked;
            start = Time.unscaledTime;
            shownDots = -1;
            popped = false;
            for (int i = revealFrom - 1; i < revealTo - 1 && i < map.TrailCount; i++)
                foreach (var d in map.Trail(i)) d.color = LevelMap.Off;
            for (int i = 0; i < map.MarkerCount; i++) map.MarkerRoot(i).localScale = Vector3.one;
            if (revealTo > revealFrom && revealTo - 1 < map.MarkerCount) map.MarkerRoot(revealTo - 1).localScale = Vector3.one * 0.6f;
        }

        public void Shake(RectTransform rt) { shaking = rt; shakeStart = Time.unscaledTime; }

        void Update()
        {
            float now = Time.unscaledTime;
            float t = now - start - StartDelay;

            // Reveal: walk the dots of every new trail in order.
            if (revealTo > revealFrom)
            {
                int total = 0, shown = Mathf.Max(0, Mathf.FloorToInt(t / DotTime));
                for (int i = revealFrom - 1; i < revealTo - 1 && i < map.TrailCount; i++)
                {
                    var dots = map.Trail(i);
                    for (int k = 0; k < dots.Count; k++, total++)
                    {
                        bool on = t > 0f && total < shown;
                        dots[k].color = on ? LevelMap.On : LevelMap.Off;
                        float age = t - total * DotTime;
                        dots[k].rectTransform.localScale = Vector3.one * (on ? 1f + 0.8f * Mathf.Exp(-age * 12f) : 1f);
                    }
                }
                if (shown != shownDots && t > 0f && shown <= total) { shownDots = shown; if (shown % 3 == 0) map.Tick(); }
                var marker = map.MarkerRoot(Mathf.Min(revealTo - 1, map.MarkerCount - 1));
                float after = t - total * DotTime;
                if (after >= 0f)
                {
                    if (!popped) { popped = true; map.Pop(); }
                    marker.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, Ease.OutBack(Mathf.Clamp01(after / 0.45f)));
                    if (after > 0.45f) revealFrom = revealTo;   // done
                }
            }
            else if (revealTo >= 1 && revealTo - 1 < map.MarkerCount)
            {
                // Idle: the newest open marker breathes so the eye finds it.
                map.MarkerRoot(revealTo - 1).localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(now * 3.2f));
            }

            if (shaking != null)
            {
                float s = now - shakeStart;
                shaking.localRotation = Quaternion.Euler(0f, 0f, s < 0.4f ? Mathf.Sin(s * 50f) * 10f * (1f - s / 0.4f) : 0f);
                if (s >= 0.4f) shaking = null;
            }
        }
    }
}
