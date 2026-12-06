// Tiny trauma-based camera shake. Anything can add trauma; the camera reads the offset.

using UnityEngine;

namespace Airroll.Feel
{
    public static class CameraShake
    {
        static float _trauma;
        static float _time;

        /// <summary>Add shake, 0..1. Shake strength is trauma squared, so small hits stay subtle.</summary>
        public static void Add(float amount) => _trauma = Mathf.Clamp01(_trauma + amount);

        /// <summary>Keep shake at least at this level while something continuous happens.</summary>
        public static void AtLeast(float amount) => _trauma = Mathf.Max(_trauma, Mathf.Clamp01(amount));

        /// <summary>Advance and return (position offset, roll degrees) for this frame.</summary>
        public static Vector4 Sample(float dt, float maxOffset = 0.06f, float maxRoll = 1.2f)
        {
            _time += dt * 22f;
            float s = _trauma * _trauma;
            _trauma = Mathf.Max(0f, _trauma - dt * 1.6f);
            if (s <= 0f) return Vector4.zero;
            float n(float seed) => Mathf.PerlinNoise(seed, _time) * 2f - 1f;
            return new Vector4(n(1.3f) * maxOffset * s, n(7.1f) * maxOffset * s, 0f, n(13.7f) * maxRoll * s);
        }
    }
}
