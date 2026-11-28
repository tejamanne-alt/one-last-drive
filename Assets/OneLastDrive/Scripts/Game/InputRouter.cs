using System.Collections.Generic;
using OneLastDrive.Core;
using UnityEngine;

namespace OneLastDrive.Game
{
    public enum TouchButton { Left, Right, Gas, Brake, Boost, Handbrake, Gear, CycleGear, QuickFix, Flare, Photo, Radio, Pause }

    /// <summary>
    /// Turns keyboard, gamepad and touch into the simulation's PlayerCommands. Momentary actions
    /// (drop gear, take a photo, pick a dialogue option) are latched until a simulation step
    /// consumes them, so nothing is lost when a frame runs zero or several steps.
    ///
    /// Keyboard: W/S or arrows drive, A/D steer, Space handbrake, Shift boost, E gear, Q next gear,
    /// F June's quick-fix, R June's flare, C photo, T radio (hold to let June pick), 1-3 answer,
    /// Enter skip line, Esc pause. Gamepad: left stick steer, RT gas, LT brake, A boost,
    /// B handbrake, X gear, Y next gear, LB quick-fix, RB flare, Back photo, Start pause.
    /// Phones: steer buttons or tilt, pedals on the right.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class InputRouter : MonoBehaviour
    {
        public bool TiltSteering;

        /// <summary>The car being driven, for speed-aware steering (DriveSession sets it every step).</summary>
        public OneLastDrive.Core.VehicleBody SteerFor;

        // Steering feel. The sim turns at the yaw rate its steering angle gives, which at speed is far more than a held
        // button should ask for, so the player's steer is scaled to ask for at most LateralGrip of sideways
        // acceleration (never less than MinYawRate) and buttons and keys build up instead of snapping to full lock.
        private const float LateralGrip = 18f;      // m/s^2: the most a held button asks for at speed
        private const float MinYawRate = 0.5f;      // rad/s: the least it asks for, however fast
        private const float SteerTap = 0.35f;       // a fresh press starts at this share of the limit...
        private const float SteerBuild = 1.9f;      // ...and builds to all of it at this rate per second
        private const float SteerRelease = 8f;      // and lets go this fast
        private float _digitalSteer;
        public bool TouchUi => Application.isMobilePlatform || _touchSeen;
        public readonly Dictionary<TouchButton, Rect> Buttons = new Dictionary<TouchButton, Rect>();
        public readonly HashSet<TouchButton> Held = new HashSet<TouchButton>();

        private PlayerCommands _latched = PlayerCommands.None;
        private readonly HashSet<TouchButton> _prevHeld = new HashSet<TouchButton>();
        private bool _touchSeen;
        private float _radioHeld;
        private bool _radioConsumed;
        private bool _pausePressed, _advancePressed, _backPressed, _tapPressed;
        private int _menuMove;

        public bool PausePressed { get { bool p = _pausePressed; _pausePressed = false; return p; } }
        /// <summary>Confirm / continue in menus and cutscenes.</summary>
        public bool AdvancePressed { get { bool p = _advancePressed; _advancePressed = false; return p; } }
        public bool BackPressed { get { bool p = _backPressed; _backPressed = false; return p; } }
        public int MenuMove { get { int m = _menuMove; _menuMove = 0; return m; } }
        /// <summary>A click or tap anywhere this frame (continue a cutscene or an end card).</summary>
        public bool TapPressed { get { bool p = _tapPressed; _tapPressed = false; return p; } }

        // Device reads go through RawInput: the Input System package when present, else the Input Manager.
        private static bool Key(KeyCode k) => RawInput.Held(k);
        private static bool Down(KeyCode k) => RawInput.Down(k);
        private static float Axis(string name) => RawInput.Axis(name);

        /// <summary>Forgets menu presses and touch layouts (called when the game changes screen).</summary>
        public void ClearMenuFlags()
        {
            _pausePressed = _advancePressed = _backPressed = _tapPressed = false;
            _menuMove = 0;
            ComicGui.Tap = null;
            Buttons.Clear();
            _latched = PlayerCommands.None;
        }

        private void Update()
        {
            // Menu presses only count for the frame they happen in.
            _pausePressed = _advancePressed = _backPressed = false;
            _menuMove = 0;
            ReadTouches();
            ReadPointer();

            // Momentary actions, latched until the next simulation step.
            if (Down(KeyCode.E) || Down(KeyCode.JoystickButton2) || Pressed(TouchButton.Gear)) _latched.UseGear = true;
            if (Down(KeyCode.Q) || Down(KeyCode.JoystickButton3) || Pressed(TouchButton.CycleGear)) _latched.CycleGear = true;
            if (Down(KeyCode.F) || Down(KeyCode.JoystickButton4) || Pressed(TouchButton.QuickFix)) _latched.QuickFix = true;
            if (Down(KeyCode.R) || Down(KeyCode.JoystickButton5) || Pressed(TouchButton.Flare)) _latched.Flare = true;
            if (Down(KeyCode.C) || Down(KeyCode.JoystickButton6) || Pressed(TouchButton.Photo)) _latched.Photo = true;
            if (Down(KeyCode.Return) || Down(KeyCode.KeypadEnter)) _latched.SkipLine = true;
            if (Down(KeyCode.Alpha1) || Down(KeyCode.Keypad1)) _latched.Choice = 0;
            if (Down(KeyCode.Alpha2) || Down(KeyCode.Keypad2)) _latched.Choice = 1;
            if (Down(KeyCode.Alpha3) || Down(KeyCode.Keypad3)) _latched.Choice = 2;

            // Radio: tap for the next station, hold to let June pick.
            bool radio = Key(KeyCode.T) || Held.Contains(TouchButton.Radio);
            if (radio)
            {
                _radioHeld += Time.unscaledDeltaTime;
                if (_radioHeld > 0.6f && !_radioConsumed) { _latched.AskJuneRadio = true; _radioConsumed = true; }
            }
            else
            {
                if (_radioHeld > 0f && !_radioConsumed) _latched.RadioNext = true;
                _radioHeld = 0f;
                _radioConsumed = false;
            }

            if (Down(KeyCode.Escape) || Down(KeyCode.P) || Down(KeyCode.JoystickButton7) || Pressed(TouchButton.Pause)) _pausePressed = true;
            if (Down(KeyCode.Return) || Down(KeyCode.Space) || Down(KeyCode.JoystickButton0) || Down(KeyCode.KeypadEnter)) _advancePressed = true;
            if (Down(KeyCode.Escape) || Down(KeyCode.Backspace) || Down(KeyCode.JoystickButton1)) _backPressed = true;
            if (Down(KeyCode.UpArrow) || Down(KeyCode.W)) _menuMove = -1;
            if (Down(KeyCode.DownArrow) || Down(KeyCode.S)) _menuMove = 1;

            _prevHeld.Clear();
            foreach (var b in Held) _prevHeld.Add(b);
        }

        /// <summary>Gives the current drive input plus any latched one-shots, then clears the latch.</summary>
        public PlayerCommands Consume()
        {
            var c = _latched;
            c.Drive = ReadDrive();
            _latched = PlayerCommands.None;
            return c;
        }

        public void Choose(int index) { _latched.Choice = index; }

        /// <summary>Takes a pending gear press for another use (popping a hood), so no gear is dropped.</summary>
        public bool ConsumeGearPress()
        {
            if (!_latched.UseGear) return false;
            _latched.UseGear = false;
            return true;
        }
        public void SkipLine() { _latched.SkipLine = true; }

        private DriveInput ReadDrive()
        {
            float throttle = 0f, brake = 0f, digital = 0f, analog = 0f;
            if (Key(KeyCode.W) || Key(KeyCode.UpArrow)) throttle = 1f;
            if (Key(KeyCode.S) || Key(KeyCode.DownArrow)) brake = 1f;
            if (Key(KeyCode.A) || Key(KeyCode.LeftArrow)) digital -= 1f;
            if (Key(KeyCode.D) || Key(KeyCode.RightArrow)) digital += 1f;

            // Gamepad (axes defined in ProjectSettings/InputManager.asset).
            float stick = Axis("OLD_Steer");
            if (Mathf.Abs(stick) > 0.12f) analog = Mathf.Sign(stick) * Mathf.InverseLerp(0.12f, 1f, Mathf.Abs(stick));
            throttle = Mathf.Max(throttle, Trigger(Axis("OLD_Gas")));
            brake = Mathf.Max(brake, Trigger(Axis("OLD_Brake")));
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            // Older Windows drivers report both triggers on one shared axis.
            float shared = Axis("OLD_Triggers");
            throttle = Mathf.Max(throttle, Mathf.Max(0f, -shared));
            brake = Mathf.Max(brake, Mathf.Max(0f, shared));
#endif

            bool handbrake = Key(KeyCode.Space) || Key(KeyCode.JoystickButton1) || Held.Contains(TouchButton.Handbrake);
            bool boost = Key(KeyCode.LeftShift) || Key(KeyCode.RightShift) || Key(KeyCode.JoystickButton0) || Held.Contains(TouchButton.Boost);
            // Boost means flat out: it brings its own throttle, so a phone player can hold BOOST
            // alone (one right thumb can't hold GAS and BOOST at once).
            if (boost) throttle = 1f;

            if (TouchUi)
            {
                if (Held.Contains(TouchButton.Gas)) throttle = 1f;
                if (Held.Contains(TouchButton.Brake)) brake = 1f;
                Vector3 tilt = TiltSteering ? RawInput.Acceleration : Vector3.zero;
                if (TiltSteering && tilt.sqrMagnitude > 0.01f)
                    analog = Mathf.Clamp(tilt.x * 2.2f, -1f, 1f);
                else
                {
                    if (Held.Contains(TouchButton.Left)) digital -= 1f;
                    if (Held.Contains(TouchButton.Right)) digital += 1f;
                }
            }

            // Buttons and keys build up: a tap is a nudge, a hold turns harder; letting go recentres quickly.
            float dt = OneLastDrive.Core.LevelSim.FixedDt;
            digital = Mathf.Clamp(digital, -1f, 1f);
            if (digital != 0f)
            {
                if (_digitalSteer == 0f || Mathf.Sign(_digitalSteer) != Mathf.Sign(digital)) _digitalSteer = digital * SteerTap;
                _digitalSteer = Mathf.MoveTowards(_digitalSteer, digital, SteerBuild * dt);
            }
            else _digitalSteer = Mathf.MoveTowards(_digitalSteer, 0f, SteerRelease * dt);
            float steer = analog != 0f ? analog : _digitalSteer;
            steer *= SteerLimit(handbrake);
            return new DriveInput { Throttle = Mathf.Clamp01(throttle), Brake = Mathf.Clamp01(brake), Steer = Mathf.Clamp(steer, -1f, 1f), Handbrake = handbrake, Boost = boost };
        }

        /// <summary>
        /// The share of full lock that turns the car at a comfortable rate at its speed: the sim's own steering
        /// (bicycle model, with less lock at speed) worked backwards from the yaw rate wanted. Full lock when slow;
        /// more with the handbrake held, so drifts still swing.
        /// </summary>
        private float SteerLimit(bool handbrake)
        {
            var car = SteerFor;
            if (car == null || car.Spec == null) return 1f;
            float v = Mathf.Abs(car.ForwardSpeed);
            if (v < 6f) return 1f;
            var s = car.Spec;
            float lockScale = Mathf.Lerp(1f, s.HighSpeedSteer, Mathf.Clamp01(v / 55f));
            float yaw = Mathf.Max(MinYawRate, LateralGrip / v);
            float angle = Mathf.Atan(yaw * s.Wheelbase / v);
            float share = angle / Mathf.Max(0.01f, s.SteerMaxDeg * Mathf.Deg2Rad * lockScale);
            if (handbrake) share *= 1.8f;
            return Mathf.Clamp(share, 0.08f, 1f);
        }

        private static float Trigger(float raw)
        {
            // Some platforms report an untouched trigger as -1, others as 0.
            return raw < -0.95f ? 0f : Mathf.Clamp01(raw);
        }

        private void ReadTouches()
        {
            Held.Clear();
            int n = RawInput.TouchCount;
            for (int i = 0; i < n; i++)
            {
                if (!RawInput.Touch(i, out Vector2 pos, out _)) continue;
                _touchSeen = true;
                // IMGUI rects are top-left based; touches are bottom-left based.
                var p = new Vector2(pos.x, Screen.height - pos.y);
                foreach (var kv in Buttons) if (kv.Value.Contains(p)) Held.Add(kv.Key);
            }
        }

        /// <summary>
        /// Hands this frame's click or tap to the drawn buttons (ComicGui.Hit). A press on one of the
        /// driving buttons stays with them, so it can't also pick a dialogue answer.
        /// </summary>
        private void ReadPointer()
        {
            ComicGui.Tap = null;
            _tapPressed = false;
            if (RawInput.PointerPressed(out Vector2 screen))
            {
                var top = new Vector2(screen.x, Screen.height - screen.y);
                bool onDriveButton = false;
                foreach (var kv in Buttons) if (kv.Value.Contains(top)) onDriveButton = true;
                if (!onDriveButton)
                {
                    ComicGui.Tap = ComicGui.ScreenToGui(screen);
                    _tapPressed = true;
                }
            }
            ComicGui.Pointer = !TouchUi && RawInput.MousePosition(out Vector2 mouse) ? ComicGui.ScreenToGui(mouse) : (Vector2?)null;
        }

        private bool Pressed(TouchButton b) => Held.Contains(b) && !_prevHeld.Contains(b);
    }
}
