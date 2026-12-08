using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Krakatuk
{
    /// <summary>
    /// Full-screen intro cutscene before a level: StreamingAssets/Video/intro_{n}.mp4 (WebGL plays video by URL).
    /// Skip with the button, Esc, Space or Enter. A missing or broken file just skips to the level.
    /// </summary>
    public sealed class IntroPlayer : MonoBehaviour
    {
        /// <summary>Levels that have an intro file. Add the number when its mp4 lands in StreamingAssets/Video.</summary>
        static readonly int[] WithIntro = { 1, 2, 3, 4 };

        VideoPlayer player;
        RenderTexture target;
        RawImage screen;
        GameObject root;
        Text skipLabel;
        Action done;
        float startedAt;

        public static bool Has(int level) => Array.IndexOf(WithIntro, level) >= 0;

        public static IntroPlayer Create(Transform canvas)
        {
            var panel = Ui.Panel("Intro", canvas, Color.black);
            var intro = panel.gameObject.AddComponent<IntroPlayer>();
            intro.Build(panel);
            return intro;
        }

        void Build(RectTransform panel)
        {
            root = panel.gameObject;
            var go = new GameObject("Screen", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(panel, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1920f, 1080f);
            go.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            go.GetComponent<AspectRatioFitter>().aspectRatio = 16f / 9f;
            screen = go.GetComponent<RawImage>();
            screen.raycastTarget = false;

            var skip = Ui.Button("Skip", panel, Vector2.zero, new Vector2(300f, 80f), out skipLabel, Finish, primary: false);
            var srt = (RectTransform)skip.transform;
            srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(1f, 0f);
            srt.anchoredPosition = new Vector2(-40f, 40f);
            skipLabel.fontSize = 34;

            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = false;
            player.source = VideoSource.Url;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.audioOutputMode = VideoAudioOutputMode.Direct;
            player.loopPointReached += _ => Finish();
            player.errorReceived += (_, message) => { Debug.LogWarning("[Intro] " + message); Finish(); };
            player.prepareCompleted += p => p.Play();
            root.SetActive(false);
        }

        /// <summary>Plays the level's intro, then calls <paramref name="then"/>. Calls it at once if the level has none.</summary>
        public void Play(int level, Action then)
        {
            if (!Has(level)) { then(); return; }
            done = then;
            if (target == null) target = new RenderTexture(1280, 720, 0);
            player.targetTexture = target;
            screen.texture = target;
            player.url = System.IO.Path.Combine(Application.streamingAssetsPath, "Video", $"intro_{level}.mp4");
            skipLabel.text = Loc.T("skip");
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            startedAt = Time.unscaledTime;
            player.Prepare();
        }

        void Update()
        {
            if (done == null) return;
            var kb = Keyboard.current;
            // A short grace period so the click that started the level does not skip the film.
            if (Time.unscaledTime - startedAt > 0.4f && kb != null &&
                (kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                Finish();
        }

        public bool Playing => done != null;

        void Finish()
        {
            if (done == null) return;
            var next = done;
            done = null;
            player.Stop();
            root.SetActive(false);
            next();
        }
    }
}
