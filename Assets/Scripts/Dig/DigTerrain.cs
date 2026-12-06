// Diggable ground: a height grid split into small chunks. Digging lowers heights, and only the
// chunks it touched rebuild their mesh and collider, so holes stay forever and cost nothing
// once dug. Heights only ever go down (towards bedrock).

using System.Collections.Generic;
using UnityEngine;

namespace Airroll.Dig
{
    public class DigTerrain : MonoBehaviour
    {
        [Tooltip("Side length of the diggable square, in metres.")]
        public float size = 128f;
        [Tooltip("Grid spacing in metres. Smaller = rounder holes, more vertices.")]
        public float cellSize = 0.25f;
        [Tooltip("Cells per chunk side. Each chunk is one mesh and one collider.")]
        public int chunkCells = 32;
        [Tooltip("Lowest the ground can be dug, in metres below the surface.")]
        public float bedrockDepth = 4f;
        [Tooltip("Depth at which the soil colour is fully the dug-out colour.")]
        public float colourDepth = 0.6f;
        public Color topsoil = new Color(0.47f, 0.52f, 0.29f);
        public Color dugSoil = new Color(0.36f, 0.24f, 0.15f);
        public Color deepSoil = new Color(0.22f, 0.15f, 0.1f);
        public Material material;

        public int VerticesPerSide { get; private set; }
        public float TotalDug { get; private set; }

        float[] _heights;
        int _cells;
        int _chunksPerSide;
        Chunk[] _chunks;
        readonly HashSet<int> _dirty = new HashSet<int>();
        readonly List<int> _dirtyList = new List<int>();
        Vector3 _origin;

        class Chunk
        {
            public int Cx, Cz;
            public Mesh Mesh;
            public MeshCollider Collider;
            public Vector3[] Vertices;
            public Vector3[] Normals;
            public Color[] Colors;
        }

        void Awake() => EnsureBuilt();

        /// <summary>Build the grid and chunks if not done yet (Awake does this in play mode).</summary>
        public void EnsureBuilt()
        {
            if (_heights != null) return;
            _cells = Mathf.Max(chunkCells, Mathf.RoundToInt(size / cellSize / chunkCells) * chunkCells);
            size = _cells * cellSize;
            VerticesPerSide = _cells + 1;
            _chunksPerSide = _cells / chunkCells;
            _heights = new float[VerticesPerSide * VerticesPerSide];
            _origin = transform.position - new Vector3(size * 0.5f, 0f, size * 0.5f);

            int vps = chunkCells + 1;
            var triangles = new int[chunkCells * chunkCells * 6];
            int t = 0;
            for (int z = 0; z < chunkCells; z++)
            {
                for (int x = 0; x < chunkCells; x++)
                {
                    int i = z * vps + x;
                    triangles[t++] = i;
                    triangles[t++] = i + vps;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + vps;
                    triangles[t++] = i + vps + 1;
                }
            }

            _chunks = new Chunk[_chunksPerSide * _chunksPerSide];
            for (int cz = 0; cz < _chunksPerSide; cz++)
            {
                for (int cx = 0; cx < _chunksPerSide; cx++)
                {
                    var c = new Chunk
                    {
                        Cx = cx,
                        Cz = cz,
                        Vertices = new Vector3[vps * vps],
                        Normals = new Vector3[vps * vps],
                        Colors = new Color[vps * vps],
                    };
                    var uvs = new Vector2[vps * vps];
                    for (int z = 0; z < vps; z++)
                    {
                        for (int x = 0; x < vps; x++)
                        {
                            float lx = (cx * chunkCells + x) * cellSize;
                            float lz = (cz * chunkCells + z) * cellSize;
                            int i = z * vps + x;
                            c.Vertices[i] = new Vector3(lx, 0f, lz);
                            uvs[i] = new Vector2(lx / 4f, lz / 4f);
                        }
                    }

                    c.Mesh = new Mesh { name = $"Dig chunk {cx},{cz}" };
                    c.Mesh.MarkDynamic();
                    c.Mesh.vertices = c.Vertices;
                    c.Mesh.uv = uvs;
                    c.Mesh.triangles = triangles;

                    var go = new GameObject(c.Mesh.name);
                    go.transform.SetParent(transform, false);
                    go.transform.position = _origin;
                    go.layer = gameObject.layer;
                    go.AddComponent<MeshFilter>().sharedMesh = c.Mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = material;
                    c.Collider = go.AddComponent<MeshCollider>();

                    _chunks[cz * _chunksPerSide + cx] = c;
                    RebuildChunk(c, true);
                }
            }
        }

        int Index(int x, int z) => z * VerticesPerSide + x;

        public bool Contains(Vector3 world)
        {
            float lx = world.x - _origin.x, lz = world.z - _origin.z;
            return lx >= 0f && lz >= 0f && lx <= size && lz <= size;
        }

        /// <summary>Ground height at a world position (bilinear), or -infinity outside.</summary>
        public float SampleHeight(Vector3 world)
        {
            if (_heights == null || !Contains(world)) return float.NegativeInfinity;
            float fx = (world.x - _origin.x) / cellSize;
            float fz = (world.z - _origin.z) / cellSize;
            int x0 = Mathf.Min((int)fx, _cells - 1);
            int z0 = Mathf.Min((int)fz, _cells - 1);
            float tx = fx - x0, tz = fz - z0;
            float h00 = _heights[Index(x0, z0)];
            float h10 = _heights[Index(x0 + 1, z0)];
            float h01 = _heights[Index(x0, z0 + 1)];
            float h11 = _heights[Index(x0 + 1, z0 + 1)];
            return _origin.y + Mathf.Lerp(Mathf.Lerp(h00, h10, tx), Mathf.Lerp(h01, h11, tx), tz);
        }

        /// <summary>
        /// Carve a bowl centred on <paramref name="center"/> (x/z) whose bottom sits at
        /// <paramref name="floorY"/>, lowering each point by at most <paramref name="maxStep"/>.
        /// Returns the volume removed in cubic metres.
        /// </summary>
        public float Dig(Vector3 center, float radius, float floorY, float maxStep)
        {
            if (_heights == null || maxStep <= 0f) return 0f;
            float floor = Mathf.Max(floorY - _origin.y, -bedrockDepth);
            float lx = center.x - _origin.x, lz = center.z - _origin.z;
            int minX = Mathf.Max(0, Mathf.FloorToInt((lx - radius) / cellSize));
            int maxX = Mathf.Min(_cells, Mathf.CeilToInt((lx + radius) / cellSize));
            int minZ = Mathf.Max(0, Mathf.FloorToInt((lz - radius) / cellSize));
            int maxZ = Mathf.Min(_cells, Mathf.CeilToInt((lz + radius) / cellSize));
            float r2 = radius * radius;
            float cellArea = cellSize * cellSize;
            float removed = 0f;

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = x * cellSize - lx, dz = z * cellSize - lz;
                    float d2 = dx * dx + dz * dz;
                    if (d2 > r2) continue;
                    float d = Mathf.Sqrt(d2) / radius;
                    // Bowl: deepest in the middle, rising to the rim.
                    float target = Mathf.Max(floor + d * d * radius * 0.8f, -bedrockDepth);
                    int i = Index(x, z);
                    float h = _heights[i];
                    if (h <= target) continue;
                    float step = maxStep * (1f - 0.5f * d);
                    float nh = Mathf.Max(target, h - step);
                    removed += (h - nh) * cellArea;
                    _heights[i] = nh;
                    MarkDirty(x, z);
                }
            }
            TotalDug += removed;
            return removed;
        }

        void MarkDirty(int x, int z)
        {
            // A vertex on a chunk edge also belongs to the neighbour; its normals reach one
            // vertex further, so mark every chunk within one vertex.
            int cx0 = Mathf.Max(0, (x - 1) / chunkCells);
            int cx1 = Mathf.Min(_chunksPerSide - 1, (x + 1) / chunkCells);
            int cz0 = Mathf.Max(0, (z - 1) / chunkCells);
            int cz1 = Mathf.Min(_chunksPerSide - 1, (z + 1) / chunkCells);
            for (int cz = cz0; cz <= cz1; cz++)
                for (int cx = cx0; cx <= cx1; cx++)
                    _dirty.Add(cz * _chunksPerSide + cx);
        }

        /// <summary>Rebuild meshes and colliders of every chunk changed since the last call.</summary>
        public void Flush()
        {
            if (_dirty.Count == 0) return;
            _dirtyList.Clear();
            _dirtyList.AddRange(_dirty);
            _dirty.Clear();
            foreach (int i in _dirtyList) RebuildChunk(_chunks[i], false);
        }

        void LateUpdate() => Flush();

        float H(int x, int z)
        {
            x = Mathf.Clamp(x, 0, _cells);
            z = Mathf.Clamp(z, 0, _cells);
            return _heights[Index(x, z)];
        }

        void RebuildChunk(Chunk c, bool first)
        {
            int vps = chunkCells + 1;
            float inv2 = 1f / (2f * cellSize);
            for (int z = 0; z < vps; z++)
            {
                int gz = c.Cz * chunkCells + z;
                for (int x = 0; x < vps; x++)
                {
                    int gx = c.Cx * chunkCells + x;
                    int i = z * vps + x;
                    float h = _heights[Index(gx, gz)];
                    c.Vertices[i].y = h;
                    // Normals from the global grid, so chunk seams match.
                    float sx = (H(gx + 1, gz) - H(gx - 1, gz)) * inv2;
                    float sz = (H(gx, gz + 1) - H(gx, gz - 1)) * inv2;
                    c.Normals[i] = new Vector3(-sx, 1f, -sz).normalized;
                    float depth = -h;
                    c.Colors[i] = depth <= 0.001f
                        ? topsoil
                        : depth < colourDepth
                            ? Color.Lerp(topsoil, dugSoil, Mathf.SmoothStep(0f, 1f, depth / colourDepth))
                            : Color.Lerp(dugSoil, deepSoil, Mathf.Clamp01((depth - colourDepth) / bedrockDepth));
                }
            }
            c.Mesh.vertices = c.Vertices;
            c.Mesh.normals = c.Normals;
            c.Mesh.colors = c.Colors;
            c.Mesh.RecalculateBounds();
            // Reassigning makes PhysX re-cook just this chunk.
            c.Collider.sharedMesh = null;
            c.Collider.sharedMesh = c.Mesh;
        }
    }
}
