using UnityEngine.InputSystem;

namespace Krakatuk
{
    /// <summary>One "hold" action for mouse, keyboard and touch.</summary>
    public sealed class HoldInput : System.IDisposable
    {
        readonly InputAction action;

        public HoldInput()
        {
            action = new InputAction("Hold", InputActionType.Button);
            action.AddBinding("<Mouse>/leftButton");
            action.AddBinding("<Keyboard>/space");
            action.AddBinding("<Touchscreen>/primaryTouch/press");
            action.AddBinding("<Gamepad>/buttonSouth");
            action.Enable();
        }

        public bool IsHeld => action.IsPressed();

        public void Dispose()
        {
            action.Disable();
            action.Dispose();
        }
    }
}
