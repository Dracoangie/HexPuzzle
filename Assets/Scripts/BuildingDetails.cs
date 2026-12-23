using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace HexPuzzle
{
    // One small reusable mesh per building, without particle objects or colliders.
    internal sealed class BuildingDetails
    {
        private readonly Mesh mesh = new() { name = "Town details" };
        private readonly List<Vector3> vertices = new(200);
        private readonly List<Color> colors = new(200);
        private readonly List<int> triangles = new(300);
        private readonly Transform model;
        private readonly float phase;
        private static readonly Color Gold = new(1, .63f, .065f);
        private static readonly Color Light = new(1, .92f, .48f);
        private static readonly Vector3 Up = Vector3.up;
        private static readonly Vector3 Right = Vector3.right;
        private static readonly Vector3 Rise = new(0, .74f, .67f);
        private float time, power;

        public BuildingDetails(Transform root, Material material, float offset)
        {
            phase = offset;
            model = root.Find("Model");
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

        public void Draw(char type, float amount, float age, float pulse)
        {
            if (mesh.vertexCount != 0) mesh.Clear();
            if (amount == 0 && pulse == 1) return;
            vertices.Clear();
            colors.Clear();
            triangles.Clear();
            time = Time.time + phase;
            power = amount;
            if (pulse < 1) Activate(pulse);
            switch (type)
            {
                case 'H': House(); break;
                case 'P': Grove(); break;
                case 'S': Market(); break;
                case 'O': Flour(); break;
                case 'C': Church(age); break;
            }
            if (vertices.Count == 0) return;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for (int j = 0; j < 4; j++) colors.Add(color);
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
            triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
        }

        private void Patch(Vector3 p, Vector3 x, Vector3 y, Color color)
            => Quad(p - x - y, p + x - y, p + x + y, p - x + y, color);

        private void Spark(Vector3 p, float size)
        {
            Patch(p, Right * size, Rise * (.22f * size), Gold);
            Patch(p, Right * (.22f * size), Rise * size, Light);
        }

        private void Activate(float t)
        {
            float radius = Lerp(.3f, .84f, 1 - (1 - t) * (1 - t));
            float inner = radius - .065f * (1 - t);
            Color ring = Gold;
            ring.a = .86f * (1 - t * t);
            Vector3 center = Up * .035f;
            Vector3 previous = Right;
            for (int i = 1; i <= 24; i++)
            {
                float a = i * PI / 12;
                Vector3 edge = new(Cos(a), 0, Sin(a));
                Quad(center + previous * inner, center + edge * inner,
                    center + edge * radius, center + previous * radius, ring);
                previous = edge;
            }
            for (int i = 0; i < 4; i++)
            {
                float a = phase + i * PI / 2;
                Spark(new Vector3(.65f * Cos(a), .22f + t * .76f, .65f * Sin(a)),
                    .091f * Sin(PI * t));
            }
        }

        // Window and chimney anchors use the original KayKit mesh coordinates.
        private Vector3 Local(float x, float y, float z) =>
            model.localPosition + model.localRotation * Vector3.Scale(new Vector3(x,y,z), model.localScale);

        private void Window(float x, float y, float z, bool side = false)
        {
            Vector3 across = model.localRotation * (side ? Vector3.forward : Right);
            Color warm = Light;
            warm.a = power * (.9f + .08f * Sin(3 * time));
            Patch(Local(x,y,z), across * .043f, Up * .057f, warm);
        }

        private void House()
        {
            Window(0, .51f, .348f);
            Window(.264f, .205f, -.095f, true);
            Window(.264f, .205f, .105f, true);
            Vector3 chimney = Local(0, .93f, -.35f);
            for (int i = 0; i < 3; i++)
            {
                float t = Repeat(time * .52f + i / 3f, 1);
                Vector3 p = chimney + Up * (.04f + .58f * t) + Right * (.19f * t + .04f * Sin(t * 7));
                float size = .036f + .04f * t;
                Color smoke = new(.94f, .93f, .85f, .58f * power * Sin(PI * t));
                Patch(p, Right * size, Up * size, smoke);
                Patch(p + Up * size, Right * size, Vector3.forward * size, smoke);
            }
            float ember = Repeat(time, 6);
            if (ember < .7f) Spark(chimney + Up * ember * .48f, .04f * power * Sin(PI * ember / .7f));
        }

        private void Grove()
        {
            float t = Repeat(time, 4) / 2;
            if (t < 1)
            {
                Vector3 leaf = new(.43f + .15f * Sin(t * 9), .77f * (1 - t), -.32f + .12f * Cos(t * 9));
                float size = .055f * power * Sin(t * PI);
                Patch(leaf, new Vector3(1,.4f,0) * size, Rise * (.55f * size), new Color(.7f,.88f,.09f));
            }
            Birds(1, .78f);
        }

        private void Market()
        {
            float t = Repeat(time, 5.5f);
            if (t >= 1) return;
            Vector3 p = Up * (.84f + t * .42f);
            float size = .098f * power * Sin(t * PI);
            Vector3 x = Right * size * (.16f + .84f * Abs(Cos(t * 8)));
            Patch(p, x, Rise * size, Gold);
            Patch(p, x * .45f, Rise * size * .72f, Light);
        }

        private void Flour()
        {
            for (int i = 0; i < 3; i++)
            {
                float t = Repeat(time + .22f * i, 4.5f);
                if (t >= 1) continue;
                Vector3 p = new(.28f + t * .34f, .22f + .28f * t, -.32f);
                float size = .035f * power * Sin(PI * t);
                Patch(p, Right * size, Rise * size, new Color(1,.95f,.72f,.8f));
            }
        }

        private void Church(float age)
        {
            Window(0, .54f, .58f);
            Window(.5f, .165f, .14f, true);
            Window(.5f, .165f, -.28f, true);
            float t = Clamp01(age / 1.65f);
            float angle = 38 * Sin(6 * PI * t) * (1 - .5f * t);
            Quaternion tilt = model.localRotation * Quaternion.Euler(0, 0, angle);
            Vector3 x = tilt * Right * .068f * power;
            Vector3 down = tilt * Vector3.down * .12f * power;
            Vector3 pivot = Local(0, .85f, .59f);
            Quad(pivot - x * .48f, pivot + x * .48f, pivot + down + x, pivot + down - x, Gold);
            Patch(pivot + down, x * 1.17f, down * .13f, Light);
            Patch(pivot + down * 1.24f, x * .23f, down * .14f, Gold);
            float sparkle = Repeat(time, 3.8f);
            if (sparkle < 1) Spark(new Vector3(.32f, 1.03f + sparkle * .26f, -.28f),
                .067f * power * Sin(PI * sparkle));
            Birds(2, 1.15f);
        }

        private void Birds(int count, float height)
        {
            for (int i = 0; i < count; i++)
            {
                float t = Repeat(time - i * .24f, 19) / 1.6f;
                if (t >= 1) continue;
                Vector3 p = new(t - .45f, height + .6f * t + .12f * i, -.14f);
                float size = .09f * power * Sin(t * PI);
                Vector3 wing = Rise * (.5f + .61f * Sin(t * 36)) * size;
                for (int side = -1; side <= 1; side += 2)
                    Quad(p, p + wing + Right * (side * size), p + Right * (side * size * .36f),
                        p - Rise * size * .3f, Color.white);
            }
        }
    }
}
