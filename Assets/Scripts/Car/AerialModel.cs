// Aerial rotation model, ported from RocketSim
// (https://github.com/ZealanL/RocketSim, Copyright (c) 2022 ZealanL, MIT License:
// src/Sim/Car/Car.cpp `_UpdateAirTorque` / `_FinishPhysicsTick`, constants from src/RLConst.h).
// See THIRD_PARTY_NOTICES.md. The JavaScript port this follows lives in the DAR trainer
// (docs/js/modules/aerialModel.js).
//
// Per physics tick (120 Hz) with controls pitch / yaw / roll in [-1, 1]:
//
//   torque  = pitch*T.p + yaw*T.y + roll*T.r                         (per axis)
//   damping = wPitch*D.p*(1-|pitch|) + wYaw*D.y*(1-|yaw|) + wRoll*D.r (per axis)
//   w      += (torque - damping) * CAR_TORQUE_SCALE * dt
//   |w|    <= MaxAngularSpeed (5.5 rad/s), clamped after the tick
//
// Angular motion is unit-free (radians, seconds), so it carries over exactly even though
// Unity uses metres. Inertia cancels out: the result is a pure angular acceleration.

using UnityEngine;

namespace Airroll.Car
{
    /// <summary>Air controls for one tick, each in [-1, 1].</summary>
    public struct AirControls
    {
        /// <summary>+1 = nose down (stick forward).</summary>
        public float Pitch;
        /// <summary>+1 = nose right.</summary>
        public float Yaw;
        /// <summary>+1 = roll right (right side drops).</summary>
        public float Roll;

        public AirControls(float pitch, float yaw, float roll)
        {
            Pitch = pitch;
            Yaw = yaw;
            Roll = roll;
        }
    }

    /// <summary>
    /// Angular velocity in the car's own frame, in the game's axis names (rad/s).
    /// Positive values match <see cref="AirControls"/>: pitch nose down, yaw nose right, roll right.
    /// </summary>
    public struct CarAngularVelocity
    {
        public float Pitch;
        public float Yaw;
        public float Roll;

        public CarAngularVelocity(float pitch, float yaw, float roll)
        {
            Pitch = pitch;
            Yaw = yaw;
            Roll = roll;
        }

        public float Magnitude => Mathf.Sqrt(Pitch * Pitch + Yaw * Yaw + Roll * Roll);

        /// <summary>
        /// Unity local angular velocity (x right, y up, z forward, left-handed).
        /// Positive rotation about +x drops the nose, about +y turns right, about +z lifts the right side.
        /// </summary>
        public Vector3 ToUnityLocal() => new Vector3(Pitch, Yaw, -Roll);

        public static CarAngularVelocity FromUnityLocal(Vector3 local) =>
            new CarAngularVelocity(local.x, local.y, -local.z);
    }

    public static class AerialModel
    {
        /// <summary>Physics ticks per second in the reference simulation.</summary>
        public const int TickRate = 120;
        public const float Tick = 1f / TickRate;

        /// <summary>RLConst::CAR_TORQUE_SCALE = 2*pi / 2^16 * 1000.</summary>
        public const float TorqueScale = (2f * Mathf.PI / 65536f) * 1000f;

        public const float TorquePitch = 130f;
        public const float TorqueYaw = 95f;
        public const float TorqueRoll = 400f;

        public const float DampingPitch = 30f;
        public const float DampingYaw = 20f;
        public const float DampingRoll = 50f;

        /// <summary>RLConst::CAR_MAX_ANG_SPEED (rad/s).</summary>
        public const float MaxAngularSpeed = 5.5f;

        static float ClampUnit(float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return 0f;
            return v > 1f ? 1f : (v < -1f ? -1f : v);
        }

        /// <summary>Advance angular velocity by one tick of air control.</summary>
        public static CarAngularVelocity ApplyAirControl(CarAngularVelocity w, AirControls controls, float dt = Tick)
        {
            float pitch = ClampUnit(controls.Pitch);
            float yaw = ClampUnit(controls.Yaw);
            float roll = ClampUnit(controls.Roll);
            float s = TorqueScale * dt;

            float aPitch = TorquePitch * pitch - DampingPitch * (1f - Mathf.Abs(pitch)) * w.Pitch;
            float aYaw = TorqueYaw * yaw - DampingYaw * (1f - Mathf.Abs(yaw)) * w.Yaw;
            // Roll damping always applies, even while rolling.
            float aRoll = TorqueRoll * roll - DampingRoll * w.Roll;

            w.Pitch += aPitch * s;
            w.Yaw += aYaw * s;
            w.Roll += aRoll * s;
            return w;
        }

        /// <summary>Clamp |w| to the car's maximum angular speed (after the tick, like the game).</summary>
        public static CarAngularVelocity ClampAngularSpeed(CarAngularVelocity w)
        {
            float mag = w.Magnitude;
            if (mag > MaxAngularSpeed)
            {
                float k = MaxAngularSpeed / mag;
                w.Pitch *= k;
                w.Yaw *= k;
                w.Roll *= k;
            }
            return w;
        }

        /// <summary>One full air tick: control, then clamp.</summary>
        public static CarAngularVelocity Step(CarAngularVelocity w, AirControls controls, float dt = Tick)
        {
            return ClampAngularSpeed(ApplyAirControl(w, controls, dt));
        }
    }
}
