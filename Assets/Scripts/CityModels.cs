using System.Collections.Generic;
using UnityEngine;

namespace HexPuzzle
{
    // Each building variant uses a single mesh shared across all matching plots.
    public class CityModels
    {
        private readonly Material material;
        private readonly MaterialPropertyBlock properties = new();
        private readonly Material scenery;
        private readonly Material[] modelLayers;
        private readonly Material tile;
        private readonly Dictionary<char, Mesh> buildings = new();
        private readonly Dictionary<PrimitiveType, Mesh> primitives = new();
        private Mesh borders, shore;

        public CityModels(Material material)
        {
            this.material = material;
            scenery = new Material(material);
            scenery.SetTexture("_BaseMap", Resources.Load<Texture2D>("KayKit/hexagons_medieval"));
            scenery.SetColor("_BaseColor", Color.white);
            var outline = Resources.Load<Material>("Outline");
            modelLayers = new[] { scenery, outline };
            tile = new Material(material);
            tile.EnableKeyword("_HEX_RIM");
            tile.SetColor("_Ink", outline.GetColor("_Ink"));
            tile.SetFloat("_Width", outline.GetFloat("_Width"));
            buildings['H'] = LoadMesh("building_home_A_red");
            buildings['P'] = LoadMesh("trees_A_medium");
            buildings['S'] = LoadMesh("building_market_yellow");
            buildings['O'] = LoadMesh("building_castle_blue");
        }

        private static Mesh LoadMesh(string name) =>
            Resources.Load<GameObject>("KayKit/" + name).GetComponentInChildren<MeshFilter>().sharedMesh;

        public Transform Decor(Transform parent, string name, Vector3 position, float scale, float yaw = 0)
        {
            var item = Object.Instantiate(Resources.Load<GameObject>("KayKit/" + name), parent).transform;
            item.localPosition = position;
            item.localRotation = Quaternion.Euler(0, yaw, 0);
            item.localScale = Vector3.one * scale;
            foreach (var renderer in item.GetComponentsInChildren<MeshRenderer>())
                renderer.sharedMaterials = modelLayers;
            return item;
        }

        public void PaintTile(Renderer renderer, Color color)
        {
            renderer.sharedMaterial = tile;
            Tint(renderer, color);
        }

        private void Paint(Renderer renderer, Color color)
        {
            renderer.sharedMaterial = material;
            Tint(renderer, color);
        }

        private void Tint(Renderer renderer, Color color)
        {
            properties.SetColor("_BaseColor", color);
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
            Paint(board.gameObject.AddComponent<MeshRenderer>(), new Color32(91, 73, 97, 255));
        }

        // A single silhouette shared by the sand and the shallow water around the island.
        public void AddShore(Transform island, List<Vector3> centers, float radius, float height)
        {
            var hex = HexTileMesh.Create();
            var pieces = new CombineInstance[centers.Count];
            for (int i = 0; i < centers.Count; i++)
                pieces[i] = new CombineInstance
                {
                    mesh = hex,
                    transform = Matrix4x4.TRS(centers[i], Quaternion.identity, new Vector3(radius, .72f, radius))
                };
            shore = new Mesh { name = "Shore" };
            shore.CombineMeshes(pieces);
            shore.UploadMeshData(true);
            Object.Destroy(hex);

            void Layer(string name, Color color, float y, float scale)
            {
                var layer = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                layer.transform.SetParent(island, false);
                layer.transform.localPosition = Vector3.up * y;
                layer.transform.localScale = new Vector3(scale, 1, scale);
                layer.GetComponent<MeshFilter>().sharedMesh = shore;
                var renderer = layer.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Paint(renderer, color);
            }
            Layer("Sand", new Color32(236, 184, 116, 255), height, 1);
            Layer("Foam", new Color32(184, 242, 231, 255), height - .14f, 1.045f);
        }

        public GameObject Build(Transform tile, char type, bool fixedPlot, GameObject model = null)
        {
            if (type == CityPuzzle.Empty)
            {
                if (model != null) model.SetActive(false);
                return model;
            }

            if (model == null)
            {
                model = new GameObject("Building", typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
                model.transform.SetParent(tile, false);
                model.GetComponent<MeshRenderer>().sharedMaterials = modelLayers;
                if (fixedPlot)
                {
                    var basePlate = new GameObject("Fixed plot").transform;
                    basePlate.SetParent(tile, false);
                    basePlate.localPosition = Vector3.up * .23f;
                    basePlate.localScale = new Vector3(1.43f, .045f, 1.43f);
                    basePlate.gameObject.AddComponent<MeshFilter>().sharedMesh = Primitive(PrimitiveType.Cylinder);
                    Paint(basePlate.gameObject.AddComponent<MeshRenderer>(), HudWidgets.Paper);
                }
            }

            var mesh = buildings[type];
            float size = type switch { 'H' => 1.24f, 'P' => .74f, 'S' => .76f, _ => .39f };
            model.transform.localPosition = Vector3.up * (fixedPlot ? .28f : .205f);
            model.transform.localScale = Vector3.one * size;
            model.transform.localRotation = Quaternion.Euler(0, 160, 0);
            model.GetComponent<MeshFilter>().sharedMesh = mesh;
            var box = model.GetComponent<BoxCollider>();
            box.center = mesh.bounds.center;
            box.size = mesh.bounds.size;
            model.SetActive(true);
            return model;
        }

        public void Dispose()
        {
            Object.Destroy(borders);
            Object.Destroy(shore);
            Object.Destroy(scenery);
            Object.Destroy(tile);
        }
    }
}
