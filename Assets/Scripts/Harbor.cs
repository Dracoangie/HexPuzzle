using System.Collections.Generic;
using UnityEngine;

namespace HexPuzzle
{
    // Local -Z leads from the sea gate to the end of the pier.
    public static class Harbor
    {
        public static void Create(CityModels models, Transform grounds, Vector3 gate, Quaternion rotation)
        {
            var pier = new GameObject("Harbor").transform;
            pier.SetParent(grounds, false);
            pier.localPosition = gate;
            pier.localRotation = rotation;

            var timber = new Shape();
            var planks = new Shape();
            var lightWood = new Shape();
            for (int i = 0; i < 13; i++)
            {
                var wood = i % 2 == 0 ? planks : lightWood;
                wood.Box(new Vector3(0, .015f, -.26f - .17f * i), new Vector3(.94f, .09f, .15f));
            }
            for (int i = 0; i < 4; i++)
            for (int side = -1; side <= 1; side += 2)
                timber.Box(new Vector3(side * .45f, -.06f, -.44f - i * .61f), new Vector3(.13f, .56f, .13f));
            models.AddMesh(pier, planks.Mesh("Oak deck"), new Color32(183, 112, 63, 255));
            models.AddMesh(pier, lightWood.Mesh("Pine deck"), new Color32(230, 163, 99, 255));
            models.Decor(pier, "crate_A_big", new Vector3(.2f, .06f, -1.02f), 1.1f, 10);
            models.Decor(pier, "barrel", new Vector3(.18f, .06f, -1.46f), 1.15f);

            var boat = new GameObject("Sailing boat").transform;
            boat.SetParent(pier, false);
            boat.localPosition = new Vector3(-1.27f, -.33f, -2.04f);
            boat.localRotation = Quaternion.Euler(0, -8, 0);
            var hull = new Shape();
            var trim = new Shape();
            var foam = new Shape();
            var rim = new Vector3[] {
                new(-.31f,.32f,.92f), new(.31f,.32f,.92f), new(.45f,.32f,.32f),
                new(.39f,.35f,-.46f), new(0,.47f,-1.12f), new(-.39f,.35f,-.46f), new(-.45f,.32f,.32f)
            };
            for (int i = 0; i < rim.Length; i++)
            {
                var a = rim[i];
                var b = rim[(i + 1) % rim.Length];
                hull.Quad(a, a * .72f - Vector3.up * .25f, b * .72f - Vector3.up * .25f, b);
                trim.Quad(a, b, b * .84f, a * .84f);
                hull.Triangle(Vector3.up * .15f, a * .84f, b * .84f);
                foam.Triangle(Vector3.zero, new Vector3(a.x * 1.14f, 0, a.z), new Vector3(b.x * 1.14f, 0, b.z));
            }
            models.AddMesh(boat, foam.Mesh("Waterline"), new Color32(162, 239, 230, 255));
            timber.Rope(new Vector3(-.45f, .16f, -1.05f), pier.InverseTransformPoint(boat.TransformPoint(rim[1])));
            timber.Rope(new Vector3(-.45f, .16f, -2.27f), pier.InverseTransformPoint(boat.TransformPoint(rim[3])));
            trim.Box(new Vector3(0, .34f, .48f), new Vector3(.78f, .065f, .16f));
            trim.Box(new Vector3(0, .34f, -.43f), new Vector3(.72f, .065f, .16f));
            models.AddMesh(boat, hull.Mesh("Painted hull"), new Color32(40, 100, 145, 255));
            models.AddMesh(boat, trim.Mesh("Gunwale"), new Color32(250, 188, 106, 255));

            var mast = boat.localPosition + Vector3.up * 1.04f;
            timber.Box(mast, new Vector3(.075f, 1.73f, .075f));
            models.AddMesh(pier, timber.Mesh("Pilings and mast"), new Color32(123, 69, 49, 255));
            var canvas = new Shape();
            var top = new Vector3(0, 1.93f, 0);
            var foot = new Vector3(0, .61f, 0);
            var clew = new Vector3(-.68f, .67f, .53f);
            var fold = new Vector3(-.45f, .61f, .08f);
            canvas.Triangle(top, foot, fold);
            canvas.Triangle(top, fold, clew);
            canvas.Triangle(new Vector3(.04f, 1.61f, -.04f), new Vector3(.49f, .67f, -.4f), foot);
            models.AddMesh(boat, canvas.Mesh("Sails"), HudWidgets.Paper);
            var flag = new Shape();
            flag.Triangle(Vector3.up * 2.24f, Vector3.up * 2f, new Vector3(-.39f, 2.13f, .31f));
            models.AddMesh(boat, flag.Mesh("Pennant"), new Color32(247, 73, 65, 255));
        }

        // Separate faces retain flat lighting. Batch all parts of one color together.
        private class Shape
        {
            private readonly List<Vector3> points = new();
            private readonly List<int> indices = new();

            public void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                int i = points.Count;
                points.AddRange(new[] { a, b, c });
                indices.AddRange(new[] { i, i + 1, i + 2 });
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Triangle(a, b, c);
                Triangle(a, c, d);
            }

            public void Rope(Vector3 a, Vector3 b)
            {
                var width = Vector3.Cross(b - a, Vector3.up).normalized * .018f;
                Quad(a - width, a + width, b + width, b - width);
            }

            public void Box(Vector3 center, Vector3 size)
            {
                Vector3 x = Vector3.right * size.x * .5f;
                Vector3 y = Vector3.up * size.y * .5f;
                Vector3 z = Vector3.forward * size.z * .5f;
                void Face(Vector3 offset, Vector3 u, Vector3 v)
                {
                    var p = center + offset;
                    Quad(p-u-v, p+u-v, p+u+v, p-u+v);
                }
                Face(x, y, z); Face(-x, z, y);
                Face(y, z, x); Face(-y, x, z);
                Face(z, x, y); Face(-z, y, x);
            }

            public Mesh Mesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(points);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals();
                return mesh;
            }
        }
    }
}
