using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HexPuzzle.Tests
{
    public class CityArtTests
    {
        private static GameObject Prefab(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{name}.prefab");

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
            Assert.IsEmpty(Prefab("Castle").GetComponentsInChildren<Collider>());
            Assert.IsEmpty(Prefab("Harbor").GetComponentsInChildren<Collider>());
        }

        [Test]
        public void MastAndSailsMoveWithTheBoat()
        {
            var harbor = Prefab("Harbor").transform;
            var boat = harbor.Find("Sailing boat");
            Assert.IsNotNull(boat.Find("Mast"));
            Assert.IsNotNull(boat.Find("Sails"));
            Assert.IsNotNull(harbor.Find("Pilings"));
        }

        [Test]
        public void HarborAndFootbridgeHaveOutlineDirections()
        {
            var kit = Resources.Load<IslandKit>("IslandKit");
            foreach (var renderer in Prefab("Harbor").GetComponentsInChildren<MeshRenderer>())
            {
                if (renderer.name == "Waterline") continue;
                CollectionAssert.Contains(renderer.sharedMaterials, kit.outline, renderer.name);
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual(3, mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord2), renderer.name);
            }

            var bridge = Meadow.BuildBridge();
            try
            {
                Assert.AreEqual(3, bridge.GetVertexAttributeDimension(VertexAttribute.TexCoord2));
            }
            finally
            {
                Object.DestroyImmediate(bridge);
            }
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
        public void BuildingDetailsShaderIsAvailable()
        {
            var shader = Resources.Load<Shader>("Details");
            Assert.AreEqual("HexPuzzle/Details", shader.name);
            Assert.IsTrue(shader.isSupported);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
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
