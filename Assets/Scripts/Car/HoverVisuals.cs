// Four glowing thruster pads under the car that swell with hover thrust and flicker a little.

using UnityEngine;

namespace Airroll.Car
{
    public class HoverVisuals : MonoBehaviour
    {
        CarController _car;
        Transform[] _pads;
        float _shown;

        public void Build(CarController car, Material glow)
        {
            _car = car;
            _pads = new Transform[car.wheelPoints.Length];
            for (int i = 0; i < _pads.Length; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                DestroyImmediate(go.GetComponent<Collider>());
                go.name = $"Hover pad {i}";
                go.layer = gameObject.layer;
                go.transform.SetParent(transform, false);
                go.transform.localPosition = car.wheelPoints[i] + new Vector3(0f, -0.02f, 0f);
                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = glow;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.SetActive(false);
                _pads[i] = go.transform;
            }
        }

        void LateUpdate()
        {
            if (_car == null || _pads == null) return;
            float target = _car.Hovering ? 0.35f + 0.65f * _car.HoverThrust : 0f;
            _shown = Mathf.MoveTowards(_shown, target, Time.deltaTime * 4f);
            bool on = _shown > 0.01f;
            for (int i = 0; i < _pads.Length; i++)
            {
                var p = _pads[i];
                if (p.gameObject.activeSelf != on) p.gameObject.SetActive(on);
                if (!on) continue;
                float flicker = 1f + 0.08f * Mathf.Sin(Time.time * 41f + i * 1.7f);
                float d = 0.26f * _shown * flicker;
                p.localScale = new Vector3(d, 0.01f + 0.04f * _shown, d);
            }
        }
    }
}
