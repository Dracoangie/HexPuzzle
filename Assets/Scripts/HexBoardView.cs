using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HexPuzzle
{
    [RequireComponent(typeof(Camera))]
    public class HexBoardView : MonoBehaviour
    {
        [SerializeField] private CityLevel level = null;
        [SerializeField] private Material tileMaterial = null;
        [SerializeField, Range(30, 80)] private float tilt = 55;

        private Camera boardCamera;
        private Lagoon lagoon;
        private CityGame game;
        private CityPuzzle Puzzle => game.Puzzle;
        private CityModels models;
        private CityHud hud;
        private Transform board;
        private MeshRenderer[] castle;
        private Mesh mesh;
        private MeshRenderer[] tiles;
        private GameObject[] buildings;
        private int selected = -1;
        private BuildingInput dragging;
        private char selectedType = CityPuzzle.Empty;
        private int pointerId;
        private Rect lastSafeArea;
        private Rect viewport;
        private float lastAspect;

        private void Start()
        {
            boardCamera = GetComponent<Camera>();
            lagoon = gameObject.AddComponent<Lagoon>();
            if (!TryGetComponent<PhysicsRaycaster>(out _))
                gameObject.AddComponent<PhysicsRaycaster>();
            game = new CityGame(level);
            models = new CityModels(tileMaterial);
            board = new GameObject("Hex Board").transform;
            mesh = HexTileMesh.Create();
            tiles = new MeshRenderer[Puzzle.Cells.Length];
            buildings = new GameObject[tiles.Length];
            var centers = new List<Vector3>(tiles.Length);
            for (int i = 0; i < tiles.Length; i++)
            {
                var cell = Puzzle.Cells[i];
                var tile = new GameObject($"{Puzzle.DistrictAt(i).name} ({cell.Q}, {cell.R})");
                tile.transform.SetParent(board, false);
                float x = Mathf.Sqrt(3f) * (cell.Q + cell.R * .5f);
                tile.transform.localPosition = new Vector3(x, 0, -1.5f * cell.R);
                centers.Add(tile.transform.localPosition);
                tile.AddComponent<MeshFilter>().sharedMesh = mesh;
                tile.AddComponent<MeshCollider>().sharedMesh = mesh;
                var plot = tile.AddComponent<BuildingInput>();
                plot.PlotIndex = i;
                plot.Board = this;
                tiles[i] = tile.AddComponent<MeshRenderer>();
                models.PaintTile(tiles[i], Puzzle.DistrictAt(i).color);
                UpdateBuilding(i);
            }

            DrawBorders();
            castle = CastleIsland.Create(models, board, centers, level.map.Length / 2)
                .GetComponentsInChildren<MeshRenderer>();
            hud = new CityHud(level, models, this, Restart, tilt, angle =>
            {
                tilt = angle;
                FitCamera();
            });
            Layout();
            ClearSelection();
        }

        private void DrawBorders()
        {
            var edges = new List<Matrix4x4>();
            for (int i = 0; i < tiles.Length; i++)
            {
                for (int j = i + 1; j < tiles.Length; j++)
                {
                    if (Puzzle.DistrictAt(i) == Puzzle.DistrictAt(j) ||
                        !Puzzle.Cells[i].IsNeighbor(Puzzle.Cells[j])) continue;

                    Vector3 a = tiles[i].transform.localPosition;
                    Vector3 b = tiles[j].transform.localPosition;
                    edges.Add(Matrix4x4.TRS((a + b) / 2 + Vector3.up * .19f,
                        Quaternion.LookRotation(b - a), new Vector3(1.06f, .09f, .16f)));
                }
            }
            models.DrawBorders(board, edges);
        }

        private void Layout()
        {
            lastAspect = boardCamera.aspect;
            lastSafeArea = Screen.safeArea;
            viewport = hud.Layout(lastAspect, lastSafeArea);
            FitCamera();
        }

        private void FitCamera()
        {
            transform.rotation = Quaternion.Euler(tilt, 0, 0);
            transform.position = -transform.forward * (10f + level.map.Length);
            float halfWidth = 0;
            float bottom = 0, top = 0;
            foreach (var tile in tiles)
            {
                Vector3 center = transform.InverseTransformPoint(tile.transform.position);
                halfWidth = Mathf.Max(halfWidth, Mathf.Abs(center.x) + 1f);
                bottom = Mathf.Min(bottom, center.y - 1.35f);
                top = Mathf.Max(top, center.y + 1.35f);
            }
            foreach (var part in castle)
            {
                var bounds = part.bounds;
                halfWidth = Mathf.Max(halfWidth, Mathf.Abs(bounds.center.x) + bounds.extents.x);
                bottom = Mathf.Min(bottom, transform.InverseTransformPoint(bounds.min).y);
                top = Mathf.Max(top, transform.InverseTransformPoint(bounds.max).y);
            }

            // Shift the board into the free space without stretching the hexagons.
            float size = Mathf.Max(((top - bottom) * .5f + .2f) / viewport.height, (halfWidth + .28f) / (viewport.width * lastAspect));
            boardCamera.orthographicSize = size;
            lagoon.Fit(boardCamera);
            transform.position += transform.right * ((1 - 2 * viewport.center.x) * size * lastAspect);
            transform.position += transform.up * ((top + bottom) * .5f + (1 - 2 * viewport.center.y) * size);
        }

        private void Update()
        {
            if (lastAspect != boardCamera.aspect || lastSafeArea != Screen.safeArea)
                Layout();
        }

        public void Tap(BuildingInput source)
        {
            if (dragging != null || game.Finished || hud.MenuOpen) return;
            int index = source.PlotIndex;
            if (index < 0)
            {
                if (selected >= 0) Build(selected, source.Building);
                else
                {
                    selectedType = selectedType == source.Building ? CityPuzzle.Empty : source.Building;
                    hud.Refresh(game, null, selectedType);
                }
            }
            else if (selectedType != CityPuzzle.Empty) Build(index, selectedType);
            else
            {
                int next = selected == index ? -1 : index;
                ResetSelection();
                selected = next;
                if (selected >= 0)
                {
                    var area = Puzzle.DistrictAt(index);
                    models.PaintTile(tiles[index], Color.Lerp(area.color, Color.white, .45f));
                    hud.Refresh(game, area, selectedType);
                }
                else hud.Refresh(game, null, selectedType);
            }
        }

        private void ResetSelection()
        {
            if (selected >= 0) models.PaintTile(tiles[selected], Puzzle.DistrictAt(selected).color);
            selected = -1;
            selectedType = CityPuzzle.Empty;
        }

        private void ClearSelection(string message = null, bool mistake = false)
        {
            ResetSelection();
            hud.Refresh(game, null, selectedType, message, mistake);
        }

        public void BeginDrag(BuildingInput source, PointerEventData data)
        {
            if (dragging != null || game.Finished || hud.MenuOpen) return;
            int from = source.PlotIndex;
            if (from >= 0 && (Puzzle.IsFixed(from) || Puzzle.At(from) == CityPuzzle.Empty)) return;

            dragging = source;
            pointerId = data.pointerId;
            bool moving = from >= 0;
            if (moving) buildings[from].SetActive(false);
            ClearSelection();
            hud.BeginPreview(moving ? Puzzle.At(from) : source.Building);
            PreviewDrag(source, data);
        }

        public void PreviewDrag(BuildingInput source, PointerEventData data)
        {
            if (dragging == source && pointerId == data.pointerId)
                hud.MovePreview(data.position);
        }

        public void EndDrag(BuildingInput source, PointerEventData data)
        {
            if (dragging != source || pointerId != data.pointerId) return;
            StopDrag();
            var hit = data.pointerCurrentRaycast.gameObject;
            var input = hit == null ? null : hit.GetComponentInParent<BuildingInput>();
            int target = input == null ? -1 : input.PlotIndex;
            int from = source.PlotIndex;
            if (from >= 0 && hud.IsTray(hit))
                Build(from, CityPuzzle.Empty);
            else if (target < 0 || target == from)
                ClearSelection();
            else if (from < 0)
                Build(target, source.Building);
            else if (game.TryMove(from, target))
            {
                // Both models stay attached to their plots and reuse the same mesh.
                UpdateBuilding(from);
                UpdateBuilding(target);
                ClearSelection();
            }
            else ClearSelection("Invalid move", true);
        }

        private void StopDrag()
        {
            if (dragging == null) return;
            if (dragging.PlotIndex >= 0) buildings[dragging.PlotIndex].SetActive(true);
            dragging = null;
            hud.HidePreview();
        }

        private void Build(int index, char type)
        {
            if (game.TryPlace(index, type, out string message))
                UpdateBuilding(index);
            ClearSelection(message, message != null);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) hud?.RestorePreviews(models);
            else CancelDrag();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) CancelDrag();
            else hud?.RestorePreviews(models);
        }

        private void CancelDrag()
        {
            if (dragging == null) return;
            StopDrag();
            ClearSelection();
        }

        private void UpdateBuilding(int index)
        {
            buildings[index] = models.Build(tiles[index].transform, Puzzle.At(index),
                Puzzle.IsFixed(index), buildings[index]);
        }

        public void OpenMenu()
        {
            if (hud.MenuOpen || game.Lost) return;
            CancelDrag();
            ClearSelection();
            hud.OpenMenu(game);
        }

        private void Restart()
        {
            StopDrag();
            game = new CityGame(level);
            for (int i = 0; i < tiles.Length; i++)
                if (!Puzzle.IsFixed(i)) UpdateBuilding(i);
            ClearSelection();
        }

        private void OnDestroy()
        {
            hud?.Dispose();
            models?.Dispose();
            if (board != null) Destroy(board.gameObject);
            Destroy(mesh);
        }
    }
}
