using UnityEngine;
using UnityEngine.InputSystem;

namespace TinkerTrek
{
    /// <summary>One frame of what the player asked for.</summary>
    public struct InputFrame
    {
        public Vector2 move;      // raw stick, before the deadzone
        public Vector2 look;      // camera stick, -1..1
        public Vector2 lookDelta; // mouse movement in pixels this frame
        public bool jumpDown;
        public bool jumpHeld;
        public bool spinDown;
        public bool anyDown;
        public bool pauseDown;
        public Vector2 menu;      // d-pad, stick or arrow keys, for menus
    }

    /// <summary>Reads the gamepad, with keyboard and mouse as a fallback. Tests set <see cref="Override"/>.</summary>
    public static class PlayerInput
    {
        public static System.Func<InputFrame> Override;

        public static InputFrame Read()
        {
            if (Override != null) return Override();

            var f = new InputFrame();
            var pad = Gamepad.current;
            if (pad != null)
            {
                f.move = pad.leftStick.ReadValue();
                f.look = pad.rightStick.ReadValue();
                f.jumpDown = pad.buttonSouth.wasPressedThisFrame;
                f.jumpHeld = pad.buttonSouth.isPressed;
                f.spinDown = pad.buttonWest.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame;
                f.pauseDown = pad.startButton.wasPressedThisFrame;
                f.anyDown = f.jumpDown || f.spinDown || f.pauseDown;
                f.menu = pad.dpad.ReadValue();
            }

            var kb = Keyboard.current;
            if (kb != null)
            {
                Vector2 k = Vector2.zero;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) k.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) k.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) k.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) k.x -= 1f;
                if (k != Vector2.zero) f.move = k.normalized;
                f.pauseDown |= kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame;
                f.jumpDown |= kb.spaceKey.wasPressedThisFrame;
                f.jumpHeld |= kb.spaceKey.isPressed;
                f.spinDown |= kb.eKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame;
                f.anyDown |= kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame;
            }

            if (f.menu == Vector2.zero) f.menu = f.move;

            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed || Cursor.lockState == CursorLockMode.Locked)
                    f.lookDelta = mouse.delta.ReadValue();
                f.spinDown |= mouse.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked;
            }
            return f;
        }

        public static void Rumble(float low, float high, float seconds)
        {
            if (Override != null) return;
            var pad = Gamepad.current;
            if (pad == null) return;
            pad.SetMotorSpeeds(low, high);
            rumbleUntil = Time.unscaledTime + seconds;
        }

        static float rumbleUntil;

        /// <summary>Called once a frame by the game so a rumble always ends.</summary>
        public static void Tick()
        {
            if (rumbleUntil > 0f && Time.unscaledTime >= rumbleUntil)
            {
                rumbleUntil = 0f;
                Gamepad.current?.SetMotorSpeeds(0f, 0f);
            }
        }
    }
}
