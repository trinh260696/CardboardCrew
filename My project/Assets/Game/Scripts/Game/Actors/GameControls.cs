using UnityEngine.InputSystem;

namespace CardboardCrew.Game
{
    /// <summary>
    /// Gameplay input, defined in code. Keyboard + gamepad bindings; the on-screen joystick and buttons
    /// (OnScreenStick / OnScreenButton) drive the gamepad controls, so mobile needs no extra bindings.
    /// </summary>
    public sealed class GameControls
    {
        public const string StickPath = "<Gamepad>/leftStick";
        public const string BoxButtonPath = "<Gamepad>/buttonSouth";
        public const string HideButtonPath = "<Gamepad>/buttonEast";
        public const string UseSlotButtonPath = "<Gamepad>/buttonNorth";

        public readonly InputAction Move = new InputAction("Move", InputActionType.Value);
        public readonly InputAction ToggleBox = new InputAction("ToggleBox", InputActionType.Button);
        public readonly InputAction Hide = new InputAction("Hide", InputActionType.Button);
        public readonly InputAction UseSlot = new InputAction("UseSlot", InputActionType.Button);

        public GameControls()
        {
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            Move.AddBinding(StickPath);

            ToggleBox.AddBinding("<Keyboard>/space");
            ToggleBox.AddBinding(BoxButtonPath);

            Hide.AddBinding("<Keyboard>/e");
            Hide.AddBinding(HideButtonPath);

            UseSlot.AddBinding("<Keyboard>/q");
            UseSlot.AddBinding(UseSlotButtonPath);
        }

        public void Enable() { Move.Enable(); ToggleBox.Enable(); Hide.Enable(); UseSlot.Enable(); }
        public void Disable() { Move.Disable(); ToggleBox.Disable(); Hide.Disable(); UseSlot.Disable(); }
        public void Dispose() { Move.Dispose(); ToggleBox.Dispose(); Hide.Dispose(); UseSlot.Dispose(); }
    }
}
