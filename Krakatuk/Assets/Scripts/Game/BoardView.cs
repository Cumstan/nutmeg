using UnityEngine;

namespace Krakatuk
{
    /// <summary>
    /// The wooden board mini-games are played on: drops from above, bounces twice and settles
    /// as the backdrop; slides back up when the mini-game ends. Sorting orders 16–19.
    /// </summary>
    public sealed class BoardView
    {
        const float StartY = 12f, Height = 8.6f, CenterY = -0.3f;
        const float FallTime = 0.42f, Bounce1 = 0.24f, Bounce2 = 0.13f, OutTime = 0.35f;
        const float Hop1 = 0.9f, Hop2 = 0.25f;
        const int Planks = 5;

        static readonly Color Frame = new(0.45f, 0.26f, 0.12f);
        static readonly Color FrameGold = new(0.91f, 0.7f, 0.23f);
        static readonly Color WoodA = new(0.62f, 0.4f, 0.22f);
        static readonly Color WoodB = new(0.57f, 0.36f, 0.19f);
        static readonly Color Seam = new(0.3f, 0.17f, 0.08f);

        enum Phase { Hidden, In, Shown, Out }

        readonly Transform root;
        readonly SpriteRenderer goldRim, frame;
        readonly SpriteRenderer[] planks = new SpriteRenderer[Planks];
        readonly SpriteRenderer[] seams = new SpriteRenderer[Planks - 1];
        readonly SpriteRenderer[] nails = new SpriteRenderer[4];
        readonly SpriteRenderer art;   // mini_board sprite; primitives are the fallback
        Phase phase;
        float phaseStart;
        bool landed;

        public BoardView(Transform parent)
        {
            root = new GameObject("Board").transform;
            root.SetParent(parent, false);
            goldRim = Shapes.Rect("Rim", root, FrameGold, Vector2.one, Vector2.zero, 16);
            frame = Shapes.Rect("Frame", root, Frame, Vector2.one, Vector2.zero, 17);
            for (int i = 0; i < Planks; i++)
                planks[i] = Shapes.Rect("Plank" + i, root, i % 2 == 0 ? WoodA : WoodB, Vector2.one, Vector2.zero, 18);
            for (int i = 0; i < seams.Length; i++)
                seams[i] = Shapes.Rect("Seam" + i, root, Seam, Vector2.one, Vector2.zero, 19);
            for (int i = 0; i < nails.Length; i++)
                nails[i] = Shapes.Disc("Nail" + i, root, FrameGold, 0.22f, Vector2.zero, 19);
            var sprite = Art.Get("mini_board");
            if (sprite != null)
            {
                art = new GameObject("Art").AddComponent<SpriteRenderer>();
                art.transform.SetParent(root, false);
                art.sprite = sprite;
                art.sortingOrder = 18;
                goldRim.enabled = frame.enabled = false;
                foreach (var r in planks) r.enabled = false;
                foreach (var r in seams) r.enabled = false;
                foreach (var r in nails) r.enabled = false;
            }
            root.gameObject.SetActive(false);
        }

        public Transform Root => root;
        public float HalfWidth { get; private set; }
        public float HalfHeight => Height / 2f - 0.5f;
        public float Center => CenterY;

        /// <summary>True once it has landed and the mini-game may start.</summary>
        public bool Ready => phase == Phase.Shown || (phase == Phase.In && landed);
        public bool Hidden => phase == Phase.Hidden;

        /// <param name="halfScreenWidth">Visible half width in world units.</param>
        public void DropIn(float halfScreenWidth)
        {
            HalfWidth = Mathf.Min(halfScreenWidth - 0.4f, 8.6f);
            Layout(HalfWidth * 2f);
            phase = Phase.In;
            phaseStart = Time.time;
            landed = false;
            root.gameObject.SetActive(true);
            root.localPosition = new Vector3(0f, StartY, 0f);
        }

        public void LiftOut()
        {
            if (phase == Phase.Hidden) return;
            phase = Phase.Out;
            phaseStart = Time.time;
        }

        public void HideNow()
        {
            phase = Phase.Hidden;
            root.gameObject.SetActive(false);
        }

        /// <returns>true on the frame the board first hits the table (for shake + sound).</returns>
        public bool Tick()
        {
            float t = Time.time - phaseStart;
            switch (phase)
            {
                case Phase.In:
                    bool impact = !landed && t >= FallTime;
                    if (impact) landed = true;
                    root.localPosition = new Vector3(0f, CenterY + DropOffset(t), 0f);
                    if (t >= FallTime + Bounce1 + Bounce2) phase = Phase.Shown;
                    return impact;
                case Phase.Out:
                    float p = Mathf.Clamp01(t / OutTime);
                    // Small dip, then up: reads as being yanked away.
                    float y = p < 0.2f ? -0.3f * Mathf.Sin(p / 0.2f * Mathf.PI) : (StartY + 2f) * Mathf.Pow((p - 0.2f) / 0.8f, 2f);
                    root.localPosition = new Vector3(0f, CenterY + y, 0f);
                    if (p >= 1f) HideNow();
                    return false;
                case Phase.Shown:
                    root.localPosition = new Vector3(0f, CenterY, 0f);
                    return false;
            }
            return false;
        }

        // Gravity fall onto the table, then two small hops.
        static float DropOffset(float t)
        {
            float top = StartY - CenterY;
            if (t < FallTime) { float p = t / FallTime; return top * (1f - p * p); }
            t -= FallTime;
            if (t < Bounce1) { float q = t / Bounce1; return Hop1 * 4f * q * (1f - q); }
            t -= Bounce1;
            if (t < Bounce2) { float q = t / Bounce2; return Hop2 * 4f * q * (1f - q); }
            return 0f;
        }

        void Layout(float width)
        {
            if (art != null)
            {
                var size = art.sprite.bounds.size;
                art.transform.localScale = new Vector3((width + 0.5f) / size.x, (Height + 0.5f) / size.y, 1f);
                return;
            }
            goldRim.transform.localScale = new Vector3(width + 0.5f, Height + 0.5f, 1f);
            frame.transform.localScale = new Vector3(width + 0.3f, Height + 0.3f, 1f);
            float plankH = (Height - 0.3f) / Planks;
            float bottom = -(Height - 0.3f) / 2f;
            for (int i = 0; i < Planks; i++)
            {
                planks[i].transform.localScale = new Vector3(width - 0.2f, plankH, 1f);
                planks[i].transform.localPosition = new Vector3(0f, bottom + plankH * (i + 0.5f), 0f);
            }
            for (int i = 0; i < seams.Length; i++)
            {
                seams[i].transform.localScale = new Vector3(width - 0.2f, 0.05f, 1f);
                seams[i].transform.localPosition = new Vector3(0f, bottom + plankH * (i + 1), 0f);
            }
            float nx = width / 2f - 0.25f, ny = Height / 2f - 0.25f;
            nails[0].transform.localPosition = new Vector3(-nx, ny, 0f);
            nails[1].transform.localPosition = new Vector3(nx, ny, 0f);
            nails[2].transform.localPosition = new Vector3(-nx, -ny, 0f);
            nails[3].transform.localPosition = new Vector3(nx, -ny, 0f);
        }
    }
}
