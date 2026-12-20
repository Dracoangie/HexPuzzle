using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HexPuzzle.Tests
{
    public class CityArtTests
    {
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
