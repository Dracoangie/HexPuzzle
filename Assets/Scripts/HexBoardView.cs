using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HexPuzzle
{
    [RequireComponent(typeof(Camera))]
    public class HexBoardView : MonoBehaviour
    {
        [SerializeField, Min(0)] private int radius = 3;
        [SerializeField] private Color normal = new Color32(246, 245, 232, 255);
        [SerializeField] private Color selected = new Color32(255, 182, 79, 255);
        [SerializeField] private Color neighbor = new Color32(104, 210, 192, 255);

        private const float TileScale = 0.94f;
        private static readonly float Width = Mathf.Sqrt(3f);
        private readonly List<(HexCell cell, SpriteRenderer tile)> tiles = new();
        private Camera boardCamera;
        private Sprite sprite;
        private float lastAspect;

        private void Start()
        {
            boardCamera = GetComponent<Camera>();
            sprite = CreateHexSprite();
            foreach (var cell in HexBoard.Create(radius))
            {
                var tile = new GameObject($"Cell ({cell.Q}, {cell.R})").AddComponent<SpriteRenderer>();
                tile.transform.SetParent(transform, false);
                tile.transform.localPosition = new Vector3(Width * (cell.Q + cell.R * 0.5f), 1.5f * cell.R, 10f);
                tile.transform.localScale = Vector3.one * TileScale;
                tile.sprite = sprite;
                tile.color = normal;
                tiles.Add((cell, tile));
            }
            FitCamera();
        }

        private void FitCamera()
        {
            lastAspect = boardCamera.aspect;
            float halfWidth = Width * (radius + 0.5f);
            float halfHeight = 1.5f * radius + 1f;
            boardCamera.orthographicSize = 1.1f * Mathf.Max(halfHeight, halfWidth / lastAspect);
        }

        private void Update()
        {
            if (lastAspect != boardCamera.aspect)
                FitCamera();

            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame)
                return;

            Vector2 point = boardCamera.ScreenToWorldPoint(pointer.position.ReadValue());
            foreach (var (cell, tile) in tiles)
            {
                Vector2 offset = point - (Vector2)tile.transform.position;
                float x = Mathf.Abs(offset.x);
                float y = Mathf.Abs(offset.y);
                // Check the vertical sides and the four sloping edges.
                if (x <= TileScale * Width / 2 && y + x / Width <= TileScale)
                {
                    Select(cell);
                    return;
                }
            }
            Select(null);
        }

        private void Select(HexCell? selection)
        {
            foreach (var (cell, tile) in tiles)
            {
                tile.color = normal;
                if (selection is not HexCell current)
                    continue;

                if (cell.Q == current.Q && cell.R == current.R)
                    tile.color = selected;
                else if (cell.IsNeighbor(current))
                    tile.color = neighbor;
            }
        }

        private static Sprite CreateHexSprite()
        {
            // Share a single unit-radius hexagon across all cells.
            var texture = Texture2D.whiteTexture;
            float size = texture.width;
            var shape = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, size / 2);
            var corners = new Vector2[6];
            for (int i = 0; i < corners.Length; i++)
            {
                float angle = i * Mathf.PI / 3;
                var direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                corners[i] = (Vector2.one + direction) * (size / 2);
            }
            shape.OverrideGeometry(corners, new ushort[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5 });
            return shape;
        }

        private void OnDestroy()
        {
            Destroy(sprite);
        }
    }
}
