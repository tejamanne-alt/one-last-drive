using UnityEngine;
#if ENABLE_INPUT_SYSTEM && OLD_INPUTSYSTEM_PACKAGE
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace OneLastDrive.Game
{
    /// <summary>
    /// The one place the game touches a device API. With the Input System package installed (Unity 6's
    /// default "Input System Package (New)" or "Both" handling) it reads Keyboard / Gamepad /
    /// Touchscreen / Accelerometer; otherwise it falls back to the old Input Manager.
    /// Everything else speaks KeyCodes: keyboard keys, and JoystickButton0-7 for the gamepad's
    /// south, east, west, north, left shoulder, right shoulder, select and start buttons.
    /// Axis names: OLD_Steer (left stick X), OLD_Gas (right trigger), OLD_Brake (left trigger),
    /// OLD_Triggers (old Windows drivers' shared trigger axis, legacy only).
    /// Pointer: PointerPressed is a mouse click or a new touch this frame, in screen pixels with a
    /// bottom-left origin. The on-screen buttons use it instead of IMGUI's own events, which get no
    /// input at runtime when Unity runs the Input System package alone.
    /// </summary>
    public static class RawInput
    {
#if ENABLE_INPUT_SYSTEM && OLD_INPUTSYSTEM_PACKAGE
        public const string Backend = "Input System";

        private static ButtonControl Control(KeyCode k)
        {
            if (k >= KeyCode.JoystickButton0 && k <= KeyCode.JoystickButton7)
            {
                var gp = Gamepad.current;
                if (gp == null) return null;
                switch (k - KeyCode.JoystickButton0)
                {
                    case 0: return gp.buttonSouth;
                    case 1: return gp.buttonEast;
                    case 2: return gp.buttonWest;
                    case 3: return gp.buttonNorth;
                    case 4: return gp.leftShoulder;
                    case 5: return gp.rightShoulder;
                    case 6: return gp.selectButton;
                    default: return gp.startButton;
                }
            }
            var kb = Keyboard.current;
            if (kb == null) return null;
            Key key = Map(k);
            return key == Key.None ? null : kb[key];
        }

        private static Key Map(KeyCode k)
        {
            switch (k)
            {
                case KeyCode.W: return Key.W;
                case KeyCode.A: return Key.A;
                case KeyCode.S: return Key.S;
                case KeyCode.D: return Key.D;
                case KeyCode.Q: return Key.Q;
                case KeyCode.E: return Key.E;
                case KeyCode.F: return Key.F;
                case KeyCode.R: return Key.R;
                case KeyCode.C: return Key.C;
                case KeyCode.T: return Key.T;
                case KeyCode.P: return Key.P;
                case KeyCode.UpArrow: return Key.UpArrow;
                case KeyCode.DownArrow: return Key.DownArrow;
                case KeyCode.LeftArrow: return Key.LeftArrow;
                case KeyCode.RightArrow: return Key.RightArrow;
                case KeyCode.Space: return Key.Space;
                case KeyCode.LeftShift: return Key.LeftShift;
                case KeyCode.RightShift: return Key.RightShift;
                case KeyCode.Return: return Key.Enter;
                case KeyCode.KeypadEnter: return Key.NumpadEnter;
                case KeyCode.Escape: return Key.Escape;
                case KeyCode.Backspace: return Key.Backspace;
                case KeyCode.Alpha1: return Key.Digit1;
                case KeyCode.Alpha2: return Key.Digit2;
                case KeyCode.Alpha3: return Key.Digit3;
                case KeyCode.Keypad1: return Key.Numpad1;
                case KeyCode.Keypad2: return Key.Numpad2;
                case KeyCode.Keypad3: return Key.Numpad3;
                default: return Key.None;
            }
        }

        public static bool Held(KeyCode k) { var c = Control(k); return c != null && c.isPressed; }
        public static bool Down(KeyCode k) { var c = Control(k); return c != null && c.wasPressedThisFrame; }

        public static float Axis(string name)
        {
            var gp = Gamepad.current;
            if (gp == null) return 0f;
            switch (name)
            {
                case "OLD_Steer": return gp.leftStick.ReadValue().x;
                case "OLD_Gas": return gp.rightTrigger.ReadValue();
                case "OLD_Brake": return gp.leftTrigger.ReadValue();
                default: return 0f;
            }
        }

        public static bool GamepadConnected => Gamepad.current != null;

        public static int TouchCount
        {
            get { var ts = Touchscreen.current; return ts == null ? 0 : ts.touches.Count; }
        }

        /// <summary>
        /// Touch slot i: false when the slot isn't pressed. Position is in screen pixels, bottom-left origin. A touch
        /// that went down this frame counts as pressed even if it has already lifted: a brisk tap's press and release
        /// can land in one input update, and PHOTO, tapped not held, never registered on the phone (owner, 30 Nov 2026:
        /// "Yes it's not working"; found by injecting taps in the Linux player).
        /// </summary>
        public static bool Touch(int i, out Vector2 position, out bool began)
        {
            var t = Touchscreen.current.touches[i];
            position = t.position.ReadValue();
            began = t.press.wasPressedThisFrame;
            return t.press.isPressed || began;
        }

        /// <summary>DIAG (diag-grass-capture only): no longer used; art counts quick taps itself (b0e46fc).</summary>
        public static bool DiagCountQuickTaps;

        public static Vector3 Acceleration
        {
            get
            {
                var a = Accelerometer.current;
                if (a == null) return Vector3.zero;
                if (!a.enabled) InputSystem.EnableDevice(a);
                return a.acceleration.ReadValue();
            }
        }

        public static bool PointerPressed(out Vector2 position)
        {
            var ts = Touchscreen.current;
            if (ts != null)
            {
                var touches = ts.touches;
                for (int i = 0; i < touches.Count; i++)
                    if (touches[i].press.wasPressedThisFrame) { position = touches[i].position.ReadValue(); return true; }
            }
            var m = Mouse.current;
            if (m != null && m.leftButton.wasPressedThisFrame) { position = m.position.ReadValue(); return true; }
            position = default;
            return false;
        }

        public static bool MousePosition(out Vector2 position)
        {
            var m = Mouse.current;
            position = m != null ? m.position.ReadValue() : default;
            return m != null;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        public const string Backend = "Input Manager";

        private static readonly System.Collections.Generic.HashSet<string> _missingAxes = new System.Collections.Generic.HashSet<string>();

        public static bool Held(KeyCode k) => Input.GetKey(k);
        public static bool Down(KeyCode k) => Input.GetKeyDown(k);

        public static float Axis(string name)
        {
            if (_missingAxes.Contains(name)) return 0f;
            try { return Input.GetAxisRaw(name); }
            catch (System.ArgumentException) { _missingAxes.Add(name); return 0f; }
        }

        public static bool GamepadConnected => System.Array.Exists(Input.GetJoystickNames(), n => !string.IsNullOrEmpty(n));

        public static int TouchCount => Input.touchCount;

        public static bool Touch(int i, out Vector2 position, out bool began)
        {
            var t = Input.GetTouch(i);
            position = t.position;
            began = t.phase == TouchPhase.Began;
            return t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled;
        }

        public static Vector3 Acceleration => Input.acceleration;

        public static bool PointerPressed(out Vector2 position)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began) { position = t.position; return true; }
            }
            if (Input.GetMouseButtonDown(0)) { position = Input.mousePosition; return true; }
            position = default;
            return false;
        }

        public static bool MousePosition(out Vector2 position)
        {
            position = Input.mousePosition;
            return Input.mousePresent;
        }
#else
        // No input backend: the project has the new Input System enabled without its package.
        // Install com.unity.inputsystem (it's in Packages/manifest.json) or switch Active Input Handling.
        public const string Backend = "none";
        public static bool Held(KeyCode k) => false;
        public static bool Down(KeyCode k) => false;
        public static float Axis(string name) => 0f;
        public static bool GamepadConnected => false;
        public static int TouchCount => 0;
        public static bool Touch(int i, out Vector2 position, out bool began) { position = default; began = false; return false; }
        public static Vector3 Acceleration => Vector3.zero;
        public static bool PointerPressed(out Vector2 position) { position = default; return false; }
        public static bool MousePosition(out Vector2 position) { position = default; return false; }
#endif
    }
}
