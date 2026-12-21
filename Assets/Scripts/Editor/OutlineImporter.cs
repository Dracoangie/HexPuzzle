using System.Collections.Generic;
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
            {
                var mesh = filter.sharedMesh;
                var vertices = mesh.vertices;
                var normals = mesh.normals;
                var sums = new Dictionary<Vector3, Vector3>();
                for (int i = 0; i < vertices.Length; i++)
                {
                    sums.TryGetValue(vertices[i], out var sum);
                    sums[vertices[i]] = sum + normals[i];
                }
                for (int i = 0; i < vertices.Length; i++)
                    normals[i] = sums[vertices[i]].normalized;
                mesh.SetUVs(2, normals);
            }
        }
    }
}
