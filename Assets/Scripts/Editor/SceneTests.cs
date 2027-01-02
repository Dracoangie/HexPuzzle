using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HexPuzzle.Tests
{
    // The scripts rely on objects placed in the scenes. Catch broken links before pressing Play.
    public class SceneTests
    {
        [TestCase("MainMenu")]
        [TestCase("SampleScene")]
        public void SceneHasNoMissingScriptsOrReferences(string name)
        {
            var scene = EditorSceneManager.OpenPreviewScene($"Assets/Scenes/{name}.unity");
            try
            {
                foreach (var root in scene.GetRootGameObjects())
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                {
                    Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject), child.name);
                    foreach (var script in child.GetComponents<MonoBehaviour>())
                    {
                        if (script.GetType().Namespace == "HexPuzzle") CheckReferences(script);
                        if (script is Button button) CheckEvent(button.onClick, button.name);
                        if (script is Slider slider) CheckEvent(slider.onValueChanged, slider.name);
                    }
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void CheckReferences(MonoBehaviour script)
        {
            var property = new SerializedObject(script).GetIterator();
            while (property.NextVisible(true))
                if (property.propertyType == SerializedPropertyType.ObjectReference)
                    Assert.IsNotNull(property.objectReferenceValue, $"{script.name}: {property.propertyPath}");
        }

        private static void CheckEvent(UnityEventBase action, string name)
        {
            Assert.Greater(action.GetPersistentEventCount(), 0, name);
            for (int i = 0; i < action.GetPersistentEventCount(); i++)
            {
                var target = action.GetPersistentTarget(i);
                Assert.IsNotNull(target, name);
                Assert.IsNotNull(target.GetType().GetMethod(action.GetPersistentMethodName(i)), name);
            }
        }
    }
}
