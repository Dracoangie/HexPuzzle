using NUnit.Framework;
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
