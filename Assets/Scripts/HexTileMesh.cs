using System.Collections.Generic;
using UnityEngine;

namespace HexPuzzle
{
    public static class HexTileMesh
    {
        public static Mesh Create()
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var top = new Vector3[6];
            var rim = new Vector3[6];
            var bottom = new Vector3[6];

            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3;
                var direction = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                top[i] = direction * 0.88f + Vector3.up * 0.2f;
                rim[i] = direction * 0.95f + Vector3.up * 0.13f;
                bottom[i] = direction * 0.95f - Vector3.up * 0.2f;
            }

            // Separate vertices keep the lighting flat on each face.
            void AddFace(params Vector3[] corners)
            {
                int start = vertices.Count;
                vertices.AddRange(corners);
                for (int i = 1; i < corners.Length - 1; i++)
                {
                    triangles.Add(start);
                    triangles.Add(start + i);
                    triangles.Add(start + i + 1);
                }
            }

            AddFace(top);
            for (int i = 0; i < 6; i++)
            {
                int next = (i + 1) % 6;
                AddFace(top[i], rim[i], rim[next], top[next]);
                AddFace(rim[i], bottom[i], bottom[next], rim[next]);
            }
            System.Array.Reverse(bottom);
            AddFace(bottom);

            var mesh = new Mesh { name = "Beveled Hex Tile" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
