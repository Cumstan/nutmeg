using System.Collections.Generic;
using Krakatuk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Krakatuk
{
    static class Ease
    {
        public static float OutBack(float x)
        {
            x = Mathf.Clamp01(x);
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        public static float OutCubic(float x) => 1f - Mathf.Pow(1f - Mathf.Clamp01(x), 3f);
        public static float InQuad(float x) => Mathf.Clamp01(x) * Mathf.Clamp01(x);
    }

    // =====================================================================================
    // Title screen
    // =====================================================================================

    /// <summary>
    /// Main menu over the Nutcracker's room. Intro: a walnut drops into the Nutcracker's mouth,
    /// the jaw snaps, the nut bursts, and the title letters pop in one by one; then the buttons
    /// bounce in. Afterwards the Nutcracker chomps now and then and snow keeps falling.
    /// </summary>
    public sealed class TitleScreen
    {
        const float ColX = 300f;

        readonly GameObject root, settingsPanel;
        readonly Text title, subtitle, playLabel, endlessLabel, roomLabel, skinsLabel, settingsLabel, footer;
        readonly Text settingsHeader, langLabel, soundLabel, shakeLabel, settingsBack;
        readonly Text topLabel, topHeader, topStatus, topBack;
        readonly Text[] topRows = new Text[Leaderboard.TopCount], topScores = new Text[Leaderboard.TopCount];
        readonly GameObject topPanel, nickPanel;
        readonly Text nickPlate, nickHeader, nickText, nickStatus, nickOk;
        readonly InputField nickInput;
        bool nickChecking;
        readonly IReadOnlyList<LevelSpec> levels;
        readonly LevelMap map;
        readonly SkinsScreen skins;
        readonly AudioService audio;
        readonly TitleAnim anim;
        readonly PauseAnim settingsAnim;
        readonly Sprite starOn, starOff;

        public TitleScreen(Transform canvas, IReadOnlyList<LevelSpec> levels, AudioService audio,
                           System.Action<int> onLevel, System.Action onRoom, System.Action onEndless)
        {
            this.levels = levels;
            this.audio = audio;
            starOn = Art.Get("ui_star");
            starOff = Art.Get("ui_star_empty");
            var rt = Ui.Panel("Title", canvas, new Color(0.06f, 0.02f, 0.04f, 0.5f));
            root = rt.gameObject;
            UiSnow.Create(rt, 70);

            var content = new GameObject("Content", typeof(RectTransform)).transform as RectTransform;
            content.SetParent(rt, false);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 0.5f);
            content.sizeDelta = new Vector2(1920f, 1080f);

            anim = root.AddComponent<TitleAnim>();
            anim.Build(content, audio);

            var mid = new Vector2(0.5f, 0.5f);
            title = Ui.Title("Name", content, 190, Ui.Gold, TextAnchor.MiddleCenter, mid, new Vector2(ColX, 330f), new Vector2(1300f, 240f));
            title.supportRichText = true;
            subtitle = Ui.Title("Sub", content, 48, Ui.Cream, TextAnchor.MiddleCenter, mid, new Vector2(ColX, 205f), new Vector2(1300f, 80f));

            // Main menu: one clear primary action, two secondary ones.
            var buttons = new List<RectTransform>();
            var play = Ui.Button("Play", content, new Vector2(ColX, 60f), new Vector2(620f, 128f), out playLabel, () =>
            {
                audio.Play(Sfx.Click);
                OpenLevels();
            });
            playLabel.resizeTextMaxSize = 64;
            var room = Ui.Button("Room", content, new Vector2(ColX, -76f), new Vector2(620f, 92f), out roomLabel, onRoom, primary: false);
            roomLabel.color = Ui.Gold;
            var skinsButton = Ui.Button("Skins", content, new Vector2(ColX, -180f), new Vector2(620f, 92f), out skinsLabel, () =>
            {
                audio.Play(Sfx.Click);
                skins.Open();
            }, primary: false);
            var settings = Ui.Button("Settings", content, new Vector2(ColX, -284f), new Vector2(620f, 92f), out settingsLabel, () =>
            {
                audio.Play(Sfx.Click);
                OpenSettings();
            }, primary: false);
            buttons.Add((RectTransform)play.transform);
            buttons.Add((RectTransform)room.transform);
            buttons.Add((RectTransform)skinsButton.transform);
            buttons.Add((RectTransform)settings.transform);

            // Under the Nutcracker's head: the endless mode and its leaderboard.
            const float SideX = -560f;
            var endless = Ui.Button("Endless", content, new Vector2(SideX, -322f), new Vector2(560f, 88f), out endlessLabel, onEndless);
            endlessLabel.resizeTextMaxSize = 40;
            var top = Ui.Button("Top", content, new Vector2(SideX, -420f), new Vector2(560f, 76f), out topLabel, () =>
            {
                audio.Play(Sfx.Click);
                OpenTop();
            }, primary: false);
            topLabel.color = Ui.Gold;
            buttons.Add((RectTransform)endless.transform);
            buttons.Add((RectTransform)top.transform);

            footer = Ui.Label("Footer", rt, 26, new Color(1f, 1f, 1f, 0.55f), TextAnchor.LowerRight,
                              new Vector2(1f, 0f), new Vector2(-30f, 24f), new Vector2(1200f, 40f));

            // ---- Level select: the story map.
            map = new LevelMap(rt, levels, audio, onLevel);
            skins = new SkinsScreen(rt, audio);

            // ---- Settings card.
            var sp = Ui.Panel("Settings", rt, new Color(0.03f, 0.01f, 0.02f, 0.75f));
            settingsPanel = sp.gameObject;
            var sfill = Ui.Box("Card", sp, Vector2.zero, new Vector2(720f, 640f), Ui.Paper, Ui.Gold, 10f);
            var scard = (RectTransform)sfill.transform.parent.parent;
            var sribbon = Ui.Box("Ribbon", scard, new Vector2(0f, 310f), new Vector2(520f, 120f), Ui.Red, Ui.Gold, 6f);
            settingsHeader = Ui.Title("Header", sribbon.transform, 64, Ui.Cream, TextAnchor.MiddleCenter, mid, new Vector2(0f, 4f), new Vector2(490f, 110f));
            Ui.Button("Sound", scard, new Vector2(0f, 150f), new Vector2(520f, 92f), out soundLabel, () =>
            {
                audio.ToggleMute();
                audio.Play(Sfx.Click);
                Refresh();
            });
            Ui.Button("Shake", scard, new Vector2(0f, 40f), new Vector2(520f, 92f), out shakeLabel, () =>
            {
                Juice.ShakeStrength = Juice.ShakeStrength > 0f ? 0f : 1f;
                audio.Play(Sfx.Click);
                Refresh();
            });
            Ui.Button("Lang", scard, new Vector2(0f, -70f), new Vector2(520f, 92f), out langLabel, () =>
            {
                audio.Play(Sfx.Click);
                Loc.Next();
            });
            Ui.Button("Back", scard, new Vector2(0f, -220f), new Vector2(380f, 86f), out settingsBack, CloseOverlays, primary: false);
            settingsAnim = settingsPanel.AddComponent<PauseAnim>();
            settingsAnim.Init(scard);
            settingsPanel.SetActive(false);

            // ---- Leaderboard card (endless mode).
            var tp = Ui.Panel("Top", rt, new Color(0.03f, 0.01f, 0.02f, 0.75f));
            topPanel = tp.gameObject;
            var tfill = Ui.Box("Card", tp, Vector2.zero, new Vector2(820f, 900f), Ui.Paper, Ui.Gold, 10f);
            var tcard = (RectTransform)tfill.transform.parent.parent;
            var tribbon = Ui.Box("Ribbon", tcard, new Vector2(0f, 440f), new Vector2(560f, 120f), Ui.Red, Ui.Gold, 6f);
            topHeader = Ui.Title("Header", tribbon.transform, 60, Ui.Cream, TextAnchor.MiddleCenter, mid, new Vector2(0f, 4f), new Vector2(530f, 110f));
            for (int i = 0; i < topRows.Length; i++)
            {
                float y = 320f - i * 62f;
                Ui.RoundedImage("Row" + i, tcard, new Vector2(0f, y), new Vector2(700f, 54f), new Color(0.9f, 0.82f, 0.68f, i % 2 == 0 ? 0.75f : 0.4f)).raycastTarget = false;
                topRows[i] = Ui.Label("Text" + i, tcard, 30, Ui.Ink, TextAnchor.MiddleLeft, mid, new Vector2(0f, y), new Vector2(660f, 54f));
                topRows[i].GetComponent<Outline>().enabled = false;
                topRows[i].supportRichText = true;
                topScores[i] = Ui.Label("Score" + i, tcard, 34, Ui.DeepRed, TextAnchor.MiddleRight, mid, new Vector2(0f, y), new Vector2(660f, 54f));
                topScores[i].font = Ui.NoticeFont;
                topScores[i].GetComponent<Outline>().enabled = false;
            }
            topStatus = Ui.Label("Status", tcard, 32, Ui.Ink, TextAnchor.MiddleCenter, mid, new Vector2(0f, 60f), new Vector2(700f, 200f));
            topStatus.GetComponent<Outline>().enabled = false;
            Ui.Button("Back", tcard, new Vector2(0f, -360f), new Vector2(380f, 86f), out topBack, CloseOverlays, primary: false);
            var tanim = topPanel.AddComponent<PauseAnim>();
            tanim.Init(tcard);
            topPanel.SetActive(false);

            // ---- Nickname: a plate above the Nutcracker (tap to change) and the first-run sign-up card.
            Ui.Button("Nick", content, new Vector2(SideX, 425f), new Vector2(400f, 64f), out nickPlate, () =>
            {
                audio.Play(Sfx.Click);
                OpenNick();
            }, primary: false);
            nickPlate.color = Ui.Gold;
            nickPlate.resizeTextMaxSize = 36;
            nickPlate.supportRichText = false;
            var np = Ui.Panel("NickPanel", rt, new Color(0.03f, 0.01f, 0.02f, 0.8f));
            nickPanel = np.gameObject;
            var nfill = Ui.Box("Card", np, Vector2.zero, new Vector2(820f, 560f), Ui.Paper, Ui.Gold, 10f);
            var ncard = (RectTransform)nfill.transform.parent.parent;
            var nribbon = Ui.Box("Ribbon", ncard, new Vector2(0f, 270f), new Vector2(600f, 120f), Ui.Red, Ui.Gold, 6f);
            nickHeader = Ui.Title("Header", nribbon.transform, 56, Ui.Cream, TextAnchor.MiddleCenter, mid, new Vector2(0f, 4f), new Vector2(570f, 110f));
            nickText = Ui.Label("Text", ncard, 30, Ui.Ink, TextAnchor.MiddleCenter, mid, new Vector2(0f, 140f), new Vector2(700f, 100f));
            nickText.GetComponent<Outline>().enabled = false;
            nickInput = Ui.Input("Field", ncard, new Vector2(0f, 20f), new Vector2(560f, 84f), 40, Leaderboard.NameMax, out var nickPh);
            nickPh.text = "";
            nickInput.onEndEdit.AddListener(_ =>
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) ConfirmNick();
            });
            nickStatus = Ui.Label("Status", ncard, 28, Ui.DeepRed, TextAnchor.MiddleCenter, mid, new Vector2(0f, -60f), new Vector2(700f, 50f));
            nickStatus.GetComponent<Outline>().enabled = false;
            Ui.Button("Ok", ncard, new Vector2(0f, -170f), new Vector2(400f, 96f), out nickOk, ConfirmNick);
            var nanim = nickPanel.AddComponent<PauseAnim>();
            nanim.Init(ncard);
            nickPanel.SetActive(false);

            anim.SetTitle(title, subtitle, buttons);
            Loc.Changed += Refresh;
            Wallet.Changed += Refresh;
            Refresh();
        }

        bool introPlayed;

        /// <summary>An overlay (level select / settings) is open: Esc should close it, not leave the menu.</summary>
        public bool OverlayOpen => map.Visible || skins.Visible || settingsPanel.activeSelf || topPanel.activeSelf || nickPanel.activeSelf;

        public void Show(bool visible)
        {
            root.SetActive(visible);
            map.Hide();
            skins.Hide();
            settingsPanel.SetActive(false);
            topPanel.SetActive(false);
            nickPanel.SetActive(false);
            if (!visible) return;
            Refresh();
            if (Leaderboard.PlayerName.Length == 0) OpenNick();   // first run: pick a nickname
            anim.Play(full: !introPlayed);
            introPlayed = true;
        }

        int topRequest;

        void OpenNick()
        {
            nickPanel.SetActive(true);
            nickPanel.transform.SetAsLastSibling();
            nickInput.text = Leaderboard.PlayerName;
            nickStatus.text = "";
            nickChecking = false;
            nickInput.ActivateInputField();
        }

        void ConfirmNick()
        {
            if (nickChecking) return;
            string name = Leaderboard.CleanName(nickInput.text);
            if (name.Length == 0) { nickInput.ActivateInputField(); return; }
            if (name == Leaderboard.PlayerName) { CloseNick(); return; }
            nickChecking = true;
            nickStatus.text = Loc.T("nick_checking");
            Leaderboard.NameTaken(name, taken =>
            {
                nickChecking = false;
                if (!nickPanel.activeSelf) return;
                if (taken == true) { nickStatus.text = Loc.T("nick_taken"); nickInput.ActivateInputField(); return; }
                Leaderboard.PlayerName = name;   // offline (null): accept, the board is checked next time
                CloseNick();
            });
        }

        void CloseNick()
        {
            audio.Play(Sfx.Click);
            nickPanel.SetActive(false);
            Refresh();
        }

        void OpenTop()
        {
            topPanel.SetActive(true);
            topPanel.transform.SetAsLastSibling();
            for (int i = 0; i < topRows.Length; i++) topRows[i].text = topScores[i].text = "";
            if (!Leaderboard.Enabled) { topStatus.text = Loc.T("top_off"); return; }
            topStatus.text = Loc.T("top_loading");
            int request = ++topRequest;
            Leaderboard.Top(rows =>
            {
                if (request != topRequest || !topPanel.activeSelf) return;
                if (rows == null) { topStatus.text = Loc.T("top_error"); return; }
                topStatus.text = rows.Length == 0 ? Loc.T("top_empty") : "";
                string mine = Leaderboard.PlayerName;
                for (int i = 0; i < topRows.Length; i++)
                {
                    if (i >= rows.Length) { topRows[i].text = topScores[i].text = ""; continue; }
                    var r = rows[i];
                    string name = r.name == mine && mine.Length > 0 ? $"<color=#9b1b1b>{Escape(r.name)}</color>" : Escape(r.name);
                    topRows[i].text = $"{i + 1}.  {name}<color=#6b4a2a>   ·   {Loc.T("top_waves", r.waves)}</color>";
                    topScores[i].text = r.score.ToString();
                }
            });
        }

        static string Escape(string s) => s.Replace("<", "‹").Replace(">", "›");

        void OpenLevels()
        {
            map.Open();
        }

        /// <summary>Title with the story map already open (after a won level: the trail grows to the next marker).</summary>
        public void ShowMap()
        {
            Show(true);
            map.Open();
        }

        void OpenSettings()
        {
            Refresh();
            settingsPanel.SetActive(true);
            settingsPanel.transform.SetAsLastSibling();
            settingsAnim.Open();
        }

        public void CloseOverlays()
        {
            if (map.Visible) { map.Close(); return; }
            if (skins.Visible) { skins.Close(); return; }
            if (nickPanel.activeSelf && Leaderboard.PlayerName.Length == 0) return;   // a nickname is required
            audio.Play(Sfx.Click);
            nickPanel.SetActive(false);
            settingsPanel.SetActive(false);
            topPanel.SetActive(false);
        }

        void Refresh()
        {
            anim.SetTitleText(Loc.T("title"));
            subtitle.text = Loc.T("subtitle");
            playLabel.text = Loc.T("play");
            endlessLabel.text = Loc.T("endless_button", Progress.Best(Balance.EndlessNumber));
            topLabel.text = Loc.T("top_button");
            nickPlate.text = Leaderboard.PlayerName.Length > 0 ? Leaderboard.PlayerName : Loc.T("nick_hint");
            nickHeader.text = Loc.T("nick_title");
            nickText.text = Loc.T("nick_text");
            nickOk.text = Loc.T("nick_ok");
            topHeader.text = Loc.T("top_title");
            topBack.text = Loc.T("back");
            roomLabel.text = Loc.T("room_button", Wallet.Coins);
            settingsLabel.text = Loc.T("settings");
            skinsLabel.text = Loc.T("skins");
            footer.text = Loc.T("title_footer");

            settingsHeader.text = Loc.T("settings");
            settingsBack.text = Loc.T("back");
            langLabel.text = Loc.T("lang");
            soundLabel.text = Loc.T(audio.Muted ? "sound_off" : "sound_on");
            shakeLabel.text = Loc.T(Juice.ShakeStrength > 0f ? "shake_on" : "shake_off");
        }
    }

    /// <summary>The title screen's motion: nut drop, jaw snap, letter pop, button bounce, idle chomps.</summary>
    public sealed class TitleAnim : MonoBehaviour
    {
        const float FigureScale = 0.6f, OpenGap = 90f, CutY = 40f, MouthWidth = 0.56f, MouthFrame = 7f;   // share of the jaw's width
        const float NutFall = 0.65f, LetterStep = 0.07f, ButtonStep = 0.07f;

        RectTransform content, figure, head, jaw, mouth, mouthFrame, nut, ghost;
        Text title, subtitle;
        readonly List<RectTransform> buttons = new();
        readonly List<Vector2> buttonHome = new();
        readonly List<(RectTransform rt, Vector2 vel, float spin)> shards = new();
        AudioService audio;
        Image flash;
        string titleText = "";
        float start, crackTime, nextChomp, chompStart = -10f, shake;
        bool full, cracked, skip;
        int shownLetters = -1;

        public void Build(RectTransform parent, AudioService audioService)
        {
            content = parent;
            audio = audioService;
            var headSprite = Art.Get("nutcracker_head");
            var jawSprite = Art.Get("nutcracker_jaw");

            figure = new GameObject("Figure", typeof(RectTransform)).transform as RectTransform;
            figure.SetParent(content, false);
            figure.anchoredPosition = new Vector2(-560f, -60f);   // room above for the nickname plate

            if (headSprite != null && jawSprite != null)
            {
                var glow = Ui.Icon("Glow", figure, Shapes.Circle, new Vector2(0f, 60f), 900f);
                glow.color = new Color(1f, 0.75f, 0.35f, 0.1f);
                mouthFrame = Ui.Icon("MouthFrame", figure, Shapes.Square, Vector2.zero, 10f).rectTransform;
                mouthFrame.GetComponent<Image>().color = new Color(0.17f, 0.08f, 0.04f);   // the sprites' outline colour
                mouthFrame.GetComponent<Image>().preserveAspect = false;
                mouth = Ui.Icon("Mouth", figure, Shapes.Square, Vector2.zero, 10f).rectTransform;
                var inside = Art.Get("mouth_inside");
                if (inside != null) mouth.GetComponent<Image>().sprite = inside;
                mouth.GetComponent<Image>().color = inside != null ? Color.white : new Color(0.3f, 0.07f, 0.07f);
                mouth.GetComponent<Image>().preserveAspect = false;   // a square sprite stretched into the gap
                jaw = Part("Jaw", jawSprite);
                head = Part("Head", headSprite);
                ApplySkin();
                Skins.Changed += ApplySkin;
                head.anchoredPosition = new Vector2(0f, CutY);
            }
            nut = Ui.Icon("Nut", figure, Art.NutSprite("walnut"), Vector2.zero, 110f).rectTransform;
            ghost = Ui.Icon("Cracked", figure, Art.CrackedSprite("walnut"), Vector2.zero, 130f).rectTransform;
            ghost.gameObject.SetActive(false);
            for (int i = 0; i < 14; i++)
            {
                var s = Ui.Icon("Shard", figure, Shapes.Square, Vector2.zero, 16f);
                s.color = new Color(0.62f, 0.42f, 0.24f);
                s.gameObject.SetActive(false);
                shards.Add((s.rectTransform, Vector2.zero, 0f));
            }

            var fl = Ui.Panel("Flash", transform, Color.clear);
            flash = fl.GetComponent<Image>();
            flash.raycastTarget = false;
        }

        void ApplySkin()
        {
            string id = Skins.Current;
            if (head == null || Skins.Head(id) is not { } h || Skins.Jaw(id) is not { } j) return;
            var hi = head.GetComponent<Image>();
            var ji = jaw.GetComponent<Image>();
            hi.sprite = h;
            ji.sprite = j;
            hi.color = ji.color = Skins.Tint(id);
        }

        RectTransform Part(string name, Sprite sprite)
        {
            var img = Ui.Icon(name, figure, sprite, Vector2.zero, 10f);
            var rt = img.rectTransform;
            rt.pivot = sprite.pivot / sprite.rect.size;   // both pivot on the mouth line
            rt.sizeDelta = sprite.rect.size * FigureScale;
            return rt;
        }

        public void SetTitle(Text titleText, Text sub, List<RectTransform> buttonList)
        {
            title = titleText;
            subtitle = sub;
            buttons.AddRange(buttonList);
            foreach (var b in buttons) buttonHome.Add(b.anchoredPosition);
        }

        public void SetTitleText(string text)
        {
            titleText = text;
            shownLetters = -1;   // force a redraw
        }

        public void Play(bool full)
        {
            this.full = full;
            start = Time.unscaledTime;
            crackTime = full ? start + NutFall : start - 10f;
            cracked = !full;
            skip = false;
            nextChomp = start + 4f;
            ghost.gameObject.SetActive(false);
            nut.gameObject.SetActive(full);
            foreach (var s in shards) s.rt.gameObject.SetActive(false);
        }

        float Since => Time.unscaledTime - start;

        void Update()
        {
            float t = Time.unscaledTime;
            // Any click or key during the intro skips to the end.
            if (full && !skip && Since > 0.15f && Since < LettersEnd + 0.5f && AnyPress()) skip = true;
            if (skip && !cracked) { crackTime = t; Crack(); }

            if (!cracked && t >= crackTime) Crack();
            UpdateNut(t);
            UpdateJaw(t);
            UpdateLetters(t);
            UpdateButtons();
            UpdateShards();

            shake = Mathf.Max(0f, shake - Time.unscaledDeltaTime * 2.5f);
            content.anchoredPosition = shake > 0f
                ? new Vector2(Mathf.Sin(t * 53f), Mathf.Sin(t * 41f)) * 22f * shake * shake * Juice.ShakeStrength
                : Vector2.zero;
            var fc = flash.color;
            fc.a = Mathf.Max(0f, fc.a - Time.unscaledDeltaTime * 2.2f);
            flash.color = fc;

            // Idle: a gentle bob of the title and an occasional chomp.
            if (title != null) title.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f) * 1.2f);
            if (cracked && t > nextChomp)
            {
                chompStart = t;
                nextChomp = t + Random.Range(3f, 5.5f);
            }
        }

        float LettersStart => full ? NutFall + 0.15f : 0.05f;
        float LettersEnd => LettersStart + titleText.Length * (full ? LetterStep : 0.02f);

        static bool AnyPress()
        {
            var p = UnityEngine.InputSystem.Pointer.current;
            var k = UnityEngine.InputSystem.Keyboard.current;
            return (p != null && p.press.wasPressedThisFrame) || (k != null && k.anyKey.wasPressedThisFrame);
        }

        void Crack()
        {
            cracked = true;
            chompStart = Time.unscaledTime;
            nut.gameObject.SetActive(false);
            if (!full) return;
            ghost.gameObject.SetActive(true);
            ghost.anchoredPosition = MouthPos(0f);
            shake = 1f;
            flash.color = new Color(1f, 0.9f, 0.6f, 0.35f);
            audio.Play(Sfx.Crack, 0f);
            for (int i = 0; i < shards.Count; i++)
            {
                var dir = Random.insideUnitCircle.normalized;
                dir.y = Mathf.Abs(dir.y) * 0.9f + 0.2f;
                shards[i].rt.gameObject.SetActive(true);
                shards[i].rt.anchoredPosition = MouthPos(0f);
                shards[i] = (shards[i].rt, dir * Random.Range(500f, 1100f), Random.Range(-720f, 720f));
            }
        }

        Vector2 MouthPos(float gap) => new(0f, CutY - gap / 2f);

        // A chomp: snap shut fast, hold, open slower.
        float Gap(float t)
        {
            float c = t - chompStart;
            if (c < 0f || c >= 0.35f) return OpenGap;
            if (c < 0.1f) return Mathf.Lerp(OpenGap, 4f, c / 0.1f);
            if (c < 0.15f) return 4f;
            return Mathf.Lerp(4f, OpenGap, (c - 0.15f) / 0.2f);
        }

        void UpdateJaw(float t)
        {
            if (jaw == null) return;
            float gap = Gap(t);
            jaw.anchoredPosition = new Vector2(0f, CutY - gap);
            mouth.anchoredPosition = MouthPos(gap);
            float w = jaw.sizeDelta.x * MouthWidth * Skins.Mouth(Skins.Current);
            mouth.sizeDelta = new Vector2(w, gap);
            mouthFrame.anchoredPosition = mouth.anchoredPosition;
            mouthFrame.sizeDelta = new Vector2(w + 2f * MouthFrame, gap);   // side bars; head and jaw cover top and bottom
        }

        void UpdateNut(float t)
        {
            if (nut.gameObject.activeSelf)
            {
                float p = Ease.InQuad((t - start) / NutFall);
                nut.anchoredPosition = Vector2.Lerp(new Vector2(0f, 900f), MouthPos(OpenGap), p);
                nut.localRotation = Quaternion.Euler(0f, 0f, p * 540f);
            }
            if (ghost.gameObject.activeSelf)
            {
                float g = (t - crackTime) / 0.6f;
                if (g >= 1f) ghost.gameObject.SetActive(false);
                else
                {
                    ghost.anchoredPosition = MouthPos(0f) + new Vector2(0f, 140f * g);
                    ghost.localScale = Vector3.one * (1f + 0.4f * g);
                    ghost.GetComponent<Image>().color = new Color(1f, 1f, 1f, 1f - g * g);
                }
            }
        }

        void UpdateLetters(float t)
        {
            if (title == null) return;
            int n = Mathf.Clamp(Mathf.FloorToInt((Since - LettersStart) / (full ? LetterStep : 0.02f)) + 1, 0, titleText.Length);
            if (skip) n = titleText.Length;
            if (n != shownLetters)
            {
                if (n > shownLetters && shownLetters >= 0 && full && !skip && n <= titleText.Length) audio.Play(Sfx.Click, 0.15f);
                shownLetters = n;
                title.text = titleText.Substring(0, n) + (n < titleText.Length ? $"<color=#00000000>{titleText.Substring(n)}</color>" : "");
            }
            // Pop on each new letter, settle when done.
            float since = Since - LettersStart - (n - 1) * (full ? LetterStep : 0.02f);
            float pop = n < titleText.Length || since < 0.3f ? 1f + 0.12f * (1f - Ease.OutCubic(since / 0.25f)) : 1f;
            title.rectTransform.localScale = Vector3.one * (skip ? 1f : pop);
            float sub = Ease.OutCubic((Since - LettersEnd) / 0.5f);
            subtitle.color = new Color(Ui.Cream.r, Ui.Cream.g, Ui.Cream.b, skip ? 1f : sub);
        }

        void UpdateButtons()
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                float t0 = (full && !skip ? LettersEnd + 0.1f : 0.05f) + i * ButtonStep;
                float p = Ease.OutBack((Since - t0) / 0.45f);
                if (skip && full) p = Ease.OutBack((Since - 0.02f * i) / 0.3f);
                bool visible = Since >= t0 || skip;
                buttons[i].gameObject.SetActive(visible);
                buttons[i].anchoredPosition = buttonHome[i] + new Vector2(0f, -160f * (1f - p));
                buttons[i].localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(p));
            }
        }

        void UpdateShards()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < shards.Count; i++)
            {
                var (rt, vel, spin) = shards[i];
                if (!rt.gameObject.activeSelf) continue;
                vel.y -= 2600f * dt;
                rt.anchoredPosition += vel * dt;
                rt.Rotate(0f, 0f, spin * dt);
                if (rt.anchoredPosition.y < -900f) rt.gameObject.SetActive(false);
                shards[i] = (rt, vel, spin);
            }
        }
    }

    // =====================================================================================
    // Briefing card: how to play a level or a mini-game
    // =====================================================================================

    public readonly struct BriefRow
    {
        public readonly Sprite[] Icons;
        public readonly string IconText;   // symbols drawn with Inter (♥ ≈ ↔ ◆ ●)
        public readonly bool Gauge;        // draw a little gauge with a green zone
        public readonly string Text;

        public BriefRow(string text, Sprite[] icons = null, string iconText = null, bool gauge = false)
        {
            Text = text; Icons = icons ?? System.Array.Empty<Sprite>(); IconText = iconText; Gauge = gauge;
        }
    }

    public readonly struct Brief
    {
        public readonly string Title, Go, Note;
        public readonly IReadOnlyList<BriefRow> Rows;

        public Brief(string title, IReadOnlyList<BriefRow> rows, string go, string note)
        {
            Title = title; Rows = rows; Go = go; Note = note;
        }
    }

    /// <summary>A paper card with a ribbon header, rows of key icons + text, and a «Go!» button.</summary>
    public sealed class BriefingCard
    {
        const int MaxRows = 4, MaxIcons = 3;

        readonly GameObject root;
        readonly RectTransform card;
        readonly Text header, goLabel, note;
        readonly Image[,] icons = new Image[MaxRows, MaxIcons];
        readonly Text[] iconTexts = new Text[MaxRows], texts = new Text[MaxRows];
        readonly GameObject[] rows = new GameObject[MaxRows], gauges = new GameObject[MaxRows];
        readonly CardAnim anim;
        System.Action onGo;
        string goText;

        /// <param name="respectPause">Freeze the countdown and keys while the pause menu is open.</param>
        public BriefingCard(Transform canvas, bool respectPause)
        {
            var rt = Ui.Panel("Briefing", canvas, new Color(0.03f, 0.01f, 0.02f, 0.55f));
            root = rt.gameObject;
            UiSnow.Create(rt, 30, 0.5f);

            var cardImg = Ui.Box("Card", rt, Vector2.zero, new Vector2(1240f, 760f), Ui.Paper, Ui.Gold, 8f);
            card = (RectTransform)cardImg.transform.parent.parent;   // outline root of the box

            var ribbon = Ui.Box("Ribbon", card, new Vector2(0f, 350f), new Vector2(760f, 120f), Ui.Red, Ui.Gold, 6f);
            header = Ui.Title("Header", ribbon.transform, 64, Ui.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f),
                              new Vector2(0f, 4f), new Vector2(720f, 110f));
            header.resizeTextForBestFit = true;
            header.resizeTextMinSize = 30;
            header.resizeTextMaxSize = 64;

            for (int r = 0; r < MaxRows; r++)
            {
                var row = new GameObject("Row" + r, typeof(RectTransform)).transform as RectTransform;
                row.SetParent(card, false);
                row.anchoredPosition = new Vector2(0f, 205f - r * 118f);
                rows[r] = row.gameObject;
                var plate = Ui.RoundedImage("Plate", row, new Vector2(0f, 0f), new Vector2(1120f, 104f), new Color(0.9f, 0.82f, 0.68f, 0.7f));
                plate.raycastTarget = false;
                for (int i = 0; i < MaxIcons; i++)
                    icons[r, i] = Ui.Icon("Icon" + i, row, null, new Vector2(-440f + (i - 1) * 104f, 0f), 96f);
                iconTexts[r] = Ui.Label("IconText", row, 54, Ui.Red, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f),
                                        new Vector2(-440f, 0f), new Vector2(330f, 100f));
                iconTexts[r].GetComponent<Outline>().enabled = false;
                gauges[r] = MakeGauge(row);
                texts[r] = Ui.Label("Text", row, 36, Ui.Ink, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f),
                                    new Vector2(150f, 0f), new Vector2(800f, 110f));
                texts[r].GetComponent<Outline>().enabled = false;
                texts[r].resizeTextForBestFit = true;
                texts[r].resizeTextMinSize = 22;
                texts[r].resizeTextMaxSize = 36;
            }

            Ui.Button("Go", card, new Vector2(0f, -262f), new Vector2(480f, 100f), out goLabel, () => Go());
            note = Ui.Label("Note", card, 26, new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.7f), TextAnchor.MiddleCenter,
                            new Vector2(0.5f, 0.5f), new Vector2(0f, -340f), new Vector2(900f, 40f));
            note.GetComponent<Outline>().enabled = false;

            anim = root.AddComponent<CardAnim>();
            anim.Init(card, this, respectPause);
            Loc.Changed += Relabel;
            root.SetActive(false);
        }

        public bool Visible => root.activeSelf;

        static GameObject MakeGauge(Transform row)
        {
            var g = new GameObject("Gauge", typeof(RectTransform));
            g.transform.SetParent(row, false);
            ((RectTransform)g.transform).anchoredPosition = new Vector2(-440f, 0f);
            Ui.RoundedImage("Rim", g.transform, Vector2.zero, new Vector2(48f, 104f), Ui.Gold).raycastTarget = false;
            Ui.RoundedImage("Bg", g.transform, Vector2.zero, new Vector2(36f, 92f), new Color(0.23f, 0.14f, 0.09f)).raycastTarget = false;
            var zone = Ui.Icon("Zone", g.transform, Shapes.Square, new Vector2(0f, 14f), 10f);
            zone.rectTransform.sizeDelta = new Vector2(36f, 24f);
            zone.color = new Color(0.3f, 0.75f, 0.35f);
            var needle = Ui.Icon("Needle", g.transform, Shapes.Square, new Vector2(0f, 14f), 10f);
            needle.rectTransform.sizeDelta = new Vector2(64f, 6f);
            needle.color = Ui.Cream;
            g.AddComponent<GaugeWiggle>().Init(needle.rectTransform);
            return g;
        }

        System.Func<Brief> source;

        /// <param name="make">Builds the card text; called again when the language changes.</param>
        /// <param name="autoStart">Seconds until it starts by itself (0 = wait for the player).</param>
        public void Show(System.Func<Brief> make, System.Action onGo, float autoStart = 0f)
        {
            this.onGo = onGo;
            source = make;
            Fill(make());
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            anim.Open(autoStart);
        }

        void Relabel()
        {
            if (root.activeSelf && source != null) Fill(source());
        }

        void Fill(Brief b)
        {
            string title = b.Title, go = b.Go, noteText = b.Note;
            var content = b.Rows;
            goText = go;
            header.text = title;
            note.text = noteText;
            for (int r = 0; r < MaxRows; r++)
            {
                bool has = r < content.Count;
                rows[r].SetActive(has);
                if (!has) continue;
                var row = content[r];
                int n = row.Icons.Length;
                for (int i = 0; i < MaxIcons; i++)
                {
                    bool on = i < n && row.Icons[i] != null;
                    icons[r, i].gameObject.SetActive(on);
                    if (!on) continue;
                    icons[r, i].sprite = row.Icons[i];
                    icons[r, i].rectTransform.anchoredPosition = new Vector2(-440f + (i - (n - 1) / 2f) * 104f, 0f);
                }
                iconTexts[r].text = row.IconText ?? "";
                gauges[r].SetActive(row.Gauge);
                texts[r].text = row.Text;
            }
            goLabel.text = go;
        }

        public void Hide() => root.SetActive(false);

        internal void SetCountdown(int seconds) => goLabel.text = seconds > 0 ? $"{goText} {seconds}" : goText;

        internal void Go()
        {
            if (!root.activeSelf) return;
            root.SetActive(false);
            var go = onGo;
            onGo = null;
            go?.Invoke();
        }
    }

    /// <summary>Card pop-in, auto-start countdown, Space / Enter to confirm. Unscaled time.</summary>
    public sealed class CardAnim : MonoBehaviour
    {
        RectTransform card;
        BriefingCard owner;
        float opened, autoStart;
        bool respectPause;

        public void Init(RectTransform target, BriefingCard card, bool pauseAware)
        {
            this.card = target;
            owner = card;
            respectPause = pauseAware;
        }

        public void Open(float auto)
        {
            opened = Time.unscaledTime;
            autoStart = auto;
            card.localScale = Vector3.one * 0.6f;
        }

        void Update()
        {
            if (respectPause && Juice.Paused) { opened += Time.unscaledDeltaTime; return; }
            float since = Time.unscaledTime - opened;
            card.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, Ease.OutBack(since / 0.35f));
            if (autoStart > 0f)
            {
                float left = autoStart - since;
                owner.SetCountdown(Mathf.CeilToInt(left));
                if (left <= 0f) { owner.Go(); return; }
            }
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (since > 0.3f && kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                owner.Go();
        }
    }

    /// <summary>The little gauge on the card: the needle rises, sits in the green, drops.</summary>
    public sealed class GaugeWiggle : MonoBehaviour
    {
        RectTransform needle;
        public void Init(RectTransform n) => needle = n;

        void Update()
        {
            float t = Mathf.Repeat(Time.unscaledTime, 2.2f);
            float v = t < 1.2f ? t / 1.2f * 0.72f : t < 1.7f ? 0.72f : 0f;
            needle.anchoredPosition = new Vector2(0f, -46f + 92f * v);
        }
    }

    // =====================================================================================
    // Pause menu (Esc)
    // =====================================================================================

    public sealed class PauseScreen
    {
        readonly GameObject root;
        readonly RectTransform card;
        readonly Text header, resumeLabel, restartLabel, howLabel, soundLabel, shakeLabel, langLabel, menuLabel, note, info;
        readonly AudioService audio;
        readonly PauseAnim anim;

        public PauseScreen(Transform canvas, AudioService audio, System.Action onResume, System.Action onRestart,
                           System.Action onHowTo, System.Action onMenu)
        {
            this.audio = audio;
            var rt = Ui.Panel("Pause", canvas, new Color(0.03f, 0.01f, 0.02f, 0.7f));
            root = rt.gameObject;
            UiSnow.Create(rt, 50, 0.7f);

            var fill = Ui.Box("Card", rt, Vector2.zero, new Vector2(800f, 900f), Ui.Paper, Ui.Gold, 10f);
            card = (RectTransform)fill.transform.parent.parent;
            // Corner baubles.
            foreach (var (x, y, c) in new[] { (-370f, 420f, Ui.Red), (370f, 420f, new Color(0.2f, 0.5f, 0.3f)), (-370f, -420f, new Color(0.2f, 0.5f, 0.3f)), (370f, -420f, Ui.Red) })
            {
                Ui.Icon("BaubleRim", card, Shapes.Circle, new Vector2(x, y), 64f).color = Ui.Gold;
                Ui.Icon("Bauble", card, Shapes.Circle, new Vector2(x, y), 52f).color = c;
                Ui.Icon("Shine", card, Shapes.Circle, new Vector2(x - 10f, y + 10f), 14f).color = new Color(1f, 1f, 1f, 0.6f);
            }

            var ribbon = Ui.Box("Ribbon", card, new Vector2(0f, 430f), new Vector2(560f, 130f), Ui.Red, Ui.Gold, 6f);
            header = Ui.Title("Header", ribbon.transform, 80, Ui.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f),
                              new Vector2(0f, 4f), new Vector2(520f, 120f));
            info = Ui.Label("Info", card, 30, Ui.Ink, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f),
                            new Vector2(0f, 320f), new Vector2(700f, 50f));
            info.GetComponent<Outline>().enabled = false;

            Ui.Button("Resume", card, new Vector2(0f, 215f), new Vector2(600f, 110f), out resumeLabel, onResume);
            Ui.Button("Restart", card, new Vector2(0f, 90f), new Vector2(600f, 96f), out restartLabel, onRestart);
            Ui.Button("HowTo", card, new Vector2(0f, -25f), new Vector2(600f, 96f), out howLabel, onHowTo);
            Ui.Button("Sound", card, new Vector2(-200f, -145f), new Vector2(190f, 80f), out soundLabel, () =>
            {
                audio.ToggleMute();
                audio.Play(Sfx.Click);
                Refresh();
            }, primary: false);
            Ui.Button("Shake", card, new Vector2(0f, -145f), new Vector2(190f, 80f), out shakeLabel, () =>
            {
                Juice.ShakeStrength = Juice.ShakeStrength > 0f ? 0f : 1f;
                audio.Play(Sfx.Click);
                Refresh();
            }, primary: false);
            Ui.Button("Lang", card, new Vector2(200f, -145f), new Vector2(190f, 80f), out langLabel, Loc.Next, primary: false);
            Ui.Button("Menu", card, new Vector2(0f, -275f), new Vector2(600f, 96f), out menuLabel, onMenu, primary: false);
            note = Ui.Label("Note", card, 28, new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.7f), TextAnchor.MiddleCenter,
                            new Vector2(0.5f, 0.5f), new Vector2(0f, -380f), new Vector2(700f, 44f));
            note.GetComponent<Outline>().enabled = false;

            anim = root.AddComponent<PauseAnim>();
            anim.Init(card);
            Loc.Changed += Refresh;
            root.SetActive(false);
        }

        public bool Visible => root.activeSelf;

        System.Func<string> levelInfo;

        public void Show(System.Func<string> levelInfo)
        {
            this.levelInfo = levelInfo;
            Refresh();
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            anim.Open();
        }

        public void Hide() => root.SetActive(false);

        void Refresh()
        {
            header.text = Loc.T("pause_title");
            info.text = levelInfo?.Invoke() ?? "";
            resumeLabel.text = Loc.T("resume");
            restartLabel.text = Loc.T("restart");
            howLabel.text = Loc.T("how_to_play");
            soundLabel.text = Loc.T(audio.Muted ? "sound_off_short" : "sound_on_short");
            shakeLabel.text = Loc.T(Juice.ShakeStrength > 0f ? "shake_on_short" : "shake_off_short");
            langLabel.text = Loc.T("lang_short");
            menuLabel.text = Loc.T("quit_menu");
            note.text = Loc.T("pause_note");
        }
    }

    public sealed class PauseAnim : MonoBehaviour
    {
        RectTransform card;
        float opened;

        public void Init(RectTransform target) => card = target;

        public void Open()
        {
            opened = Time.unscaledTime;
            card.localScale = Vector3.one * 0.5f;
        }

        void Update()
        {
            float since = Time.unscaledTime - opened;
            float s = Mathf.LerpUnclamped(0.5f, 1f, Ease.OutBack(since / 0.32f));
            card.localScale = new Vector3(s, s, 1f);
            card.localRotation = Quaternion.Euler(0f, 0f, (1f - Ease.OutCubic(since / 0.4f)) * -4f + Mathf.Sin(Time.unscaledTime * 1.1f) * 0.4f);
        }
    }
}
