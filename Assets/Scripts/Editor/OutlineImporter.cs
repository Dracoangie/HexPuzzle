using UnityEditor;
using UnityEngine;

namespace HexPuzzle.Editor
{
    // Keep the original flat normals for lighting. Weld the outline directions
    // across hard edges and UV seams once, while Unity imports the model.
    public class OutlineImporter : AssetPostprocessor
    {
        private void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith("Assets/Resources/KayKit/")) return;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                CityModels.SetOutlineNormals(filter.sharedMesh);
        }
    }
}
