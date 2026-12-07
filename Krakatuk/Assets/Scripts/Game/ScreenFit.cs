using UnityEngine;
using UnityEngine.UI;

namespace Krakatuk
{
    /// <summary>
    /// Keeps the stage (≈11.2 × 10 world units) on screen at any aspect ratio, and asks
    /// phone players in portrait to rotate: the layout is designed for landscape.
    /// </summary>
    public sealed class ScreenFit
    {
        const float MinHalfHeight = 5f;
        const float DefaultHalfWidth = 5.6f;
        float minHalfWidth = DefaultHalfWidth;

        readonly Camera cam;
        readonly GameObject rotateOverlay;
        readonly Text rotateText;
        int lastW, lastH;

        public ScreenFit(Camera cam, Transform canvas)
        {
            this.cam = cam;
            var panel = Ui.Panel("Rotate", canvas, new Color(0.12f, 0.05f, 0.08f, 1f));
            rotateText = Ui.Label("Text", panel, 64, Ui.Gold, TextAnchor.MiddleCenter,
                                  new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 600));
            rotateOverlay = panel.gameObject;
            rotateOverlay.transform.SetAsLastSibling();
            rotateOverlay.SetActive(false);
            Loc.Changed += () => rotateText.text = Loc.T("rotate");
            rotateText.text = Loc.T("rotate");
        }

        /// <summary>Visible half width needed by the current layout (two nutcrackers need more).</summary>
        public void RequireHalfWidth(float halfWidth)
        {
            minHalfWidth = Mathf.Max(DefaultHalfWidth, halfWidth);
            lastW = lastH = 0;   // force a refit
        }

        public float HalfWidth => cam.orthographicSize * cam.aspect;

        public void Update()
        {
            if (Screen.width == lastW && Screen.height == lastH) return;
            lastW = Screen.width;
            lastH = Screen.height;

            float aspect = (float)lastW / Mathf.Max(1, lastH);
            cam.orthographicSize = Mathf.Max(MinHalfHeight, minHalfWidth / aspect);
            rotateOverlay.SetActive(Application.isMobilePlatform && aspect < 1f);
        }
    }
}
