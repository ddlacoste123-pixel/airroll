using Airroll.Dig;
using NUnit.Framework;
using UnityEngine;

namespace Airroll.Tests
{
    public class DigTerrainTests
    {
        GameObject _go;
        DigTerrain _t;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("dig test");
            _go.SetActive(false);
            _t = _go.AddComponent<DigTerrain>();
            _t.size = 8f;
            _t.cellSize = 0.25f;
            _t.chunkCells = 8;
            _t.EnsureBuilt();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        [Test]
        public void StartsFlat()
        {
            Assert.AreEqual(0f, _t.SampleHeight(new Vector3(1.1f, 0f, -0.7f)), 1e-5f);
            Assert.IsTrue(float.IsNegativeInfinity(_t.SampleHeight(new Vector3(100f, 0f, 0f))));
        }

        [Test]
        public void DigLowersGroundAndReportsVolume()
        {
            float removed = _t.Dig(Vector3.zero, 0.5f, -0.3f, 1f);
            Assert.Greater(removed, 0f);
            Assert.AreEqual(-0.3f, _t.SampleHeight(Vector3.zero), 1e-4f);
            Assert.AreEqual(0f, _t.SampleHeight(new Vector3(2f, 0f, 2f)), 1e-5f, "far away is untouched");
            Assert.AreEqual(removed, _t.TotalDug, 1e-5f);
        }

        [Test]
        public void DigIsRateLimited()
        {
            _t.Dig(Vector3.zero, 0.5f, -1f, 0.1f);
            Assert.AreEqual(-0.1f, _t.SampleHeight(Vector3.zero), 1e-4f);
        }

        [Test]
        public void DiggingAboveTheGroundDoesNothingAndNeverRaises()
        {
            _t.Dig(Vector3.zero, 0.5f, -0.4f, 1f);
            float removed = _t.Dig(Vector3.zero, 0.5f, 0.5f, 1f);
            Assert.AreEqual(0f, removed, 1e-6f);
            Assert.AreEqual(-0.4f, _t.SampleHeight(Vector3.zero), 1e-4f);
        }

        [Test]
        public void StopsAtBedrock()
        {
            _t.Dig(Vector3.zero, 0.5f, -100f, 100f);
            Assert.AreEqual(-_t.bedrockDepth, _t.SampleHeight(Vector3.zero), 1e-4f);
        }
    }
}
