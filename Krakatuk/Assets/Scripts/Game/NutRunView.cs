using System.Collections.Generic;
using Krakatuk.Core;
using UnityEngine;

namespace Krakatuk
{
    /// <summary>
    /// Draws «Орех в бегах» over everything (orders 30–45) and scrolls the level, not the camera.
    /// Background is the Nutcracker's room (room_bg tiles + window/clock/fireplace/garland at parallax 0.5);
    /// enemies are the toy soldiers from the mouse-holes game with a code-driven waddle; coins are ui_coin.
    /// Falls back to plain shapes when a sprite is missing. Wanted art: ART_PROMPTS.md, section J.
    /// </summary>
    public sealed class NutRunView
    {
        const float GroundY = -2.6f;                       // world y of the level's ground top
        const float Parallax = 0.5f;
        static readonly Color Pit = new(0.07f, 0.03f, 0.03f);
        static readonly Color Plank = new(0.47f, 0.28f, 0.16f);
        static readonly Color PlankDark = new(0.36f, 0.2f, 0.11f);
        static readonly Color PlankTop = new(0.72f, 0.48f, 0.26f);
        static readonly Color PlankEdge = new(0.58f, 0.38f, 0.2f);
        static readonly Color Shelf = new(0.55f, 0.3f, 0.15f);

        readonly Transform root, level, far;
        readonly SpriteRenderer hero, heroShadow;
        readonly List<(Walker w, Transform t, SpriteRenderer body)> walkers = new();
        readonly List<(Kernel k, SpriteRenderer sr, float size)> kernels = new();
        float camX, heroBase, landSquash;
        bool wasGrounded = true;

        public NutRunView(Transform parent)
        {
            root = new GameObject("NutRun").transform;
            root.SetParent(parent, false);
            far = new GameObject("Far").transform;
            far.SetParent(root, false);
            level = new GameObject("Level").transform;
            level.SetParent(root, false);
            heroShadow = Shapes.Disc("HeroShadow", root, new Color(0f, 0f, 0f, 0.35f), 1f, Vector2.zero, 38);
            hero = new GameObject("Hero").AddComponent<SpriteRenderer>();
            hero.transform.SetParent(root, false);
            hero.sortingOrder = 42;
            root.gameObject.SetActive(false);
        }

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

        public void Show(NutRun run)
        {
            foreach (Transform c in level) Object.Destroy(c.gameObject);
            foreach (Transform c in far) Object.Destroy(c.gameObject);
            walkers.Clear();
            kernels.Clear();
            BuildFar(run);

            // Pits: dark under the whole level, visible only in the gaps.
            Shapes.Rect("Pit", level, Pit, new Vector2(run.Length + 60f, 6f), new Vector2(run.Length / 2f, GroundY - 3.2f), 33);

            foreach (var s in run.Solids)
            {
                bool floor = s.H >= 3.9f;
                var c = new Vector2(s.X + s.W / 2f, s.Y + s.H / 2f + GroundY);
                if (floor)
                {
                    // A chunk of parquet: dark body, lighter boards, a bright top edge.
                    Shapes.Rect("Floor", level, PlankDark, new Vector2(s.W, s.H), c, 34);
                    for (float y = s.Top - 0.45f; y > s.Y + 0.2f; y -= 0.9f)
                        Shapes.Rect("Board", level, Plank, new Vector2(s.W - 0.1f, 0.78f), new Vector2(c.x, y + GroundY), 35);
                    Shapes.Rect("Top", level, PlankTop, new Vector2(s.W, 0.16f), new Vector2(c.x, s.Top + GroundY - 0.08f), 36);
                    Shapes.Rect("EdgeL", level, PlankEdge, new Vector2(0.1f, s.H), new Vector2(s.X + 0.05f, c.y), 36);
                    Shapes.Rect("EdgeR", level, PlankEdge, new Vector2(0.1f, s.H), new Vector2(s.Right - 0.05f, c.y), 36);
                }
                else
                {
                    // A wall shelf on two gold brackets.
                    Shapes.Rect("Shelf", level, Shelf, new Vector2(s.W, s.H), c, 35);
                    Shapes.Rect("ShelfTop", level, PlankTop, new Vector2(s.W, 0.1f), new Vector2(c.x, s.Top + GroundY - 0.05f), 36);
                    foreach (float bx in new[] { s.X + 0.5f, s.Right - 0.5f })
                        Shapes.Tri("Bracket", level, Ui.Gold, new Vector2(0.4f, 0.5f), new Vector2(bx, s.Y + GroundY - 0.25f), 35)
                              .transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
                }
            }

            Decorate(run);

            foreach (var w in run.Walkers) walkers.Add(MakeWalker(w));

            foreach (var k in run.Kernels)
            {
                var pos = new Vector2(k.X, k.Y + GroundY);
                var sr = Pic(level, "ui_coin", 0.6f, pos, 39)
                         ?? Shapes.Disc("Coin", level, new Color(1f, 0.82f, 0.35f), 0.45f, pos, 39);
                kernels.Add((k, sr, sr.transform.localScale.y));
            }

            // Goal: the Christmas tree with gifts; the run ends at its foot.
            var goal = new Vector2(run.GoalX + 1.2f, GroundY);
            if (Pic(level, "room_tree", 5.6f, goal + new Vector2(0f, 2.8f), 36) != null)
            {
                Pic(level, "room_star", 1.1f, goal + new Vector2(0f, 5.75f), 37);
                Pic(level, "room_gifts", 1.8f, goal + new Vector2(-1.9f, 0.9f), 37);
                Shapes.Disc("Glow", level, new Color(1f, 0.85f, 0.4f, 0.18f), 7f, goal + new Vector2(0f, 3f), 34);
            }
            else
            {
                Shapes.Rect("Pole", level, new Color(0.85f, 0.85f, 0.8f), new Vector2(0.14f, 4f), goal + new Vector2(0f, 2f), 36);
                Shapes.Disc("Top", level, Ui.Gold, 0.5f, goal + new Vector2(0f, 4.1f), 37);
            }

            hero.sprite = Art.NutSprite("walnut");
            hero.color = Art.Look("walnut").Tint;
            heroBase = NutRun.HeroSize / Mathf.Max(0.01f, hero.sprite.bounds.size.y) * (hero.sprite == Shapes.Circle ? 1f : 1.15f);
            hero.transform.localScale = Vector3.one * heroBase;
            camX = run.X;
            wasGrounded = true;
            root.gameObject.SetActive(true);
            Render(run, 0f);
        }

        /// <summary>The room behind: room_bg tiles (mirrored every other) and room furniture, slower than the level.</summary>
        void BuildFar(NutRun run)
        {
            float span = run.Length * Parallax + 40f;
            var bg = Art.Get("room_bg");
            if (bg == null)
            {
                Shapes.Rect("Backdrop", far, new Color(0.3f, 0.08f, 0.1f), new Vector2(span + 40f, 30f), new Vector2(span / 2f, 0f), 30);
                return;
            }
            const float h = 14f;
            float w = h * bg.bounds.size.x / bg.bounds.size.y;
            int i = 0;
            for (float x = -20f; x < span; x += w, i++)
            {
                var tile = Pic(far, "room_bg", h, new Vector2(x, RoomView.FloorBottom + h / 2f), 30);
                tile.flipX = i % 2 == 1;
            }
            Shapes.Rect("Ceiling", far, new Color(0.57f, 0.45f, 0.34f), new Vector2(span + 40f, 10f), new Vector2(span / 2f, RoomView.FloorBottom + h + 4.9f), 30);
            // Furniture against the wall, every few metres.
            int n = 0;
            for (float x = 4f; x < span; x += 9f, n++)
            {
                switch (n % 3)
                {
                    case 0: Pic(far, "room_window", 4.2f, new Vector2(x, 1.6f), 31); break;
                    case 1: Pic(far, "room_gifts", 2.6f, new Vector2(x, -2.3f), 31); break;
                    default: Pic(far, "room_fireplace", 4.6f, new Vector2(x, -1.6f), 31); break;
                }
            }
            for (float x = -6f; x < span; x += 12f) Pic(far, "room_garland", 2.2f, new Vector2(x, 4.2f), 32);
            // Dim the far layer a little so the level reads in front of it.
            Shapes.Rect("Dim", far, new Color(0.08f, 0.02f, 0.04f, 0.35f), new Vector2(span + 40f, 30f), new Vector2(span / 2f, 0f), 33);
        }

        /// <summary>Small props lying on the floor: gifts and nuts, no collision.</summary>
        void Decorate(NutRun run)
        {
            string[] props = { "mini_gift_pink", "nut_hazel", "mini_gift_blue", "nut_almond", "mini_gift_green", "nut_coconut" };
            int n = 0;
            foreach (var s in run.Solids)
            {
                if (s.H < 3.9f || s.W < 6f || s.X < 0f) continue;
                string id = props[n++ % props.Length];
                bool nut = id.StartsWith("nut");
                float px = s.X + 0.7f + (n % 2) * (s.W - 1.4f);
                Pic(level, id, nut ? 0.5f : 0.75f, new Vector2(px, s.Top + GroundY + (nut ? 0.25f : 0.37f)), 37);
            }
        }

        public void Hide() => root.gameObject.SetActive(false);

        (Walker, Transform, SpriteRenderer) MakeWalker(Walker w)
        {
            var t = new GameObject("Walker").transform;
            t.SetParent(level, false);
            var body = Pic(t, "mini_soldier", Walker.Height * 1.08f, new Vector2(0f, Walker.Height * 0.54f), 38);
            if (body != null)
            {
                Shapes.Disc("Shadow", t, new Color(0f, 0f, 0f, 0.3f), 1f, new Vector2(0f, 0.02f), 37).transform.localScale = new Vector3(1.1f, 0.2f, 1f);
                return (w, t, body);
            }
            // Fallback: a block soldier.
            var coat = Shapes.Rect("Coat", t, new Color(0.75f, 0.12f, 0.14f), new Vector2(Walker.Width, Walker.Height * 0.7f), new Vector2(0f, Walker.Height * 0.35f), 38);
            Shapes.Rect("Shako", t, new Color(0.08f, 0.08f, 0.1f), new Vector2(Walker.Width * 0.8f, Walker.Height * 0.3f), new Vector2(0f, Walker.Height * 0.85f), 38);
            return (w, t, coat);
        }

        public void Render(NutRun run, float halfWidth)
        {
            // Camera leads a bit in front of the nut.
            float target = Mathf.Clamp(run.X + halfWidth * 0.25f, halfWidth - 6f, run.Length - halfWidth + 2f);
            camX = Mathf.Lerp(camX, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
            level.localPosition = new Vector3(-camX, 0f, 0f);
            far.localPosition = new Vector3(-camX * Parallax, 0f, 0f);

            float t = Time.time;
            // Landing squash: a quick flat-and-back when the nut touches down; stretch while flying.
            if (run.OnGround && !wasGrounded) landSquash = 1f;
            wasGrounded = run.OnGround;
            landSquash = Mathf.Max(0f, landSquash - Time.deltaTime * 6f);
            float sq = landSquash * 0.25f, stretch = run.OnGround ? 0f : Mathf.Clamp(run.VY * 0.012f, -0.1f, 0.12f);
            hero.transform.localScale = new Vector3(heroBase * (1f + sq - stretch), heroBase * (1f - sq + stretch), 1f);
            hero.transform.localPosition = new Vector3(run.X - camX, run.Y + GroundY + NutRun.HeroSize / 2f * (1f - sq), 0f);
            hero.transform.localRotation = Quaternion.Euler(0f, 0f, -run.Rolled / (NutRun.HeroSize * 0.5f) * Mathf.Rad2Deg);
            hero.color = run.Invulnerable && Mathf.Repeat(t * 12f, 1f) < 0.5f ? new Color(1f, 1f, 1f, 0.35f) : Art.Look("walnut").Tint;
            heroShadow.transform.localPosition = new Vector3(run.X - camX, GroundY + 0.03f, 0f);
            heroShadow.transform.localScale = new Vector3(0.9f, 0.22f, 1f) * Mathf.Clamp01(1f - run.Y / 6f);
            heroShadow.enabled = run.Y > -0.5f && run.Y < 0.3f;

            foreach (var (w, tr, body) in walkers)
            {
                if (!w.Alive)
                {
                    // Stomped: squashed flat, fades and sinks.
                    float d = w.DeadTime;
                    tr.localScale = new Vector3(1.35f, Mathf.Max(0.15f, 0.35f - d * 0.2f), 1f);
                    tr.localPosition = new Vector3(w.X, GroundY + w.Y - d * 0.4f, 0f);
                    tr.localRotation = Quaternion.identity;
                    var col = body.color;
                    body.color = new Color(col.r, col.g, col.b, Mathf.Clamp01(1f - (d - 0.3f) * 2f));
                    tr.gameObject.SetActive(d < 0.9f);
                    continue;
                }
                // Toy-soldier waddle: rock side to side, hop on each step, lean into the walk.
                float phase = t * 7f + w.Min;
                float step = Mathf.Abs(Mathf.Sin(phase));
                tr.localPosition = new Vector3(w.X, GroundY + w.Y + step * 0.12f, 0f);
                tr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * 7f - w.Dir * 4f);
                tr.localScale = new Vector3(-w.Dir * (1f + (1f - step) * 0.04f), 1f - (1f - step) * 0.05f, 1f);
            }

            foreach (var (k, sr, size) in kernels)
            {
                sr.enabled = !k.Taken;
                if (!sr.enabled) continue;
                // Coin spin: squeeze the width with a cosine; bob a little.
                sr.transform.localScale = new Vector3(size * Mathf.Max(0.12f, Mathf.Abs(Mathf.Cos(t * 3f + k.X * 0.7f))), size, 1f);
                sr.transform.localPosition = new Vector3(k.X, k.Y + GroundY + Mathf.Sin(t * 3f + k.X) * 0.08f, 0f);
            }
        }

        /// <summary>World position of the hero, for particles.</summary>
        public Vector2 HeroWorld(NutRun run) => new(run.X - camX, run.Y + GroundY + NutRun.HeroSize / 2f);
    }
}
