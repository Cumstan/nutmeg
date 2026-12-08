using System.Collections.Generic;
using Krakatuk.Core;
using UnityEngine;

namespace Krakatuk
{
    /// <summary>
    /// Draws «Орех в бегах» over everything (orders 30–45) and scrolls the level, not the camera.
    /// Primitives only for now; the sprite list is in ART_PROMPTS.md, section J.
    /// </summary>
    public sealed class NutRunView
    {
        const float GroundY = -3.2f;                       // world y of the level's ground top
        static readonly Color Sky = new(0.3f, 0.08f, 0.1f);
        static readonly Color Wall = new(0.34f, 0.09f, 0.11f);
        static readonly Color WallDark = new(0.3f, 0.075f, 0.095f);
        static readonly Color Plank = new(0.45f, 0.26f, 0.14f);
        static readonly Color PlankTop = new(0.7f, 0.46f, 0.25f);
        static readonly Color Shelf = new(0.62f, 0.4f, 0.2f);
        static readonly Color Coat = new(0.75f, 0.12f, 0.14f);
        static readonly Color Skin = new(0.96f, 0.82f, 0.68f);

        readonly Transform root, level, far;
        readonly SpriteRenderer hero, heroShadow;
        readonly List<(Walker w, Transform t, Transform jaw)> walkers = new();
        readonly List<(Kernel k, SpriteRenderer sr)> kernels = new();
        readonly List<Transform> farProps = new();
        float camX;

        public NutRunView(Transform parent)
        {
            root = new GameObject("NutRun").transform;
            root.SetParent(parent, false);
            Shapes.Rect("Backdrop", root, Sky, new Vector2(80f, 30f), Vector2.zero, 30);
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

        public void Show(NutRun run)
        {
            foreach (Transform c in level) Object.Destroy(c.gameObject);
            foreach (Transform c in far) Object.Destroy(c.gameObject);
            walkers.Clear();
            kernels.Clear();
            farProps.Clear();

            // Far layer (parallax 0.4): wallpaper strips and a few windows with moonlight.
            for (int i = 0; i < Mathf.CeilToInt(run.Length * 0.4f / 3f) + 12; i++)
            {
                var strip = Shapes.Rect("Strip", far, i % 2 == 0 ? Wall : WallDark, new Vector2(1.5f, 14f), new Vector2(i * 3f - 15f, 2f), 31);
                farProps.Add(strip.transform);
                if (i % 5 == 2)
                {
                    Shapes.Rect("Window", far, new Color(0.12f, 0.16f, 0.3f), new Vector2(2.2f, 3f), new Vector2(i * 3f - 15f, 1.5f), 32);
                    Shapes.Disc("Moon", far, new Color(0.95f, 0.92f, 0.75f, 0.9f), 0.6f, new Vector2(i * 3f - 14.6f, 2.4f), 33);
                }
            }

            foreach (var s in run.Solids)
            {
                bool ground = s.Top <= 0.01f;
                var c = new Vector2(s.X + s.W / 2f, s.Y + s.H / 2f + GroundY);
                Shapes.Rect("Solid", level, ground ? Plank : Shelf, new Vector2(s.W, s.H), c, 34);
                Shapes.Rect("Top", level, PlankTop, new Vector2(s.W, 0.14f), new Vector2(c.x, s.Top + GroundY - 0.07f), 35);
                if (ground)
                    for (float x = s.X + 1.2f; x < s.Right - 0.2f; x += 1.6f)
                        Shapes.Rect("Seam", level, Plank * 0.75f, new Vector2(0.06f, s.H - 0.2f), new Vector2(x, c.y - 0.1f), 35);
            }

            foreach (var w in run.Walkers) walkers.Add(MakeWalker(w));

            foreach (var k in run.Kernels)
            {
                var sr = Shapes.Disc("Kernel", level, new Color(1f, 0.82f, 0.35f), 0.45f, new Vector2(k.X, k.Y + GroundY), 39);
                Shapes.Disc("Shine", sr.transform, new Color(1f, 1f, 1f, 0.7f), 0.35f, new Vector2(-0.12f, 0.12f), 40);
                kernels.Add((k, sr));
            }

            // Goal: a tall gold star on a pole.
            var goal = new Vector2(run.GoalX, GroundY);
            Shapes.Rect("Pole", level, new Color(0.85f, 0.85f, 0.8f), new Vector2(0.14f, 4f), goal + new Vector2(0f, 2f), 36);
            Shapes.Tri("Flag", level, Ui.Red, new Vector2(1.4f, 0.9f), goal + new Vector2(0.75f, 3.4f), 37)
                  .transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            Shapes.Disc("Top", level, Ui.Gold, 0.5f, goal + new Vector2(0f, 4.1f), 37);

            hero.sprite = Art.NutSprite("walnut");
            hero.color = Art.Look("walnut").Tint;
            float size = NutRun.HeroSize / Mathf.Max(0.01f, hero.sprite.bounds.size.y);
            hero.transform.localScale = Vector3.one * size * (hero.sprite == Shapes.Circle ? 1f : 1.15f);
            camX = run.X;
            root.gameObject.SetActive(true);
            Render(run, 0f);
        }

        public void Hide() => root.gameObject.SetActive(false);

        (Walker, Transform, Transform) MakeWalker(Walker w)
        {
            // A little wooden nutcracker: black shako, face, red coat, white belt, snapping jaw.
            var t = new GameObject("Walker").transform;
            t.SetParent(level, false);
            float h = Walker.Height, wd = Walker.Width;
            Shapes.Rect("Legs", t, new Color(0.1f, 0.1f, 0.14f), new Vector2(wd * 0.6f, h * 0.22f), new Vector2(0f, h * 0.11f), 36);
            Shapes.Rect("Coat", t, Coat, new Vector2(wd, h * 0.38f), new Vector2(0f, h * 0.4f), 37);
            Shapes.Rect("Belt", t, Color.white, new Vector2(wd, 0.09f), new Vector2(0f, h * 0.3f), 38);
            Shapes.Rect("Face", t, Skin, new Vector2(wd * 0.72f, h * 0.2f), new Vector2(0f, h * 0.7f), 37);
            Shapes.Disc("EyeL", t, Color.black, 0.09f, new Vector2(-0.15f, h * 0.73f), 38);
            Shapes.Disc("EyeR", t, Color.black, 0.09f, new Vector2(0.15f, h * 0.73f), 38);
            Shapes.Rect("Shako", t, new Color(0.08f, 0.08f, 0.1f), new Vector2(wd * 0.78f, h * 0.24f), new Vector2(0f, h * 0.9f), 37);
            Shapes.Disc("Badge", t, Ui.Gold, 0.16f, new Vector2(0f, h * 0.9f), 38);
            var jaw = new GameObject("Jaw").transform;
            jaw.SetParent(t, false);
            jaw.localPosition = new Vector3(0f, h * 0.6f, 0f);
            Shapes.Rect("JawBlock", jaw, new Color(0.55f, 0.32f, 0.18f), new Vector2(wd * 0.72f, 0.16f), new Vector2(0f, -0.08f), 38);
            Shapes.Rect("Beard", jaw, Color.white, new Vector2(wd * 0.5f, 0.1f), new Vector2(0f, -0.2f), 38);
            return (w, t, jaw);
        }

        public void Render(NutRun run, float halfWidth)
        {
            // Camera leads a bit in front of the nut.
            float target = Mathf.Clamp(run.X + halfWidth * 0.25f, halfWidth - 6f, run.Length - halfWidth);
            camX = Mathf.Lerp(camX, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
            level.localPosition = new Vector3(-camX, 0f, 0f);
            far.localPosition = new Vector3(-camX * 0.4f, 0f, 0f);

            float t = Time.time;
            hero.transform.localPosition = new Vector3(run.X - camX, run.Y + GroundY + NutRun.HeroSize / 2f, 0f);
            hero.transform.localRotation = Quaternion.Euler(0f, 0f, -run.Rolled / (NutRun.HeroSize * 0.5f) * Mathf.Rad2Deg);
            hero.color = run.Invulnerable && Mathf.Repeat(t * 12f, 1f) < 0.5f ? new Color(1f, 1f, 1f, 0.35f) : Art.Look("walnut").Tint;
            heroShadow.transform.localPosition = new Vector3(run.X - camX, GroundY + 0.03f, 0f);
            heroShadow.transform.localScale = new Vector3(0.9f, 0.22f, 1f) * Mathf.Clamp01(1f - run.Y / 6f);
            heroShadow.enabled = run.Y > -0.5f;

            foreach (var (w, tr, jaw) in walkers)
            {
                if (!w.Alive)
                {
                    // Flattened, then sinks away.
                    tr.localScale = new Vector3(1.3f, Mathf.Max(0.05f, 0.25f - w.DeadTime * 0.3f), 1f);
                    tr.localPosition = new Vector3(w.X, GroundY + w.Y - w.DeadTime * 0.5f, 0f);
                    tr.gameObject.SetActive(w.DeadTime < 0.8f);
                    continue;
                }
                tr.localPosition = new Vector3(w.X, GroundY + w.Y + Mathf.Abs(Mathf.Sin(t * 8f + w.Min)) * 0.08f, 0f);
                tr.localScale = new Vector3(-w.Dir, 1f, 1f);
                float snap = Mathf.Max(0f, Mathf.Sin(t * 6f + w.Max));
                jaw.localPosition = new Vector3(0f, Walker.Height * 0.6f - snap * 0.12f, 0f);
            }

            foreach (var (k, sr) in kernels)
            {
                sr.enabled = !k.Taken;
                sr.transform.localPosition = new Vector3(k.X, k.Y + GroundY + Mathf.Sin(t * 3f + k.X) * 0.1f, 0f);
            }
        }

        /// <summary>World position of the hero, for particles.</summary>
        public Vector2 HeroWorld(NutRun run) => new(run.X - camX, run.Y + GroundY + NutRun.HeroSize / 2f);
    }
}
