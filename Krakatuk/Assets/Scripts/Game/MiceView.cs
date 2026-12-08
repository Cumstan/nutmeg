using Krakatuk.Core;
using UnityEngine;

namespace Krakatuk
{
    /// <summary>Draws MouseHoles on the board: holes, and a mouse / tin soldier / gift per hole. Orders 20–24.</summary>
    public sealed class MiceView
    {
        static readonly Color Hole = new(0.12f, 0.06f, 0.04f);
        static readonly Color HoleRim = new(0.35f, 0.2f, 0.1f);
        static readonly Color Fur = new(0.6f, 0.6f, 0.66f);
        static readonly Color Pink = new(0.95f, 0.6f, 0.65f);
        static readonly Color Coat = new(0.78f, 0.12f, 0.15f);
        static readonly Color Skin = new(0.96f, 0.82f, 0.7f);

        readonly Transform root;
        readonly Slot[] slots = new Slot[6];
        readonly Font font;

        sealed class Slot
        {
            public Transform Hole, Mouse, Soldier, Gift;
            public SpriteRenderer GiftBox, Shadow, GiftArt, GiftMark;
            public Transform GiftPrim;
            public TextMesh GiftIcon;
        }

        public MiceView(Transform parent, Font font)
        {
            this.font = font;
            root = new GameObject("Mice").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < slots.Length; i++) slots[i] = MakeSlot(i);
            root.gameObject.SetActive(false);
        }

        /// <summary>The view is parented to the board, so holes ride down with it.</summary>
        public void Show(MouseHoles game)
        {
            root.gameObject.SetActive(true);
            root.localPosition = Vector3.zero;
            for (int i = 0; i < slots.Length; i++)
            {
                var (x, y) = game.Holes[i];
                slots[i].Hole.localPosition = new Vector3(x, y, 0f);
                foreach (var t in new[] { slots[i].Mouse, slots[i].Soldier, slots[i].Gift })
                    t.gameObject.SetActive(false);
            }
        }

        public void Render(MouseHoles game)
        {
            foreach (var s in slots)
            {
                s.Shadow.enabled = false;
                s.Mouse.gameObject.SetActive(false);
                s.Soldier.gameObject.SetActive(false);
                s.Gift.gameObject.SetActive(false);
            }
            foreach (var c in game.Critters)
            {
                var slot = slots[c.Hole];
                var t = c.Kind switch
                {
                    CritterKind.Mouse => slot.Mouse,
                    CritterKind.Soldier => slot.Soldier,
                    _ => slot.Gift,
                };
                if (c.Kind == CritterKind.Gift)
                {
                    var kind = (RainKind)((int)RainKind.Heal + (int)c.Boost);
                    bool art = RainView.DressGift(slot.GiftArt, slot.GiftMark, kind, 1.35f);
                    slot.GiftArt.enabled = art;
                    slot.GiftMark.enabled = art;
                    slot.GiftPrim.gameObject.SetActive(!art);
                    slot.GiftBox.color = RainView.BoostColor(kind);
                    slot.GiftIcon.text = RainView.BoostIcon(kind);
                }
                float h = c.Height;
                t.gameObject.SetActive(h > 0.01f);
                t.localScale = new Vector3(0.6f + 0.4f * h, h, 1f);
                t.localPosition = new Vector3(0f, 0.4f * h, 0f);

                var sh = slot.Shadow;
                sh.enabled = h > 0.01f;
                sh.color = new Color(0f, 0f, 0f, 0.38f * h);
                sh.transform.localPosition = new Vector3(0.35f + 0.3f * h, -0.12f + 0.08f * h, 0f);
                sh.transform.localScale = new Vector3(0.9f + 0.7f * h, 0.32f + 0.12f * h, 1f);
                sh.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
            }
        }

        public void Hide() => root.gameObject.SetActive(false);

        public static Color DebrisColor(string look) => look switch
        {
            "mouse" => Fur,
            "soldier" => Coat,
            _ => Ui.Gold,
        };

        Slot MakeSlot(int i)
        {
            var hole = new GameObject("Hole" + i).transform;
            hole.SetParent(root, false);
            var holeSprite = Art.Get("mini_hole");
            if (holeSprite != null)
            {
                var sr = new GameObject("HoleArt").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(hole, false);
                sr.sprite = holeSprite;
                sr.sortingOrder = 20;
                sr.transform.localPosition = new Vector3(0f, -0.1f, 0f);
                sr.transform.localScale = Vector3.one * (2.2f / holeSprite.bounds.size.x);
            }
            else
            {
                var rim = Shapes.Disc("Rim", hole, HoleRim, 1f, new Vector2(0f, -0.1f), 20);
                rim.transform.localScale = new Vector3(1.9f, 0.75f, 1f);
                var pit = Shapes.Disc("Pit", hole, Hole, 1f, new Vector2(0f, -0.1f), 21);
                pit.transform.localScale = new Vector3(1.6f, 0.55f, 1f);
            }

            var slot = new Slot { Hole = hole };
            // Cast shadow on the board, light from the upper left. Order 21: over the hole, under the critter.
            slot.Shadow = Shapes.Disc("Shadow", hole, Color.clear, 1f, Vector2.zero, 21);

            slot.Mouse = Group("Mouse", hole);
            slot.Soldier = Group("Soldier", hole);
            bool mouseArt = SpriteCritter(slot.Mouse, "mini_mouse", 1.55f);
            bool soldierArt = SpriteCritter(slot.Soldier, "mini_soldier", 1.75f);
            if (!mouseArt) PrimitiveMouse(slot.Mouse);
            if (!soldierArt) PrimitiveSoldier(slot.Soldier);

            // Gift: coloured box with a ribbon and the booster symbol.
            slot.Gift = Group("Gift", hole);
            slot.GiftArt = new GameObject("GiftArt").AddComponent<SpriteRenderer>();
            slot.GiftArt.transform.SetParent(slot.Gift, false);
            slot.GiftArt.transform.localPosition = Vector3.zero;
            slot.GiftArt.sortingOrder = 22;
            slot.GiftMark = new GameObject("GiftMark").AddComponent<SpriteRenderer>();
            slot.GiftMark.transform.SetParent(slot.GiftArt.transform.parent, false);
            slot.GiftMark.sortingOrder = 23;
            slot.GiftPrim = Group("Prim", slot.Gift);
            slot.GiftBox = Shapes.Rect("Box", slot.GiftPrim, Color.white, new Vector2(1f, 0.9f), Vector2.zero, 22);
            Shapes.Rect("RibbonV", slot.GiftPrim, Ui.Gold, new Vector2(0.14f, 0.9f), Vector2.zero, 23);
            Shapes.Rect("RibbonH", slot.GiftPrim, Ui.Gold, new Vector2(1f, 0.14f), new Vector2(0f, 0.2f), 23);
            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(slot.GiftPrim, false);
            iconGo.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            slot.GiftIcon = iconGo.AddComponent<TextMesh>();
            slot.GiftIcon.font = font;
            slot.GiftIcon.fontSize = 96;
            slot.GiftIcon.characterSize = 0.05f;
            slot.GiftIcon.anchor = TextAnchor.MiddleCenter;
            slot.GiftIcon.color = Color.white;
            var mr = iconGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            mr.sortingOrder = 24;
            return slot;
        }

        static bool SpriteCritter(Transform group, string name, float height)
        {
            var sprite = Art.Get(name);
            if (sprite == null) return false;
            var sr = new GameObject("Art").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(group, false);
            sr.sprite = sprite;
            sr.sortingOrder = 22;
            sr.transform.localScale = Vector3.one * (height / sprite.bounds.size.y);
            sr.transform.localPosition = new Vector3(0f, height * 0.5f - 0.55f, 0f);
            return true;
        }

        static void PrimitiveMouse(Transform mouse)
        {
            var slot = new Slot { Mouse = mouse };
            // Mouse: grey head with ears, eyes and a pink nose.
            Shapes.Disc("EarL", slot.Mouse, Fur, 0.55f, new Vector2(-0.45f, 0.45f), 22);
            Shapes.Disc("EarR", slot.Mouse, Fur, 0.55f, new Vector2(0.45f, 0.45f), 22);
            Shapes.Disc("InL", slot.Mouse, Pink, 0.3f, new Vector2(-0.45f, 0.45f), 23);
            Shapes.Disc("InR", slot.Mouse, Pink, 0.3f, new Vector2(0.45f, 0.45f), 23);
            Shapes.Disc("Head", slot.Mouse, Fur, 1.15f, Vector2.zero, 23);
            Shapes.Disc("EyeL", slot.Mouse, Color.black, 0.15f, new Vector2(-0.2f, 0.12f), 24);
            Shapes.Disc("EyeR", slot.Mouse, Color.black, 0.15f, new Vector2(0.2f, 0.12f), 24);
            Shapes.Disc("Nose", slot.Mouse, Pink, 0.18f, new Vector2(0f, -0.12f), 24);
            Shapes.Tri("Crown", slot.Mouse, Ui.Gold, new Vector2(0.4f, 0.3f), new Vector2(0f, 0.62f), 24);

        }

        static void PrimitiveSoldier(Transform soldier)
        {
            var slot = new Slot { Soldier = soldier };
            // Tin soldier: red coat, face, tall black shako with a gold badge.
            Shapes.Rect("Coat", slot.Soldier, Coat, new Vector2(0.85f, 0.7f), new Vector2(0f, -0.25f), 22);
            Shapes.Rect("Belt", slot.Soldier, Color.white, new Vector2(0.85f, 0.1f), new Vector2(0f, -0.3f), 23);
            Shapes.Disc("Face", slot.Soldier, Skin, 0.6f, new Vector2(0f, 0.3f), 23);
            Shapes.Disc("EyeL", slot.Soldier, Color.black, 0.09f, new Vector2(-0.11f, 0.33f), 24);
            Shapes.Disc("EyeR", slot.Soldier, Color.black, 0.09f, new Vector2(0.11f, 0.33f), 24);
            Shapes.Rect("Shako", slot.Soldier, new Color(0.08f, 0.08f, 0.1f), new Vector2(0.5f, 0.55f), new Vector2(0f, 0.82f), 23);
            Shapes.Disc("Badge", slot.Soldier, Ui.Gold, 0.16f, new Vector2(0f, 0.78f), 24);

        }

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.gameObject.SetActive(false);
            return t;
        }
    }
}
