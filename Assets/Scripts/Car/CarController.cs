// The player's car: raycast suspension and grippy arcade driving on the ground, and the
// ported aerial model in the air. Runs at the reference 120 Hz tick.

using Airroll.Input;
using UnityEngine;

namespace Airroll.Car
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(CarInput))]
    public class CarController : MonoBehaviour
    {
        public CarTuning tuning = new CarTuning();

        [Tooltip("Wheel contact points in the car's local space (front-left, front-right, rear-left, rear-right).")]
        public Vector3[] wheelPoints =
        {
            new Vector3(-0.42f, 0f, 0.48f),
            new Vector3(0.42f, 0f, 0.48f),
            new Vector3(-0.42f, 0f, -0.42f),
            new Vector3(0.42f, 0f, -0.42f),
        };

        [Tooltip("Wheel meshes in the same order as wheelPoints (optional, visual only).")]
        public Transform[] wheelVisuals = new Transform[0];

        public LayerMask groundMask = ~0;

        // Read by the HUD and later by the cargo and economy systems.
        public float Boost { get; private set; }
        public bool Grounded { get; private set; }
        public int WheelContacts { get; private set; }
        public float ForwardSpeed { get; private set; }
        public float Speed => _rb != null ? _rb.linearVelocity.magnitude : 0f;
        public AirRollMode AirRoll { get; private set; }
        public bool Boosting { get; private set; }
        public bool Hovering { get; private set; }
        public float HoverFuel { get; private set; }
        /// <summary>0..1, how hard the hover thrusters are pushing (for visuals and audio).</summary>
        public float HoverThrust { get; private set; }
        public bool Flipping => _flipping;

        Rigidbody _rb;
        CarInput _input;
        Vector3 _spawnPosition;
        Quaternion _spawnRotation;

        bool _hasJumped;
        bool _hasDoubleJumped;
        bool _jumping;
        float _jumpTime;
        float _timeSinceJump;
        float _stuckTime;
        bool _touchingSomething;
        float _wheelSpin;
        bool _flipping;
        float _flipTimer;
        Vector2 _flipDir;

        readonly bool[] _wheelHit = new bool[4];
        readonly float[] _wheelCompression = new float[4];

        void Awake()
        {
            Time.fixedDeltaTime = AerialModel.Tick;
            Physics.gravity = new Vector3(0f, -tuning.gravity, 0f);

            _rb = GetComponent<Rigidbody>();
            _input = GetComponent<CarInput>();
            _rb.mass = 180f;
            _rb.linearDamping = 0f;
            _rb.angularDamping = 0f;
            _rb.maxAngularVelocity = AerialModel.MaxAngularSpeed;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.centerOfMass = new Vector3(0f, -0.05f, 0f);

            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;
            Boost = tuning.boostCapacity * 0.33f;
            HoverFuel = tuning.hoverFuelCapacity;
        }

        public void SetSpawn(Vector3 position, Quaternion rotation)
        {
            _spawnPosition = position;
            _spawnRotation = rotation;
        }

        public void ResetCar()
        {
            _rb.position = _spawnPosition;
            _rb.rotation = _spawnRotation;
            transform.SetPositionAndRotation(_spawnPosition, _spawnRotation);
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            _hasJumped = _hasDoubleJumped = _jumping = _flipping = false;
            Hovering = false;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            var input = _input.State;

            if (input.ResetPressed)
            {
                ResetCar();
                _input.ConsumePresses();
                return;
            }

            UpdateSuspension(dt);
            Grounded = WheelContacts >= 3;

            Vector3 up = transform.up;
            Vector3 fwd = transform.forward;
            ForwardSpeed = Vector3.Dot(_rb.linearVelocity, fwd);

            if (input.HoverPressed) Hovering = !Hovering && HoverFuel > 1f;
            if (Hovering && HoverFuel <= 0f) Hovering = false;

            if (Hovering)
            {
                Hover(input, dt);
                if (input.JumpPressed)
                {
                    // Jumping drops out of hover with a strong hop, ready for an aerial.
                    Hovering = false;
                    StartJump(Vector3.up);
                }
            }
            else if (Grounded)
            {
                // Still on the wheels for a few ticks right after a jump: keep the jump state.
                if (!_jumping)
                {
                    _hasJumped = _hasDoubleJumped = _flipping = false;
                    _timeSinceJump = 0f;
                }
                Drive(input, dt);
                if (input.JumpPressed && !_hasJumped) StartJump(up);
            }
            else
            {
                Air(input, dt, up, fwd);
            }

            if (_jumping)
            {
                _jumpTime += dt;
                bool held = input.JumpHeld || _jumpTime < tuning.jumpMinTime;
                if (held && _jumpTime < tuning.jumpMaxTime)
                    _rb.AddForce(up * tuning.jumpHoldAccel, ForceMode.Acceleration);
                else
                    _jumping = false;
            }

            UpdateBoost(input, dt, fwd);
            UpdateHoverFuel(dt);
            if (!Hovering) HoverThrust = Mathf.MoveTowards(HoverThrust, 0f, dt * 4f);
            if (!Hovering) AutoRight(dt);
            ClampSpeed();
            _input.ConsumePresses();
        }

        void UpdateSuspension(float dt)
        {
            int contacts = 0;
            Vector3 down = -transform.up;
            float length = tuning.suspensionRest + tuning.wheelRadius;
            for (int i = 0; i < wheelPoints.Length && i < 4; i++)
            {
                Vector3 origin = transform.TransformPoint(wheelPoints[i]);
                if (Physics.Raycast(origin, down, out var hit, length, groundMask, QueryTriggerInteraction.Ignore)
                    && hit.rigidbody != _rb)
                {
                    contacts++;
                    _wheelHit[i] = true;
                    float compression = length - hit.distance;
                    _wheelCompression[i] = compression;
                    float pointVel = Vector3.Dot(_rb.GetPointVelocity(origin), transform.up);
                    // Per-wheel spring in acceleration terms, so mass upgrades won't detune it.
                    float accel = tuning.springStrength * compression - tuning.springDamping * pointVel;
                    if (accel > 0f)
                        _rb.AddForceAtPosition(transform.up * accel * _rb.mass * 0.25f, origin, ForceMode.Force);
                }
                else
                {
                    _wheelHit[i] = false;
                    _wheelCompression[i] = 0f;
                }
            }
            WheelContacts = contacts;
        }

        void Drive(CarInputState input, float dt)
        {
            Vector3 up = transform.up;
            Vector3 fwd = transform.forward;
            Vector3 right = transform.right;
            Vector3 vel = _rb.linearVelocity;
            float v = Vector3.Dot(vel, fwd);
            float throttle = input.Throttle;

            float accel;
            if (Mathf.Abs(throttle) > 0.01f)
            {
                bool opposing = Mathf.Abs(v) > 0.1f && Mathf.Sign(throttle) != Mathf.Sign(v);
                accel = opposing
                    ? tuning.brakeAccel * Mathf.Sign(throttle)
                    : throttle * tuning.ThrottleAccelAt(v);
            }
            else
            {
                // Coast towards a stop without overshooting.
                accel = -Mathf.Sign(v) * Mathf.Min(tuning.coastDecel, Mathf.Abs(v) / dt);
            }
            _rb.AddForce(fwd * accel, ForceMode.Acceleration);

            // Sideways grip.
            float lateral = Vector3.Dot(vel, right);
            float grip = input.PowerslideHeld ? tuning.powerslideGrip : tuning.lateralGrip;
            float lateralFix = -lateral * Mathf.Min(1f, grip * dt) / dt;
            _rb.AddForce(right * lateralFix, ForceMode.Acceleration);

            // Steering sets the yaw rate from the speed-dependent turning curvature.
            float steer = input.Stick.x;
            float yawRate = steer * tuning.CurvatureAt(v) * v;
            if (input.PowerslideHeld) yawRate *= 1.4f;
            Vector3 w = _rb.angularVelocity;
            w = w - up * Vector3.Dot(w, up) + up * yawRate;
            _rb.angularVelocity = w;
        }

        void StartJump(Vector3 up)
        {
            _rb.linearVelocity += up * tuning.jumpImpulse;
            _jumping = true;
            _jumpTime = 0f;
            _hasJumped = true;
            _timeSinceJump = 0f;
        }

        void Air(CarInputState input, float dt, Vector3 up, Vector3 fwd)
        {
            _timeSinceJump += dt;

            // Second jump, or one jump after driving off a ledge. Flips (dodges) come later.
            bool canAirJump = _hasJumped
                ? !_hasDoubleJumped && _timeSinceJump < tuning.doubleJumpWindow
                : !_hasDoubleJumped;
            if (input.JumpPressed && canAirJump)
            {
                if (input.Stick.magnitude >= tuning.dodgeDeadzone) StartDodge(input.Stick);
                else _rb.linearVelocity += up * tuning.jumpImpulse;
                _hasDoubleJumped = true;
                _jumping = false;
            }

            if (Mathf.Abs(input.Throttle) > 0.01f)
                _rb.AddForce(fwd * (input.Throttle * tuning.airThrottleAccel), ForceMode.Acceleration);

            // Aerial model: work in the car's frame in the game's axis names.
            AirRoll = input.AirRoll;
            Vector3 localW = Quaternion.Inverse(_rb.rotation) * _rb.angularVelocity;
            var w = CarAngularVelocity.FromUnityLocal(localW);
            var controls = input.ToAirControls();
            if (_flipping)
            {
                _flipTimer += dt;
                if (_flipTimer >= tuning.flipTime) _flipping = false;
            }
            if (_flipping)
            {
                // The flip owns the axes it turns; the stick can still steer the others.
                if (Mathf.Abs(_flipDir.y) > 0.1f) controls.Pitch = 0f;
                if (Mathf.Abs(_flipDir.x) > 0.1f) { controls.Roll = 0f; controls.Yaw = 0f; }
                w = AerialModel.ApplyAirControl(w, controls, dt);
                w.Pitch += _flipDir.y * tuning.flipTorquePitch * dt;
                w.Roll += _flipDir.x * tuning.flipTorqueRoll * dt;
                w = AerialModel.ClampAngularSpeed(w);
            }
            else
            {
                w = AerialModel.Step(w, controls, dt);
            }
            _rb.angularVelocity = _rb.rotation * w.ToUnityLocal();
        }

        static Vector3 Flat(Vector3 v, Vector3 fallback)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-4f ? v.normalized : fallback;
        }

        void StartDodge(Vector2 stick)
        {
            // Stick forward = front flip, back = backflip, sideways = side flip.
            _flipDir = stick.normalized;
            Vector3 fwdFlat = Flat(transform.forward, Flat(-transform.up, Vector3.forward));
            Vector3 rightFlat = Vector3.Cross(Vector3.up, fwdFlat);
            float forward = _flipDir.y * (_flipDir.y < 0f ? tuning.dodgeBackwardScale : 1f);
            Vector3 v = _rb.linearVelocity + (fwdFlat * forward + rightFlat * _flipDir.x) * tuning.dodgeImpulse;
            // A flip stops the fall, which is what makes flip resets and dodges feel crisp.
            if (v.y < 0f) v.y = 0f;
            _rb.linearVelocity = v;
            _flipping = true;
            _flipTimer = 0f;
        }

        void Hover(CarInputState input, float dt)
        {
            var t = tuning;
            Vector3 v = _rb.linearVelocity;
            const float probeLift = 0.3f;

            float bob = t.hoverBob * Mathf.Sin(Time.time * 2.3f);
            float lift;
            if (Physics.Raycast(_rb.position + Vector3.up * probeLift, Vector3.down, out var hit,
                    t.hoverRange + probeLift, groundMask, QueryTriggerInteraction.Ignore))
            {
                float height = hit.distance - probeLift;
                float err = t.hoverHeight + bob - height;
                lift = Mathf.Clamp(t.gravity + t.hoverSpring * err - t.hoverDamping * v.y, 0f, t.gravity * 3f);
            }
            else
            {
                // Out of range: thrusters can only slow the fall.
                lift = t.gravity * 0.55f;
            }
            HoverThrust = Mathf.Clamp01(lift / (t.gravity * 2f));
            _rb.AddForce(Vector3.up * lift, ForceMode.Acceleration);

            Vector3 fwdFlat = Flat(transform.forward, Vector3.forward);
            Vector3 rightFlat = Vector3.Cross(Vector3.up, fwdFlat);
            _rb.AddForce(fwdFlat * (input.Throttle * t.hoverAccel), ForceMode.Acceleration);

            Vector3 vh = new Vector3(v.x, 0f, v.z);
            float vf = Vector3.Dot(vh, fwdFlat), vr = Vector3.Dot(vh, rightFlat);
            _rb.AddForce(-fwdFlat * (vf * t.hoverDrag) - rightFlat * (vr * t.hoverLateralDrag), ForceMode.Acceleration);
            float over = vh.magnitude - t.hoverMaxSpeed;
            if (over > 0f && !input.BoostHeld)
                _rb.AddForce(-vh.normalized * (over * 4f), ForceMode.Acceleration);

            // Stay level, lean into throttle and bank into turns, yaw with the stick.
            float steer = input.Stick.x;
            Vector3 desiredUp = Quaternion.AngleAxis(input.Throttle * t.hoverLean, rightFlat) * Vector3.up;
            desiredUp = Quaternion.AngleAxis(-steer * t.hoverBank, fwdFlat) * desiredUp;
            Vector3 level = Vector3.Cross(transform.up, desiredUp) * t.hoverLevelStrength;
            Vector3 targetW = level + Vector3.up * (steer * t.hoverYawRate);
            _rb.angularVelocity = Vector3.Lerp(_rb.angularVelocity, targetW, 1f - Mathf.Exp(-10f * dt));
        }

        void UpdateHoverFuel(float dt)
        {
            if (Hovering)
                HoverFuel = Mathf.Max(0f, HoverFuel - tuning.hoverFuelUsePerSecond * dt);
            else if (Grounded)
                HoverFuel = Mathf.Min(tuning.hoverFuelCapacity, HoverFuel + tuning.hoverFuelRegenPerSecond * dt);
        }

        void UpdateBoost(CarInputState input, float dt, Vector3 fwd)
        {
            Boosting = input.BoostHeld && Boost > 0f;
            if (Boosting)
            {
                float a = Grounded ? tuning.boostAccelGround : tuning.boostAccelAir;
                _rb.AddForce(fwd * a, ForceMode.Acceleration);
                Boost = Mathf.Max(0f, Boost - tuning.boostUsePerSecond * dt);
            }
            else
            {
                Boost = Mathf.Min(tuning.boostCapacity, Boost + tuning.boostRegenPerSecond * dt);
            }
        }

        void AutoRight(float dt)
        {
            // On its roof or side and not moving: tip back onto the wheels.
            bool stuck = !Grounded && _touchingSomething && _rb.linearVelocity.sqrMagnitude < 1f
                         && Vector3.Dot(transform.up, Vector3.up) < 0.5f;
            _stuckTime = stuck ? _stuckTime + dt : 0f;
            if (_stuckTime > 0.6f)
            {
                _rb.AddForce(Vector3.up * 4f, ForceMode.VelocityChange);
                Vector3 axis = Vector3.Cross(transform.up, Vector3.up).normalized;
                if (axis.sqrMagnitude < 0.01f) axis = transform.forward;
                _rb.angularVelocity = axis * 4f;
                _stuckTime = 0f;
            }
        }

        void ClampSpeed()
        {
            Vector3 v = _rb.linearVelocity;
            if (v.sqrMagnitude > tuning.maxSpeed * tuning.maxSpeed)
                _rb.linearVelocity = v.normalized * tuning.maxSpeed;
        }

        void OnCollisionStay(Collision _) => _touchingSomething = true;
        void OnCollisionExit(Collision _) => _touchingSomething = false;

        void LateUpdate()
        {
            if (wheelVisuals == null) return;
            _wheelSpin += ForwardSpeed / Mathf.Max(0.01f, tuning.wheelRadius) * Mathf.Rad2Deg * Time.deltaTime;
            float steerAngle = _input.State.Stick.x * 25f;
            for (int i = 0; i < wheelVisuals.Length && i < wheelPoints.Length; i++)
            {
                var wheel = wheelVisuals[i];
                if (wheel == null) continue;
                float drop = tuning.suspensionRest - (_wheelHit[i] ? _wheelCompression[i] : 0f);
                wheel.localPosition = wheelPoints[i] + Vector3.down * Mathf.Clamp(drop, 0f, tuning.suspensionRest);
                float yaw = i < 2 && Grounded ? steerAngle : 0f;
                wheel.localRotation = Quaternion.Euler(_wheelSpin, yaw, 0f);
            }
        }
    }
}
