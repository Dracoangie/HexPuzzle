using NUnit.Framework;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HexPuzzle.Tests
{
    public class CityArtTests
    {
        [Test]
        public void IslandKitProvidesPlayablePlotsAndBuildings()
        {
            var kit = Resources.Load<IslandKit>("IslandKit");
            Assert.IsNotNull(kit);
            Assert.IsNotNull(kit.plot.ground);
            Assert.IsNotNull(kit.plot.input);
            Assert.IsNotNull(kit.plot.anchor);
            Assert.IsNotNull(kit.plot.fixedAnchor);
            Assert.IsNotNull(kit.plot.fixedBase);
            Assert.IsNotNull(kit.plot.GetComponent<MeshCollider>().sharedMesh);
            foreach (char type in CityPuzzle.Buildings)
            {
                var prefab = kit.Building(type);
                Assert.IsNotNull(prefab.GetComponentInChildren<Collider>(), prefab.name);
                Assert.IsNotNull(prefab.GetComponentInChildren<MeshRenderer>(), prefab.name);
            }
            Assert.IsNotNull(kit.windmill.GetComponentInChildren<Windmill>());
            Assert.IsEmpty(kit.castle.GetComponentsInChildren<Collider>());
            Assert.IsEmpty(kit.harbor.GetComponentsInChildren<Collider>());
        }

        [TestCase("Toon")]
        [TestCase("Outline")]
        public void MaterialUsesSupportedShader(string name)
        {
            var material = Resources.Load<Material>(name);
            Assert.AreEqual("HexPuzzle/" + name, material.shader.name);
            Assert.IsTrue(material.shader.isSupported);
            Assert.IsFalse(ShaderUtil.ShaderHasError(material.shader));
        }

        [Test]
        public void RiversideTrailsStayOnPlotEdges()
        {
            var level = AssetDatabase.LoadAssetAtPath<CityLevel>("Assets/Levels/New Beginnings.asset");
            var puzzle = new CityPuzzle(level);
            float halfWidth = Mathf.Sqrt(3f) / 2;
            var centers = puzzle.Cells.Select(cell =>
                new Vector3(halfWidth * (2 * cell.Q + cell.R), 0, -1.5f * cell.R)).ToList();
            var trails = new Meadow(centers, puzzle, true).Trails;

            // Scan the inner hexagon of every plot, leaving a narrow band for the road.
            foreach (var center in centers)
            for (int x = -17; x <= 17; x++)
            for (int z = -20; z <= 20; z++)
            {
                var offset = new Vector3(x, 0, z) * .04f;
                float edge = Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.x) * .5f + Mathf.Abs(offset.z) * halfWidth);
                if (edge < halfWidth - .16f && trails.Contains(center + offset, 0))
                    Assert.Fail($"Trail enters plot at {center + offset}");
            }

            Assert.IsTrue(trails.Contains(new Vector3(0, 0, 4.5f), 0)); // Castle
            Assert.IsTrue(trails.Contains(new Vector3(-halfWidth, 0, .1f), 0)); // Bridge
            Assert.IsTrue(trails.Contains(new Vector3(-2 * halfWidth, 0, -2), 0)); // Lane
            Assert.IsTrue(trails.Contains(new Vector3(halfWidth / 2, 0, -3.75f), 0)); // Harbor
        }

        [Test]
        public void TrailClearanceLeavesOpeningsWithoutJoiningSeparatePaths()
        {
            var trails = new TrailMap();
            trails.Add(new() { Vector3.left, Vector3.right }, .15f);
            trails.Add(new() { Vector3.left + Vector3.forward, Vector3.right + Vector3.forward }, .12f);
            Assert.IsTrue(trails.Contains(Vector3.zero, 0));
            Assert.IsTrue(trails.Contains(Vector3.forward, 0));
            Assert.IsFalse(trails.Contains(Vector3.forward * .5f, .05f));
            Assert.IsFalse(trails.Contains(Vector3.forward * .2f, 0));
            Assert.IsTrue(trails.Contains(Vector3.forward * .2f, .1f));
        }

        [Test]
        public void KayKitModelsHaveOutlineDirections()
        {
            var models = Resources.LoadAll<GameObject>("KayKit");
            Assert.IsNotEmpty(models);
            foreach (var model in models)
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                Assert.AreEqual(3, mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord2), mesh.name);
                // The second material draws the same geometry again for the outline.
                Assert.AreEqual(1, mesh.subMeshCount, mesh.name);
            }
        }
    }
}
