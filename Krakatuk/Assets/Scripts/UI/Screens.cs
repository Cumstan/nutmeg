using System.Collections.Generic;
using Krakatuk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Krakatuk
{
    public sealed class TitleScreen
    {
        readonly GameObject root;
        readonly Text title, subtitle, langLabel, soundLabel, shakeLabel, roomLabel;
        readonly IReadOnlyList<LevelSpec> levels;
        readonly List<(Button button, Text label)> levelButtons = new();
        readonly AudioService audio;

        public TitleScreen(Transform canvas, IReadOnlyList<LevelSpec> levels, AudioService audio,
                           System.Action<int> onLevel, System.Action onRoom)
        {
            this.levels = levels;
            this.audio = audio;
            var rt = Ui.Panel("Title", canvas, Ui.Shade);
            root = rt.gameObject;
            var center = new Vector2(0.5f, 0.5f);
            title = Ui.Label("Name", rt, 130, Ui.Gold, TextAnchor.MiddleCenter, center, new Vector2(0, 360), new Vector2(1600, 180));
            subtitle = Ui.Label("Sub", rt, 44, Ui.Cream, TextAnchor.MiddleCenter, center, new Vector2(0, 255), new Vector2(1600, 70));

            for (int i = 0; i < levels.Count; i++)
            {
                int number = levels[i].Number;
                var btn = Ui.Button("Level" + number, rt, new Vector2(0, 140 - i * 110), new Vector2(760, 96),
                                    out var label, () => onLevel(number));
                label.fontSize = 38;
                levelButtons.Add((btn, label));
            }

            Ui.Button("Room", rt, new Vector2(0, -200), new Vector2(760, 84), out roomLabel, onRoom);
            roomLabel.fontSize = 34;
            roomLabel.color = Ui.Gold;

            Ui.Button("Lang", rt, new Vector2(-400, -320), new Vector2(360, 80), out langLabel, Loc.Next);
            Ui.Button("Sound", rt, new Vector2(0, -320), new Vector2(360, 80), out soundLabel, () =>
            {
                audio.ToggleMute();
                audio.Play(Sfx.Click);
                Refresh();
            });
            Ui.Button("Shake", rt, new Vector2(400, -320), new Vector2(360, 80), out shakeLabel, () =>
            {
                Juice.ShakeStrength = Juice.ShakeStrength > 0f ? 0f : 1f;
                audio.Play(Sfx.Click);
                Refresh();
            });
            langLabel.fontSize = soundLabel.fontSize = shakeLabel.fontSize = 30;
            Loc.Changed += Refresh;
            Wallet.Changed += Refresh;
            Refresh();
        }

        public void Show(bool visible)
        {
            root.SetActive(visible);
            if (visible) Refresh();
        }

        void Refresh()
        {
            title.text = Loc.T("title");
            subtitle.text = Loc.T("subtitle");
            langLabel.text = Loc.T("lang");
            soundLabel.text = Loc.T(audio.Muted ? "sound_off" : "sound_on");
            shakeLabel.text = Loc.T(Juice.ShakeStrength > 0f ? "shake_on" : "shake_off");
            roomLabel.text = Loc.T("room_button", Wallet.Coins);

            for (int i = 0; i < levelButtons.Count; i++)
            {
                var level = levels[i];
                var (button, label) = levelButtons[i];
                bool open = Progress.IsUnlocked(level.Number);
                button.interactable = open;
                string name = Loc.T("level_button", level.Number, Loc.T(level.NameKey));
                int best = Progress.Best(level.Number);
                label.text = !open ? $"{name} · {Loc.T("locked")}"
                           : best > 0 ? $"{name} · {Loc.T("best", best)}"
                           : name;
            }
        }
    }

    public sealed class Hud
    {
        readonly GameObject root;
        readonly Text teeth, score, coins, combo, level, boosts, banner, hint, feedback;
        float bannerUntil, feedbackUntil, feedbackStart, scoreStart = -10f;
        int lastScore;

        public Hud(Transform canvas)
        {
            var rt = Ui.Panel("Hud", canvas, Color.clear);
            root = rt.gameObject;
            var tl = new Vector2(0, 1);
            var tr = new Vector2(1, 1);
            teeth = Ui.Label("Teeth", rt, 48, Ui.Cream, TextAnchor.UpperLeft, tl, new Vector2(40, -30), new Vector2(600, 60));
            score = Ui.Label("Score", rt, 44, Ui.Cream, TextAnchor.UpperLeft, tl, new Vector2(40, -95), new Vector2(600, 60));
            coins = Ui.Label("Coins", rt, 36, Ui.Gold, TextAnchor.UpperLeft, tl, new Vector2(40, -155), new Vector2(600, 50));
            combo = Ui.Label("Combo", rt, 40, Ui.Gold, TextAnchor.UpperLeft, tl, new Vector2(40, -205), new Vector2(600, 60));
            level = Ui.Label("Level", rt, 34, Ui.Cream, TextAnchor.UpperRight, tr, new Vector2(-40, -30), new Vector2(700, 50));
            boosts = Ui.Label("Boosts", rt, 34, Ui.Gold, TextAnchor.UpperRight, tr, new Vector2(-40, -80), new Vector2(700, 140));
            // Banner and feedback sit right of the nutcracker so they never cover its head.
            banner = Ui.Label("Banner", rt, 48, Ui.Gold, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(330, -100), new Vector2(1050, 220));
            hint = Ui.Label("Hint", rt, 42, Ui.Cream, TextAnchor.LowerCenter, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1600, 120));
            feedback = Ui.Label("Feedback", rt, 68, Ui.Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(170, 110), new Vector2(700, 100));
        }

        public void Show(bool visible)
        {
            root.SetActive(visible);
            lastScore = 0;
            if (!visible) bannerUntil = feedbackUntil = 0f;
        }

        public void Banner(string text, float seconds)
        {
            banner.text = text;
            bannerUntil = Time.time + seconds;
        }

        public void Hint(string text) => hint.text = text;

        public void Level(string text) => level.text = text;

        public void Feedback(string text, Color color)
        {
            feedback.text = text;
            feedback.color = color;
            feedbackStart = Time.unscaledTime;
            feedbackUntil = Time.time + 0.9f;
        }

        // Quick "punch" that decays back to exactly 1.
        static float Punch(float start, float strength) =>
            1f + strength * Mathf.Exp(-12f * Mathf.Max(0f, Time.unscaledTime - start));

        public void Render(GameSession s, int runCoins)
        {
            coins.text = Loc.T("coins_hud", runCoins);
            teeth.text = Loc.T("teeth", new string('●', s.Teeth) + new string('○', GameSession.StartTeeth - s.Teeth));
            if (s.Score != lastScore) { lastScore = s.Score; scoreStart = Time.unscaledTime; }
            score.text = Loc.T("score", s.Score);
            score.transform.localScale = Vector3.one * Punch(scoreStart, 0.35f);
            feedback.transform.localScale = Vector3.one * Punch(feedbackStart, 0.6f);
            combo.text = s.Multiplier > 1f ? Loc.T("combo", s.Multiplier) : "";

            var parts = new List<string>();
            if (s.SlowNuts > 0) parts.Add(Loc.T("boost_slow_left", s.SlowNuts));
            if (s.WideNuts > 0) parts.Add(Loc.T("boost_wide_left", s.WideNuts));
            if (s.Shields > 0) parts.Add(Loc.T("boost_shield_left", s.Shields));
            boosts.text = string.Join("\n", parts);

            banner.enabled = Time.time < bannerUntil;
            feedback.enabled = Time.time < feedbackUntil;
        }
    }

    public sealed class ResultScreen
    {
        readonly GameObject root;
        readonly Text title, text, stats, record, primaryLabel, menuLabel;
        System.Action onPrimary;

        public ResultScreen(Transform canvas, System.Action onMenu)
        {
            var rt = Ui.Panel("Result", canvas, Ui.Shade);
            root = rt.gameObject;
            var c = new Vector2(0.5f, 0.5f);
            title = Ui.Label("Title", rt, 96, Ui.Gold, TextAnchor.MiddleCenter, c, new Vector2(0, 320), new Vector2(1600, 140));
            text = Ui.Label("Text", rt, 42, Ui.Cream, TextAnchor.MiddleCenter, c, new Vector2(0, 200), new Vector2(1400, 120));
            stats = Ui.Label("Stats", rt, 44, Ui.Cream, TextAnchor.MiddleCenter, c, new Vector2(0, 30), new Vector2(1000, 240));
            record = Ui.Label("Record", rt, 52, Ui.Gold, TextAnchor.MiddleCenter, c, new Vector2(0, -115), new Vector2(1000, 70));
            Ui.Button("Primary", rt, new Vector2(0, -220), new Vector2(560, 110), out primaryLabel, () => onPrimary?.Invoke());
            Ui.Button("Menu", rt, new Vector2(0, -350), new Vector2(560, 90), out menuLabel, onMenu);
            root.SetActive(false);
        }

        /// <param name="next">Start the next level, or null when there is none or the run was lost.</param>
        public void Show(GameSession s, LevelSpec level, bool newRecord, int coins, System.Action again, System.Action next)
        {
            title.text = Loc.T(s.Won ? (next == null ? "final_title" : "win_title") : "lose_title");
            text.text = Loc.T(s.Won ? (next == null ? "final_text" : "win_text") : "lose_text");
            int sec = Mathf.FloorToInt(s.Elapsed);
            stats.text = Loc.T("result_score", s.Score, $"{sec / 60}:{sec % 60:00}", Progress.Best(level.Number), coins);
            record.text = newRecord ? Loc.T("new_record") : "";

            onPrimary = next ?? again;
            primaryLabel.text = Loc.T(next != null ? "next_level" : "again");
            menuLabel.text = Loc.T("menu");
            root.SetActive(true);
        }

        public void Hide() => root.SetActive(false);
    }

    /// <summary>Shop for the Nutcracker's room: a column on the left, the room itself stays visible on the right.</summary>
    public sealed class RoomScreen
    {
        readonly GameObject root;
        readonly Text header, coins, backLabel;
        readonly List<(string id, Button button, Text label)> rows = new();
        readonly System.Action<string> onBuy;

        public RoomScreen(Transform canvas, System.Action<string> onBuy, System.Action onBack)
        {
            this.onBuy = onBuy;
            var rt = Ui.Panel("Room", canvas, new Color(0.08f, 0.04f, 0.05f, 0.88f));
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(0.4f, 1f);
            root = rt.gameObject;
            var c = new Vector2(0.5f, 0.5f);
            header = Ui.Label("Header", rt, 52, Ui.Gold, TextAnchor.MiddleCenter, c, new Vector2(0, 450), new Vector2(720, 80));
            coins = Ui.Label("Coins", rt, 38, Ui.Cream, TextAnchor.MiddleCenter, c, new Vector2(0, 380), new Vector2(720, 60));
            for (int i = 0; i < Wallet.Items.Length; i++)
            {
                string id = Wallet.Items[i].id;
                var btn = Ui.Button("Item_" + id, rt, new Vector2(0, 290 - i * 88), new Vector2(640, 78), out var label,
                                    () => this.onBuy(id));
                label.fontSize = 32;
                rows.Add((id, btn, label));
            }
            Ui.Button("Back", rt, new Vector2(0, -440), new Vector2(420, 80), out backLabel, onBack);
            backLabel.fontSize = 36;
            Loc.Changed += Refresh;
            Wallet.Changed += Refresh;
            root.SetActive(false);
        }

        public void Show(bool visible)
        {
            root.SetActive(visible);
            if (visible) Refresh();
        }

        void Refresh()
        {
            header.text = Loc.T("room_title");
            coins.text = Loc.T("coins_total", Wallet.Coins);
            backLabel.text = Loc.T("back");
            foreach (var (id, button, label) in rows)
            {
                string name = Loc.T("room_" + id);
                bool owned = Wallet.Owns(id);
                int price = Wallet.Price(id);
                button.interactable = !owned && Wallet.Coins >= price;
                label.text = owned ? Loc.T("room_owned", name) : Loc.T("room_price", name, price);
                label.color = owned ? Ui.Gold : Ui.Cream;
            }
        }
    }
}
