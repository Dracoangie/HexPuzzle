using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HexPuzzle
{
    [RequireComponent(typeof(Camera))]
    public class HexBoardView : MonoBehaviour
    {
        [SerializeField, Min(0)] private int radius = 3;
        [SerializeField] private Material tileMaterial = null;
        [SerializeField] private Color normal = new Color32(246, 245, 232, 255);
        [SerializeField] private Color selected = new Color32(255, 182, 79, 255);
        [SerializeField] private Color neighbor = new Color32(104, 210, 192, 255);

        private readonly Dictionary<Collider, HexCell> cells = new();
        private readonly List<(HexCell cell, MeshRenderer tile)> tiles = new();
        private Camera boardCamera;
        private Transform board;
        private Mesh mesh;
        private MaterialPropertyBlock properties;
        private float lastAspect;

        private void Start()
        {
            boardCamera = GetComponent<Camera>();
            board = new GameObject("Hex Board").transform;
            mesh = HexTileMesh.Create();
            properties = new MaterialPropertyBlock();
            properties.SetFloat("_Smoothness", 0.22f);

            foreach (var cell in HexBoard.Create(radius))
            {
                var tile = new GameObject($"Cell ({cell.Q}, {cell.R})");
                tile.transform.SetParent(board, false);
                float x = Mathf.Sqrt(3f) * (cell.Q + cell.R * 0.5f);
                tile.transform.localPosition = new Vector3(x, 0, 1.5f * cell.R);
                tile.AddComponent<MeshFilter>().sharedMesh = mesh;
                var surface = tile.AddComponent<MeshRenderer>();
                surface.sharedMaterial = tileMaterial;
                var collider = tile.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                cells.Add(collider, cell);
                tiles.Add((cell, surface));
            }

            Select(null);
            FitCamera();
        }

        private void FitCamera()
        {
            lastAspect = boardCamera.aspect;
            transform.position = -transform.forward * (10f + 2f * radius);

            // Measure the board along the camera axes, leaving room for the tile edges.
            float halfWidth = 0;
            float halfHeight = 0;
            foreach (var (_, tile) in tiles)
            {
                Vector3 center = transform.InverseTransformPoint(tile.transform.position);
                halfWidth = Mathf.Max(halfWidth, Mathf.Abs(center.x) + 1f);
                halfHeight = Mathf.Max(halfHeight, Mathf.Abs(center.y) + 1f);
            }
            boardCamera.orthographicSize = 1.08f * Mathf.Max(halfHeight, halfWidth / lastAspect);
        }

        private void Update()
        {
            if (lastAspect != boardCamera.aspect)
                FitCamera();

            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame)
                return;

            Ray ray = boardCamera.ScreenPointToRay(pointer.position.ReadValue());
            if (Physics.Raycast(ray, out var hit) && cells.TryGetValue(hit.collider, out var cell))
                Select(cell);
            else
                Select(null);
        }

        private void Select(HexCell? selection)
        {
            foreach (var (cell, tile) in tiles)
            {
                Color color = normal;
                if (selection is HexCell current)
                {
                    if (cell.Q == current.Q && cell.R == current.R)
                        color = selected;
                    else if (cell.IsNeighbor(current))
                        color = neighbor;
                }
                properties.SetColor("_BaseColor", color);
                tile.SetPropertyBlock(properties);
            }
        }

        private void OnDestroy()
        {
            if (board != null)
                Destroy(board.gameObject);
            Destroy(mesh);
        }
    }
}
