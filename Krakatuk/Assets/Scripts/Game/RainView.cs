using System.Collections.Generic;
using Krakatuk.Core;
using UnityEngine;

namespace Krakatuk
{
    /// <summary>Draws NutRain items: nut sprites, coal, and booster tokens with a symbol.</summary>
    public sealed class RainView
    {
        static readonly string[] NutIds = { "hazel", "walnut", "almond", "coconut" };
        const float NutScale = 1.0f, TokenSize = 1.25f;

        readonly Transform root;
        readonly Font font;
        readonly SpriteRenderer dim;      // darkens the stage so the mini-game reads as its own mode
        readonly Dictionary<RainItem, Token> live = new();
        readonly Stack<Token> pool = new();

        sealed class Token
        {
            public Transform Tf;
            public SpriteRenderer Body, IconArt;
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

        static string BoostName(RainKind kind) => kind switch
        {
            RainKind.Heal => "heal",
            RainKind.Slow => "slow",
            RainKind.Wide => "wide",
            _ => "shield",
        };

        /// <summary>Wrapped present in the boost's colour (Gemini art), or null.</summary>
        public static Sprite GiftSprite(RainKind kind) => Art.Get("mini_gift_" + kind switch
        {
            RainKind.Heal => "pink",
            RainKind.Slow => "blue",
            RainKind.Wide => "green",
            _ => "gold",
        });

        /// <summary>The boost's own icon (tooth, snowflake, branch, gingerbread shield), or null.</summary>
        public static Sprite BoostSprite(RainKind kind) => Art.Get("boost_" + BoostName(kind));

        /// <summary>Puts a present with the boost icon on its front into two renderers; false if the art is missing.</summary>
        public static bool DressGift(SpriteRenderer box, SpriteRenderer icon, RainKind kind, float height)
        {
            var gift = GiftSprite(kind);
            var mark = BoostSprite(kind);
            if (gift == null || mark == null) return false;
            box.sprite = gift;
            box.color = Color.white;
            box.transform.localScale = Vector3.one * (height / gift.bounds.size.y);
            icon.sprite = mark;
            icon.enabled = true;
            float iconSize = height * 0.42f;
            icon.transform.localScale = Vector3.one * (iconSize / Mathf.Max(mark.bounds.size.x, mark.bounds.size.y));
            icon.transform.localPosition = new Vector3(0f, -height * 0.17f, 0f);   // centre of the plain front face
            return true;
        }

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
                token.IconArt.enabled = false;
            }
            else if (DressGift(token.Body, token.IconArt, it.Kind, TokenSize * 1.35f))
            {
                token.Icon.text = "";
            }
            else
            {
                token.IconArt.enabled = false;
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

            var iconArt = new GameObject("IconArt").AddComponent<SpriteRenderer>();
            iconArt.transform.SetParent(go.transform, false);
            iconArt.sortingOrder = 21;
            iconArt.enabled = false;
            return new Token { Tf = go.transform, Body = body, Icon = icon, IconArt = iconArt };
        }

        void Release(Token t)
        {
            t.Tf.gameObject.SetActive(false);
            pool.Push(t);
        }
    }
}
