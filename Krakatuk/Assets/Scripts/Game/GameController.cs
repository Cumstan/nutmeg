using System.Collections.Generic;
using Krakatuk.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Krakatuk
{
    /// <summary>
    /// Entry point. Title ⇄ Room, Title → Playing ⇄ Mini → Result. Builds the whole scene from code.
    /// Teeth are shared between the nutcrackers and the mini-games; coins go to the room shop.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        enum State { Title, Room, Briefing, Playing, Mini, Run, Result }
        enum MiniPhase { Drop, Brief, Play, Lift }

        const float BannerSeconds = 2.5f;
        const float ResultDelay = 0.8f;      // let the final impact play before the result screen

        State state;
        IReadOnlyList<LevelSpec> levels;
        LevelSpec level;
        GameSession session;
        readonly System.Random rng = new();
        readonly HashSet<string> introduced = new();

        IMiniGame mini;
        MiniPhase miniPhase;
        int minisLeft, nextMiniKind, runCoins;

        HoldInput input;
        AudioService audio;
        RoomView room;
        StageView stage;
        BoardView board;
        RainView rainView;
        NutRunView runView;
        NutRun run;
        bool runPlaying, bossMusic;
        MiceView miceView;
        ShellView shellView;
        TitleScreen title;
        BriefingCard brief, help;
        PauseScreen pause;
        bool paused;
        RoomScreen roomScreen;
        Hud hud;
        ResultScreen result;
        IntroPlayer intro;
        ScreenFit screenFit;
        Juice juice;
        Camera cam;

        readonly bool[] armed = new bool[2];   // ignore a hold that started elsewhere until it is released
        readonly string[] currentNutId = new string[2];
        int shownWave = -1;
        bool tutorialHolding;

        void Awake()
        {
            cam = Camera.main;
            levels = Balance.Levels();
            Progress.Migrate();
            input = new HoldInput();
            audio = new AudioService(transform);
            room = new RoomView(transform);
            stage = new StageView(transform, Ui.MainFont);
            rainView = new RainView(transform, Ui.MainFont);
            runView = new NutRunView(transform);
            board = new BoardView(transform);
            miceView = new MiceView(board.Root, Ui.MainFont);
            shellView = new ShellView(board.Root);
            var canvas = Ui.Canvas(transform).transform;
            hud = new Hud(canvas, Pause);
            juice = gameObject.AddComponent<Juice>();
            juice.Init(cam, canvas);   // flash sits above HUD, below menus
            title = new TitleScreen(canvas, levels, audio, OnLevelChosen, OnRoom, OnEndless);
            roomScreen = new RoomScreen(canvas, OnBuy, OnMenu);
            result = new ResultScreen(canvas, audio, OnMenu);
            intro = IntroPlayer.Create(canvas);
            brief = new BriefingCard(canvas, respectPause: true);
            pause = new PauseScreen(canvas, audio, Resume, RestartFromPause, HowToFromPause, MenuFromPause);
            help = new BriefingCard(canvas, respectPause: false);
            screenFit = new ScreenFit(cam, canvas);   // last: its overlay sits on top
            Loc.Changed += stage.RefreshLabels;
            EnterTitle();
        }

        void OnDestroy() => input?.Dispose();

        // ---------------- flow ----------------

        void EnterTitle()
        {
            Unpause();
            brief.Hide();
            room.Dimmed = false;
            room.RoomLayout = false;
            state = State.Title;
            StopAllCoroutines();
            juice.ResetAll();
            ClearMini();
            screenFit.RequireHalfWidth(0f);
            juice.SetCameraX(0f);
            juice.SetCameraY(0f);
            stage.SetVisible(false);
            hud.Show(false);
            result.Hide();
            roomScreen.Show(false);
            title.Show(true);
            audio.PlayMusic(Music.Menu);
        }

        void OnLevelChosen(int number)
        {
            audio.Play(Sfx.Click);
            if (!IntroPlayer.Has(number)) { StartLevel(number); return; }
            audio.StopMusic();
            title.Show(false);
            intro.Play(number, () => StartLevel(number));
        }

        void OnEndless()
        {
            audio.Play(Sfx.Click);
            StartLevel(Balance.EndlessNumber);
        }

        /// <summary>HUD / pause title: «3. Орех в бегах», or «Бесконечный · волна 7».</summary>
        string LevelTitle() => level.Endless
            ? Loc.T("endless_hud", (session?.WaveIndex ?? 0) + 1)
            : Loc.T("level_button", level.Number, Loc.T(level.NameKey));

        void OnMenu()
        {
            audio.Play(Sfx.Click);
            EnterTitle();
        }

        void OnRoom()
        {
            audio.Play(Sfx.Click);
            room.Dimmed = false;
            room.RoomLayout = true;
            state = State.Room;
            title.Show(false);
            roomScreen.Show(true);
            // The shop column covers the left 40%: zoom out and shift so the whole room
            // (x ≈ −8.6…8.6) sits in the right 60% of the screen.
            screenFit.RequireHalfWidth(RoomHalfWidth / 0.6f);
            screenFit.Update();
            juice.SetCameraX(-0.4f * screenFit.HalfWidth);
            // Zoomed out, but the floor stays on the screen bottom: no empty strip under it.
            juice.SetCameraY(cam.orthographicSize + RoomView.FloorBottom);
        }

        const float RoomHalfWidth = 7.9f;

        void OnBuy(string id)
        {
            if (!Wallet.TryBuy(id)) return;
            room.Refresh();
            audio.Play(Sfx.Win, 0f);
            juice.AddTrauma(0.25f);
        }

        void StartLevel(int number)
        {
            StopAllCoroutines();
            juice.ResetAll();
            ClearMini();
            room.Dimmed = true;
            room.RoomLayout = false;
            level = number == Balance.EndlessNumber ? Balance.Endless() : levels[number - 1];
            session = new GameSession(level.Waves, level.Lanes);
            minisLeft = level.MiniGames;
            nextMiniKind = rng.Next(MiniGames.Kinds);
            runCoins = 0;
            introduced.Clear();
            Unpause();
            state = State.Briefing;
            armed[0] = armed[1] = false;
            currentNutId[0] = currentNutId[1] = null;
            shownWave = -1;
            tutorialHolding = false;

            juice.SetCameraX(0f);
            juice.SetCameraY(0f);
            screenFit.RequireHalfWidth(level.Lanes == 2 ? StageView.TwoLaneHalfWidth : 0f);
            title.Show(false);
            result.Hide();
            stage.Configure(level.Lanes);
            stage.ApplySkin();
            stage.SetTutorial(level.Number == 1);
            stage.SetVisible(true);
            stage.NewNut();
            hud.Show(true);
            hud.Hint("");
            hud.Level(LevelTitle);
            stage.Render(session);
            hud.Render(session, runCoins);
            if (level.Platformer) { StartRunLevel(); return; }
            audio.PlayMusic(Music.Game);
            brief.Show(() => new Brief(Loc.T(level.NameKey), LevelRows(level), Loc.T("lets_go"), Loc.T("brief_note")), BeginLevel);
        }

        // ---------------- level 3: «Орех в бегах» ----------------

        void StartRunLevel()
        {
            stage.SetVisible(false);
            stage.SetTutorial(false);
            run = new NutRun(level.Number, rng);
            runPlaying = false;
            bossMusic = false;
            runView.Show(run);
            runView.Render(run, screenFit.HalfWidth);
            audio.PlayMusic(Music.Game);
            brief.Show(() => new Brief(Loc.T(level.NameKey), RunRows(), Loc.T("lets_go"), Loc.T("brief_note")), BeginRun);
        }

        void BeginRun()
        {
            audio.Play(Sfx.Click);
            state = State.Run;
            runPlaying = true;
            hud.Hint(() => Loc.T(Touch ? "run_hint_touch" : "run_hint"));
        }

        void UpdateRun()
        {
            if (run == null) return;
            if (runPlaying)
            {
                var kb = Keyboard.current;
                var pointer = Pointer.current;
                bool overUi = UnityEngine.EventSystems.EventSystem.current?.IsPointerOverGameObject() ?? false;
                bool tap = pointer != null && pointer.press.wasPressedThisFrame && !overUi;
                bool hold = pointer != null && pointer.press.isPressed && !overUi;
                float move = Touch ? 1f : 0f;   // touch: auto-run, tap to jump
                bool jump = tap, held = hold;
                if (kb != null)
                {
                    if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) move += 1f;
                    if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) move -= 1f;
                    jump |= kb.spaceKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
                    held |= kb.spaceKey.isPressed || kb.upArrowKey.isPressed || kb.wKey.isPressed;
                }
                session.AddTime(Time.deltaTime);
                OnRunEvent(run.Tick(Time.deltaTime, Mathf.Clamp(move, -1f, 1f), jump, held));
            }
            if (run != null) runView.Render(run, screenFit.HalfWidth);
            hud.Render(session, runCoins);
        }

        void OnRunEvent(RunEvent ev)
        {
            var pos = runView.HeroWorld(run);
            switch (ev)
            {
                case RunEvent.Stomp:
                    session.AddScore(NutRun.StompPoints);
                    audio.Play(Sfx.Crack);
                    hud.Feedback(Loc.T("fb_stomp"), Ui.Gold);
                    juice.Feedback(FeelTier.Small, pos, new Color(0.75f, 0.12f, 0.14f));
                    break;
                case RunEvent.Kernel:
                    session.AddScore(NutRun.KernelPoints);
                    runCoins++;
                    audio.Play(Sfx.Click, 0f);
                    break;
                case RunEvent.Hurt:
                case RunEvent.Fell:
                    if (ev == RunEvent.Hurt && run.InArena) juice.AddTrauma(0.6f);
                    audio.Play(Sfx.Crush);
                    hud.Feedback(Loc.T(ev == RunEvent.Fell ? "fb_fall" : run.InArena && run.Boss != BossPhase.Defeated ? "fb_ice_hit" : "fb_hurt"), Ui.Red);
                    juice.Feedback(FeelTier.Large, pos, new Color(0.55f, 0.35f, 0.2f), bad: true);
                    if (session.Damage() == SessionEvent.Lost) { runPlaying = false; EndRun(); }
                    break;
                case RunEvent.BossWarn:
                    if (!bossMusic)
                    {
                        bossMusic = true;
                        audio.PlayMusic(Music.Boss);
                        hud.Hint(() => Loc.T("run_boss_hint"));
                        hud.Feedback(Loc.T("run_boss"), Ui.Red);
                    }
                    audio.Play(Sfx.Timeout, 0f);
                    break;
                case RunEvent.BossSlam:
                    audio.Play(Sfx.Under);
                    juice.AddTrauma(0.45f);
                    break;
                case RunEvent.BossHit:
                    session.AddScore(NutRun.StompPoints * 2);
                    audio.Play(Sfx.Crack);
                    juice.AddTrauma(0.35f);
                    hud.Feedback(Loc.T(run.BossWave >= NutRun.BossWaves - 1 ? "fb_boss_last" : "fb_boss_tooth"), Ui.Gold);
                    juice.Feedback(FeelTier.Large, pos, new Color(0.75f, 0.9f, 1f));
                    break;
                case RunEvent.BossDown:
                    session.AddScore(NutRun.BossPoints);
                    audio.Play(Sfx.Win, 0f);
                    audio.PlayMusic(Music.Game);
                    hud.Hint(() => Loc.T("run_boss_done"));
                    hud.Feedback(Loc.T("fb_boss_down"), Ui.Gold);
                    break;
                case RunEvent.Finished:
                    runPlaying = false;
                    session.ForceWin();
                    hud.Hint("");
                    hud.Feedback(Loc.T("run_done"), Ui.Gold);
                    EndRun();
                    break;
            }
        }

        static List<BriefRow> RunRows() => new()
        {
            Touch ? new BriefRow(Loc.T("brief_run_auto"), Keys("touch_tap")) : new BriefRow(Loc.T("brief_run_move"), iconText: "A  D"),
            new BriefRow(Loc.T("brief_run_jump"), Touch ? Keys("touch_tap") : Keys("keyboard_space")),
            new BriefRow(Loc.T("brief_run_stomp"), iconText: "!"),
            TeethRow("brief_run_teeth"),
        };

        void BeginLevel()
        {
            audio.Play(Sfx.Click);
            state = State.Playing;
            armed[0] = armed[1] = false;
            hud.Hint(() => level.Number == 1 ? Loc.T("hint_hold") : level.Lanes == 2 ? Loc.T(Application.isMobilePlatform ? "hint_two_touch" : "hint_two") : "");
        }

        void EndRun()
        {
            state = State.Result;
            juice.SetTension(0f);
            StartCoroutine(ShowResultAfterImpact());
        }

        System.Collections.IEnumerator ShowResultAfterImpact()
        {
            if (session.Won) runCoins += level.WinCoins;
            if (level.Endless) runCoins += 2 * session.WaveIndex;   // two coins per survived wave
            Wallet.Add(runCoins);
            bool record = Progress.Submit(level.Number, session.Score, session.Won, levels.Count, ResultScreen.Stars(session));
            audio.Play(session.Won ? Sfx.Win : Sfx.Lose, 0f);
            yield return new WaitForSecondsRealtime(ResultDelay);
            audio.PlayMusic(session.Won ? Music.Win : Music.Menu);
            ClearMini();
            stage.SetVisible(false);
            hud.Show(false);

            int number = level.Number;
            System.Action next = session.Won && !level.Endless && number < levels.Count
                ? () => { audio.Play(Sfx.Click); EnterTitle(); title.ShowMap(); }   // back to the map: the next chapter is picked there
                : null;
            result.Show(session, level, record, runCoins, () => { audio.Play(Sfx.Click); StartLevel(number); }, next);
        }

        // ---------------- update ----------------

        void Update()
        {
            screenFit.Update();
            room.Tick();
            if (intro.Playing) return;   // the cutscene handles its own keys
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (help.Visible) help.Hide();
                else if (state == State.Title && title.OverlayOpen) title.CloseOverlays();
                else if (paused) Resume();
                else Pause();
            }
            if (paused) return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DebugKeys();
#endif
            switch (state)
            {
                case State.Playing: UpdatePlaying(); break;
                case State.Mini: UpdateMini(); break;
                case State.Run: UpdateRun(); break;
            }
        }

        bool HeldLane(int lane)
        {
            bool held = level.Lanes == 1 ? input.IsHeld : input.IsHeldLane(lane);
            if (armed[lane]) return held;
            if (!held) armed[lane] = true;
            return false;
        }

        void UpdatePlaying()
        {
            // A press that lands on a UI button (pause) is not a squeeze.
            var pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame &&
                UnityEngine.EventSystems.EventSystem.current != null &&
                UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                armed[0] = armed[1] = false;
            bool held0 = HeldLane(0);
            bool held1 = level.Lanes > 1 && HeldLane(1);

            var events = session.Tick(Time.deltaTime, held0, held1);
            bool nutFinished = false;
            SessionEvent first = SessionEvent.None;
            // Copy: OnEvent may end the run, and the list is reused by the session.
            var batch = new List<LaneEvent>(events);
            foreach (var e in batch)
            {
                // A result fired while still held (auto-crush, timeout): demand a release so the
                // same press does not carry over into the next nut.
                if (e.Lane == 0 ? held0 : held1) armed[e.Lane] = false;
                if (first == SessionEvent.None && e.Lane == 0) first = e.Event;
                nutFinished |= NutFinished(e.Event);
                OnEvent(e);
                if (state != State.Playing) return;
            }

            float tension = 0f;
            for (int i = 0; i < level.Lanes; i++)
            {
                var lane = session.Lanes[i];
                bool held = i == 0 ? held0 : held1;
                if (held && !lane.Done) tension = Mathf.Max(tension, (lane.Meter.Value - 0.8f) / 0.2f);
            }
            juice.SetTension(tension);
            AnnounceWaveAndNut();
            TutorialHints(held0, first);
            stage.Render(session);
            hud.Render(session, runCoins);

            if (nutFinished) MaybeStartMini();
        }

        static bool NutFinished(SessionEvent ev) => ev is SessionEvent.Cracked or SessionEvent.Avoided
            or SessionEvent.Crushed or SessionEvent.TimedOut or SessionEvent.BitCoal or SessionEvent.Shielded;

        void OnEvent(LaneEvent e)
        {
            var nut = e.Nut;
            int lane = e.Lane;
            var pos = stage.NutPos(lane);
            var debris = Art.Look(nut.Id).Debris;
            switch (e.Event)
            {
                case SessionEvent.Cracked:
                    hud.Feedback(Loc.T("fb_cracked"), Ui.Gold);
                    audio.Play(Sfx.Crack);
                    stage.Slam(lane);
                    stage.NutDone(lane, nut.Id, cracked: true);
                    juice.Feedback(nut.IsBoss ? FeelTier.Large : FeelTier.Medium, pos, debris);
                    break;
                case SessionEvent.PartialHit:
                    hud.Feedback(Loc.T("fb_partial"), Ui.Gold);
                    audio.Play(Sfx.Partial);
                    stage.Slam(lane);
                    juice.Feedback(FeelTier.Small, pos, debris);
                    break;
                case SessionEvent.Avoided:
                    hud.Feedback(Loc.T("fb_avoided"), Ui.Gold);
                    audio.Play(Sfx.Timeout);
                    stage.NutDone(lane, nut.Id, cracked: false);
                    break;
                case SessionEvent.Under:
                    hud.Feedback(Loc.T("fb_under"), Ui.Red);
                    stage.Wince(lane);
                    audio.Play(Sfx.Under);
                    juice.Feedback(FeelTier.Small, pos, debris, bad: true);
                    break;
                case SessionEvent.Crushed:
                    hud.Feedback(Loc.T("fb_crushed"), Ui.Red);
                    stage.Wince(lane);
                    audio.Play(Sfx.Crush);
                    stage.Slam(lane);
                    if (!nut.IsBoss) stage.NutDone(lane, nut.Id, cracked: false);
                    juice.Feedback(FeelTier.Large, pos, debris, bad: true);
                    break;
                case SessionEvent.TimedOut:
                    hud.Feedback(Loc.T("fb_timeout"), Ui.Red);
                    stage.Wince(lane);
                    audio.Play(Sfx.Timeout);
                    stage.NutDone(lane, nut.Id, cracked: false);
                    juice.AddTrauma(0.3f);
                    break;
                case SessionEvent.BitCoal:
                    hud.Feedback(Loc.T("fb_coal"), Ui.Red);
                    stage.Wince(lane);
                    audio.Play(Sfx.Crush);
                    stage.Slam(lane);
                    stage.NutDone(lane, nut.Id, cracked: false);
                    juice.Feedback(FeelTier.Large, pos, debris, bad: true);
                    break;
                case SessionEvent.Shielded:
                    hud.Feedback(Loc.T("fb_shielded"), Ui.Gold);
                    audio.Play(Sfx.Partial);
                    stage.NutDone(lane, nut.Id, cracked: false);
                    juice.Feedback(FeelTier.Small, pos, debris);
                    break;
                case SessionEvent.Won:
                    stage.Slam(lane);
                    stage.NutDone(lane, nut.Id, cracked: true);
                    juice.Feedback(FeelTier.Large, pos, debris);
                    EndRun();
                    break;
                case SessionEvent.Lost:
                    stage.Slam(lane);
                    stage.Wince(lane);
                    juice.Feedback(FeelTier.Large, pos, debris, bad: true);
                    EndRun();
                    break;
            }
        }

        void AnnounceWaveAndNut()
        {
            if (session.WaveIndex != shownWave)
            {
                shownWave = session.WaveIndex;
                bool boss = session.CurrentWave.IsBoss;
                if (level.Endless && shownWave % Balance.EndlessBossEvery == 0) minisLeft = level.MiniGames;   // one mini-game per round
                hud.Level(LevelTitle);
                if (shownWave > 0 || level.Number > 1)
                {
                    if (!boss) { int w = shownWave; hud.Banner(() => w == 0 ? Loc.T(level.NameKey) : Loc.T("wave_n", w + 1), BannerSeconds); }
                    if (shownWave > 0) { hud.Hint(""); stage.SetTutorial(false); }
                    audio.Play(Sfx.Wave, 0f);
                }
                else hud.Banner(() => Loc.T(level.NameKey), BannerSeconds);
                if (boss)
                {
                    audio.PlayMusic(Music.Boss);
                    if (level.Lanes == 2) { hud.Banner(() => Loc.T("intro_double_boss"), BannerSeconds + 1f); MarkIntroduced(); return; }
                }
            }

            // First appearance of a nut type in this run: explain it.
            for (int i = 0; i < level.Lanes; i++)
            {
                var nut = session.Lanes[i].Current;
                if (nut == null || nut.Id == currentNutId[i]) continue;
                currentNutId[i] = nut.Id;
                if (!introduced.Add(nut.Id)) continue;
                string key = "intro_" + nut.Id;
                string text = Loc.T(key);
                if (text != key) hud.Banner(() => Loc.T(key), BannerSeconds + 0.5f);
            }
        }

        // The double boss gets one combined banner instead of two that overwrite each other.
        void MarkIntroduced()
        {
            for (int i = 0; i < level.Lanes; i++)
            {
                var nut = session.Lanes[i].Current;
                if (nut == null) continue;
                currentNutId[i] = nut.Id;
                introduced.Add(nut.Id);
            }
        }

        // Level 1, wave 1 teaches the whole mechanic with context hints.
        void TutorialHints(bool held, SessionEvent ev)
        {
            if (level.Number != 1 || session.WaveIndex != 0) return;
            switch (ev)
            {
                case SessionEvent.Under: hud.Hint(() => Loc.T("hint_under")); return;
                case SessionEvent.Crushed: hud.Hint(() => Loc.T("hint_over")); return;
                case SessionEvent.TimedOut: hud.Hint(() => Loc.T("hint_timeout")); return;
                case SessionEvent.Cracked: hud.Hint(() => Loc.T("hint_good")); return;
            }
            if (held && !tutorialHolding) hud.Hint(() => Loc.T("hint_release"));
            tutorialHolding = held;
        }

        // ---------------- pause (Esc / HUD button) ----------------

        void Pause()
        {
            if (paused || state is State.Title or State.Room or State.Result) return;
            paused = true;
            Juice.Paused = true;
            Time.timeScale = 0f;
            audio.Play(Sfx.Click, 0f);
            pause.Show(() => LevelTitle() + " · " + Loc.T("score", session.Score));
        }

        void Resume()
        {
            if (!paused) return;
            audio.Play(Sfx.Click, 0f);
            Unpause();
            armed[0] = armed[1] = false;   // the click on «Continue» must not squeeze
        }

        void Unpause()
        {
            paused = false;
            Juice.Paused = false;
            Time.timeScale = 1f;
            pause.Hide();
            help.Hide();
        }

        void RestartFromPause()
        {
            Unpause();
            StartLevel(level.Number);
        }

        void MenuFromPause()
        {
            Unpause();
            audio.Play(Sfx.Click);
            EnterTitle();
        }

        void HowToFromPause()
        {
            audio.Play(Sfx.Click, 0f);
            if (level != null && level.Platformer && state is State.Run)
                help.Show(() => new Brief(Loc.T(level.NameKey), RunRows(), Loc.T("back"), ""), null);
            else if (state == State.Mini && mini != null)
                help.Show(() => new Brief(Loc.T(mini.TitleKey), MiniRows(mini), Loc.T("back"), ""), null);
            else
                help.Show(() => new Brief(Loc.T(level.NameKey), LevelRows(level), Loc.T("back"), ""), null);
        }

        // ---------------- how-to-play cards ----------------

        static bool Touch => Application.isMobilePlatform;
        static Sprite Key(string name) => Art.Get("Keys/" + name);
        static Sprite[] Keys(params string[] names) => System.Array.ConvertAll(names, Key);
        const string BoostIcons = "♥≈↔◆";

        /// <summary>The lives row: three tooth icons (the same art as the HUD), dots if the art is missing.</summary>
        static BriefRow TeethRow(string key)
        {
            var tooth = Art.Get("ui_tooth");
            return tooth != null ? new BriefRow(Loc.T(key), new[] { tooth, tooth, tooth }) : new BriefRow(Loc.T(key), iconText: "●●●");
        }

        static List<BriefRow> LevelRows(LevelSpec l)
        {
            var rows = new List<BriefRow>();
            if (l.Endless) rows.Add(new BriefRow(Loc.T("brief_endless"), iconText: "∞"));
            if (l.Lanes == 1)
            {
                rows.Add(new BriefRow(Loc.T(Touch ? "brief_hold_touch" : "brief_hold"),
                                      Touch ? Keys("touch_tap_hold") : Keys("keyboard_space", "mouse_left")));
                rows.Add(new BriefRow(Loc.T("brief_release"), gauge: true));
                rows.Add(l.Number == 1
                    ? new BriefRow(Loc.T("brief_minis"), iconText: BoostIcons)
                    : new BriefRow(Loc.T("brief_coal"), iconText: "!"));
                rows.Add(TeethRow("brief_teeth"));
            }
            else
            {
                rows.Add(new BriefRow(Loc.T(Touch ? "brief_left_touch" : "brief_left"),
                                      Touch ? Keys("touch_tap_hold") : Keys("keyboard_f", "mouse_left")));
                rows.Add(new BriefRow(Loc.T(Touch ? "brief_right_touch" : "brief_right"),
                                      Touch ? Keys("touch_tap_hold") : Keys("keyboard_j", "mouse_right")));
                rows.Add(new BriefRow(Loc.T("brief_two_gauges"), gauge: true));
                rows.Add(TeethRow("brief_teeth_shared"));
            }
            return rows;
        }

        static List<BriefRow> MiniRows(IMiniGame g)
        {
            var tap = Touch ? Keys("touch_tap") : Keys("mouse_left");
            return g switch
            {
                NutRain => new List<BriefRow>
                {
                    new(Loc.T("brief_rain_tap"), tap),
                    new(Loc.T("brief_gifts"), iconText: BoostIcons),
                    new(Loc.T("brief_rain_coal"), iconText: "!"),
                },
                MouseHoles => new List<BriefRow>
                {
                    new(Loc.T("brief_mice_tap"), tap),
                    new(Loc.T("brief_mice_gifts"), iconText: BoostIcons),
                    new(Loc.T("brief_mice_soldier"), iconText: "!"),
                },
                _ => new List<BriefRow>
                {
                    new(Loc.T("brief_shell_watch"), new[] { Art.NutSprite("krakatuk") }),
                    new(Loc.T("brief_shell_pick"), tap),
                    new(Loc.T("brief_shell_wrong"), iconText: "!"),
                },
            };
        }

        // Playtest helpers, compiled out of release builds.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Editor / development builds only: F8 shell game, F9 next mini-game, F10 unlock all, F11 +100 coins.</summary>
        void DebugKeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f9Key.wasPressedThisFrame && state == State.Playing) StartMini();
            if (kb.f7Key.wasPressedThisFrame && state == State.Run && run != null) run.Warp(run.ArenaX + 0.5f);   // to the boss
            if (kb.f8Key.wasPressedThisFrame && state == State.Playing) { nextMiniKind = 2; StartMini(); }   // shell game
            if (kb.f10Key.wasPressedThisFrame && state == State.Title)
            {
                PlayerPrefs.SetInt("unlocked", levels.Count);
                title.Show(true);
            }
            if (kb.f11Key.wasPressedThisFrame && state is State.Title or State.Room) Wallet.Add(100);
        }
#endif

        // ---------------- mini-games on the board ----------------

        void MaybeStartMini()
        {
            if (minisLeft <= 0 || session.IsOver || session.CurrentWave.IsBoss) return;
            if (level.Number == 1 && session.WaveIndex == 0) return;   // not during the tutorial
            int left = Mathf.Max(1, session.NutsLeftBeforeBoss);
            // Spread the remaining mini-games over the remaining nuts; guaranteed by the last ones.
            float chance = Mathf.Clamp01(1.4f * minisLeft / left);
            if (rng.NextDouble() > chance) return;

            minisLeft--;
            StartMini();
        }

        void StartMini()
        {
            int kind = nextMiniKind;
            nextMiniKind = (nextMiniKind + 1) % MiniGames.Kinds;   // alternate for variety

            board.DropIn(screenFit.HalfWidth);
            int miniLevel = level.Endless ? Mathf.Clamp(1 + session.WaveIndex / Balance.EndlessBossEvery, 1, 3) : level.Number;
            mini = MiniGames.Create(kind, miniLevel, rng, board.HalfWidth - 0.8f, board.HalfHeight);
            if (mini is MouseHoles mice) miceView.Show(mice);
            if (mini is ShellGame) shellView.Show();
            miniPhase = MiniPhase.Drop;
            state = State.Mini;
            hud.MiniActive = true;
            rainView.SetActive(true);
            juice.SetTension(0f);
            hud.Hint("");
            audio.Play(Sfx.Wave, 0f);
        }

        void UpdateMini()
        {
            if (board.Tick())
            {
                juice.AddTrauma(0.55f);
                audio.Play(Sfx.Under);
            }

            switch (miniPhase)
            {
                case MiniPhase.Drop:
                    if (!board.Ready) break;
                    miniPhase = MiniPhase.Brief;
                    brief.Show(() => new Brief(Loc.T(mini.TitleKey), MiniRows(mini), Loc.T("lets_go"), Loc.T("brief_note_mini")), BeginMini, autoStart: 5f);
                    break;

                case MiniPhase.Brief:
                    break;

                case MiniPhase.Play:
                    mini.Tick(Time.deltaTime);
                    var pointer = Pointer.current;
                    if (pointer != null && pointer.press.wasPressedThisFrame &&
                        !(UnityEngine.EventSystems.EventSystem.current?.IsPointerOverGameObject() ?? false))
                        OnTap(pointer.position.ReadValue());
                    if (state != State.Mini) return;
                    if (mini.IsDone) FinishMini();
                    break;

                case MiniPhase.Lift:
                    if (board.Hidden) ResumeAfterMini();
                    break;
            }

            if (mini is NutRain rain) rainView.Render(rain);
            else if (mini is MouseHoles mice) miceView.Render(mice);
            else if (mini is ShellGame shell) shellView.Render(shell);
            hud.Render(session, runCoins);
        }

        void BeginMini()
        {
            if (state != State.Mini) return;
            miniPhase = MiniPhase.Play;
            { string hk = mini.HintKey; hud.Hint(() => Loc.T(hk)); }
        }

        // Mouse holes and cups live on the board (local y), the nut rain in world space.
        float MiniOffsetY => mini is MouseHoles or ShellGame ? board.Center : 0f;

        void OnTap(Vector2 screen)
        {
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
            float offset = MiniOffsetY;
            if (!mini.TryHit(world.x, world.y - offset, out var hit)) return;

            var pos = new Vector2(hit.X, hit.Y + offset);
            var color = MiniDebris(hit.Look);
            switch (hit.Kind)
            {
                case MiniKind.Good:
                    session.AddScore(hit.Points);
                    runCoins++;
                    if (mini is ShellGame) hud.Feedback(Loc.T("fb_shell_right"), Ui.Gold);
                    audio.Play(Sfx.Crack);
                    juice.Feedback(FeelTier.Small, pos, color);
                    break;
                case MiniKind.Hazard:
                    audio.Play(Sfx.Crush);
                    hud.Feedback(Loc.T(hit.Look switch { "soldier" => "fb_soldier", "cup" => "fb_shell_wrong", _ => "fb_coal" }), Ui.Red);
                    juice.Feedback(FeelTier.Large, pos, color, bad: true);
                    if (session.Damage() == SessionEvent.Lost)
                    {
                        board.LiftOut();
                        EndRun();
                    }
                    break;
                case MiniKind.Boost:
                    session.ApplyBoost(hit.Boost);
                    audio.Play(Sfx.Partial, 0f);
                    var kind = (RainKind)((int)RainKind.Heal + (int)hit.Boost);
                    hud.Feedback(Loc.T("boost_" + hit.Boost.ToString().ToLowerInvariant()), RainView.BoostColor(kind));
                    juice.Feedback(FeelTier.Small, pos, RainView.BoostColor(kind));
                    break;
            }
        }

        static Color MiniDebris(string look) => look switch
        {
            "mouse" or "soldier" or "gift" => MiceView.DebrisColor(look),
            "cup" => Ui.Red,
            _ => Art.Look(look).Debris,
        };

        void FinishMini()
        {
            if (mini.Perfect)
            {
                session.AddScore(MiniGames.PerfectBonus);
                runCoins += MiniGames.PerfectCoins;
                hud.Feedback(Loc.T("mini_perfect"), Ui.Gold);
                audio.Play(Sfx.Win, 0f);
            }
            hud.Hint("");
            rainView.Clear();
            rainView.SetActive(true);   // keep the dim until the board is gone
            board.LiftOut();
            miniPhase = MiniPhase.Lift;
        }

        void ResumeAfterMini()
        {
            ClearMini();
            state = State.Playing;
            armed[0] = armed[1] = false;   // a tap that ended the mini-game must not start a squeeze
            stage.NewNut();
        }

        void ClearMini()
        {
            run = null;
            runPlaying = false;
            runView.Hide();
            mini = null;
            hud.MiniActive = false;
            rainView.Clear();
            miceView.Hide();
            shellView.Hide();
            if (state == State.Mini || state == State.Result) brief.Hide();
            board.HideNow();
        }
    }
}
