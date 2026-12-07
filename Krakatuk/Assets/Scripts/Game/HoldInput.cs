using UnityEngine;
using UnityEngine.InputSystem;

namespace Krakatuk
{
    /// <summary>
    /// Hold input for one or two nutcrackers.
    /// One: mouse, space, F/J, any touch, gamepad A.
    /// Two: left = F, left mouse, touch on the left half, gamepad LB/X;
    ///      right = J, right mouse, touch on the right half, gamepad RB/B.
    /// </summary>
    public sealed class HoldInput : System.IDisposable
    {
        readonly InputAction single, left, right;

        public HoldInput()
        {
            single = new InputAction("Hold", InputActionType.Button);
            single.AddBinding("<Mouse>/leftButton");
            single.AddBinding("<Keyboard>/space");
            single.AddBinding("<Keyboard>/f");
            single.AddBinding("<Keyboard>/j");
            single.AddBinding("<Touchscreen>/primaryTouch/press");
            single.AddBinding("<Gamepad>/buttonSouth");

            left = new InputAction("HoldLeft", InputActionType.Button);
            left.AddBinding("<Keyboard>/f");
            left.AddBinding("<Mouse>/leftButton");
            left.AddBinding("<Gamepad>/leftShoulder");
            left.AddBinding("<Gamepad>/buttonWest");

            right = new InputAction("HoldRight", InputActionType.Button);
            right.AddBinding("<Keyboard>/j");
            right.AddBinding("<Mouse>/rightButton");
            right.AddBinding("<Gamepad>/rightShoulder");
            right.AddBinding("<Gamepad>/buttonEast");

            single.Enable();
            left.Enable();
            right.Enable();
        }

        public bool IsHeld => single.IsPressed();

        /// <summary>Two-nutcracker mode: is lane 0 (left) or 1 (right) held?</summary>
        public bool IsHeldLane(int lane) =>
            (lane == 0 ? left : right).IsPressed() || TouchOnHalf(lane);

        static bool TouchOnHalf(int lane)
        {
            var ts = Touchscreen.current;
            if (ts == null) return false;
            float mid = Screen.width / 2f;
            foreach (var touch in ts.touches)
            {
                if (!touch.press.isPressed) continue;
                bool isLeft = touch.position.ReadValue().x < mid;
                if (isLeft == (lane == 0)) return true;
            }
            return false;
        }

        public void Dispose()
        {
            foreach (var a in new[] { single, left, right })
            {
                a.Disable();
                a.Dispose();
            }
        }
    }
}
