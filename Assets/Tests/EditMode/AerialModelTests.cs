using Airroll.Car;
using Airroll.Input;
using NUnit.Framework;
using UnityEngine;

namespace Airroll.Tests
{
    public class AerialModelTests
    {
        const float Eps = 1e-4f;

        [Test]
        public void AngularAccelerationsMatchTheReference()
        {
            // RocketSim / DAR trainer reference values (rad/s^2).
            Assert.AreEqual(12.46f, AerialModel.TorquePitch * AerialModel.TorqueScale, 0.01f);
            Assert.AreEqual(9.11f, AerialModel.TorqueYaw * AerialModel.TorqueScale, 0.01f);
            Assert.AreEqual(38.35f, AerialModel.TorqueRoll * AerialModel.TorqueScale, 0.01f);
        }

        [Test]
        public void OneTickOfFullPitchFromRest()
        {
            var w = AerialModel.ApplyAirControl(default, new AirControls(1f, 0f, 0f));
            Assert.AreEqual(130f * AerialModel.TorqueScale / 120f, w.Pitch, Eps);
            Assert.AreEqual(0f, w.Yaw, Eps);
            Assert.AreEqual(0f, w.Roll, Eps);
        }

        [Test]
        public void HeldInputDampsOnlyRoll()
        {
            var start = new CarAngularVelocity(2f, 2f, 2f);
            var w = AerialModel.ApplyAirControl(start, new AirControls(1f, 1f, 0f));
            float s = AerialModel.TorqueScale / 120f;
            Assert.AreEqual(2f + 130f * s, w.Pitch, Eps, "full pitch: no pitch damping");
            Assert.AreEqual(2f + 95f * s, w.Yaw, Eps, "full yaw: no yaw damping");
            Assert.AreEqual(2f - 50f * 2f * s, w.Roll, Eps, "roll damping always applies");
        }

        [Test]
        public void ReleasedStickDampsTowardsZero()
        {
            var w = new CarAngularVelocity(3f, -3f, 0f);
            for (int i = 0; i < 240; i++) w = AerialModel.Step(w, default);
            Assert.Less(Mathf.Abs(w.Pitch), 0.01f);
            Assert.Less(Mathf.Abs(w.Yaw), 0.05f);
        }

        [Test]
        public void SpinIsCappedAtMaxAngularSpeed()
        {
            CarAngularVelocity w = default;
            for (int i = 0; i < 600; i++) w = AerialModel.Step(w, new AirControls(1f, 1f, 1f));
            Assert.AreEqual(AerialModel.MaxAngularSpeed, w.Magnitude, 1e-3f);
        }

        [Test]
        public void InputsAreClampedAndNaNIsIgnored()
        {
            var a = AerialModel.ApplyAirControl(default, new AirControls(5f, float.NaN, -3f));
            var b = AerialModel.ApplyAirControl(default, new AirControls(1f, 0f, -1f));
            Assert.AreEqual(b.Pitch, a.Pitch, Eps);
            Assert.AreEqual(b.Yaw, a.Yaw, Eps);
            Assert.AreEqual(b.Roll, a.Roll, Eps);
        }

        [Test]
        public void UnityFrameRoundTrip()
        {
            var w = new CarAngularVelocity(1f, 2f, 3f);
            var back = CarAngularVelocity.FromUnityLocal(w.ToUnityLocal());
            Assert.AreEqual(w.Pitch, back.Pitch, Eps);
            Assert.AreEqual(w.Yaw, back.Yaw, Eps);
            Assert.AreEqual(w.Roll, back.Roll, Eps);
        }

        [Test]
        public void RollRightDropsTheRightSide()
        {
            // Spin the car's frame by a small roll-right step and check where its right side goes.
            var local = new CarAngularVelocity(0f, 0f, 1f).ToUnityLocal();
            var q = Quaternion.AngleAxis(local.magnitude * Mathf.Rad2Deg * 0.1f, local.normalized);
            Assert.Less((q * Vector3.right).y, 0f);
        }

        [Test]
        public void PitchForwardDropsTheNose()
        {
            var local = new CarAngularVelocity(1f, 0f, 0f).ToUnityLocal();
            var q = Quaternion.AngleAxis(local.magnitude * Mathf.Rad2Deg * 0.1f, local.normalized);
            Assert.Less((q * Vector3.forward).y, 0f);
        }
    }

    public class ControllerTests
    {
        [Test]
        public void StickInsideDeadzoneIsZero()
        {
            Assert.AreEqual(Vector2.zero, ControllerSettings.ProcessStick(new Vector2(0.1f, 0.1f), 0.15f, 1f));
        }

        [Test]
        public void StickOutsideDeadzoneIsNotRescaled()
        {
            var v = ControllerSettings.ProcessStick(new Vector2(0.5f, 0f), 0.15f, 1f);
            Assert.AreEqual(0.5f, v.x, 1e-5f);
        }

        [Test]
        public void SensitivityScalesThenClampsEachAxis()
        {
            var v = ControllerSettings.ProcessStick(new Vector2(0.707f, 0.707f), 0.15f, 1.5f);
            Assert.AreEqual(1f, v.x, 1e-5f);
            Assert.AreEqual(1f, v.y, 1e-5f);
        }

        [Test]
        public void FreeAirRollMovesStickXToRoll()
        {
            var s = new CarInputState { Stick = new Vector2(0.6f, -0.4f), AirRoll = AirRollMode.Free };
            var c = s.ToAirControls();
            Assert.AreEqual(-0.4f, c.Pitch, 1e-5f);
            Assert.AreEqual(0f, c.Yaw, 1e-5f);
            Assert.AreEqual(0.6f, c.Roll, 1e-5f);
        }

        [Test]
        public void DirectionalAirRollKeepsPitchAndYaw()
        {
            var s = new CarInputState { Stick = new Vector2(0.6f, -0.4f), AirRoll = AirRollMode.Left };
            var c = s.ToAirControls();
            Assert.AreEqual(-0.4f, c.Pitch, 1e-5f);
            Assert.AreEqual(0.6f, c.Yaw, 1e-5f);
            Assert.AreEqual(-1f, c.Roll, 1e-5f);
        }

        [Test]
        public void RemapAndDefaults()
        {
            var cfg = new ControllerSettings();
            cfg.SetButton(CarAction.Boost, UnityEngine.InputSystem.LowLevel.GamepadButton.RightShoulder);
            Assert.AreEqual(UnityEngine.InputSystem.LowLevel.GamepadButton.RightShoulder, cfg.GetButton(CarAction.Boost));
            cfg.ResetToDefaults();
            Assert.AreEqual(UnityEngine.InputSystem.LowLevel.GamepadButton.East, cfg.GetButton(CarAction.Boost));
        }
    }
}
