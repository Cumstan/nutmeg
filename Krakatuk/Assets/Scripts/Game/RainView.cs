using System.Collections.Generic;
using Krakatuk.Core;
using UnityEngine;

namespace Krakatuk
{
    /// <summary>Draws NutRain items: nut sprites, coal, and booster tokens with a symbol.</summary>
    public sealed class RainView
    {
        static readonly string[] NutIds = { "hazel", "walnut", "almond", "coconut" };
        const float NutScale = 0.75f, TokenSize = 1.1f;

        readonly Transform root;
        readonly Font font;
        readonly SpriteRenderer dim;      // darkens the stage so the mini-game reads as its own mode
        readonly Dictionary<RainItem, Token> live = new();
        readonly Stack<Token> pool = new();

        sealed class Token
        {
            public Transform Tf;
            public SpriteRenderer Body;
            public TextMesh Icon;
        }

        public RainView(Transform parent, Font font)
        {
            this.font = font;
            root = new GameObject("Rain").transform;
            root.SetParent(parent, false);
            dim = Shapes.Rect("Dim", root, new Color(0.05f, 0.02f, 0.03f, 0.6f), new Vector2(60f, 30f), Vector2.zero, 15);
            dim.enabled = false;
        }

        public void SetActive(bool active) => dim.enabled = active;

        public static Color BoostColor(RainKind kind) => kind switch
        {
            RainKind.Heal => new Color(0.95f, 0.45f, 0.55f),
            RainKind.Slow => new Color(0.45f, 0.75f, 1f),
            RainKind.Wide => new Color(0.4f, 0.85f, 0.45f),
            RainKind.Shield => new Color(0.95f, 0.75f, 0.25f),
            _ => Color.white,
        };

        public static string BoostIcon(RainKind kind) => kind switch
        {
            RainKind.Heal => "♥",
            RainKind.Slow => "≈",
            RainKind.Wide => "↔",
            RainKind.Shield => "◆",
            _ => "",
        };

        public static Color DebrisColor(RainItem it) => it.Kind switch
        {
            RainKind.Nut => Art.Look(NutIds[it.Variant % NutIds.Length]).Debris,
            RainKind.Coal => Art.Look("coal").Debris,
            _ => BoostColor(it.Kind),
        };

        public void Render(NutRain rain)
        {
            // Release tokens whose item is gone
            var gone = new List<RainItem>();
            foreach (var kv in live) if (!kv.Key.Alive) gone.Add(kv.Key);
            foreach (var it in gone) { Release(live[it]); live.Remove(it); }

            foreach (var it in rain.Items)
            {
                if (!live.TryGetValue(it, out var token)) live[it] = token = Acquire(it);
                token.Tf.localPosition = new Vector3(it.X, it.Y, 0f);
                token.Body.transform.localRotation = Quaternion.Euler(0f, 0f, it.Kind <= RainKind.Coal ? it.Angle : 0f);
            }
        }

        public void Clear()
        {
            dim.enabled = false;
            foreach (var t in live.Values) Release(t);
            live.Clear();
        }

        Token Acquire(RainItem it)
        {
            var token = pool.Count > 0 ? pool.Pop() : Create();
            token.Tf.gameObject.SetActive(true);

            if (it.Kind is RainKind.Nut or RainKind.Coal)
            {
                string id = it.Kind == RainKind.Coal ? "coal" : NutIds[it.Variant % NutIds.Length];
                var look = Art.Look(id);
                token.Body.sprite = Art.NutSprite(id);
                token.Body.color = look.Tint;
                float s = NutScale * look.Scale * (token.Body.sprite == Shapes.Circle ? 1.3f : 1f);
                token.Body.transform.localScale = Vector3.one * s;
                token.Icon.text = "";
            }
            else
            {
                token.Body.sprite = Shapes.Circle;
                token.Body.color = BoostColor(it.Kind);
                token.Body.transform.localScale = Vector3.one * TokenSize;
                token.Icon.text = BoostIcon(it.Kind);
            }
            return token;
        }

        Token Create()
        {
            var go = new GameObject("RainItem");
            go.transform.SetParent(root, false);
            var body = new GameObject("Body").AddComponent<SpriteRenderer>();
            body.transform.SetParent(go.transform, false);
            body.sortingOrder = 20;

            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(go.transform, false);
            var icon = iconGo.AddComponent<TextMesh>();
            icon.font = font;
            icon.fontSize = 96;
            icon.characterSize = 0.075f;
            icon.anchor = TextAnchor.MiddleCenter;
            icon.alignment = TextAlignment.Center;
            icon.color = Color.white;
            var mr = iconGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            mr.sortingOrder = 21;

            return new Token { Tf = go.transform, Body = body, Icon = icon };
        }

        void Release(Token t)
        {
            t.Tf.gameObject.SetActive(false);
            pool.Push(t);
        }
    }
}
