// One particle system for every clod of dirt the spoon throws up. Clods pop out, tumble,
// and shrink away to nothing, so dug material quietly disappears. A single system with
// Emit() keeps this to one draw call and no per-clod objects.

using UnityEngine;

namespace Airroll.Dig
{
    [RequireComponent(typeof(ParticleSystem))]
    public class DirtParticles : MonoBehaviour
    {
        public int maxParticles = 1500;
        ParticleSystem _ps;
        ParticleSystem.EmitParams _emit;

        public static DirtParticles Create(Transform parent, Material material, Mesh clodMesh)
        {
            var go = new GameObject("Dirt Particles");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 1.6f;
            main.maxParticles = 1500;
            main.startSize3D = false;
            main.startRotation3D = true;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;

            // Hold full size, then shrink smoothly to nothing.
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            var curve = new AnimationCurve(
                new Keyframe(0f, 0.6f, 0f, 4f),
                new Keyframe(0.15f, 1f),
                new Keyframe(0.55f, 0.9f),
                new Keyframe(1f, 0f));
            sol.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-6f, 6f);
            rot.y = new ParticleSystem.MinMaxCurve(-6f, 6f);
            rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);

            var col = ps.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.mode = ParticleSystemCollisionMode.Collision3D;
            col.quality = ParticleSystemCollisionQuality.Medium;
            col.dampen = 0.55f;
            col.bounce = 0.25f;
            col.radiusScale = 0.5f;
            // Clods land on the ground, not on the car.
            col.collidesWith = ~(1 << 2);

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = clodMesh;
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.alignment = ParticleSystemRenderSpace.World;

            ps.Play();
            var dp = go.AddComponent<DirtParticles>();
            dp._ps = ps;
            return dp;
        }

        void Awake()
        {
            _ps = GetComponent<ParticleSystem>();
        }

        public void Emit(Vector3 position, Vector3 velocity, float size, float lifetime, Color color)
        {
            _emit.position = position;
            _emit.velocity = velocity;
            _emit.startSize = size;
            _emit.startLifetime = lifetime;
            _emit.startColor = color;
            _emit.rotation3D = new Vector3(Random.value * 360f, Random.value * 360f, Random.value * 360f);
            _ps.Emit(_emit, 1);
        }
    }
}
