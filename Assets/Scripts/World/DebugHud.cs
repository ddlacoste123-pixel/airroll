// Plain on-screen readout for the test map: speed, boost, air roll and the control layout.

using Airroll.Car;
using Airroll.Input;
using UnityEngine;

namespace Airroll.World
{
    public class DebugHud : MonoBehaviour
    {
        public CarController car;
        public CarInput input;
        GUIStyle _style;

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
                  $"{cfg.Label(cfg.GetButton(CarAction.Reset))} reset"
                : "W/S drive + pitch   A/D steer + yaw   Space jump   Shift boost   Ctrl air roll / powerslide   Q/E air roll left/right   R reset";

            var rb = car.GetComponent<Rigidbody>();
            float angSpeed = rb != null ? rb.angularVelocity.magnitude : 0f;
            string text =
                $"<b>Speed</b> {car.Speed:0.0} m/s ({car.Speed * 100f:0} uu/s)\n" +
                $"<b>Boost</b> {car.Boost:0}{(car.Boosting ? "  BOOSTING" : "")}\n" +
                $"<b>{(car.Grounded ? "Grounded" : "Airborne")}</b>  wheels {car.WheelContacts}/4\n" +
                $"<b>Air roll</b> {car.AirRoll}   spin {angSpeed:0.00} / {AerialModel.MaxAngularSpeed} rad/s\n" +
                $"<size=14>{controls}</size>";

            GUI.Box(new Rect(10, 10, 560, 140), GUIContent.none);
            GUI.Label(new Rect(20, 16, 540, 130), text, _style);
        }
    }
}
