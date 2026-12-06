// Controller settings, carried over from the DAR trainer (docs/js/modules/input/gamepadInput.js):
// per-stick deadzone (radial, default 0.15), per-stick sensitivity (default 1.0, the stick
// vector is scaled and then each axis clamped to +-1, like the game's aerial sensitivity),
// Xbox and PlayStation presets, and remappable buttons. Saved in PlayerPrefs as JSON.

using System;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

namespace Airroll.Input
{
    public enum ControllerPreset
    {
        Xbox,
        PlayStation
    }

    public enum CarAction
    {
        Jump,
        Boost,
        AirRollFree,
        AirRollLeft,
        AirRollRight,
        Powerslide,
        Reset,
        Pause,
        Dig,
        Hover
    }

    [Serializable]
    public class ButtonBinding
    {
        public CarAction action;
        public GamepadButton button;

        public ButtonBinding(CarAction action, GamepadButton button)
        {
            this.action = action;
            this.button = button;
        }
    }

    [Serializable]
    public class ControllerSettings
    {
        const string PrefsKey = "airroll.controllerSettings.v1";

        public ControllerPreset preset = ControllerPreset.Xbox;

        [Range(0f, 0.9f)] public float leftStickDeadzone = 0.15f;
        [Range(0f, 0.9f)] public float rightStickDeadzone = 0.15f;
        [Range(0.5f, 2f)] public float leftStickSensitivity = 1f;
        [Range(0.5f, 2f)] public float rightStickSensitivity = 1f;

        /// <summary>Throttle on the right trigger, reverse on the left (game default).</summary>
        [Range(0f, 0.5f)] public float triggerDeadzone = 0.05f;

        public ButtonBinding[] buttons = DefaultButtons();

        /// <summary>
        /// Default layout. Unity names gamepad buttons by position (South = A / Cross,
        /// East = B / Circle, West = X / Square, North = Y / Triangle), so both presets
        /// share one physical layout; the preset only changes the labels shown to the player.
        /// </summary>
        public static ButtonBinding[] DefaultButtons() => new[]
        {
            new ButtonBinding(CarAction.Jump, GamepadButton.South),
            new ButtonBinding(CarAction.Boost, GamepadButton.East),
            new ButtonBinding(CarAction.AirRollFree, GamepadButton.West),
            new ButtonBinding(CarAction.Powerslide, GamepadButton.West),
            new ButtonBinding(CarAction.AirRollLeft, GamepadButton.LeftShoulder),
            new ButtonBinding(CarAction.AirRollRight, GamepadButton.RightShoulder),
            new ButtonBinding(CarAction.Reset, GamepadButton.Select),
            new ButtonBinding(CarAction.Pause, GamepadButton.Start),
            new ButtonBinding(CarAction.Dig, GamepadButton.North),
            new ButtonBinding(CarAction.Hover, GamepadButton.RightStick),
        };

        public GamepadButton GetButton(CarAction action)
        {
            foreach (var b in buttons)
                if (b.action == action) return b.button;
            foreach (var b in DefaultButtons())
                if (b.action == action) return b.button;
            return GamepadButton.South;
        }

        public void SetButton(CarAction action, GamepadButton button)
        {
            foreach (var b in buttons)
            {
                if (b.action == action)
                {
                    b.button = button;
                    return;
                }
            }
            Array.Resize(ref buttons, buttons.Length + 1);
            buttons[buttons.Length - 1] = new ButtonBinding(action, button);
        }

        public void ResetToDefaults()
        {
            var fresh = new ControllerSettings { preset = preset };
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(fresh), this);
        }

        /// <summary>Label for a button in the current preset, for prompts and the remap screen.</summary>
        public string Label(GamepadButton button)
        {
            bool ps = preset == ControllerPreset.PlayStation;
            switch (button)
            {
                case GamepadButton.South: return ps ? "Cross" : "A";
                case GamepadButton.East: return ps ? "Circle" : "B";
                case GamepadButton.West: return ps ? "Square" : "X";
                case GamepadButton.North: return ps ? "Triangle" : "Y";
                case GamepadButton.LeftShoulder: return ps ? "L1" : "LB";
                case GamepadButton.RightShoulder: return ps ? "R1" : "RB";
                case GamepadButton.LeftTrigger: return ps ? "L2" : "LT";
                case GamepadButton.RightTrigger: return ps ? "R2" : "RT";
                case GamepadButton.LeftStick: return ps ? "L3" : "LS";
                case GamepadButton.RightStick: return ps ? "R3" : "RS";
                case GamepadButton.Select: return ps ? "Create" : "View";
                case GamepadButton.Start: return ps ? "Options" : "Menu";
                case GamepadButton.DpadUp: return "D-pad Up";
                case GamepadButton.DpadDown: return "D-pad Down";
                case GamepadButton.DpadLeft: return "D-pad Left";
                case GamepadButton.DpadRight: return "D-pad Right";
                default: return button.ToString();
            }
        }

        /// <summary>
        /// Stick processing from the trainer: radial deadzone (no rescale), then scale the
        /// vector by sensitivity and clamp each axis to +-1 on its own.
        /// </summary>
        public static Vector2 ProcessStick(Vector2 raw, float deadzone, float sensitivity)
        {
            if (raw.magnitude <= deadzone) return Vector2.zero;
            return new Vector2(
                Mathf.Clamp(raw.x * sensitivity, -1f, 1f),
                Mathf.Clamp(raw.y * sensitivity, -1f, 1f));
        }

        public static ControllerSettings Load()
        {
            var settings = new ControllerSettings();
            string json = PlayerPrefs.GetString(PrefsKey, null);
            if (!string.IsNullOrEmpty(json))
            {
                try { JsonUtility.FromJsonOverwrite(json, settings); }
                catch (Exception e) { Debug.LogWarning($"Controller settings were unreadable and were reset: {e.Message}"); }
            }
            if (settings.buttons == null || settings.buttons.Length == 0)
                settings.buttons = DefaultButtons();
            return settings;
        }

        public void Save()
        {
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
