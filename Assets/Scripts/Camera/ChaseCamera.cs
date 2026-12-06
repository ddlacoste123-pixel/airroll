// Car camera with game-style defaults: sits behind and above the car, following its heading
// on the flat. Values are in metres (the game's defaults are 270 uu distance, 100 uu height,
// 110 FOV, -3 angle).

using Airroll.Car;
using Airroll.Feel;
using UnityEngine;

namespace Airroll.CameraRig
{
    [RequireComponent(typeof(Camera))]
    public class ChaseCamera : MonoBehaviour
    {
        public CarController target;
        public float distance = 2.7f;
        public float height = 1.0f;
        public float fieldOfView = 110f;
        [Tooltip("Degrees; negative tilts the view down.")]
        public float angle = -3f;
        [Tooltip("How quickly the camera swings round behind the car.")]
        public float followStiffness = 6f;

        Vector3 _heading = Vector3.forward;

        void Start()
        {
            GetComponent<Camera>().fieldOfView = Camera.HorizontalToVerticalFieldOfView(fieldOfView, GetComponent<Camera>().aspect);
            GetComponent<Camera>().nearClipPlane = 0.05f;
            if (target != null) _heading = Flat(target.transform.forward, Vector3.forward);
        }

        static Vector3 Flat(Vector3 v, Vector3 fallback)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0025f ? v.normalized : fallback;
        }

        void LateUpdate()
        {
            if (target == null) return;
            var cam = GetComponent<Camera>();
            cam.fieldOfView = Camera.HorizontalToVerticalFieldOfView(fieldOfView, cam.aspect);

            Vector3 desired = Flat(target.transform.forward, _heading);
            float t = 1f - Mathf.Exp(-followStiffness * Time.deltaTime);
            _heading = Vector3.Slerp(_heading, desired, t).normalized;

            Vector3 pivot = target.transform.position;
            transform.position = pivot - _heading * distance + Vector3.up * height;
            Quaternion look = Quaternion.LookRotation(pivot + Vector3.up * (height * 0.55f) - transform.position, Vector3.up);
            var shake = CameraShake.Sample(Time.deltaTime);
            transform.rotation = look * Quaternion.Euler(-angle, 0f, shake.w);
            transform.position += transform.right * shake.x + transform.up * shake.y;
        }
    }
}
