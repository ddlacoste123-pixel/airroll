// Builds the flat test map at run time: ground with a grid, ramps and a wall to jump from,
// lighting, an original placeholder car (a small hauler with a cargo bed) and the camera.
// Building from code keeps the scene file trivial; real art replaces the primitives later.

using Airroll.CameraRig;
using Airroll.Car;
using Airroll.Dig;
using Airroll.Input;
using UnityEngine;

namespace Airroll.World
{
    public class TestMapBootstrap : MonoBehaviour
    {
        public float groundSize = 300f;
        [Tooltip("Side of the diggable square in the middle of the map, metres.")]
        public float digAreaSize = 128f;
        public Vector3 spawnPosition = new Vector3(0f, 0.5f, 0f);
        [Tooltip("Material every test-map material is copied from, so its shader is kept in builds.")]
        public Material baseMaterial;
        [Tooltip("Material for the diggable ground and dirt clods (shader Airroll/DigTerrain).")]
        public Material terrainMaterial;

        /// <summary>Unity's built-in "Ignore Raycast" layer: the car's wheel rays skip it.</summary>
        const int CarLayer = 2;

        void Awake()
        {
            if (FindAnyObjectByType<CarController>() != null) return;

            if (baseMaterial == null) baseMaterial = Resources.Load<Material>("Airroll/TestMapBase");
            if (terrainMaterial == null) terrainMaterial = Resources.Load<Material>("Airroll/DigTerrain");
            if (terrainMaterial == null)
            {
                var shader = Shader.Find("Airroll/DigTerrain");
                if (shader != null) terrainMaterial = new Material(shader);
            }

            BuildLighting();
            var terrain = BuildGround();
            BuildObstacles();
            var car = BuildCar();
            BuildSpoon(car, terrain);
            BuildCamera(car);

            var hud = gameObject.AddComponent<DebugHud>();
            hud.car = car;
            hud.input = car.GetComponent<CarInput>();
        }

        Material Mat(Color color, float smoothness = 0.3f)
        {
            var m = baseMaterial != null
                ? new Material(baseMaterial)
                : new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.color = color;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            return m;
        }

        void BuildLighting()
        {
            if (FindAnyObjectByType<Light>() == null)
            {
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1.2f;
                sun.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.7f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.45f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.22f, 0.2f);
        }

        DigTerrain BuildGround()
        {
            var grid = GridTexture();

            // Diggable square in the middle.
            var terrainMat = terrainMaterial != null ? new Material(terrainMaterial) : Mat(Color.white, 0.1f);
            terrainMat.mainTexture = grid;
            var terrainGo = new GameObject("Dig Terrain");
            terrainGo.SetActive(false);
            var terrain = terrainGo.AddComponent<DigTerrain>();
            terrain.size = digAreaSize;
            terrain.material = terrainMat;
            terrainGo.SetActive(true); // builds the chunks
            float half = terrain.size * 0.5f;

            // Solid ground all around it, as four slabs so the middle stays open.
            var mat = Mat(new Color(0.47f, 0.52f, 0.29f), 0.08f);
            mat.mainTexture = grid;
            mat.mainTextureScale = new Vector2(groundSize / 4f, groundSize / 4f);
            float outer = groundSize * 0.5f;
            float band = outer - half;
            Slab("Ground north", new Vector3(0f, -0.5f, half + band * 0.5f), new Vector3(groundSize, 1f, band), mat);
            Slab("Ground south", new Vector3(0f, -0.5f, -half - band * 0.5f), new Vector3(groundSize, 1f, band), mat);
            Slab("Ground east", new Vector3(half + band * 0.5f, -0.5f, 0f), new Vector3(band, 1f, terrain.size), mat);
            Slab("Ground west", new Vector3(-half - band * 0.5f, -0.5f, 0f), new Vector3(band, 1f, terrain.size), mat);
            // Bedrock under the dig area, in case anything falls through.
            Slab("Bedrock", new Vector3(0f, -terrain.bedrockDepth - 0.6f, 0f), new Vector3(terrain.size, 1f, terrain.size), mat);

            var clodMesh = GetPrimitiveMesh(PrimitiveType.Cube);
            var clodMat = terrainMaterial != null ? new Material(terrainMaterial) : Mat(terrain.dugSoil, 0.05f);
            clodMat.mainTexture = null;
            DirtParticles.Create(terrainGo.transform, clodMat, clodMesh);
            return terrain;
        }

        static void Slab(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static Mesh GetPrimitiveMesh(PrimitiveType type)
        {
            var tmp = GameObject.CreatePrimitive(type);
            var mesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            DestroyImmediate(tmp);
            return mesh;
        }

        void BuildSpoon(CarController car, DigTerrain terrain)
        {
            var spoon = car.gameObject.AddComponent<SpoonTool>();
            spoon.terrain = terrain;
            spoon.particles = terrain.GetComponentInChildren<DirtParticles>();
            spoon.BuildVisual(Mat(new Color(0.78f, 0.8f, 0.83f), 0.85f), Mat(new Color(0.2f, 0.2f, 0.22f), 0.3f));

            var glow = Mat(new Color(0.3f, 0.9f, 1f), 0.9f);
            if (glow.HasProperty("_EmissionColor"))
            {
                glow.EnableKeyword("_EMISSION");
                glow.SetColor("_EmissionColor", new Color(0.3f, 0.9f, 1f) * 2f);
            }
            car.gameObject.AddComponent<HoverVisuals>().Build(car, glow);
        }

        static Texture2D GridTexture()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            var baseCol = new Color(0.55f, 0.47f, 0.36f);
            var line = new Color(0.4f, 0.33f, 0.25f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, (x < 2 || y < 2) ? line : baseCol);
            tex.Apply();
            return tex;
        }

        void BuildObstacles()
        {
            var rampMat = Mat(new Color(0.85f, 0.55f, 0.2f));
            var wallMat = Mat(new Color(0.5f, 0.55f, 0.6f));

            Ramp("Ramp small", new Vector3(0f, 0f, 25f), 0f, 8f, 6f, 14f, rampMat);
            Ramp("Ramp big", new Vector3(-30f, 0f, 45f), 20f, 10f, 12f, 22f, rampMat);
            Ramp("Ramp side", new Vector3(35f, 0f, 10f), -70f, 6f, 8f, 18f, rampMat);

            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Wall";
            wall.transform.position = new Vector3(0f, 10f, 90f);
            wall.transform.localScale = new Vector3(80f, 20f, 2f);
            wall.GetComponent<Renderer>().sharedMaterial = wallMat;

            // Scattered rocks stand in for the dig sites that come next.
            var rockMat = Mat(new Color(0.35f, 0.33f, 0.32f));
            var rng = new System.Random(7);
            for (int i = 0; i < 14; i++)
            {
                var rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rock.name = "Rock";
                float s = 1f + (float)rng.NextDouble() * 2.5f;
                rock.transform.position = new Vector3(-80f + (float)rng.NextDouble() * 160f, s * 0.3f, -80f + (float)rng.NextDouble() * 60f);
                rock.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 15f);
                rock.transform.localScale = new Vector3(s, s * 0.8f, s * 1.2f);
                rock.GetComponent<Renderer>().sharedMaterial = rockMat;
            }
        }

        void Ramp(string name, Vector3 basePos, float yaw, float width, float height, float length, Material mat)
        {
            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = name;
            float slope = Mathf.Atan2(height, length) * Mathf.Rad2Deg;
            float hyp = Mathf.Sqrt(height * height + length * length);
            var rot = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-slope, 0f, 0f);
            ramp.transform.rotation = rot;
            ramp.transform.localScale = new Vector3(width, 0.5f, hyp);
            // Centre the slab so its low edge meets the ground at basePos.
            ramp.transform.position = basePos + rot * new Vector3(0f, -0.25f, hyp * 0.5f);
            ramp.GetComponent<Renderer>().sharedMaterial = mat;
        }

        CarController BuildCar()
        {
            var root = new GameObject("Player Car");
            root.transform.SetPositionAndRotation(spawnPosition, Quaternion.identity);

            var body = root.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, 0.12f, 0.03f);
            body.size = new Vector3(0.84f, 0.3f, 1.18f);
            var slick = new PhysicsMaterial("Car") { dynamicFriction = 0.1f, staticFriction = 0.1f, bounciness = 0.1f,
                frictionCombine = PhysicsMaterialCombine.Minimum };
            body.sharedMaterial = slick;

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 180f;
            var input = root.AddComponent<CarInput>();
            var car = root.AddComponent<CarController>();

            // Original look: a stubby hauler with a cab up front and an open cargo bed behind.
            var paint = Mat(new Color(0.12f, 0.55f, 0.85f), 0.6f);
            var trim = Mat(new Color(0.12f, 0.12f, 0.14f), 0.2f);
            var glass = Mat(new Color(0.2f, 0.25f, 0.3f), 0.9f);
            var tyre = Mat(new Color(0.08f, 0.08f, 0.08f), 0.1f);
            var accent = Mat(new Color(1f, 0.75f, 0.1f), 0.5f);

            Part(root.transform, "Chassis", new Vector3(0f, 0.08f, 0.03f), new Vector3(0.8f, 0.16f, 1.18f), trim);
            Part(root.transform, "Hood", new Vector3(0f, 0.2f, 0.4f), new Vector3(0.78f, 0.12f, 0.42f), paint);
            Part(root.transform, "Cab", new Vector3(0f, 0.3f, 0.08f), new Vector3(0.72f, 0.28f, 0.3f), paint);
            Part(root.transform, "Windscreen", new Vector3(0f, 0.32f, 0.235f), new Vector3(0.64f, 0.2f, 0.02f), glass);
            Part(root.transform, "Bed floor", new Vector3(0f, 0.18f, -0.33f), new Vector3(0.78f, 0.04f, 0.5f), trim);
            Part(root.transform, "Bed left", new Vector3(-0.38f, 0.26f, -0.33f), new Vector3(0.03f, 0.14f, 0.5f), paint);
            Part(root.transform, "Bed right", new Vector3(0.38f, 0.26f, -0.33f), new Vector3(0.03f, 0.14f, 0.5f), paint);
            Part(root.transform, "Tailgate", new Vector3(0f, 0.26f, -0.575f), new Vector3(0.78f, 0.14f, 0.03f), accent);
            Part(root.transform, "Bumper", new Vector3(0f, 0.12f, 0.62f), new Vector3(0.8f, 0.08f, 0.06f), accent);

            var wheels = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject($"Wheel {i}").transform;
                pivot.SetParent(root.transform, false);
                pivot.localPosition = car.wheelPoints[i] + Vector3.down * car.tuning.suspensionRest;
                var mesh = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                DestroyImmediate(mesh.GetComponent<Collider>());
                mesh.transform.SetParent(pivot, false);
                mesh.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                float d = car.tuning.wheelRadius * 2f;
                mesh.transform.localScale = new Vector3(d, 0.06f, d);
                mesh.GetComponent<Renderer>().sharedMaterial = tyre;
                wheels[i] = pivot;
            }
            car.wheelVisuals = wheels;
            car.groundMask = ~(1 << CarLayer);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = CarLayer;
            car.SetSpawn(spawnPosition, Quaternion.identity);
            return car;
        }

        static void Part(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        void BuildCamera(CarController car)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.Skybox;
            if (!cam.TryGetComponent<ChaseCamera>(out var chase)) chase = cam.gameObject.AddComponent<ChaseCamera>();
            chase.target = car;
        }
    }
}
