using Krakatuk.Core;
using UnityEngine;

namespace Krakatuk
{
    /// <summary>Entry point: Title → Playing → Result → Playing… Builds the whole scene from code.</summary>
    public sealed class GameController : MonoBehaviour
    {
        enum State { Title, Playing, Result }

        const float BannerSeconds = 2.5f;

        State state;
        GameSession session;
        HoldInput input;
        StageView stage;
        TitleScreen title;
        Hud hud;
        ResultScreen result;
        AudioService audio;
        ScreenFit screenFit;

        bool armed;          // ignore a hold that started on a UI click until it is released
        int shownWave = -1;
        bool tutorialHolding;

        void Awake()
        {
            input = new HoldInput();
            audio = new AudioService(transform);
            stage = new StageView(transform);
            var canvas = Ui.Canvas(transform).transform;
            hud = new Hud(canvas);
            title = new TitleScreen(canvas, audio, OnPlayClicked);
            result = new ResultScreen(canvas, OnPlayClicked);
            screenFit = new ScreenFit(Camera.main, canvas);   // last: its overlay sits on top
            EnterTitle();
        }

        void OnDestroy() => input?.Dispose();

        void EnterTitle()
        {
            state = State.Title;
            stage.SetVisible(false);
            hud.Show(false);
            title.Show(true);
            audio.PlayMusic(Music.Menu);
        }

        void OnPlayClicked()
        {
            audio.Play(Sfx.Click);
            StartRun();
        }

        void StartRun()
        {
            session = new GameSession(Balance.Waves());
            state = State.Playing;
            armed = false;
            shownWave = -1;
            tutorialHolding = false;
            title.Show(false);
            result.Hide();
            stage.SetVisible(true);
            hud.Show(true);
            hud.Hint(Loc.T("hint_hold"));
            audio.PlayMusic(Music.Game);
        }

        void Update()
        {
            screenFit.Update();
            if (state != State.Playing) return;

            bool held = input.IsHeld;
            if (!armed)
            {
                if (held) held = false;
                else armed = true;
            }

            var ev = session.Tick(Time.deltaTime, held);
            // An auto-crush (gauge full) fires while still held: demand a release
            // so the same press does not carry over into the next nut.
            if (held && ev != SessionEvent.None) armed = false;
            OnEvent(ev);
            if (state != State.Playing) return;

            AnnounceWave();
            TutorialHints(held, ev);
            stage.Render(session);
            hud.Render(session);
        }

        void OnEvent(SessionEvent ev)
        {
            switch (ev)
            {
                case SessionEvent.Cracked:    hud.Feedback(Loc.T("fb_cracked"), Ui.Gold); audio.Play(Sfx.Crack); break;
                case SessionEvent.PartialHit: hud.Feedback(Loc.T("fb_partial"), Ui.Gold); audio.Play(Sfx.Partial); break;
                case SessionEvent.Under:      hud.Feedback(Loc.T("fb_under"), Ui.Cream); audio.Play(Sfx.Under); break;
                case SessionEvent.Crushed:    hud.Feedback(Loc.T("fb_crushed"), Ui.Red); audio.Play(Sfx.Crush); break;
                case SessionEvent.TimedOut:   hud.Feedback(Loc.T("fb_timeout"), Ui.Cream); audio.Play(Sfx.Timeout); break;
                case SessionEvent.Won:
                case SessionEvent.Lost:
                    EndRun();
                    break;
            }
        }

        void AnnounceWave()
        {
            if (session.WaveIndex == shownWave) return;
            shownWave = session.WaveIndex;
            hud.Banner(Loc.T(session.CurrentWave.TitleKey), BannerSeconds);
            if (shownWave > 0)
            {
                hud.Hint("");
                audio.Play(Sfx.Wave, 0f);
            }
            if (session.CurrentNut.IsBoss) audio.PlayMusic(Music.Boss);
        }

        // Wave 1 teaches the whole mechanic with context hints; later waves stay silent.
        void TutorialHints(bool held, SessionEvent ev)
        {
            if (session.WaveIndex != 0) return;
            switch (ev)
            {
                case SessionEvent.Under:   hud.Hint(Loc.T("hint_under")); return;
                case SessionEvent.Crushed: hud.Hint(Loc.T("hint_over")); return;
                case SessionEvent.Cracked: hud.Hint(Loc.T("hint_good")); return;
            }
            if (held && !tutorialHolding) hud.Hint(Loc.T("hint_release"));
            tutorialHolding = held;
        }

        void EndRun()
        {
            state = State.Result;
            bool record = HighScore.Submit(session.Score);
            audio.Play(session.Won ? Sfx.Win : Sfx.Lose, 0f);
            audio.PlayMusic(session.Won ? Music.Win : Music.Menu);
            stage.SetVisible(false);
            hud.Show(false);
            result.Show(session, record);
        }
    }
}
