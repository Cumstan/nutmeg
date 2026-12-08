using System.Collections.Generic;
using UnityEngine;

namespace Krakatuk
{
    /// <summary>
    /// The Nutcracker's room behind the stage: a warm wall and floor plus the decorations bought
    /// with coins (Wallet). Primitive shapes for now; orders −20…−6, always behind the stage.
    /// </summary>
    public sealed class RoomView
    {
        static readonly Color Wall = new(0.24f, 0.09f, 0.11f);
        static readonly Color WallStripe = new(0.27f, 0.1f, 0.12f);
        static readonly Color Floor = new(0.16f, 0.08f, 0.05f);
        static readonly Color Trim = new(0.42f, 0.25f, 0.12f);
        static readonly Color[] Bulbs =
        {
            new(1f, 0.3f, 0.3f), new(1f, 0.85f, 0.3f), new(0.4f, 0.9f, 0.45f), new(0.4f, 0.65f, 1f),
        };

        readonly Transform root;
        readonly Dictionary<string, GameObject> items = new();
        readonly List<SpriteRenderer> bulbs = new();
        readonly List<Transform> snow = new();
        readonly List<SpriteRenderer> flames = new();
        Transform pendulum, hand, minuteHand;
        SpriteRenderer star, fireGlow, floorGlow;
        readonly List<(SpriteRenderer sr, Vector3 scale, float phase)> fireLayers = new();
        readonly List<(SpriteRenderer sr, float seed)> embers = new();
        readonly List<SpriteRenderer> garlandArt = new();

        public RoomView(Transform parent)
        {
            root = new GameObject("Room").transform;
            root.SetParent(parent, false);

            // Painted wall: the bottom edge of room_bg (painted floor) sits on the screen bottom, y = −5.
            // The camera keeps that bottom edge in place when it zooms out (GameController, room view).
            // Three copies, the outer two mirrored, so the seams match and the zoomed-out shop view is covered.
            const float BgHeight = 14f;
            var bg = Pic(root, "room_bg", BgHeight, new Vector2(0f, FloorBottom + BgHeight / 2f), -21);
            if (bg != null)
            {
                float w = bg.bounds.size.x;
                foreach (float dx in new[] { -w, w })
                {
                    var side = Pic(root, "room_bg", BgHeight, new Vector2(dx, bg.transform.localPosition.y), -21);
                    side.flipX = true;
                }
            }
            Shapes.Rect("Wall", root, Wall, new Vector2(40f, 20f), new Vector2(0f, 3f), -20).enabled = bg == null;
            // Ceiling colour above the picture, for tall (4:3, portrait) shop views.
            Shapes.Rect("Ceiling", root, new Color(0.57f, 0.45f, 0.34f), new Vector2(80f, 10f), new Vector2(0f, FloorBottom + BgHeight + 4.9f), -22).enabled = bg != null;
            for (int i = -10; i <= 10; i++)
                Shapes.Rect("Stripe", root, WallStripe, new Vector2(0.35f, 20f), new Vector2(i * 1.6f, 3f), -19).enabled = bg == null;
            // The floor strip stays under the picture: it fills below the painted floor in the shop view.
            Shapes.Rect("Floor", root, bg != null ? new Color(0.2f, 0.11f, 0.07f) : Floor, new Vector2(80f, 8f), new Vector2(0f, -7.6f), bg != null ? -22 : -18);
            Shapes.Rect("Skirting", root, Trim, new Vector2(40f, 0.25f), new Vector2(0f, -3.6f), -17).enabled = bg == null;

            items["garland"] = Garland();
            items["rug"] = Rug();
            items["window"] = Window();
            items["gifts"] = Gifts();
            items["clock"] = Clock();
            items["fireplace"] = Fireplace();
            items["tree"] = Tree();
            items["star"] = Star();
            var vig = new GameObject("Vignette").AddComponent<SpriteRenderer>();
            vig.transform.SetParent(root, false);
            vig.sprite = Vignette();
            vig.sortingOrder = -9;
            vig.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            vig.transform.localScale = new Vector3(14f, 13f, 1f);   // the sprite is 2 × 1.125 units → 28 × 14.6, the whole shop view
            // Levels darken the room like the title overlay does, so the nutcracker and the nut stand out.
            dim = Shapes.Rect("LevelDim", root, new Color(0.06f, 0.02f, 0.04f, 0.5f), new Vector2(60f, 40f), Vector2.zero, -8);
            dim.enabled = false;
            Refresh();
        }

        SpriteRenderer dim;

        /// <summary>Darken the whole room behind a level.</summary>
        public bool Dimmed { set => dim.enabled = value; }

        // The title and levels frame the room at y 0..5; the room screen zooms out, so the garland can hang near its top.
        const float GarlandY = 4.6f, GarlandRoomY = 6.7f;
        Transform garland;

        /// <summary>Room screen layout (zoomed out): garland up near the ceiling.</summary>
        public bool RoomLayout
        {
            set { if (garland != null) garland.localPosition = new Vector2(0f, value ? GarlandRoomY : GarlandY); }
        }

        public void Refresh()
        {
            foreach (var kv in items) kv.Value.SetActive(Wallet.Owns(kv.Key));
        }

        public void Tick()
        {
            float t = Time.time;
            for (int i = 0; i < bulbs.Count; i++)
            {
                var c = Bulbs[i % Bulbs.Length];
                float k = 0.55f + 0.45f * Mathf.Sin(t * 3f + i * 1.7f);
                bulbs[i].color = new Color(c.r * k, c.g * k, c.b * k);
            }
            for (int i = 0; i < snow.Count; i++)
            {
                var p = snow[i].localPosition;
                p.y -= Time.deltaTime * (0.35f + 0.1f * (i % 3));
                p.x += Mathf.Sin(t * 1.3f + i) * 0.003f;
                if (p.y < -1.2f) p.y = 1.2f;
                snow[i].localPosition = p;
            }
            for (int i = 0; i < flames.Count; i++)
                flames[i].transform.localScale = new Vector3(0.5f - 0.1f * i, (0.8f - 0.15f * i) * (0.85f + 0.2f * Mathf.Sin(t * 11f + i * 2f)), 1f);
            foreach (var sr in garlandArt)
            {
                float k = 0.85f + 0.15f * Mathf.Sin(t * 2.5f);
                sr.color = new Color(k, k, k);
            }
            TickFire(t);
            if (pendulum != null) pendulum.localRotation = Quaternion.Euler(0f, 0f, 18f * Mathf.Sin(t * 3.2f));
            // Clock runs 60× fast: the minute hand goes round once a minute, the hour hand once in 12.
            if (minuteHand != null) minuteHand.localRotation = Quaternion.Euler(0f, 0f, -t * 6f);
            if (hand != null) hand.localRotation = Quaternion.Euler(0f, 0f, minuteHand != null ? -t * 0.5f - 60f : -t * 6f);
            if (star != null) star.transform.localRotation = Quaternion.Euler(0f, 0f, 5f * Mathf.Sin(t * 2f));
        }

        /// <summary>Art sprite scaled to a world height, or null when the art is missing (primitives stay).</summary>
        static SpriteRenderer Pic(Transform parent, string name, float height, Vector2 pos, int order)
        {
            var sprite = Art.Get(name);
            if (sprite == null) return null;
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(parent, false);
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.transform.localPosition = pos;
            sr.transform.localScale = Vector3.one * (height / sprite.bounds.size.y);
            return sr;
        }

        // ---- Light and shadow: the lamps and garland light the room from above-left, the fire from the right.
        static readonly Color ShadowInk = new(0.05f, 0.01f, 0.02f);

        /// <summary>The same silhouette, dark and offset, just behind the sprite: wall items cast it on the wallpaper.</summary>
        static void DropShadow(SpriteRenderer src, Vector2 offset, float alpha = 0.32f)
        {
            if (src == null) return;
            var sh = new GameObject(src.name + "Shadow").AddComponent<SpriteRenderer>();
            sh.transform.SetParent(src.transform.parent, false);
            sh.sprite = src.sprite;
            sh.flipX = src.flipX;
            sh.color = new Color(ShadowInk.r, ShadowInk.g, ShadowInk.b, alpha);
            sh.sortingOrder = src.sortingOrder;
            var p = src.transform.localPosition;
            sh.transform.localPosition = new Vector3(p.x + offset.x, p.y + offset.y, p.z + 0.05f);   // farther = drawn first
            sh.transform.localRotation = src.transform.localRotation;
            sh.transform.localScale = src.transform.localScale;
        }

        /// <summary>Soft dark ellipse where an item stands on the floor.</summary>
        static void Contact(Transform g, Vector2 pos, Vector2 size, int order, float alpha = 0.42f)
        {
            var d = Shapes.Disc("Contact", g, new Color(ShadowInk.r, ShadowInk.g, ShadowInk.b, alpha), 1f, pos, order);
            d.transform.localScale = new Vector3(size.x, size.y, 1f);
            d.transform.localPosition = new Vector3(pos.x, pos.y, 0.05f);
            var core = Shapes.Disc("ContactCore", g, new Color(ShadowInk.r, ShadowInk.g, ShadowInk.b, alpha * 0.8f), 1f, pos, order);
            core.transform.localScale = new Vector3(size.x * 0.6f, size.y * 0.55f, 1f);
            core.transform.localPosition = new Vector3(pos.x, pos.y, 0.04f);
        }

        static Sprite vignette;

        /// <summary>Dark corners over the whole room (radial alpha), so the lit middle reads as a cosy pool of light.</summary>
        static Sprite Vignette()
        {
            if (vignette != null) return vignette;
            const int w = 128, h = 72;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x + 0.5f) / w * 2f - 1f, dy = (y + 0.5f) / h * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx * 0.8f + dy * dy);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.35f, r)) * 0.6f;
                px[y * w + x] = new Color32(8, 2, 4, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return vignette = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w / 2f);
        }

        /// <summary>World y of the screen bottom at the default zoom; the painted floor ends here.</summary>
        public const float FloorBottom = -5f;
        // Items are pulled toward the centre and enlarged so the room reads as one cosy corner.
        const float Spread = 0.68f, Grow = 1.2f;

        Transform Group(string name, Vector2 pos, float scale = 1f)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            t.localPosition = new Vector2(pos.x * Spread, pos.y);
            t.localScale = new Vector3(scale * Grow, scale * Grow, 1f);
            return t;
        }

        GameObject Garland()
        {
            var g = Group("Garland", new Vector2(0f, GarlandY));
            garland = g;
            var art = Pic(g, "room_garland", 2.0f, new Vector2(-6.4f, -0.5f), -12);
            DropShadow(art, new Vector2(-0.08f, -0.28f), 0.22f);
            if (art != null)
            {
                DropShadow(Pic(g, "room_garland", 2.0f, new Vector2(0f, -0.5f), -12), new Vector2(-0.08f, -0.28f), 0.22f);
                DropShadow(Pic(g, "room_garland", 2.0f, new Vector2(6.4f, -0.5f), -12), new Vector2(-0.08f, -0.28f), 0.22f);
                foreach (var sr in g.GetComponentsInChildren<SpriteRenderer>()) garlandArt.Add(sr);
                return g.gameObject;
            }
            for (int i = 0; i < 34; i++)
            {
                float x = -16f + i * 0.97f;
                float y = -0.25f * Mathf.Abs(Mathf.Sin(i * Mathf.PI / 4f));   // gentle swags
                Shapes.Rect("Wire", g, new Color(0.1f, 0.25f, 0.12f), new Vector2(1f, 0.05f), new Vector2(x, y + 0.08f), -13);
                bulbs.Add(Shapes.Disc("Bulb", g, Bulbs[i % Bulbs.Length], 0.24f, new Vector2(x, y), -12));
            }
            return g.gameObject;
        }

        GameObject Rug()
        {
            var g = Group("Rug", new Vector2(0f, -4.15f));
            if (Pic(g, "room_rug", 3.0f, new Vector2(0f, -0.2f), -16) != null) return g.gameObject;
            var rim = Shapes.Disc("RugRim", g, Ui.Gold, 1f, Vector2.zero, -16);
            rim.transform.localScale = new Vector3(9.4f, 1.5f, 1f);
            var body = Shapes.Disc("RugBody", g, new Color(0.55f, 0.1f, 0.13f), 1f, Vector2.zero, -15);
            body.transform.localScale = new Vector3(9f, 1.25f, 1f);
            var inner = Shapes.Disc("RugInner", g, new Color(0.45f, 0.08f, 0.1f), 1f, Vector2.zero, -14);
            inner.transform.localScale = new Vector3(6f, 0.7f, 1f);
            return g.gameObject;
        }

        GameObject Window()
        {
            var g = Group("Window", new Vector2(-7.5f, 1.5f));
            if (Pic(g, "room_window", 4.5f, Vector2.zero, -16) is { } win)
            {
                DropShadow(win, new Vector2(0.22f, -0.2f));
                return g.gameObject;
            }
            Shapes.Rect("Frame", g, Trim, new Vector2(2.6f, 3f), Vector2.zero, -16);
            Shapes.Rect("Night", g, new Color(0.08f, 0.12f, 0.28f), new Vector2(2.2f, 2.6f), Vector2.zero, -15);
            Shapes.Disc("Moon", g, new Color(1f, 0.95f, 0.8f), 0.5f, new Vector2(0.55f, 0.8f), -14);
            for (int i = 0; i < 14; i++)
            {
                var flake = Shapes.Disc("Snow", g, Color.white, 0.08f + 0.04f * (i % 3),
                                        new Vector2(-1f + (i * 0.37f) % 2f, -1.2f + (i * 0.71f) % 2.4f), -13);
                snow.Add(flake.transform);
            }
            Shapes.Rect("BarV", g, Trim, new Vector2(0.12f, 2.6f), Vector2.zero, -12);
            Shapes.Rect("BarH", g, Trim, new Vector2(2.2f, 0.12f), Vector2.zero, -12);
            Shapes.Rect("Sill", g, Trim, new Vector2(3f, 0.25f), new Vector2(0f, -1.55f), -12);
            return g.gameObject;
        }

        GameObject Gifts()
        {
            var g = Group("Gifts", new Vector2(2.5f, -3.95f));
            if (Pic(g, "room_gifts", 2.5f, new Vector2(0f, 0.65f), -11) != null)
            {
                Contact(g, new Vector2(0.15f, -0.55f), new Vector2(2.3f, 0.4f), -11);
                return g.gameObject;
            }
            Box(g, new Vector2(-0.6f, 0f), new Vector2(0.9f, 0.8f), new Color(0.2f, 0.5f, 0.85f));
            Box(g, new Vector2(0.35f, -0.1f), new Vector2(0.7f, 0.6f), new Color(0.85f, 0.2f, 0.25f));
            Box(g, new Vector2(-0.15f, 0.65f), new Vector2(0.55f, 0.5f), new Color(0.3f, 0.7f, 0.35f));
            return g.gameObject;
        }

        static void Box(Transform g, Vector2 pos, Vector2 size, Color color)
        {
            Shapes.Rect("Box", g, color, size, pos, -11);
            Shapes.Rect("RibbonV", g, Ui.Gold, new Vector2(0.1f, size.y), pos, -10);
            Shapes.Rect("RibbonH", g, Ui.Gold, new Vector2(size.x, 0.1f), pos, -10);
        }

        /// <summary>A clock hand pivoting at the face centre, pointing up at rotation 0.</summary>
        static Transform HandAt(Transform parent, Vector2 centre, Color color, float width, float length)
        {
            var pivot = new GameObject("HandPivot").transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = centre;
            Shapes.Rect("Hand", pivot, color, new Vector2(width, length), new Vector2(0f, length / 2f - 0.03f), -14);
            return pivot;
        }

        GameObject Clock()
        {
            var g = Group("Clock", new Vector2(6.8f, 2.75f), 1.15f);
            if (Pic(g, "room_clock", 4.2f, new Vector2(0f, -1.1f), -16) is { } clockArt)
            {
                DropShadow(clockArt, new Vector2(-0.22f, -0.12f));
                var pivot = new GameObject("Pendulum").transform;
                pivot.SetParent(g, false);
                pivot.localPosition = new Vector3(0f, -1.15f, 0f);
                var rod = Pic(pivot, "room_clock_pendulum", 1.15f, new Vector2(0f, -0.55f), -15);
                if (rod != null) pendulum = pivot;
                // The painted face has garbled numerals: cover it with a clean face drawn in code.
                // Face centre in room_clock.png: (199, 385) px of 400×1024, radius ≈ 110 px.
                const float px = 4.2f / 1024f;
                var face = new Vector2(0f, -1.1f + (512f - 385f) * px);
                Shapes.Disc("CleanFace", g, new Color(0.96f, 0.92f, 0.82f), 2f * 108f * px, face, -15);
                var ink = new Color(0.2f, 0.1f, 0.06f);
                for (int i = 0; i < 12; i++)
                {
                    var tick = new GameObject("Tick" + i).transform;
                    tick.SetParent(g, false);
                    tick.localPosition = face;
                    tick.localRotation = Quaternion.Euler(0f, 0f, -30f * i);
                    bool major = i % 3 == 0;
                    Shapes.Rect("Mark", tick, ink, new Vector2(major ? 0.05f : 0.03f, major ? 0.1f : 0.06f), new Vector2(0f, 0.36f), -14);
                }
                minuteHand = HandAt(g, face, ink, 0.035f, 0.33f);
                hand = HandAt(g, face, ink, 0.06f, 0.22f);
                Shapes.Disc("Cap", g, Ui.Gold, 0.09f, face, -13);
                return g.gameObject;
            }
            Shapes.Rect("Case", g, Trim, new Vector2(1.3f, 3.2f), new Vector2(0f, -0.9f), -16);
            Shapes.Disc("Face", g, new Color(0.95f, 0.9f, 0.78f), 1f, Vector2.zero, -15);
            hand = Shapes.Rect("Hand", g, Color.black, new Vector2(0.06f, 0.4f), Vector2.zero, -14).transform;
            // Pivot the hand at the centre: child offset.
            var handPivot = new GameObject("HandPivot").transform;
            handPivot.SetParent(g, false);
            hand.SetParent(handPivot, false);
            hand.localPosition = new Vector3(0f, 0.18f, 0f);
            hand = handPivot;
            var pend = new GameObject("Pendulum").transform;
            pend.SetParent(g, false);
            pend.localPosition = new Vector3(0f, -0.6f, 0f);
            Shapes.Rect("Rod", pend, Ui.Gold, new Vector2(0.05f, 1.1f), new Vector2(0f, -0.55f), -14);
            Shapes.Disc("Bob", pend, Ui.Gold, 0.32f, new Vector2(0f, -1.1f), -14);
            pendulum = pend;
            return g.gameObject;
        }

        /// <summary>Three flame layers swaying around their base, wall and floor glow, rising embers.</summary>
        void MakeFire(Transform g)
        {
            var pivot = new GameObject("FirePivot").transform;
            pivot.SetParent(g, false);
            pivot.localPosition = new Vector3(0f, -1.02f, 0f);   // bottom of the flames, on the logs

            fireGlow = Shapes.Disc("WallGlow", g, new Color(1f, 0.55f, 0.2f, 0.22f), 2.6f, new Vector2(0f, -0.45f), -15);
            floorGlow = Shapes.Disc("FloorGlow", g, new Color(1f, 0.6f, 0.25f, 0.2f), 1f, new Vector2(0f, -1.5f), -15);
            floorGlow.transform.localScale = new Vector3(4.2f, 0.7f, 1f);

            var layers = new (float h, float y, Color c, int order, float phase)[]
            {
                (1.2f, 0.6f, new Color(1f, 0.45f, 0.2f, 0.8f), -14, 0f),
                (1.0f, 0.5f, Color.white, -13, 1.7f),
                (0.6f, 0.3f, new Color(1f, 0.95f, 0.7f, 0.9f), -12, 3.1f),
            };
            foreach (var (h, y, c, order, phase) in layers)
            {
                var sr = Pic(pivot, "room_fire", h, new Vector2(0f, y), order);
                if (sr == null) continue;
                sr.color = c;
                // Re-parent under a per-layer pivot so the flame sways and stretches from its base.
                var lp = new GameObject("Layer").transform;
                lp.SetParent(pivot, false);
                sr.transform.SetParent(lp, true);
                fireLayers.Add((sr, lp.localScale, phase));
            }
            for (int i = 0; i < 14; i++)
            {
                var e = Shapes.Disc("Ember" + i, pivot, new Color(1f, 0.7f, 0.3f), 0.06f + 0.03f * (i % 3), Vector2.zero, -12);
                embers.Add((e, i * 0.618f % 1f));
            }
        }

        void TickFire(float t)
        {
            float heat = Mathf.PerlinNoise(t * 2.3f, 0.3f);
            foreach (var (sr, scale, phase) in fireLayers)
            {
                var lp = sr.transform.parent;
                float n = Mathf.PerlinNoise(t * 3.1f + phase, phase);
                lp.localScale = new Vector3(scale.x * (0.94f + 0.12f * Mathf.PerlinNoise(t * 4f, phase + 5f)),
                                            scale.y * (0.78f + 0.4f * n), 1f);
                lp.localRotation = Quaternion.Euler(0f, 0f, 5f * (Mathf.PerlinNoise(t * 1.7f, phase + 9f) - 0.5f) * 2f);
            }
            if (fireGlow != null)
            {
                fireGlow.color = new Color(1f, 0.55f, 0.2f, 0.12f + 0.16f * heat);
                fireGlow.transform.localScale = Vector3.one * (2.4f + 0.5f * heat);
                floorGlow.color = new Color(1f, 0.6f, 0.25f, 0.1f + 0.14f * heat);
            }
            foreach (var (e, seed) in embers)
            {
                float life = (t * (0.35f + 0.25f * seed) + seed) % 1f;
                float x = (seed - 0.5f) * 0.9f + Mathf.Sin(t * 2.2f + seed * 20f) * 0.18f * life;
                e.transform.localPosition = new Vector3(x, 0.1f + life * 1.5f, 0f);
                var c = e.color;
                c.a = (1f - life) * (0.5f + 0.5f * Mathf.PerlinNoise(t * 8f, seed * 30f));
                e.color = c;
            }
        }

        GameObject Fireplace()
        {
            var g = Group("Fireplace", new Vector2(6.9f, -2.7f), 1.22f);
            if (Pic(g, "room_fireplace", 2.9f, new Vector2(0f, 0.1f), -16) is { } hearth)
            {
                DropShadow(hearth, new Vector2(-0.25f, -0.08f));
                Contact(g, new Vector2(-0.1f, -1.3f), new Vector2(3.6f, 0.4f), -16);
                MakeFire(g);
                return g.gameObject;
            }
            Shapes.Rect("Mantel", g, new Color(0.55f, 0.5f, 0.48f), new Vector2(2.8f, 0.3f), new Vector2(0f, 1.15f), -16);
            Shapes.Rect("Body", g, new Color(0.45f, 0.4f, 0.38f), new Vector2(2.4f, 2.1f), Vector2.zero, -16);
            Shapes.Rect("Hearth", g, new Color(0.08f, 0.04f, 0.03f), new Vector2(1.5f, 1.3f), new Vector2(0f, -0.35f), -15);
            for (int i = 0; i < 3; i++)
            {
                var c = i == 0 ? new Color(0.95f, 0.35f, 0.1f) : i == 1 ? new Color(1f, 0.65f, 0.15f) : new Color(1f, 0.9f, 0.5f);
                flames.Add(Shapes.Tri("Flame" + i, g, c, new Vector2(0.5f, 0.8f), new Vector2(0f, -0.55f + 0.05f * i), -14 + i));
            }
            return g.gameObject;
        }

        GameObject Tree()
        {
            var g = Group("Tree", new Vector2(0f, -1.7f));
            if (Pic(g, "room_tree", 5.6f, new Vector2(0f, -0.1f), -15) != null)
            {
                Contact(g, new Vector2(0.1f, -2.8f), new Vector2(2.4f, 0.45f), -15);
                return g.gameObject;
            }
            Shapes.Rect("Trunk", g, new Color(0.35f, 0.2f, 0.1f), new Vector2(0.4f, 0.6f), new Vector2(0f, -1.9f), -16);
            var green = new Color(0.12f, 0.4f, 0.2f);
            Shapes.Tri("Low", g, green, new Vector2(2.8f, 1.8f), new Vector2(0f, -0.9f), -15);
            Shapes.Tri("Mid", g, green * 1.1f, new Vector2(2.2f, 1.6f), new Vector2(0f, 0f), -14);
            Shapes.Tri("Top", g, green * 1.2f, new Vector2(1.5f, 1.4f), new Vector2(0f, 0.85f), -13);
            for (int i = 0; i < 9; i++)
            {
                var pos = new Vector2(Mathf.Sin(i * 2.4f) * (0.9f - 0.08f * i), -1.3f + i * 0.27f);
                bulbs.Add(Shapes.Disc("Ball", g, Bulbs[i % Bulbs.Length], 0.2f, pos, -12));
            }
            return g.gameObject;
        }

        GameObject Star()
        {
            var g = Group("Star", new Vector2(0f, 0.5f));
            var starArt = Pic(g, "room_star", 1.1f, new Vector2(0f, 0.55f), -11);
            if (starArt != null) { star = starArt; return g.gameObject; }
            star = Shapes.Tri("StarUp", g, Ui.Gold, new Vector2(0.7f, 0.6f), Vector2.zero, -11);
            var down = Shapes.Tri("StarDown", star.transform, Ui.Gold, new Vector2(1f, 1f), new Vector2(0f, -0.25f), -11);
            down.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            return g.gameObject;
        }
    }
}
