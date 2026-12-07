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
        Transform pendulum, hand;
        SpriteRenderer star;

        public RoomView(Transform parent)
        {
            root = new GameObject("Room").transform;
            root.SetParent(parent, false);

            Shapes.Rect("Wall", root, Wall, new Vector2(40f, 20f), new Vector2(0f, 3f), -20);
            for (int i = -10; i <= 10; i++)
                Shapes.Rect("Stripe", root, WallStripe, new Vector2(0.35f, 20f), new Vector2(i * 1.6f, 3f), -19);
            Shapes.Rect("Floor", root, Floor, new Vector2(40f, 4f), new Vector2(0f, -5.6f), -18);
            Shapes.Rect("Skirting", root, Trim, new Vector2(40f, 0.25f), new Vector2(0f, -3.6f), -17);

            items["garland"] = Garland();
            items["rug"] = Rug();
            items["window"] = Window();
            items["gifts"] = Gifts();
            items["clock"] = Clock();
            items["fireplace"] = Fireplace();
            items["tree"] = Tree();
            items["star"] = Star();
            Refresh();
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
            if (pendulum != null) pendulum.localRotation = Quaternion.Euler(0f, 0f, 18f * Mathf.Sin(t * 3.2f));
            if (hand != null) hand.localRotation = Quaternion.Euler(0f, 0f, -t * 6f);
            if (star != null) star.transform.localRotation = Quaternion.Euler(0f, 0f, 5f * Mathf.Sin(t * 2f));
        }

        Transform Group(string name, Vector2 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            t.localPosition = pos;
            return t;
        }

        GameObject Garland()
        {
            var g = Group("Garland", new Vector2(0f, 4.6f));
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
            var g = Group("Rug", new Vector2(0f, -4.5f));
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
            var g = Group("Window", new Vector2(-7.2f, 1.9f));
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
            var g = Group("Gifts", new Vector2(-5.6f, -4.3f));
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

        GameObject Clock()
        {
            var g = Group("Clock", new Vector2(7.2f, 3.0f));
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

        GameObject Fireplace()
        {
            var g = Group("Fireplace", new Vector2(7.2f, -3f));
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
            var g = Group("Tree", new Vector2(-7.2f, -2.2f));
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
            var g = Group("Star", new Vector2(-7.2f, -0.45f));
            star = Shapes.Tri("StarUp", g, Ui.Gold, new Vector2(0.7f, 0.6f), Vector2.zero, -11);
            var down = Shapes.Tri("StarDown", star.transform, Ui.Gold, new Vector2(1f, 1f), new Vector2(0f, -0.25f), -11);
            down.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            return g.gameObject;
        }
    }
}
