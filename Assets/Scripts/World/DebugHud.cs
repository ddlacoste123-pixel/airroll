// Plain on-screen readout for the test map: speed, boost, air roll and the control layout.

using Airroll.Car;
using Airroll.Dig;
using Airroll.Input;
using UnityEngine;

namespace Airroll.World
{
    public class DebugHud : MonoBehaviour
    {
        public CarController car;
        public CarInput input;
        GUIStyle _style;
        SpoonTool spoon;

        void OnGUI()
        {
            if (car == null || input == null) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 18, richText = true };

            var cfg = input.Settings;
            string controls = input.UsingGamepad
                ? $"RT/LT ({cfg.Label(UnityEngine.InputSystem.LowLevel.GamepadButton.RightTrigger)}/{cfg.Label(UnityEngine.InputSystem.LowLevel.GamepadButton.LeftTrigger)}) drive   " +
                  $"{cfg.Label(cfg.GetButton(CarAction.Jump))} jump   {cfg.Label(cfg.GetButton(CarAction.Boost))} boost   " +
                  $"{cfg.Label(cfg.GetButton(CarAction.AirRollFree))} air roll / powerslide   " +
                  $"{cfg.Label(cfg.GetButton(CarAction.AirRollLeft))}/{cfg.Label(cfg.GetButton(CarAction.AirRollRight))} air roll left/right   " +
                  $"{cfg.Label(cfg.GetButton(CarAction.Reset))} reset\n" +
                  $"{cfg.Label(cfg.GetButton(CarAction.Dig))} (hold) dig   {cfg.Label(cfg.GetButton(CarAction.Hover))} hover on/off   stick + jump in the air = flip"
                : "W/S drive + pitch   A/D steer + yaw   Space jump   Shift boost   Ctrl air roll / powerslide   Q/E air roll left/right   R reset\n" +
                  "F (hold) dig   H hover on/off   direction + jump in the air = flip";

            if (spoon == null) spoon = car.GetComponent<SpoonTool>();
            var rb = car.GetComponent<Rigidbody>();
            float angSpeed = rb != null ? rb.angularVelocity.magnitude : 0f;
            string text =
                $"<b>Speed</b> {car.Speed:0.0} m/s ({car.Speed * 100f:0} uu/s)\n" +
                $"<b>Boost</b> {car.Boost:0}{(car.Boosting ? "  BOOSTING" : "")}\n" +
                $"<b>{(car.Grounded ? "Grounded" : "Airborne")}</b>  wheels {car.WheelContacts}/4\n" +
                $"<b>Air roll</b> {car.AirRoll}   spin {angSpeed:0.00} / {AerialModel.MaxAngularSpeed} rad/s{(car.Flipping ? "  FLIP" : "")}\n" +
                $"<b>Hover</b> {(car.Hovering ? "ON" : "off")}  fuel {car.HoverFuel:0}\n" +
                (spoon != null ? $"<b>{spoon.stats.displayName}</b> {(spoon.Lowered ? "digging" : "raised")}  dug {spoon.TotalDug * 1000f:0} litres\n" : "") +
                $"<size=14>{controls}</size>";

            GUI.Box(new Rect(10, 10, 700, 215), GUIContent.none);
            GUI.Label(new Rect(20, 16, 680, 205), text, _style);
        }
    }
}
