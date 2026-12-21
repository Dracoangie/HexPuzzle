using System.Collections.Generic;
using UnityEngine;

namespace HexPuzzle
{
    // Only the terrain and outer walls depend on the level layout.
    public class CityModels
    {
        public readonly IslandKit Kit = Resources.Load<IslandKit>("IslandKit");
        private readonly MaterialPropertyBlock properties = new();
        private readonly Material tile, landscape;
        private readonly List<Mesh> islandMeshes = new();
        private Texture2D trails;

        public CityModels(Material material)
        {
            tile = new Material(material);
            tile.EnableKeyword("_HEX_RIM");
            landscape = new Material(material);
            landscape.EnableKeyword("_LANDSCAPE");
        }

        public void SetTrails(TrailMap map)
        {
            trails = map.Bake();
            tile.SetTexture("_Trails", trails);
            tile.SetFloat("_TrailScale", 1f / TrailMap.WorldSize);
        }

        public void PaintTile(Renderer renderer, Color color)
        {
            renderer.sharedMaterial = tile;
            properties.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(properties);
        }

        public void AddMesh(Transform parent, Mesh mesh, params Material[] materials)
        {
            var item = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(parent, false);
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            item.GetComponent<MeshRenderer>().sharedMaterials = materials.Length == 0 ? new[] { landscape } : materials;
            mesh.UploadMeshData(true);
            islandMeshes.Add(mesh);
        }

        public void Ramparts(Transform parent, List<Matrix4x4> sections)
        {
            var wall = Kit.wall;
            var pieces = new CombineInstance[sections.Count];
            var directions = new List<Vector3>();
            wall.GetUVs(2, directions);
            var ink = new List<Vector3>(directions.Count * sections.Count);
            for (int i = 0; i < sections.Count; i++)
            {
                pieces[i] = new CombineInstance { mesh = wall, transform = sections[i] };
                // CombineMeshes transforms normals but treats outline directions as UVs.
                var normalMatrix = sections[i].inverse.transpose;
                foreach (var direction in directions) ink.Add(normalMatrix.MultiplyVector(direction).normalized);
            }
            var mesh = new Mesh { name = "Ramparts", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(pieces);
            mesh.SetUVs(2, ink);
            AddMesh(parent, mesh, Kit.scenery, Kit.outline);
        }

        public void Dispose()
        {
            Object.Destroy(landscape);
            Object.Destroy(tile);
            Object.Destroy(trails);
            foreach (var mesh in islandMeshes) Object.Destroy(mesh);
        }
    }
}
