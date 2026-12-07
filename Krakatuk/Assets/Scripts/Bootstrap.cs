using UnityEngine;
using UnityEngine.InputSystem;

// Smoke test for the WebGL pipeline: background flashes while mouse/space/touch is held.
// Replaced by the real game entry point in the core-loop step.
public class Bootstrap : MonoBehaviour
{
    static readonly Color Idle = new(0.12f, 0.05f, 0.08f);
    static readonly Color Held = new(0.15f, 0.45f, 0.2f);

    Camera cam;

    void Awake() => cam = Camera.main;

    void Update()
    {
        bool held = (Mouse.current?.leftButton.isPressed ?? false)
                    || (Keyboard.current?.spaceKey.isPressed ?? false)
                    || (Touchscreen.current?.primaryTouch.press.isPressed ?? false);
        cam.backgroundColor = held ? Held : Idle;
    }

    void OnGUI()
    {
        GUI.Label(new Rect(20, 20, 600, 40), "Krakatuk — smoke test: hold mouse / space / touch");
    }
}
