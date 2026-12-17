using System.Collections.Generic;
using UnityEngine;

namespace HexPuzzle
{
    // Each building variant uses a single mesh shared across all matching plots.
    public class CityModels
    {
        private readonly Material material;
        private readonly MaterialPropertyBlock properties = new();
        private static readonly Color Cream = new Color32(255, 242, 207, 255);
        private static readonly Color Ink = new Color32(34, 53, 78, 255);
        private static readonly Color Red = new Color32(221, 65, 47, 255);
        private static readonly Color Glass = new Color32(93, 204, 229, 255);

        private readonly Dictionary<(char, bool), Mesh> shapes = new();
        private readonly Dictionary<PrimitiveType, Mesh> primitives = new();
        private readonly List<Color> colors = new();
        private readonly Texture2D palette = new(32, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        private readonly Material buildingMaterial;
        private Mesh borders;

        public CityModels(Material material)
        {
            this.material = material;
            buildingMaterial = new Material(material);
            buildingMaterial.SetTexture("_BaseMap", palette);
            buildingMaterial.SetColor("_BaseColor", Color.white);
            buildingMaterial.SetFloat("_Smoothness", .18f);
        }

        public void Paint(Renderer renderer, Color color)
        {
            renderer.sharedMaterial = material;
            properties.SetColor("_BaseColor", color);
            properties.SetFloat("_Smoothness", 0.18f);
            renderer.SetPropertyBlock(properties);
        }

        private Mesh Primitive(PrimitiveType type)
        {
            if (primitives.TryGetValue(type, out var mesh)) return mesh;
            var sample = GameObject.CreatePrimitive(type);
            mesh = sample.GetComponent<MeshFilter>().sharedMesh;
            sample.SetActive(false);
            Object.Destroy(sample);
            primitives.Add(type, mesh);
            return mesh;
        }

        public void DrawBorders(Transform board, List<Matrix4x4> edges)
        {
            if (edges.Count == 0) return;
            var segments = new CombineInstance[edges.Count];
            var cube = Primitive(PrimitiveType.Cube);
            for (int i = 0; i < edges.Count; i++)
                segments[i] = new CombineInstance { mesh = cube, transform = edges[i] };
            borders = new Mesh { name = "District borders" };
            borders.CombineMeshes(segments);
            borders.UploadMeshData(true);
            board.gameObject.AddComponent<MeshFilter>().sharedMesh = borders;
            Paint(board.gameObject.AddComponent<MeshRenderer>(), new Color32(30, 45, 70, 255));
        }

        public GameObject Build(Transform tile, char type, bool fixedPlot, GameObject model = null)
        {
            if (type == CityPuzzle.Empty)
            {
                if (model != null) model.SetActive(false);
                return model;
            }

            if (!shapes.TryGetValue((type, fixedPlot), out var mesh))
            {
                mesh = CreateMesh(type, fixedPlot);
                shapes.Add((type, fixedPlot), mesh);
            }

            if (model == null)
            {
                model = new GameObject("Building", typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
                model.transform.SetParent(tile, false);
                model.GetComponent<MeshRenderer>().sharedMaterial = buildingMaterial;
            }
            model.transform.localPosition = Vector3.up * (fixedPlot ? .24f : .23f);
            model.GetComponent<MeshFilter>().sharedMesh = mesh;
            var box = model.GetComponent<BoxCollider>();
            box.center = mesh.bounds.center;
            box.size = mesh.bounds.size;
            model.SetActive(true);
            return model;
        }

        // A single texture coordinate per part samples its color from the palette.
        private readonly List<CombineInstance> parts = new();
        private readonly List<Vector2> uv = new();

        private void Part(Color color, Vector3 position, Vector3 size,
            PrimitiveType shape = PrimitiveType.Cube, float roll = 0, float pitch = 0)
        {
            var mesh = Primitive(shape);
            parts.Add(new CombineInstance
            {
                mesh = mesh,
                transform = Matrix4x4.TRS(position, Quaternion.Euler(pitch, 0, roll), size)
            });
            int index = colors.IndexOf(color);
            if (index < 0)
            {
                index = colors.Count;
                colors.Add(color);
                palette.SetPixel(index, 0, color);
            }
            var sample = new Vector2((index + .5f) / palette.width, .5f);
            for (int i = 0; i < mesh.vertexCount; i++) uv.Add(sample);
        }

        private Mesh CreateMesh(char type, bool fixedPlot)
        {
            parts.Clear();
            uv.Clear();
            if (fixedPlot)
            {
                Part(Ink, Vector3.zero, new Vector3(1.34f, .035f, 1.34f), PrimitiveType.Cylinder);
                Part(Cream, Vector3.up * .04f, new Vector3(1.22f, .015f, 1.22f), PrimitiveType.Cylinder);
            }

            switch (type)
            {
                case 'H':
                    Part(Cream, new(0, .3f, 0), new(.82f, .54f, .72f));
                    Part(Ink, new(-.14f, .24f, -.37f), new(.2f, .39f, .04f));
                    Part(Glass, new(.17f, .35f, -.37f), new(.23f, .21f, .04f));
                    Part(Cream, new(0, .55f, 0), new(.57f, .57f, .71f), roll: 45);
                    for (int side = -1; side <= 1; side += 2)
                        Part(Red, new(.23f * side, .77f, 0), new(.7f, .1f, .88f), roll: -45 * side);
                    Part(Cream, new(.26f, .82f, .18f), new(.14f, .39f, .14f));
                    break;
                case 'P':
                    Tree(new(-.18f, 0, .12f), 1f);
                    Tree(new(.29f, 0, -.16f), .7f);
                    break;
                case 'S':
                    Part(Cream, new(0, .3f, 0), new(.96f, .53f, .72f));
                    Part(Ink, new(0, .28f, -.37f), new(.78f, .4f, .04f));
                    Part(new Color32(255, 171, 49, 255), new(0, .61f, 0), new(1.04f, .1f, .82f));
                    for (int i = -3; i <= 3; i++)
                        Part(i % 2 == 0 ? Cream : Red, new(i * .15f, .53f, -.46f),
                            new(.15f, .13f, .35f), pitch: -20);
                    break;
                case 'O':
                    Part(Ink, new(0, .62f, 0), new(.68f, 1.2f, .66f));
                    for (int i = 0; i < 4; i++)
                        Part(Glass, new(0, .29f + i * .24f, 0), new(.7f, .14f, .68f));
                    Part(Cream, new(0, 1.24f, 0), new(.77f, .08f, .75f));
                    break;
            }
            var mesh = new Mesh { name = $"Building {type}" };
            mesh.CombineMeshes(parts.ToArray());
            mesh.SetUVs(0, uv);
            mesh.UploadMeshData(true);
            palette.Apply(false);
            return mesh;
        }

        public void Dispose()
        {
            foreach (var mesh in shapes.Values) Object.Destroy(mesh);
            Object.Destroy(borders);
            Object.Destroy(buildingMaterial);
            Object.Destroy(palette);
        }

        private void Tree(Vector3 offset, float scale)
        {
            Part(new Color32(129, 72, 43, 255), offset + Vector3.up * .28f * scale,
                new Vector3(.16f, .49f, .16f) * scale);
            Part(new Color32(25, 148, 79, 255), offset + Vector3.up * .73f * scale,
                new Vector3(.7f, .84f, .7f) * scale, PrimitiveType.Sphere);
        }
    }
}
