// Reads the gamepad (or keyboard as a fallback) once per frame and turns it into car controls.
// Air roll works as in the DAR trainer (docs/js/modules/input/airRollController.js and
// physics.js getAirControls): hold-only; Air Roll Left/Right are digital (roll = -1 / +1)
// and keep pitch and yaw on the stick; free Air Roll turns stick X into roll instead of yaw.

using Airroll.Car;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Airroll.Input
{
    public enum AirRollMode
    {
        None,
        Left,
        Right,
        Free
    }

    public struct CarInputState
    {
        /// <summary>-1 (reverse) to +1 (full throttle).</summary>
        public float Throttle;
        /// <summary>Left stick after deadzone and sensitivity.</summary>
        public Vector2 Stick;
        public bool JumpHeld;
        public bool JumpPressed;
        public bool BoostHeld;
        public bool PowerslideHeld;
        public bool ResetPressed;
        /// <summary>Hold to lower the digging tool.</summary>
        public bool DigHeld;
        /// <summary>Toggles hover mode.</summary>
        public bool HoverPressed;
        public AirRollMode AirRoll;

        /// <summary>
        /// Air controls for the aerial model. Stick forward pitches the nose down,
        /// stick right yaws right, air roll right rolls right.
        /// </summary>
        public AirControls ToAirControls()
        {
            float pitch = Stick.y;
            float yaw = Stick.x;
            float roll = 0f;
            switch (AirRoll)
            {
                case AirRollMode.Free:
                    yaw = 0f;
                    roll = Stick.x;
                    break;
                case AirRollMode.Left:
                    roll = -1f;
                    break;
                case AirRollMode.Right:
                    roll = 1f;
                    break;
            }
            return new AirControls(pitch, yaw, roll);
        }
    }

    public class CarInput : MonoBehaviour
    {
        public ControllerSettings Settings { get; private set; }
        public CarInputState State => _state;
        public bool UsingGamepad { get; private set; }

        CarInputState _state;
        bool _jumpLatched;
        bool _resetLatched;
        bool _hoverLatched;
        AirRollMode _lastDirectional = AirRollMode.None;

        void Awake()
        {
            Settings = ControllerSettings.Load();
        }

        void Update()
        {
            var pad = Gamepad.current;
            var kb = Keyboard.current;
            var s = new CarInputState();

            if (pad != null && PadActive(pad))
            {
                UsingGamepad = true;
                ReadGamepad(pad, ref s);
            }
            else if (kb != null)
            {
                UsingGamepad = false;
                ReadKeyboard(kb, ref s);
            }

            // Edge presses are latched until the physics step consumes them, so a quick tap
            // between two fixed updates is never lost.
            _jumpLatched |= s.JumpPressed;
            _resetLatched |= s.ResetPressed;
            _hoverLatched |= s.HoverPressed;
            s.JumpPressed = _jumpLatched;
            s.ResetPressed = _resetLatched;
            s.HoverPressed = _hoverLatched;
            _state = s;
        }

        /// <summary>Called by the car after each physics tick that read the edge presses.</summary>
        public void ConsumePresses()
        {
            _jumpLatched = false;
            _resetLatched = false;
            _hoverLatched = false;
            _state.JumpPressed = false;
            _state.ResetPressed = false;
            _state.HoverPressed = false;
        }

        bool PadActive(Gamepad pad)
        {
            // Prefer the pad unless the keyboard is being used right now.
            var kb = Keyboard.current;
            if (kb == null || !kb.anyKey.isPressed) return true;
            return pad.leftStick.ReadUnprocessedValue().sqrMagnitude > 0.04f
                || pad.rightTrigger.ReadValue() > 0.1f
                || pad.leftTrigger.ReadValue() > 0.1f;
        }

        void ReadGamepad(Gamepad pad, ref CarInputState s)
        {
            var cfg = Settings;
            // Unprocessed: Unity's own stick deadzone would stack with ours.
            s.Stick = ControllerSettings.ProcessStick(
                pad.leftStick.ReadUnprocessedValue(), cfg.leftStickDeadzone, cfg.leftStickSensitivity);

            float rt = pad.rightTrigger.ReadValue();
            float lt = pad.leftTrigger.ReadValue();
            if (rt < cfg.triggerDeadzone) rt = 0f;
            if (lt < cfg.triggerDeadzone) lt = 0f;
            s.Throttle = Mathf.Clamp(rt - lt, -1f, 1f);

            var jump = pad[cfg.GetButton(CarAction.Jump)];
            s.JumpHeld = jump.isPressed;
            s.JumpPressed = jump.wasPressedThisFrame;
            s.BoostHeld = pad[cfg.GetButton(CarAction.Boost)].isPressed;
            s.PowerslideHeld = pad[cfg.GetButton(CarAction.Powerslide)].isPressed;
            s.ResetPressed = pad[cfg.GetButton(CarAction.Reset)].wasPressedThisFrame;
            s.DigHeld = pad[cfg.GetButton(CarAction.Dig)].isPressed;
            s.HoverPressed = pad[cfg.GetButton(CarAction.Hover)].wasPressedThisFrame;

            s.AirRoll = ResolveAirRoll(
                pad[cfg.GetButton(CarAction.AirRollFree)].isPressed,
                pad[cfg.GetButton(CarAction.AirRollLeft)],
                pad[cfg.GetButton(CarAction.AirRollRight)]);
        }

        AirRollMode ResolveAirRoll(bool free, UnityEngine.InputSystem.Controls.ButtonControl left,
            UnityEngine.InputSystem.Controls.ButtonControl right)
        {
            // Both directions held: the one pressed last wins.
            if (left.wasPressedThisFrame) _lastDirectional = AirRollMode.Left;
            if (right.wasPressedThisFrame) _lastDirectional = AirRollMode.Right;
            bool l = left.isPressed, r = right.isPressed;
            if (l && r) return _lastDirectional;
            if (l) return AirRollMode.Left;
            if (r) return AirRollMode.Right;
            return free ? AirRollMode.Free : AirRollMode.None;
        }

        void ReadKeyboard(Keyboard kb, ref CarInputState s)
        {
            // W/S throttle on the ground and pitch in the air; A/D steer and yaw.
            float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
            float y = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
            // Stick forward (W) = nose down, as on a pad pushed forward.
            s.Stick = new Vector2(x, y);
            s.Throttle = y;
            s.JumpHeld = kb.spaceKey.isPressed;
            s.JumpPressed = kb.spaceKey.wasPressedThisFrame;
            s.BoostHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            s.PowerslideHeld = kb.leftCtrlKey.isPressed;
            s.ResetPressed = kb.rKey.wasPressedThisFrame;
            s.DigHeld = kb.fKey.isPressed;
            s.HoverPressed = kb.hKey.wasPressedThisFrame;

            bool free = kb.leftCtrlKey.isPressed;
            if (kb.qKey.wasPressedThisFrame) _lastDirectional = AirRollMode.Left;
            if (kb.eKey.wasPressedThisFrame) _lastDirectional = AirRollMode.Right;
            bool l = kb.qKey.isPressed, r = kb.eKey.isPressed;
            s.AirRoll = l && r ? _lastDirectional
                : l ? AirRollMode.Left
                : r ? AirRollMode.Right
                : free ? AirRollMode.Free
                : AirRollMode.None;
        }
    }
}
