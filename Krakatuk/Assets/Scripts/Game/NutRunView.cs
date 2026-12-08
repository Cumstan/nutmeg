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

        /// <summary>A wooden support under a shelf (run_bracket art, or a carved post with a brace and a gold knob).</summary>
        void Bracket(Vector2 top, bool right)
        {
            if (Art.Get("run_bracket") is { } art)
            {
                var sr = new GameObject("Bracket").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(level, false);
                sr.sprite = art;
                float k = 0.7f / art.bounds.size.y;
                sr.transform.localScale = new Vector3(right ? k : -k, k, 1f);   // the art has its post on the right
                sr.transform.localPosition = top + new Vector2(0f, -0.35f);
                sr.sortingOrder = 35;
                return;
            }
            float side = right ? -1f : 1f;
            Shapes.Rect("BracketPost", level, PlankEdge, new Vector2(0.16f, 0.6f), top + new Vector2(0f, -0.3f), 35);
            var brace = Shapes.Rect("BracketBrace", level, Shelf, new Vector2(0.12f, 0.62f), top + new Vector2(0.2f * side, -0.22f), 35);
            brace.transform.localRotation = Quaternion.Euler(0f, 0f, 45f * side);
            Shapes.Disc("BracketKnob", level, Ui.Gold, 0.16f, top + new Vector2(0f, -0.6f), 36);
        }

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

        // Boss: the giant's head + upper jaw (beam with teeth) move together; the gate blocks the way to the tree.
        const float TeethRest = 3.9f, ToothLen = 1.0f, WarnLift = 0.7f;   // teeth bottom above the ground at rest
        Transform bossTop, gate;
        readonly List<SpriteRenderer> bossTeeth = new();
        SpriteRenderer target, jawShadow;
        float gateSink;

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
            rigs.Clear();
            kernels.Clear();
            bossTeeth.Clear();
            gateSink = 0f;
            BuildFar(run);

            // Pits: dark under the whole level, visible only in the gaps.
            Shapes.Rect("Pit", level, Pit, new Vector2(run.Length + 60f, 6f), new Vector2(run.Length / 2f, GroundY - 3.2f), 33);

            foreach (var s in run.Solids)
            {
                bool floor = s.H >= 3.9f;
                var c = new Vector2(s.X + s.W / 2f, s.Y + s.H / 2f + GroundY);
                if (floor && Art.Get("run_floor") is { } floorArt)
                {
                    // Painted planks over the whole chunk: the top row as painted, the rows below a shade darker.
                    const float th = 1.6f;
                    Tile(floorArt, new Vector2(c.x, s.Top + GroundY - th / 2f), s.W, th, Color.white, 35);
                    for (float top = s.Top - th; top > s.Y + 0.01f; top -= th)
                    {
                        float hh = Mathf.Min(th, top - s.Y);
                        Tile(floorArt, new Vector2(c.x, top + GroundY - hh / 2f), s.W, hh, new Color(0.62f, 0.55f, 0.5f), 34);
                    }
                    Shapes.Rect("EdgeL", level, PlankEdge, new Vector2(0.08f, s.H), new Vector2(s.X + 0.04f, c.y), 36);
                    Shapes.Rect("EdgeR", level, PlankEdge, new Vector2(0.08f, s.H), new Vector2(s.Right - 0.04f, c.y), 36);
                }
                else if (floor)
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
                    // A wall shelf on two brackets, in the same painted wood as the floor.
                    if (Art.Get("run_floor") is { } shelfArt) Tile(shelfArt, c, s.W, s.H, new Color(0.9f, 0.82f, 0.75f), 35);
                    else Shapes.Rect("Shelf", level, Shelf, new Vector2(s.W, s.H), c, 35);
                    Shapes.Rect("ShelfTop", level, PlankTop, new Vector2(s.W, 0.1f), new Vector2(c.x, s.Top + GroundY - 0.05f), 36);
                    Bracket(new Vector2(s.X + 0.45f, s.Y + GroundY), false);
                    Bracket(new Vector2(s.Right - 0.45f, s.Y + GroundY), true);
                }
            }

            BuildBoss(run);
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

        void BuildBoss(NutRun run)
        {
            float x0 = run.ArenaX, x1 = run.ArenaX + NutRun.ArenaW;
            // Gate: three gold-capped wooden bars that sink into the floor once the giant is down.
            gate = new GameObject("Gate").transform;
            gate.SetParent(level, false);
            gate.localPosition = new Vector3(run.BossGate.X + run.BossGate.W / 2f, GroundY, 0f);
            for (int i = -1; i <= 1; i++)
            {
                Shapes.Rect("Bar", gate, PlankDark, new Vector2(0.22f, 4.2f), new Vector2(i * 0.3f, 2.1f), 36);
                Shapes.Disc("Cap", gate, Ui.Gold, 0.3f, new Vector2(i * 0.3f, 4.25f), 37);
            }
            Shapes.Rect("Rail", gate, Shelf, new Vector2(1.1f, 0.2f), new Vector2(0f, 3.2f), 37);

            // Shadow of the jaw on the floor and the "stand here" mark under the rotten tooth.
            jawShadow = Shapes.Rect("JawShadow", level, new Color(0f, 0f, 0f, 0.2f), new Vector2(NutRun.ArenaW, 0.35f), new Vector2((x0 + x1) / 2f, GroundY + 0.1f), 37);
            target = Shapes.Disc("Target", level, new Color(1f, 0.85f, 0.3f, 0.6f), 1f, new Vector2(0f, GroundY + 0.05f), 37);
            target.transform.localScale = new Vector3(1.5f, 0.35f, 1f);

            // Upper jaw: the giant head on the right, a long wooden beam with teeth over the arena.
            bossTop = new GameObject("BossTop").transform;
            bossTop.SetParent(level, false);
            float beamY = GroundY + TeethRest + ToothLen;                  // beam bottom = teeth top
            var head = Art.Get("boss_head") != null
                ? Pic(bossTop, "boss_head", 4.3f, new Vector2(x1 + 1.7f, beamY - 0.6f), 41)    // pivot at the bottom: its grin level with the beam
                : Pic(bossTop, "nutcracker_head", 7.5f, new Vector2(x1 + 1.2f, beamY), 41);
            if (head == null) Shapes.Rect("Head", bossTop, new Color(0.95f, 0.8f, 0.68f), new Vector2(4f, 4f), new Vector2(x1 + 1.2f, beamY + 2f), 41);
            Shapes.Rect("Beam", bossTop, PlankDark, new Vector2(x1 - x0 + 3f, 0.9f), new Vector2((x0 + x1) / 2f + 0.5f, beamY + 0.45f), 40);
            Shapes.Rect("BeamTrim", bossTop, Ui.Gold, new Vector2(x1 - x0 + 3f, 0.12f), new Vector2((x0 + x1) / 2f + 0.5f, beamY + 0.06f), 41);
            for (int i = 0; i < NutRun.BossTeeth; i++)
            {
                bool bad = run.IsRotten(i);
                if (Art.Get(bad ? "boss_tooth_rotten" : "boss_tooth") is { } toothArt)
                {
                    // Painted tooth: hangs from the beam, a bit longer than the hit box so the root hides behind it.
                    float h = ToothLen * 1.25f, k = h / toothArt.bounds.size.y;
                    var art = new GameObject("Tooth" + i).AddComponent<SpriteRenderer>();
                    art.transform.SetParent(bossTop, false);
                    art.sprite = toothArt;
                    art.sortingOrder = 39;
                    art.transform.localScale = new Vector3(1.4f / toothArt.bounds.size.x, k, 1f);   // chunky: as wide as the hit zone
                    art.transform.localPosition = new Vector2(run.ToothX(i), beamY - ToothLen / 2f + (h - ToothLen) / 2f);
                    bossTeeth.Add(art);
                    continue;
                }
                var tooth = Shapes.Rect("Tooth" + i, bossTop, bad ? new Color(0.52f, 0.43f, 0.22f) : new Color(0.97f, 0.95f, 0.88f),
                                        new Vector2(1.5f, ToothLen), new Vector2(run.ToothX(i), beamY - ToothLen / 2f), 39);
                if (bad)
                {
                    Shapes.Disc("Spot", tooth.transform, new Color(0.25f, 0.2f, 0.08f), 0.3f, new Vector2(-0.15f, 0.1f), 40);
                    Shapes.Disc("Spot", tooth.transform, new Color(0.3f, 0.25f, 0.1f), 0.2f, new Vector2(0.2f, -0.2f), 40);
                }
                bossTeeth.Add(tooth);
            }
        }

        /// <summary>Upper-jaw offset (world y) for the boss phase: rest, lift and shake, fast drop, hold, lift back.</summary>
        static float JawOffset(NutRun run, out float shake)
        {
            shake = 0f;
            float drop = NutRun.HeroSize + 0.02f - TeethRest;               // teeth bottom just over the nut
            float t = run.BossTime;
            switch (run.Boss)
            {
                case BossPhase.Warn:
                    float k = Mathf.Clamp01(t / NutRun.WarnTime);
                    shake = k * 0.08f;
                    return Ease.OutCubic(k) * WarnLift;
                case BossPhase.Slam:
                    return Mathf.Lerp(WarnLift, drop, Ease.InQuad(Mathf.Clamp01(t / NutRun.SlamTime)));
                case BossPhase.Hold:
                    return drop;
                case BossPhase.Rise:
                    return Mathf.Lerp(drop, 0f, Ease.OutCubic(Mathf.Clamp01(t / NutRun.RiseTime)));
                case BossPhase.Defeated:
                    return drop - Mathf.Min(6f, t * t * 6f);                 // the giant slumps down
                default:
                    return Mathf.Sin(Time.time * 1.6f) * 0.12f;              // idle breathing
            }
        }

        void RenderBoss(NutRun run)
        {
            if (bossTop == null) return;
            float off = JawOffset(run, out float shake);
            bossTop.localPosition = new Vector3(Mathf.Sin(Time.time * 47f) * shake, off, 0f);
            bossTop.localRotation = run.Boss == BossPhase.Defeated ? Quaternion.Euler(0f, 0f, Mathf.Min(12f, run.BossTime * 20f)) : Quaternion.identity;
            int tgt = run.TargetTooth;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 8f);
            for (int i = 0; i < bossTeeth.Count; i++)
            {
                bossTeeth[i].enabled = !run.ToothGone(i);
                if (i == tgt) bossTeeth[i].color = Color.Lerp(new Color(0.52f, 0.43f, 0.22f), new Color(0.75f, 0.68f, 0.3f), pulse);
            }
            bool active = run.Boss is not (BossPhase.Waiting or BossPhase.Defeated);
            target.enabled = active && tgt >= 0;
            if (tgt >= 0) target.transform.localPosition = new Vector3(run.ToothX(tgt), GroundY + 0.05f, 0f);
            target.color = new Color(1f, 0.85f, 0.3f, 0.35f + 0.4f * pulse);
            // The shadow darkens as the jaw comes down.
            float near = Mathf.InverseLerp(TeethRest, NutRun.HeroSize, TeethRest + off);
            jawShadow.color = new Color(0f, 0f, 0f, 0.12f + 0.4f * near);
            jawShadow.enabled = run.Boss != BossPhase.Defeated;
            if (run.Boss == BossPhase.Defeated) gateSink = Mathf.Min(4.6f, gateSink + Time.deltaTime * 4f);
            gate.localPosition = new Vector3(run.BossGate.X + run.BossGate.W / 2f, GroundY - gateSink, 0f);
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
            // Dim the far layer like the title screen, so the level reads in front of it.
            Shapes.Rect("Dim", far, new Color(0.06f, 0.02f, 0.04f, 0.58f), new Vector2(span + 40f, 30f), new Vector2(span / 2f, 0f), 33);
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

        /// <summary>soldier_walk_1/2 (side view, facing left), or null to waddle the single mini_soldier.</summary>
        /// <summary>run_floor-style art tiled over a w×h box (texture keeps its aspect, repeats along x).</summary>
        void Tile(Sprite art, Vector2 centre, float w, float h, Color tint, int order)
        {
            var tile = new GameObject("Tile").AddComponent<SpriteRenderer>();
            tile.transform.SetParent(level, false);
            tile.sprite = art;
            tile.drawMode = SpriteDrawMode.Tiled;
            tile.color = tint;
            float k = 1.6f / art.bounds.size.y;   // one plank row = 1.6 units tall, like the floor
            tile.transform.localScale = new Vector3(k, k, 1f);
            tile.size = new Vector2(w / k, h / k);
            tile.transform.localPosition = new Vector3(centre.x, centre.y, 0f);
            tile.sortingOrder = order;
        }

        // Cut-out soldier (soldier_body + two legs on one canvas): legs swing around the hips.
        readonly Dictionary<Transform, (Transform front, Transform back, SpriteRenderer[] parts)> rigs = new();
        static readonly Vector2 HipFront = new(195f, 580f), HipBack = new(300f, 580f);   // px on the 512×788 canvas

        static Sprite[] WalkFrames =>
            Art.Get("soldier_walk_1") is { } a && Art.Get("soldier_walk_2") is { } b ? new[] { a, b } : null;

        (Walker, Transform, SpriteRenderer) MakeWalker(Walker w)
        {
            var t = new GameObject("Walker").transform;
            t.SetParent(level, false);
            if (Art.Get("soldier_body") is { } bodyArt && Art.Get("soldier_leg_front") is { } frontArt && Art.Get("soldier_leg_back") is { } backArt)
            {
                float hgt = Walker.Height * 1.08f, k = hgt / bodyArt.bounds.size.y;
                float u = hgt / bodyArt.rect.height;   // world units per canvas px
                Vector2 centre = new(bodyArt.rect.width / 2f, bodyArt.rect.height / 2f);
                SpriteRenderer Part(Transform parent, Sprite sp, Vector2 pos, int order)
                {
                    var sr = new GameObject(sp.name).AddComponent<SpriteRenderer>();
                    sr.transform.SetParent(parent, false);
                    sr.sprite = sp;
                    sr.sortingOrder = order;
                    sr.transform.localScale = new Vector3(k, k, 1f);
                    sr.transform.localPosition = pos;
                    return sr;
                }
                Transform Hip(Vector2 hipPx, Sprite sp, int order, out SpriteRenderer sr)
                {
                    var off = new Vector2(hipPx.x - centre.x, centre.y - hipPx.y) * u;   // hip relative to the canvas centre
                    var pivot = new GameObject("Hip").transform;
                    pivot.SetParent(t, false);
                    pivot.localPosition = new Vector2(off.x, hgt / 2f + off.y);
                    sr = Part(pivot, sp, -off, order);
                    return pivot;
                }
                var back = Hip(HipBack, backArt, 37, out var backSr);
                var front = Hip(HipFront, frontArt, 37, out var frontSr);
                frontSr.sortingOrder = 38;
                var torso = Part(t, bodyArt, new Vector2(0f, hgt / 2f), 39);
                Shapes.Disc("Shadow", t, new Color(0f, 0f, 0f, 0.3f), 1f, new Vector2(0f, 0.02f), 36).transform.localScale = new Vector3(1.1f, 0.2f, 1f);
                rigs[t] = (front, back, new[] { torso, frontSr, backSr });
                return (w, t, torso);
            }
            bool framed = WalkFrames != null;
            var body = Pic(t, framed ? "soldier_walk_1" : "mini_soldier", Walker.Height * 1.08f, new Vector2(0f, Walker.Height * 0.54f), 38);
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
            float camTarget = Mathf.Clamp(run.X + halfWidth * 0.25f, halfWidth - 6f, run.Length - halfWidth + 2f);
            // In the boss arena the camera frames the whole jaw.
            if (run.InArena && run.Boss != BossPhase.Defeated) camTarget = run.ArenaX + NutRun.ArenaW / 2f + 2.2f;
            camX = Mathf.Lerp(camX, camTarget, 1f - Mathf.Exp(-6f * Time.deltaTime));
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
                    float fade = Mathf.Clamp01(1f - (d - 0.3f) * 2f);
                    if (rigs.TryGetValue(tr, out var deadRig))
                        foreach (var part in deadRig.parts) part.color = new Color(1f, 1f, 1f, fade);
                    else body.color = new Color(body.color.r, body.color.g, body.color.b, fade);
                    tr.gameObject.SetActive(d < 0.9f);
                    continue;
                }
                // Toy-soldier waddle: rock side to side, hop on each step, lean into the walk.
                float phase = t * 7f + w.Min;
                float step = Mathf.Abs(Mathf.Sin(phase));
                if (WalkFrames is { } frames) body.sprite = frames[Mathf.Sin(phase) > 0f ? 0 : 1];   // two-frame march
                tr.localPosition = new Vector3(w.X, GroundY + w.Y + step * 0.12f, 0f);
                bool rigged = rigs.TryGetValue(tr, out var rig);
                if (rigged)
                {
                    // March: legs swing opposite each other, the body bobs on every step.
                    rig.front.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * 24f);
                    rig.back.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Sin(phase) * 24f);
                }
                tr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * (rigged ? 2.5f : 7f) - w.Dir * (rigged ? 2f : 4f));
                tr.localScale = new Vector3(-w.Dir * (1f + (1f - step) * 0.04f), 1f - (1f - step) * 0.05f, 1f);
            }

            RenderBoss(run);

            foreach (var (k, sr, size) in kernels)
            {
                sr.enabled = !k.Taken;
                if (!sr.enabled) continue;
                // Coins hover: a slow float up and down, each a little out of step with its neighbours.
                sr.transform.localPosition = new Vector3(k.X, k.Y + GroundY + Mathf.Sin(t * 2.4f + k.X * 0.9f) * 0.12f, 0f);
            }
        }

        /// <summary>World position of the hero, for particles.</summary>
        public Vector2 HeroWorld(NutRun run) => new(run.X - camX, run.Y + GroundY + NutRun.HeroSize / 2f);
    }
}
