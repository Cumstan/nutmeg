using Krakatuk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Krakatuk
{
    public sealed class TitleScreen
    {
        readonly GameObject root;
        readonly Text title, subtitle, best, playLabel, langLabel, soundLabel;
        readonly AudioService audio;

        public TitleScreen(Transform canvas, AudioService audio, System.Action onPlay)
        {
            this.audio = audio;
            var rt = Ui.Panel("Title", canvas, Ui.Shade);
            root = rt.gameObject;
            var center = new Vector2(0.5f, 0.5f);
            title = Ui.Label("Name", rt, 140, Ui.Gold, TextAnchor.MiddleCenter, center, new Vector2(0, 260), new Vector2(1600, 200));
            subtitle = Ui.Label("Sub", rt, 48, Ui.Cream, TextAnchor.MiddleCenter, center, new Vector2(0, 130), new Vector2(1600, 80));
            Ui.Button("Play", rt, new Vector2(0, -40), new Vector2(420, 120), out playLabel, onPlay);
            Ui.Button("Lang", rt, new Vector2(0, -200), new Vector2(420, 80), out langLabel, Loc.Next);
            langLabel.fontSize = 32;
            Ui.Button("Sound", rt, new Vector2(0, -300), new Vector2(420, 80), out soundLabel, () =>
            {
                audio.ToggleMute();
                audio.Play(Sfx.Click);
                Refresh();
            });
            soundLabel.fontSize = 32;
            best = Ui.Label("Best", rt, 40, Ui.Cream, TextAnchor.MiddleCenter, center, new Vector2(0, -410), new Vector2(1000, 60));
            Loc.Changed += Refresh;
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
            playLabel.text = Loc.T("play");
            langLabel.text = Loc.T("lang");
            soundLabel.text = Loc.T(audio.Muted ? "sound_off" : "sound_on");
            best.text = HighScore.Best > 0 ? Loc.T("best", HighScore.Best) : "";
        }
    }

    public sealed class Hud
    {
        readonly GameObject root;
        readonly Text teeth, score, combo, banner, hint, feedback;
        float bannerUntil, feedbackUntil;

        public Hud(Transform canvas)
        {
            var rt = Ui.Panel("Hud", canvas, Color.clear);
            root = rt.gameObject;
            var tl = new Vector2(0, 1);
            teeth = Ui.Label("Teeth", rt, 44, Ui.Cream, TextAnchor.UpperLeft, tl, new Vector2(40, -30), new Vector2(600, 60));
            score = Ui.Label("Score", rt, 44, Ui.Cream, TextAnchor.UpperLeft, tl, new Vector2(40, -90), new Vector2(600, 60));
            combo = Ui.Label("Combo", rt, 40, Ui.Gold, TextAnchor.UpperLeft, tl, new Vector2(40, -150), new Vector2(600, 60));
            banner = Ui.Label("Banner", rt, 56, Ui.Gold, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(1500, 160));
            hint = Ui.Label("Hint", rt, 42, Ui.Cream, TextAnchor.LowerCenter, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1600, 120));
            feedback = Ui.Label("Feedback", rt, 72, Ui.Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(-110, 330), new Vector2(900, 100));
        }

        public void Show(bool visible) => root.SetActive(visible);

        public void Banner(string text, float seconds)
        {
            banner.text = text;
            bannerUntil = Time.time + seconds;
        }

        public void Hint(string text) => hint.text = text;

        public void Feedback(string text, Color color)
        {
            feedback.text = text;
            feedback.color = color;
            feedbackUntil = Time.time + 0.9f;
        }

        public void Render(GameSession s)
        {
            teeth.text = Loc.T("teeth", $"{s.Teeth}/{GameSession.StartTeeth}");
            score.text = Loc.T("score", s.Score);
            combo.text = s.Multiplier > 1f ? Loc.T("combo", s.Multiplier) : "";
            banner.enabled = Time.time < bannerUntil;
            feedback.enabled = Time.time < feedbackUntil;
        }
    }

    public sealed class ResultScreen
    {
        readonly GameObject root;
        readonly Text title, text, stats, record, againLabel;

        public ResultScreen(Transform canvas, System.Action onAgain)
        {
            var rt = Ui.Panel("Result", canvas, Ui.Shade);
            root = rt.gameObject;
            var c = new Vector2(0.5f, 0.5f);
            title = Ui.Label("Title", rt, 96, Ui.Gold, TextAnchor.MiddleCenter, c, new Vector2(0, 300), new Vector2(1600, 140));
            text = Ui.Label("Text", rt, 44, Ui.Cream, TextAnchor.MiddleCenter, c, new Vector2(0, 180), new Vector2(1400, 120));
            stats = Ui.Label("Stats", rt, 48, Ui.Cream, TextAnchor.MiddleCenter, c, new Vector2(0, 20), new Vector2(1000, 200));
            record = Ui.Label("Record", rt, 52, Ui.Gold, TextAnchor.MiddleCenter, c, new Vector2(0, -110), new Vector2(1000, 70));
            Ui.Button("Again", rt, new Vector2(0, -260), new Vector2(420, 120), out againLabel, onAgain);
            root.SetActive(false);
        }

        public void Show(GameSession s, bool newRecord)
        {
            title.text = Loc.T(s.Won ? "win_title" : "lose_title");
            text.text = Loc.T(s.Won ? "win_text" : "lose_text");
            int sec = Mathf.FloorToInt(s.Elapsed);
            stats.text = Loc.T("result_score", s.Score, $"{sec / 60}:{sec % 60:00}", HighScore.Best);
            record.text = newRecord ? Loc.T("new_record") : "";
            againLabel.text = Loc.T("again");
            root.SetActive(true);
        }

        public void Hide() => root.SetActive(false);
    }
}
