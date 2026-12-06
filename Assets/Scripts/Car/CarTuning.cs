// Car handling numbers. Most are RocketSim's RLConst values (MIT, see THIRD_PARTY_NOTICES.md)
// converted from Unreal units (1 uu = 1 cm) to metres. Upgrades in the hauling game will
// change the ones marked "upgradable" at run time.

using System;
using UnityEngine;

namespace Airroll.Car
{
    [Serializable]
    public class CarTuning
    {
        [Header("World")]
        [Tooltip("RLConst::GRAVITY_Z = -650 uu/s^2")]
        public float gravity = 6.5f;

        [Header("Driving")]
        [Tooltip("Top speed from throttle alone (1410 uu/s).")]
        public float maxThrottleSpeed = 14.1f;
        [Tooltip("Absolute top speed (2300 uu/s).")]
        public float maxSpeed = 23f;
        [Tooltip("Braking when throttle opposes motion (3500 uu/s^2).")]
        public float brakeAccel = 35f;
        [Tooltip("Slow-down with no throttle (525 uu/s^2).")]
        public float coastDecel = 5.25f;
        [Tooltip("Sideways grip, per second. Higher = less sliding.")]
        public float lateralGrip = 22f;
        [Tooltip("Sideways grip while powersliding.")]
        public float powerslideGrip = 3f;

        [Header("Boost (upgradable)")]
        [Tooltip("BOOST_ACCEL_GROUND = 2975/3 uu/s^2")]
        public float boostAccelGround = 9.9167f;
        [Tooltip("BOOST_ACCEL_AIR = 3175/3 uu/s^2")]
        public float boostAccelAir = 10.5833f;
        public float boostCapacity = 100f;
        [Tooltip("Boost used per second (33.3 in the game).")]
        public float boostUsePerSecond = 33.3f;
        [Tooltip("Test-map regeneration while not boosting. Pads or upgrades will replace this.")]
        public float boostRegenPerSecond = 10f;

        [Header("Jump")]
        [Tooltip("JUMP_IMMEDIATE_FORCE = 875/3 uu/s")]
        public float jumpImpulse = 2.9167f;
        [Tooltip("JUMP_ACCEL = 4375/3 uu/s^2, while held")]
        public float jumpHoldAccel = 14.583f;
        public float jumpMinTime = 0.025f;
        public float jumpMaxTime = 0.2f;
        [Tooltip("Second jump allowed up to this long after the first.")]
        public float doubleJumpWindow = 1.25f;
        [Tooltip("THROTTLE_AIR_ACCEL = 200/3 uu/s^2")]
        public float airThrottleAccel = 0.6667f;

        [Header("Suspension")]
        public float suspensionRest = 0.14f;
        public float wheelRadius = 0.16f;
        public float springStrength = 90f;
        public float springDamping = 9f;

        // RLConst::DRIVE_SPEED_TORQUE_FACTOR_CURVE: throttle acceleration (uu/s^2 scaled) by speed.
        static readonly Vector2[] ThrottleCurve =
        {
            new Vector2(0f, 16f),
            new Vector2(14f, 1.6f),
            new Vector2(14.1f, 0f),
        };

        // RLConst::STEER_ANGLE_FROM_SPEED-style curvature (1/m) by speed (m/s).
        static readonly Vector2[] CurvatureCurve =
        {
            new Vector2(0f, 0.69f),
            new Vector2(5f, 0.398f),
            new Vector2(10f, 0.235f),
            new Vector2(15f, 0.1375f),
            new Vector2(17.5f, 0.11f),
            new Vector2(23f, 0.088f),
        };

        public static float Sample(Vector2[] curve, float x)
        {
            if (x <= curve[0].x) return curve[0].y;
            for (int i = 1; i < curve.Length; i++)
            {
                if (x <= curve[i].x)
                {
                    var a = curve[i - 1];
                    var b = curve[i];
                    return Mathf.Lerp(a.y, b.y, (x - a.x) / (b.x - a.x));
                }
            }
            return curve[curve.Length - 1].y;
        }

        public float ThrottleAccelAt(float speed) => Sample(ThrottleCurve, Mathf.Abs(speed));
        public float CurvatureAt(float speed) => Sample(CurvatureCurve, Mathf.Abs(speed));
    }
}
