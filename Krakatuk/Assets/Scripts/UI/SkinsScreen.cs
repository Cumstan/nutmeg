using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Krakatuk
{
    /// <summary>
    /// Skins overlay from the main menu: four nutcracker portraits on a paper card.
    /// Each tile: preview, name, and one button — buy for coins, choose, or "chosen".
    /// </summary>
    public sealed class SkinsScreen
    {
        // Two rows: nutcrackers on top, the runaway nut's skins below.
        const float TileW = 330f, TileH = 390f, NutTileH = 290f, Gap = 30f, TopRowY = 150f, NutRowY = -235f, RowLabelX = -405f;

        readonly GameObject root;
        readonly AudioService audio;
        readonly Text header, coins, back, rowNutcrackers, rowNuts;
        readonly List<Tile> tiles = new();

        sealed class Tile
        {
            public string Id;
            public bool Nut;
            public Image Fill, Head, Jaw, NutIcon;
            public Text Name, Label;
            public Button Button;
        }

        public SkinsScreen(Transform parent, AudioService audio)
        {
            this.audio = audio;
            var mid = new Vector2(0.5f, 0.5f);
            var panel = Ui.Panel("Skins", parent, new Color(0.03f, 0.01f, 0.02f, 0.8f));
            root = panel.gameObject;
            var fill = Ui.Box("Card", panel, new Vector2(0f, -10f), new Vector2(1540f, 940f), Ui.Paper, Ui.Gold, 10f);
            var card = (RectTransform)fill.transform.parent.parent;
            var ribbon = Ui.Box("Ribbon", card, new Vector2(0f, 455f), new Vector2(560f, 116f), Ui.Red, Ui.Gold, 6f);
            header = Ui.Title("Header", ribbon.transform, 62, Ui.Cream, TextAnchor.MiddleCenter, mid, new Vector2(0f, 4f), new Vector2(530f, 106f));

            if (Art.Get("ui_coin") is { } coin) Ui.Icon("Coin", card, coin, new Vector2(560f, 375f), 46f);
            coins = Ui.Label("Coins", card, 40, Ui.Ink, TextAnchor.MiddleLeft, mid, new Vector2(695f, 375f), new Vector2(200f, 56f));
            rowNutcrackers = Ui.Title("RowTop", card, 40, Ui.DeepRed, TextAnchor.MiddleLeft, mid, new Vector2(RowLabelX, 375f), new Vector2(600f, 56f));
            rowNuts = Ui.Title("RowNuts", card, 40, Ui.DeepRed, TextAnchor.MiddleLeft, mid, new Vector2(RowLabelX, NutRowY + NutTileH / 2f + 30f), new Vector2(600f, 56f));
            foreach (var t in new[] { rowNutcrackers, rowNuts }) { t.GetComponent<Shadow>().enabled = false; t.GetComponent<Outline>().enabled = false; }
            coins.font = Ui.NoticeFont;
            coins.GetComponent<Outline>().enabled = false;

            for (int i = 0; i < Skins.All.Length; i++)
            {
                string id = Skins.All[i].id;
                float x = (i - (Skins.All.Length - 1) / 2f) * (TileW + Gap);
                var t = new Tile { Id = id };
                t.Fill = Ui.Box("Tile_" + id, card, new Vector2(x, TopRowY), new Vector2(TileW, TileH), new Color(0.93f, 0.86f, 0.74f), Ui.Gold, 6f);
                var tr = t.Fill.transform;
                Ui.Icon("Halo", tr, Shapes.Circle, new Vector2(0f, 70f), 220f).color = new Color(1f, 0.8f, 0.4f, 0.25f);
                // Portrait: jaw under head, both pivot on the mouth line like the title figure.
                t.Jaw = Part(tr, "Jaw", Skins.Jaw(id), new Vector2(0f, 40f));
                t.Head = Part(tr, "Head", Skins.Head(id), new Vector2(0f, 40f));
                AddLabelAndButton(t, tr, TileH, mid);
                tiles.Add(t);
            }

            for (int i = 0; i < NutSkins.All.Length; i++)
            {
                string id = NutSkins.All[i].id;
                float x = (i - (NutSkins.All.Length - 1) / 2f) * (TileW + Gap);
                var t = new Tile { Id = id, Nut = true };
                t.Fill = Ui.Box("NutTile_" + id, card, new Vector2(x, NutRowY), new Vector2(TileW, NutTileH), new Color(0.93f, 0.86f, 0.74f), Ui.Gold, 6f);
                var tr = t.Fill.transform;
                Ui.Icon("Halo", tr, Shapes.Circle, new Vector2(0f, 55f), 170f).color = new Color(1f, 0.8f, 0.4f, 0.25f);
                t.NutIcon = Ui.Icon("Nut", tr, NutSkins.Sprite(id), new Vector2(0f, 55f), 130f);
                AddLabelAndButton(t, tr, NutTileH, mid);
                tiles.Add(t);
            }

            Ui.Button("Back", card, new Vector2(0f, -425f), new Vector2(360f, 70f), out back, Close, primary: false);
            // Flat text on the paper card: no drop shadows or outlines (readability).
            foreach (var label in card.GetComponentsInChildren<Text>(true))
                foreach (var fx in label.GetComponents<Shadow>()) fx.enabled = false;
            var anim = root.AddComponent<PauseAnim>();
            anim.Init(card);
            root.SetActive(false);
            Loc.Changed += Refresh;
            Wallet.Changed += Refresh;
            Skins.Changed += Refresh;
            NutSkins.Changed += Refresh;
        }

        /// <summary>Name and the buy / choose button along the bottom of a tile.</summary>
        void AddLabelAndButton(Tile t, Transform tr, float h, Vector2 mid)
        {
            string id = t.Id;
            t.Name = Ui.Title("Name", tr, 36, Ui.Ink, TextAnchor.MiddleCenter, mid, new Vector2(0f, -h / 2f + 112f), new Vector2(TileW - 20f, 52f));
            t.Name.GetComponent<Shadow>().enabled = false;
            t.Name.GetComponent<Outline>().enabled = false;
            t.Button = Ui.Button("Pick", tr, new Vector2(0f, -h / 2f + 48f), new Vector2(TileW - 50f, 72f), out t.Label, () => Pick(t.Nut, id));
            t.Label.fontSize = 30;
        }

        static Image Part(Transform parent, string name, Sprite sprite, Vector2 pos)
        {
            var img = Ui.Icon(name, parent, sprite ?? Shapes.Circle, pos, 10f);
            if (sprite == null) { img.rectTransform.sizeDelta = Vector2.one * 200f; return img; }
            var rt = img.rectTransform;
            rt.pivot = sprite.pivot / sprite.rect.size;
            rt.sizeDelta = sprite.rect.size * 0.2f;
            return img;
        }

        public bool Visible => root.activeSelf;

        public void Open()
        {
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            root.GetComponent<PauseAnim>().Open();
            Refresh();
        }

        public void Close()
        {
            audio.Play(Sfx.Click);
            root.SetActive(false);
        }

        public void Hide() => root.SetActive(false);

        void Pick(bool nut, string id)
        {
            if (nut ? NutSkins.Owns(id) : Skins.Owns(id))
            {
                audio.Play(Sfx.Click);
                if (nut) NutSkins.Select(id); else Skins.Select(id);
            }
            else if (nut ? NutSkins.TryBuy(id) : Skins.TryBuy(id)) audio.Play(Sfx.Win, 0f);
            else audio.Play(Sfx.Under, 0f);   // not enough coins
        }

        void Refresh()
        {
            header.text = Loc.T("skins");
            coins.text = Wallet.Coins.ToString();
            back.text = Loc.T("back");
            rowNutcrackers.text = Loc.T("nutcrackers");
            rowNuts.text = Loc.T("nuts");
            string current = Skins.Current, currentNut = NutSkins.Current;
            foreach (var t in tiles)
            {
                bool owned = t.Nut ? NutSkins.Owns(t.Id) : Skins.Owns(t.Id);
                bool chosen = t.Id == (t.Nut ? currentNut : current);
                int price = t.Nut ? NutSkins.Price(t.Id) : Skins.Price(t.Id);
                if (t.Nut) t.NutIcon.color = NutSkins.Tint(t.Id);
                else t.Head.color = t.Jaw.color = Skins.Tint(t.Id);
                t.Name.text = Loc.T(t.Nut ? "nut_" + t.Id : "skin_" + t.Id);
                t.Label.text = chosen ? Loc.T("skin_chosen") : owned ? Loc.T("skin_choose") : Loc.T("skin_buy", price);
                t.Button.interactable = !chosen && (owned || Wallet.Coins >= price);
                t.Fill.color = chosen ? new Color(1f, 0.93f, 0.7f) : new Color(0.93f, 0.86f, 0.74f);
            }
        }
    }
}
