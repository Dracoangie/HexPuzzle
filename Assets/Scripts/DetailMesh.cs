using System.Collections.Generic;
using UnityEngine;

namespace HexPuzzle
{
    // One dynamic mesh for all the colored shapes in an effect.
    internal abstract class DetailMesh
    {
        private readonly Mesh mesh = new() { name = "Town details" };
        private readonly List<Vector3> vertices = new(200);
        private readonly List<Color> colors = new(200);
        private readonly List<int> triangles = new(300);
        protected static readonly Color Gold = new(1, .63f, .065f);
        protected static readonly Color Light = new(1, .92f, .48f);
        protected static readonly Vector3 Up = Vector3.up;
        protected static readonly Vector3 Right = Vector3.right;
        protected static readonly Vector3 Rise = new(0, .74f, .67f);

        protected DetailMesh(Transform root, Material material)
        {
            var detail = new GameObject("Details", typeof(MeshFilter), typeof(MeshRenderer));
            detail.transform.SetParent(root, false);
            mesh.MarkDynamic();
            detail.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = detail.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Clear() => mesh.Clear();
        public void Dispose() => Object.Destroy(mesh);

        protected void Begin()
        {
            Clear();
            vertices.Clear();
            colors.Clear();
            triangles.Clear();
        }

        protected void End()
        {
            if (vertices.Count == 0) return;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
        }

        protected void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for (int j = 0; j < 4; j++) colors.Add(color);
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
            triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
        }

        protected void Patch(Vector3 p, Vector3 x, Vector3 y, Color color)
            => Quad(p - x - y, p + x - y, p + x + y, p - x + y, color);

        protected void Spark(Vector3 p, float size)
        {
            Patch(p, Right * size, Rise * (.22f * size), Gold);
            Patch(p, Right * (.22f * size), Rise * size, Light);
        }
    }
}
