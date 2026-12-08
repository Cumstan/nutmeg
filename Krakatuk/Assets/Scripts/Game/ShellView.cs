using Krakatuk.Core;
using UnityEngine;

namespace Krakatuk
{
    /// <summary>Draws the shell game on the board: four cups with shadows and the golden nut. Orders 20–24.</summary>
    public sealed class ShellView
    {
        const float LiftHeight = 1.6f;

        readonly Transform root;
        readonly Transform[] cups = new Transform[ShellGame.Cups];
        readonly SpriteRenderer[] shadows = new SpriteRenderer[ShellGame.Cups];
        readonly SpriteRenderer[] marks = new SpriteRenderer[ShellGame.Cups];
        readonly SpriteRenderer nut, glow;

        public ShellView(Transform board)
        {
            root = new GameObject("Shells").transform;
            root.SetParent(board, false);

            var cupSprite = Art.Get("mini_cup");
            for (int i = 0; i < cups.Length; i++)
            {
                shadows[i] = Shapes.Disc("Shadow" + i, root, new Color(0f, 0f, 0f, 0.35f), 1f, Vector2.zero, 20);
                shadows[i].transform.localScale = new Vector3(2.8f, 0.55f, 1f);

                cups[i] = new GameObject("Cup" + i).transform;
                cups[i].SetParent(root, false);
                if (cupSprite != null)
                {
                    var sr = new GameObject("Body").AddComponent<SpriteRenderer>();
                    sr.transform.SetParent(cups[i], false);
                    sr.sprite = cupSprite;
                    sr.sortingOrder = 23;
                    float s = ShellGame.CupHeight / cupSprite.bounds.size.y;
                    sr.transform.localScale = Vector3.one * s;
                    sr.transform.localPosition = new Vector3(0f, ShellGame.CupHeight / 2f, 0f);
                }
                else
                {
                    Shapes.Rect("Body", cups[i], Ui.Red, new Vector2(1.8f, ShellGame.CupHeight),
                                new Vector2(0f, ShellGame.CupHeight / 2f), 23);
                    Shapes.Rect("Band", cups[i], Ui.Gold, new Vector2(1.8f, 0.2f), new Vector2(0f, 0.5f), 24);
                }
                // Red / green ring under a revealed cup: was the pick right?
                marks[i] = Shapes.Disc("Mark" + i, root, Color.clear, 1f, Vector2.zero, 21);
                marks[i].transform.localScale = new Vector3(3f, 0.65f, 1f);
            }

            glow = Shapes.Disc("NutGlow", root, new Color(1f, 0.85f, 0.3f, 0.35f), 1.5f, Vector2.zero, 21);
            nut = new GameObject("GoldenNut").AddComponent<SpriteRenderer>();
            nut.transform.SetParent(root, false);
            nut.sprite = Art.NutSprite("krakatuk");
            nut.color = Art.Look("krakatuk").Tint;
            nut.sortingOrder = 22;
            nut.transform.localScale = Vector3.one * (nut.sprite == Shapes.Circle ? 0.9f : 0.75f);
            root.gameObject.SetActive(false);
        }

        public void Show() => root.gameObject.SetActive(true);

        public void Hide() => root.gameObject.SetActive(false);

        public void Render(ShellGame g)
        {
            for (int i = 0; i < cups.Length; i++)
            {
                float x = g.CupX(i), y = g.CupY(i);
                float lift = Ease(g.Lift(i));
                cups[i].localPosition = new Vector3(x, y + lift * LiftHeight, 0f);
                cups[i].localRotation = Quaternion.Euler(0f, 0f, lift * (i - (cups.Length - 1) / 2f) * -6f);
                shadows[i].transform.localPosition = new Vector3(x, g.Y, 0f);
                var sc = shadows[i].color;
                sc.a = 0.35f * (1f - 0.5f * lift);
                shadows[i].color = sc;

                bool revealed = g.Phase == ShellPhase.Reveal && i == g.Picked;
                marks[i].transform.localPosition = new Vector3(x, g.Y, 0f);
                marks[i].color = revealed
                    ? (g.LastCorrect ? new Color(0.4f, 1f, 0.45f, 0.6f) : new Color(1f, 0.3f, 0.3f, 0.6f))
                    : Color.clear;
            }

            nut.enabled = glow.enabled = g.NutVisible;
            if (g.NutVisible)
            {
                float nx = g.CupX(g.NutCup);
                nut.transform.localPosition = new Vector3(nx, g.Y + 0.45f, 0f);
                glow.transform.localPosition = new Vector3(nx, g.Y + 0.45f, 0f);
                float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 6f);
                glow.transform.localScale = Vector3.one * 1.5f * pulse;
            }
        }

        static float Ease(float t) => 1f - (1f - t) * (1f - t);
    }
}
