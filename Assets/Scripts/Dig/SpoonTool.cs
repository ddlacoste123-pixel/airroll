// The starter digging tool: a big spoon on the front of the car. Hold Dig to lower it; when
// its bowl goes under the surface it carves the ground, flicks up clods of dirt that shrink
// away, pulls back on the car a little, and rumbles the controller in proportion to how much
// it is digging. Bigger tools later only change the numbers in SpoonStats.

using System;
using Airroll.Car;
using Airroll.Feel;
using Airroll.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Airroll.Dig
{
    [Serializable]
    public class SpoonStats
    {
        public string displayName = "Spoon";
        [Tooltip("Radius of the hole the bowl cuts, metres.")]
        public float radius = 0.32f;
        [Tooltip("How fast the bowl cuts down, metres per second at full speed.")]
        public float digSpeed = 2.4f;
        [Tooltip("Fraction of digSpeed available while standing still.")]
        public float stillDigFactor = 0.35f;
        [Tooltip("Arm length from the bumper pivot to the middle of the bowl, metres.")]
        public float armLength = 0.72f;
        [Tooltip("How far the lowered bowl reaches below the car's wheels, metres.")]
        public float reach = 0.12f;
        [Tooltip("Pull-back on the car per cubic metre per second dug (m/s^2).")]
        public float resistance = 14f;
        public float maxResistance = 5f;
    }

    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(CarController))]
    public class SpoonTool : MonoBehaviour
    {
        public SpoonStats stats = new SpoonStats();
        public DigTerrain terrain;
        public DirtParticles particles;

        [Header("Mount")]
        public Vector3 pivotLocal = new Vector3(0f, 0.16f, 0.6f);
        [Tooltip("Arm angle when raised (negative = bowl up), degrees.")]
        public float raisedAngle = -28f;

        [Header("Feel")]
        public float armSpring = 320f;
        public float armDamping = 20f;
        [Tooltip("Clods spawned per cubic metre dug.")]
        public float clodsPerCubicMetre = 1400f;
        public int maxClodsPerTick = 6;
        public bool rumble = true;

        /// <summary>0..1: how hard the spoon is digging right now (for HUD, audio, camera).</summary>
        public float DigIntensity { get; private set; }
        /// <summary>Cubic metres dug with this tool.</summary>
        public float TotalDug { get; private set; }
        public bool Lowered { get; private set; }

        Transform _pivot;
        Rigidbody _rb;
        CarController _car;
        CarInput _input;
        float _angle;
        float _angleVel;
        float _clodBudget;
        float _rumbleLow, _rumbleHigh;
        bool _rumbling;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _car = GetComponent<CarController>();
            _input = GetComponent<CarInput>();
            _angle = raisedAngle;
        }

        void Start()
        {
            if (terrain == null) terrain = FindAnyObjectByType<DigTerrain>();
        }

        /// <summary>Build the spoon's look out of primitives. Real art replaces this later.</summary>
        public void BuildVisual(Material metal, Material handle)
        {
            _pivot = new GameObject("Spoon").transform;
            _pivot.SetParent(transform, false);
            _pivot.localPosition = pivotLocal;
            _pivot.localRotation = Quaternion.Euler(raisedAngle, 0f, 0f);

            var bracket = Prim(PrimitiveType.Cube, _pivot, new Vector3(0f, 0f, 0f), new Vector3(0.22f, 0.07f, 0.07f), handle);
            bracket.name = "Bracket";

            var stick = Prim(PrimitiveType.Cylinder, _pivot, new Vector3(0f, 0f, stats.armLength * 0.45f),
                new Vector3(0.05f, stats.armLength * 0.45f, 0.05f), handle);
            stick.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            stick.name = "Handle";

            float bowl = stats.radius * 2f;
            var cup = Prim(PrimitiveType.Sphere, _pivot, new Vector3(0f, -0.02f, stats.armLength),
                new Vector3(bowl * 0.95f, bowl * 0.28f, bowl * 1.2f), metal);
            cup.name = "Bowl";
            var rim = Prim(PrimitiveType.Sphere, _pivot, new Vector3(0f, 0.015f, stats.armLength),
                new Vector3(bowl * 0.8f, bowl * 0.12f, bowl * 1.02f), handle);
            rim.name = "Bowl inside";
        }

        static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            DestroyImmediate(go.GetComponent<Collider>());
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go;
        }

        /// <summary>Arm angle that puts the bowl <c>reach</c> below the wheels' contact plane.</summary>
        float LoweredAngle()
        {
            var t = _car.tuning;
            // Car origin sits roughly (rest - sag + radius) above the ground; aim below that.
            float groundBelowPivot = pivotLocal.y + t.suspensionRest + t.wheelRadius - 0.07f;
            float drop = groundBelowPivot + stats.reach;
            float s = Mathf.Clamp(drop / stats.armLength, -0.95f, 0.95f);
            return Mathf.Asin(s) * Mathf.Rad2Deg;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            var input = _input.State;
            Lowered = input.DigHeld && !_car.Hovering;

            // Springy arm: snaps down with a little overshoot, which reads as weight.
            float target = Lowered ? LoweredAngle() : raisedAngle;
            float accel = armSpring * (target - _angle) - armDamping * _angleVel;
            _angleVel += accel * dt;
            _angle += _angleVel * dt;

            float intensity = 0f;
            if (terrain != null && Lowered)
                intensity = DigStep(dt);

            DigIntensity = Mathf.Lerp(DigIntensity, intensity, 1f - Mathf.Exp(-12f * dt));
        }

        float DigStep(float dt)
        {
            Vector3 pivotWorld = transform.TransformPoint(pivotLocal);
            Quaternion armRot = transform.rotation * Quaternion.Euler(_angle, 0f, 0f);
            Vector3 tip = pivotWorld + armRot * new Vector3(0f, 0f, stats.armLength);
            // The bowl's cutting point is its underside.
            Vector3 cut = tip - transform.up * (stats.radius * 0.25f);

            float surface = terrain.SampleHeight(cut);
            if (float.IsNegativeInfinity(surface) || cut.y >= surface) return 0f;

            float speed = Vector3.ProjectOnPlane(_rb.linearVelocity, Vector3.up).magnitude;
            float speedFactor = Mathf.Lerp(stats.stillDigFactor, 1f, Mathf.Clamp01(speed / 6f));
            float removed = terrain.Dig(cut, stats.radius, cut.y, stats.digSpeed * speedFactor * dt);
            if (removed <= 0f) return 0f;
            terrain.Flush();
            TotalDug += removed;

            float rate = removed / dt; // m^3 per second
            float intensity = Mathf.Clamp01(rate / 0.12f);

            // Drag the car back a little: digging should feel like it bites.
            Vector3 v = _rb.linearVelocity;
            if (v.sqrMagnitude > 0.01f)
            {
                float pull = Mathf.Min(stats.maxResistance, rate * stats.resistance);
                _rb.AddForce(-v.normalized * pull, ForceMode.Acceleration);
            }
            // And dip the nose slightly as the bowl bites.
            _rb.AddForceAtPosition(-transform.up * (intensity * 1.5f * _rb.mass), tip, ForceMode.Force);

            SpawnClods(cut, removed, v);
            CameraShake.AtLeast(0.22f + 0.25f * intensity);
            return intensity;
        }

        void SpawnClods(Vector3 at, float removed, Vector3 carVel)
        {
            if (particles == null) return;
            _clodBudget += removed * clodsPerCubicMetre;
            int n = Mathf.Min(maxClodsPerTick, (int)_clodBudget);
            _clodBudget -= n;
            if (_clodBudget > maxClodsPerTick) _clodBudget = maxClodsPerTick;

            Vector3 fwd = transform.forward;
            float depth = Mathf.Max(0f, -at.y);
            Color baseCol = Color.Lerp(terrain.dugSoil, terrain.deepSoil, Mathf.Clamp01(depth / terrain.bedrockDepth));
            for (int i = 0; i < n; i++)
            {
                // Flicked up and forward over the bowl, carried along with the car.
                Vector3 spray = Vector3.up * UnityEngine.Random.Range(1.6f, 3.2f)
                                + fwd * UnityEngine.Random.Range(0.3f, 1.4f)
                                + UnityEngine.Random.insideUnitSphere * 0.9f;
                Vector3 p = at + Vector3.up * 0.08f + UnityEngine.Random.insideUnitSphere * stats.radius * 0.5f;
                float size = UnityEngine.Random.Range(0.045f, 0.11f);
                Color c = baseCol * UnityEngine.Random.Range(0.8f, 1.15f);
                c.a = 1f;
                particles.Emit(p, carVel * 0.7f + spray, size, UnityEngine.Random.Range(0.6f, 1.1f), c);
            }
        }

        void LateUpdate()
        {
            if (_pivot != null)
            {
                // Tiny judder while biting into the ground.
                float jitter = DigIntensity * Mathf.Sin(Time.time * 70f) * 1.5f;
                _pivot.localRotation = Quaternion.Euler(_angle + jitter, 0f, 0f);
            }
            UpdateRumble();
        }

        void UpdateRumble()
        {
            var pad = Gamepad.current;
            if (pad == null || !rumble || !_input.UsingGamepad)
            {
                StopRumble();
                return;
            }
            float k = 1f - Mathf.Exp(-15f * Time.deltaTime);
            _rumbleLow = Mathf.Lerp(_rumbleLow, DigIntensity * 0.55f, k);
            _rumbleHigh = Mathf.Lerp(_rumbleHigh, DigIntensity * 0.25f + (Lowered ? 0.02f : 0f), k);
            if (_rumbleLow < 0.01f && _rumbleHigh < 0.01f)
            {
                StopRumble();
                return;
            }
            pad.SetMotorSpeeds(_rumbleLow, _rumbleHigh);
            _rumbling = true;
        }

        void StopRumble()
        {
            if (!_rumbling) return;
            Gamepad.current?.SetMotorSpeeds(0f, 0f);
            _rumbling = false;
            _rumbleLow = _rumbleHigh = 0f;
        }

        void OnDisable() => StopRumble();
        void OnApplicationFocus(bool focus) { if (!focus) StopRumble(); }
    }
}
