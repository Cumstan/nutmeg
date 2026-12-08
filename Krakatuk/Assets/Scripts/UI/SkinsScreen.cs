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
        const float TileW = 330f, TileH = 500f, Gap = 30f;

        readonly GameObject root;
        readonly AudioService audio;
        readonly Text header, coins, back;
        readonly List<Tile> tiles = new();

        sealed class Tile
        {
            public string Id;
            public Image Fill, Head, Jaw;
            public Text Name, Label;
            public Button Button;
        }

        public SkinsScreen(Transform parent, AudioService audio)
        {
            this.audio = audio;
            var mid = new Vector2(0.5f, 0.5f);
            var panel = Ui.Panel("Skins", parent, new Color(0.03f, 0.01f, 0.02f, 0.8f));
            root = panel.gameObject;
            var fill = Ui.Box("Card", panel, new Vector2(0f, -20f), new Vector2(1540f, 820f), Ui.Paper, Ui.Gold, 10f);
            var card = (RectTransform)fill.transform.parent.parent;
            var ribbon = Ui.Box("Ribbon", card, new Vector2(0f, 400f), new Vector2(560f, 116f), Ui.Red, Ui.Gold, 6f);
            header = Ui.Title("Header", ribbon.transform, 62, Ui.Cream, TextAnchor.MiddleCenter, mid, new Vector2(0f, 4f), new Vector2(530f, 106f));

            if (Art.Get("ui_coin") is { } coin) Ui.Icon("Coin", card, coin, new Vector2(-70f, 300f), 52f);
            coins = Ui.Label("Coins", card, 40, Ui.Ink, TextAnchor.MiddleLeft, mid, new Vector2(70f, 300f), new Vector2(220f, 56f));
            coins.font = Ui.NoticeFont;
            coins.GetComponent<Outline>().enabled = false;

            for (int i = 0; i < Skins.All.Length; i++)
            {
                string id = Skins.All[i].id;
                float x = (i - (Skins.All.Length - 1) / 2f) * (TileW + Gap);
                var t = new Tile { Id = id };
                t.Fill = Ui.Box("Tile_" + id, card, new Vector2(x, -40f), new Vector2(TileW, TileH), new Color(0.93f, 0.86f, 0.74f), Ui.Gold, 6f);
                var tr = t.Fill.transform;
                Ui.Icon("Halo", tr, Shapes.Circle, new Vector2(0f, 90f), 250f).color = new Color(1f, 0.8f, 0.4f, 0.25f);
                // Portrait: jaw under head, both pivot on the mouth line like the title figure.
                t.Jaw = Part(tr, "Jaw", Skins.Jaw(id), new Vector2(0f, 40f));
                t.Head = Part(tr, "Head", Skins.Head(id), new Vector2(0f, 40f));
                t.Name = Ui.Title("Name", tr, 40, Ui.Ink, TextAnchor.MiddleCenter, mid, new Vector2(0f, -120f), new Vector2(TileW - 20f, 60f));
                t.Name.GetComponent<Shadow>().enabled = false;
                t.Name.GetComponent<Outline>().enabled = false;
                t.Button = Ui.Button("Pick", tr, new Vector2(0f, -195f), new Vector2(TileW - 50f, 86f), out t.Label, () => Pick(id));
                t.Label.fontSize = 32;
                tiles.Add(t);
            }

            Ui.Button("Back", card, new Vector2(0f, -385f), new Vector2(360f, 86f), out back, Close, primary: false);
            var anim = root.AddComponent<PauseAnim>();
            anim.Init(card);
            root.SetActive(false);
            Loc.Changed += Refresh;
            Wallet.Changed += Refresh;
            Skins.Changed += Refresh;
        }

        static Image Part(Transform parent, string name, Sprite sprite, Vector2 pos)
        {
            var img = Ui.Icon(name, parent, sprite ?? Shapes.Circle, pos, 10f);
            if (sprite == null) { img.rectTransform.sizeDelta = Vector2.one * 200f; return img; }
            var rt = img.rectTransform;
            rt.pivot = sprite.pivot / sprite.rect.size;
            rt.sizeDelta = sprite.rect.size * 0.26f;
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

        void Pick(string id)
        {
            if (Skins.Owns(id))
            {
                audio.Play(Sfx.Click);
                Skins.Select(id);
            }
            else if (Skins.TryBuy(id)) audio.Play(Sfx.Win, 0f);
            else audio.Play(Sfx.Under, 0f);   // not enough coins
        }

        void Refresh()
        {
            header.text = Loc.T("skins");
            coins.text = Wallet.Coins.ToString();
            back.text = Loc.T("back");
            string current = Skins.Current;
            foreach (var t in tiles)
            {
                bool owned = Skins.Owns(t.Id), chosen = t.Id == current;
                int price = Skins.Price(t.Id);
                t.Head.color = t.Jaw.color = Skins.Tint(t.Id);
                t.Name.text = Loc.T("skin_" + t.Id);
                t.Label.text = chosen ? Loc.T("skin_chosen") : owned ? Loc.T("skin_choose") : Loc.T("skin_buy", price);
                t.Button.interactable = !chosen && (owned || Wallet.Coins >= price);
                t.Fill.color = chosen ? new Color(1f, 0.93f, 0.7f) : new Color(0.93f, 0.86f, 0.74f);
            }
        }
    }
}
