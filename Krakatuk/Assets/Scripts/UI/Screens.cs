using System.Collections.Generic;
using Krakatuk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Krakatuk
{
    public sealed class Hud
    {
        static readonly Color Wood = new(0.24f, 0.11f, 0.07f, 0.92f);
        static readonly Color WoodLight = new(0.33f, 0.16f, 0.1f, 0.92f);

        readonly GameObject root;
        readonly Image[] teeth = new Image[GameSession.StartTeeth];
        readonly Sprite toothSprite, toothLostSprite;
        readonly Text score, coins, combo, levelName, banner, hint, feedback;
        readonly RectTransform scoreRt, coinsRt, wavePips;
        readonly List<Image> pips = new();
        readonly (GameObject root, Text count)[] boostChips = new (GameObject, Text)[3];
        float bannerUntil, feedbackUntil, feedbackStart, scoreStart = -10f, coinStart = -10f, toothStart = -10f;
        int lastScore, lastCoins, lastTeeth = GameSession.StartTeeth;
        System.Func<string> levelSource;

        /// <summary>True while a mini-game board is down: the banner would sit on the board.</summary>
        public bool MiniActive { get; set; }

        public Hud(Transform canvas, System.Action onPause)
        {
            var rt = Ui.Panel("Hud", canvas, Color.clear);
            root = rt.gameObject;
            var tl = new Vector2(0, 1);
            var top = new Vector2(0.5f, 1);

            // Left plaque: teeth, score, streak.
            var plaque = Ui.Box("Plaque", rt, new Vector2(262, -92), new Vector2(476, 150), Wood, Ui.Gold, 5f, tl).transform;
            toothSprite = Art.Get("ui_tooth");
            toothLostSprite = Art.Get("ui_tooth_lost");
            for (int i = 0; i < teeth.Length; i++)
            {
                teeth[i] = Ui.Icon("Tooth" + i, plaque, toothSprite ?? Shapes.Circle, new Vector2(-178 + i * 66, 26), 70);
                if (toothSprite == null) teeth[i].color = Ui.Cream;
            }
            combo = Ui.Label("Combo", plaque, 40, Ui.Gold, TextAnchor.MiddleRight, new Vector2(0.5f, 0.5f), new Vector2(118, 28), new Vector2(190, 56));
            combo.font = Ui.NoticeFont;
            score = Ui.Label("Score", plaque, 50, Ui.Cream, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(0, -34), new Vector2(424, 64));
            score.font = Ui.NoticeFont;
            scoreRt = score.rectTransform;
            scoreRt.pivot = new Vector2(0f, 0.5f);
            scoreRt.anchoredPosition = new Vector2(-212, -34);

            // Coins pill.
            var pill = Ui.Box("Coins", rt, new Vector2(146, -206), new Vector2(244, 66), WoodLight, Ui.Gold, 4f, tl).transform;
            coinsRt = (RectTransform)pill.parent.parent;
            var coinSprite = Art.Get("ui_coin");
            var ci = Ui.Icon("Coin", pill, coinSprite ?? Shapes.Circle, new Vector2(-80, 0), 48);
            if (coinSprite == null) ci.color = Ui.Gold;
            coins = Ui.Label("Count", pill, 38, Ui.Gold, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(30, 0), new Vector2(150, 56));
            coins.font = Ui.NoticeFont;

            // Boost chips: heal is instant, so only slow / wide / shield have counters.
            string[] boostIds = { "slow", "wide", "shield" };
            string[] glyphs = { "\u2248", "\u2194", "\u25c6" };
            for (int i = 0; i < boostChips.Length; i++)
            {
                var chip = Ui.Box("Boost_" + boostIds[i], rt, new Vector2(108 + i * 128, -278), new Vector2(116, 60), WoodLight, Ui.Gold, 3f, tl);
                var chipRoot = chip.transform.parent.parent.gameObject;
                var icon = Art.Get("boost_" + boostIds[i]);
                if (icon != null) Ui.Icon("Icon", chip.transform, icon, new Vector2(-24, 0), 46);
                else
                {
                    var g = Ui.Label("Glyph", chip.transform, 34, Ui.Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(-24, 0), new Vector2(50, 50));
                    g.text = glyphs[i];
                }
                var count = Ui.Label("Count", chip.transform, 34, Ui.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(26, 0), new Vector2(56, 50));
                count.font = Ui.NoticeFont;
                boostChips[i] = (chipRoot, count);
                chipRoot.SetActive(false);
            }

            // Centre plaque: level name and wave pips.
            var center = Ui.Box("Level", rt, new Vector2(0, -66), new Vector2(500, 108), Wood, Ui.Gold, 5f, top).transform;
            levelName = Ui.Title("Name", center, 44, Ui.Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 14), new Vector2(470, 60));
            wavePips = new GameObject("Waves", typeof(RectTransform)).GetComponent<RectTransform>();
            wavePips.SetParent(center, false);
            wavePips.anchoredPosition = new Vector2(0, -30);

            // Pause button for touch screens (Esc on keyboards).
            var pause = Ui.Button("Pause", rt, Vector2.zero, new Vector2(92, 92), out var pauseLabel, onPause, primary: false);
            var prt = (RectTransform)pause.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(1, 1);
            prt.anchoredPosition = new Vector2(-76, -66);
            pauseLabel.font = Ui.MainFont;
            pauseLabel.text = "II";

            // Banner and feedback sit right of the nutcracker so they never cover its head.
            banner = Ui.Title("Banner", rt, 54, Ui.Gold, TextAnchor.UpperCenter, top, new Vector2(330, -150), new Vector2(1100, 240));
            banner.font = Ui.NoticeFont;
            hint = Ui.Label("Hint", rt, 40, Ui.Cream, TextAnchor.LowerCenter, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1600, 120));
            feedback = Ui.Label("Feedback", rt, 66, Ui.Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(170, 110), new Vector2(900, 100));
            feedback.font = Ui.NoticeFont;
            var fs = feedback.gameObject.AddComponent<Shadow>();
            fs.effectColor = new Color(0.2f, 0.04f, 0.04f, 0.9f);
            fs.effectDistance = new Vector2(3f, -4f);
            Loc.Changed += RelabelLoc;
        }

        public void Show(bool visible)
        {
            root.SetActive(visible);
            lastScore = 0;
            lastCoins = 0;
            lastTeeth = GameSession.StartTeeth;
            MiniActive = false;
            if (!visible) bannerUntil = feedbackUntil = 0f;
        }

        // Banner, hint and level name keep their source, so a language switch mid-level redraws them.
        System.Func<string> bannerSource, hintSource;

        public void Banner(System.Func<string> text, float seconds)
        {
            bannerSource = text;
            banner.text = Ui.Notice(text());
            bannerUntil = Time.time + seconds;
        }

        public void Hint(System.Func<string> text)
        {
            hintSource = text;
            hint.text = text?.Invoke() ?? "";
        }

        public void Hint(string text) => Hint(string.IsNullOrEmpty(text) ? null : () => text);

        public void Level(System.Func<string> name)
        {
            levelSource = name;
            levelName.text = name();
        }

        void RelabelLoc()
        {
            if (bannerSource != null) banner.text = Ui.Notice(bannerSource());
            if (hintSource != null) hint.text = hintSource();
            if (levelSource != null) levelName.text = levelSource();
        }

        public void Feedback(string text, Color color)
        {
            feedback.text = Ui.Notice(text);
            feedback.color = color;
            feedbackStart = Time.unscaledTime;
            feedbackUntil = Time.time + 0.9f;
        }

        // Quick "punch" that decays back to exactly 1.
        static float Punch(float start, float strength) =>
            1f + strength * Mathf.Exp(-12f * Mathf.Max(0f, Time.unscaledTime - start));

        void BuildPips(int count)
        {
            if (pips.Count == count) return;
            foreach (var p in pips) Object.Destroy(p.transform.parent.gameObject);
            pips.Clear();
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) / 2f) * 34f;
                var rim = Ui.Icon("PipRim" + i, wavePips, Shapes.Circle, new Vector2(x, 0), 24);
                rim.color = new Color(0.12f, 0.05f, 0.04f);
                pips.Add(Ui.Icon("Pip", rim.transform, Shapes.Circle, Vector2.zero, 16));
            }
        }

        public void Render(GameSession s, int runCoins)
        {
            // Teeth: a lost one punches and greys out.
            if (s.Teeth != lastTeeth) { lastTeeth = s.Teeth; toothStart = Time.unscaledTime; }
            for (int i = 0; i < teeth.Length; i++)
            {
                bool has = i < s.Teeth;
                if (toothSprite != null) teeth[i].sprite = has ? toothSprite : toothLostSprite ?? toothSprite;
                teeth[i].color = has || toothLostSprite != null ? Color.white : new Color(1, 1, 1, 0.25f);
                float k = i == s.Teeth ? Punch(toothStart, 0.5f) : 1f;
                teeth[i].rectTransform.localScale = Vector3.one * k;
            }

            if (s.Score != lastScore) { lastScore = s.Score; scoreStart = Time.unscaledTime; }
            score.text = s.Score.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '\u2009');
            scoreRt.localScale = Vector3.one * Punch(scoreStart, 0.25f);
            combo.text = s.Multiplier > 1f ? $"\u00d7{s.Multiplier:0.#}" : "";

            if (runCoins != lastCoins) { lastCoins = runCoins; coinStart = Time.unscaledTime; }
            coins.text = runCoins.ToString();
            coinsRt.localScale = Vector3.one * Punch(coinStart, 0.3f);

            int[] counts = { s.SlowNuts, s.WideNuts, s.Shields };
            float chipY = -278;
            for (int i = 0; i < boostChips.Length; i++)
            {
                bool on = counts[i] > 0;
                boostChips[i].root.SetActive(on);
                if (!on) continue;
                boostChips[i].count.text = counts[i].ToString();
            }
            // Pack visible chips to the left.
            float x = 108;
            foreach (var (chipRoot, _) in boostChips)
            {
                if (!chipRoot.activeSelf) continue;
                ((RectTransform)chipRoot.transform).anchoredPosition = new Vector2(x, chipY);
                x += 128;
            }

            // Endless: the pips show the current round of five (the last is its boss).
            int pipCount = s.Endless ? Balance.EndlessBossEvery : s.WaveCount;
            int at = s.Endless ? s.WaveIndex % Balance.EndlessBossEvery : s.WaveIndex;
            BuildPips(pipCount);
            for (int i = 0; i < pips.Count; i++)
            {
                bool boss = i == pips.Count - 1;
                pips[i].color = i < at ? Ui.Gold
                              : i == at ? (boss ? new Color(1f, 0.35f, 0.3f) : Ui.Cream)
                              : boss ? new Color(0.5f, 0.12f, 0.12f) : new Color(0.35f, 0.25f, 0.2f);
                float pulse = i == at ? 1f + 0.15f * Mathf.Sin(Time.unscaledTime * 5f) : 1f;
                pips[i].rectTransform.localScale = Vector3.one * pulse;
            }

            feedback.transform.localScale = Vector3.one * Punch(feedbackStart, 0.6f);
            banner.enabled = Time.time < bannerUntil && !MiniActive;
            feedback.enabled = Time.time < feedbackUntil;
        }
    }

    /// <summary>End of a run: paper card, 0–3 stars (teeth left on a win), counted-up score and coins.</summary>
    public sealed class ResultScreen
    {
        readonly GameObject root;
        readonly RectTransform card, stamp;
        readonly Text title, text, primaryLabel, menuLabel, stampText;
        readonly Text[] rowLabels = new Text[4], rowValues = new Text[4];
        readonly Image[] stars = new Image[3];
        readonly Sprite starOn, starOff;
        readonly ResultAnim anim;
        readonly GameObject nameRow;
        readonly Button sendButton;
        readonly Text sendLabel, sendStatus;
        int sendScore, sendWaves;
        bool sending, sent;
        System.Action onPrimary;

        public ResultScreen(Transform canvas, AudioService audio, System.Action onMenu)
        {
            var rt = Ui.Panel("Result", canvas, new Color(0.03f, 0.01f, 0.02f, 0.72f));
            root = rt.gameObject;
            UiSnow.Create(rt, 60, 0.8f);
            var c = new Vector2(0.5f, 0.5f);

            var fill = Ui.Box("Card", rt, new Vector2(0, -10), new Vector2(980, 880), Ui.Paper, Ui.Gold, 10f);
            card = (RectTransform)fill.transform.parent.parent;
            var ribbon = Ui.Box("Ribbon", card, new Vector2(0, 432), new Vector2(720, 132), Ui.Red, Ui.Gold, 6f);
            title = Ui.Title("Title", ribbon.transform, 70, Ui.Cream, TextAnchor.MiddleCenter, c, new Vector2(0, 4), new Vector2(690, 120));
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 30;
            title.resizeTextMaxSize = 70;

            starOn = Art.Get("ui_star");
            starOff = Art.Get("ui_star_empty");
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i] = Ui.Icon("Star" + i, card, starOn ?? Shapes.Circle, new Vector2((i - 1) * 170, i == 1 ? 270 : 245), i == 1 ? 170 : 140);
            }

            text = Ui.Label("Text", card, 32, Ui.Ink, TextAnchor.MiddleCenter, c, new Vector2(0, 135), new Vector2(860, 90));
            text.GetComponent<Outline>().enabled = false;

            // Endless mode: the run goes to the leaderboard under the player's nickname (status + retry).
            nameRow = new GameObject("NameRow", typeof(RectTransform));
            nameRow.transform.SetParent(card, false);
            ((RectTransform)nameRow.transform).anchoredPosition = new Vector2(0, 135);
            sendStatus = Ui.Label("Status", nameRow.transform, 32, Ui.Ink, TextAnchor.MiddleCenter, c, new Vector2(-120, 0), new Vector2(600, 80));
            sendStatus.GetComponent<Outline>().enabled = false;
            sendButton = Ui.Button("Send", nameRow.transform, new Vector2(300, 0), new Vector2(240, 76), out sendLabel, Send);
            nameRow.SetActive(false);

            for (int i = 0; i < 4; i++)
            {
                float y = 50 - i * 66;
                Ui.RoundedImage("Row" + i, card, new Vector2(0, y), new Vector2(760, 56), new Color(0.9f, 0.82f, 0.68f, i % 2 == 0 ? 0.75f : 0.4f));
                rowLabels[i] = Ui.Label("Label" + i, card, 32, Ui.Ink, TextAnchor.MiddleLeft, c, new Vector2(-120, y), new Vector2(460, 56));
                rowLabels[i].GetComponent<Outline>().enabled = false;
                rowValues[i] = Ui.Label("Value" + i, card, 40, Ui.DeepRed, TextAnchor.MiddleRight, c, new Vector2(150, y), new Vector2(400, 56));
                rowValues[i].font = Ui.NoticeFont;
                rowValues[i].GetComponent<Outline>().enabled = false;
            }
            var coinIcon = Art.Get("ui_coin");
            if (coinIcon != null) Ui.Icon("Coin", card, coinIcon, new Vector2(-345, 50 - 3 * 66), 40);

            var stampBox = Ui.Box("Stamp", card, new Vector2(330, 150), new Vector2(250, 70), Ui.Red, Ui.Gold, 4f);
            stamp = (RectTransform)stampBox.transform.parent.parent;
            stampText = Ui.Label("Text", stampBox.transform, 30, Ui.Cream, TextAnchor.MiddleCenter, c, Vector2.zero, new Vector2(240, 60));
            stampText.font = Ui.NoticeFont;

            Ui.Button("Primary", card, new Vector2(0, -268), new Vector2(560, 104), out primaryLabel, () => onPrimary?.Invoke());
            Ui.Button("Menu", card, new Vector2(0, -378), new Vector2(420, 82), out menuLabel, onMenu, primary: false);

            anim = root.AddComponent<ResultAnim>();
            anim.Init(card, stars, stamp, rowValues[0], rowValues[3], audio);
            root.SetActive(false);
        }

        /// <summary>Story levels: teeth left on a win. Endless: a star per boss round survived (waves 5, 10, 15).</summary>
        public static int Stars(GameSession s) => s.Endless ? Mathf.Clamp(s.WaveIndex / Balance.EndlessBossEvery, 0, 3)
                                                : s.Won ? Mathf.Clamp(s.Teeth, 1, 3) : 0;

        /// <param name="next">Start the next level, or null when there is none or the run was lost.</param>
        public void Show(GameSession s, LevelSpec level, bool newRecord, int coins, System.Action again, System.Action next)
        {
            bool board = s.Endless && Leaderboard.Enabled && s.Score > 0;
            nameRow.SetActive(board);
            text.gameObject.SetActive(!board);
            if (board)
            {
                sendScore = s.Score;
                sendWaves = s.WaveIndex;
                sending = sent = false;
                Send();
            }
            title.text = Loc.T(s.Endless ? "endless_over" : s.Won ? (next == null ? "final_title" : "win_title") : "lose_title");
            text.text = s.Endless ? Loc.T("endless_text", s.WaveIndex) : Loc.T(s.Won ? (next == null ? "final_text" : "win_text") : "lose_text");
            int sec = Mathf.FloorToInt(s.Elapsed);
            string[] keys = { "res_score", "res_time", "res_best", "res_coins" };
            if (s.Endless) keys[1] = "res_waves";
            for (int i = 0; i < 4; i++) rowLabels[i].text = Loc.T(keys[i]);
            rowLabels[3].rectTransform.anchoredPosition = new Vector2(-70, 50 - 3 * 66);
            rowValues[1].text = s.Endless ? s.WaveIndex.ToString() : $"{sec / 60}:{sec % 60:00}";
            rowValues[2].text = Progress.Best(level.Number).ToString();
            stampText.text = Ui.Notice(Loc.T("new_record"));
            stamp.gameObject.SetActive(newRecord);

            int earned = Stars(s);
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].sprite = i < earned ? starOn ?? Shapes.Circle : starOff ?? Shapes.Circle;
                if (starOn == null) stars[i].color = i < earned ? Ui.Gold : new Color(0.4f, 0.3f, 0.25f);
            }

            onPrimary = next ?? again;
            primaryLabel.text = Loc.T(next != null ? "next_level" : "again");
            menuLabel.text = Loc.T("menu");
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            anim.Play(s.Score, coins, earned, newRecord);
        }

        public void Hide() => root.SetActive(false);

        void Send()
        {
            if (sending || sent) return;
            sending = true;
            ShowSend();
            Leaderboard.Submit(Leaderboard.PlayerName, sendScore, sendWaves, ok =>
            {
                sending = false;
                sent = ok;
                ShowSend(failed: !ok);
            });
        }

        void ShowSend(bool failed = false)
        {
            sendStatus.text = sending ? Loc.T("sending") : sent ? Loc.T("sent", Leaderboard.PlayerName) : Loc.T("send_fail");
            sendLabel.text = Loc.T("send_retry");
            sendButton.gameObject.SetActive(failed);
            ((RectTransform)sendStatus.transform).anchoredPosition = new Vector2(failed ? -120 : 0, 0);
        }
    }

    /// <summary>Result card motion: pop-in, stars land one by one, numbers count up, the record stamp slams.</summary>
    public sealed class ResultAnim : MonoBehaviour
    {
        const float StarsAt = 0.45f, StarStep = 0.28f, CountAt = 0.5f, CountTime = 0.9f;

        RectTransform card, stamp;
        Image[] stars;
        Text scoreText, coinText;
        AudioService audio;
        float start;
        int score, coins, earned, starsPlayed;
        bool record, stamped;

        public void Init(RectTransform card, Image[] stars, RectTransform stamp, Text scoreText, Text coinText, AudioService audio)
        {
            this.card = card; this.stars = stars; this.stamp = stamp;
            this.scoreText = scoreText; this.coinText = coinText; this.audio = audio;
        }

        public void Play(int score, int coins, int earned, bool record)
        {
            this.score = score; this.coins = coins; this.earned = earned; this.record = record;
            start = Time.unscaledTime;
            starsPlayed = 0;
            stamped = false;
            Update();
        }

        void Update()
        {
            float t = Time.unscaledTime - start;
            float s = Mathf.LerpUnclamped(0.6f, 1f, Ease.OutBack(t / 0.35f));
            card.localScale = new Vector3(s, s, 1f);

            for (int i = 0; i < stars.Length; i++)
            {
                float k = (t - StarsAt - i * StarStep) / 0.3f;
                stars[i].rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0f, 1f, Ease.OutBack(k)) * (k < 0 ? 0f : 1f);
                stars[i].rectTransform.localRotation = Quaternion.Euler(0, 0, (1f - Ease.OutCubic(k)) * 90f);
                if (k >= 0 && i >= starsPlayed && i < 3)
                {
                    starsPlayed = i + 1;
                    if (i < earned) audio?.Play(Sfx.Click, 0f);
                }
            }

            float c = Ease.OutCubic((t - CountAt) / CountTime);
            scoreText.text = Mathf.RoundToInt(score * c).ToString();
            coinText.text = "+" + Mathf.RoundToInt(coins * c);

            if (record)
            {
                float k = (t - StarsAt - 3 * StarStep - 0.2f) / 0.25f;
                stamp.localScale = Vector3.one * (k < 0 ? 0f : Mathf.Lerp(2.2f, 1f, Ease.OutCubic(k)));
                stamp.localRotation = Quaternion.Euler(0, 0, -12f);
                if (k >= 0 && !stamped) { stamped = true; audio?.Play(Sfx.Partial, 0f); }
            }
        }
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
            // Snow over the whole room view (with or without the bought window), under the shop column.
            var snowRt = Ui.Panel("RoomSnow", canvas, Color.clear);
            snowLayer = snowRt.gameObject;
            UiSnow.Create(snowRt, 55, 0.75f);
            snowLayer.SetActive(false);
            var rt = Ui.Panel("Room", canvas, new Color(0.08f, 0.04f, 0.05f, 0.88f));
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(0.4f, 1f);
            root = rt.gameObject;
            var c = new Vector2(0.5f, 0.5f);
            header = Ui.Title("Header", rt, 60, Ui.Gold, TextAnchor.MiddleCenter, c, new Vector2(0, 450), new Vector2(720, 80));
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

        GameObject snowLayer;

        public void Show(bool visible)
        {
            root.SetActive(visible);
            snowLayer.SetActive(visible);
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
