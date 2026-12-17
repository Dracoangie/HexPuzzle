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
        private CityPuzzle puzzle;
        private CityModels models;
        private CityHud hud;
        private Transform board;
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
            if (!TryGetComponent<PhysicsRaycaster>(out _))
                gameObject.AddComponent<PhysicsRaycaster>();
            puzzle = new CityPuzzle(level);
            models = new CityModels(tileMaterial);
            board = new GameObject("Hex Board").transform;
            mesh = HexTileMesh.Create();
            tiles = new MeshRenderer[puzzle.Cells.Length];
            buildings = new GameObject[tiles.Length];
            for (int i = 0; i < tiles.Length; i++)
            {
                var cell = puzzle.Cells[i];
                var tile = new GameObject($"{puzzle.DistrictAt(i).name} ({cell.Q}, {cell.R})");
                tile.transform.SetParent(board, false);
                float x = Mathf.Sqrt(3f) * (cell.Q + cell.R * .5f);
                tile.transform.localPosition = new Vector3(x, 0, -1.5f * cell.R);
                tile.AddComponent<MeshFilter>().sharedMesh = mesh;
                tile.AddComponent<MeshCollider>().sharedMesh = mesh;
                var plot = tile.AddComponent<BuildingInput>();
                plot.PlotIndex = i;
                plot.Board = this;
                tiles[i] = tile.AddComponent<MeshRenderer>();
                models.Paint(tiles[i], puzzle.DistrictAt(i).color);
                UpdateBuilding(i);
            }

            DrawBorders();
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
                    if (puzzle.DistrictAt(i) == puzzle.DistrictAt(j) ||
                        !puzzle.Cells[i].IsNeighbor(puzzle.Cells[j])) continue;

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
            float halfHeight = 0;
            foreach (var tile in tiles)
            {
                Vector3 center = transform.InverseTransformPoint(tile.transform.position);
                halfWidth = Mathf.Max(halfWidth, Mathf.Abs(center.x) + 1f);
                halfHeight = Mathf.Max(halfHeight, Mathf.Abs(center.y) + 1.32f);
            }

            // Shift the board into the free space without stretching the hexagons.
            float size = Mathf.Max(halfHeight / viewport.height, halfWidth / (viewport.width * lastAspect));
            boardCamera.orthographicSize = size;
            transform.position += transform.right * ((1 - 2 * viewport.center.x) * size * lastAspect);
            transform.position += transform.up * (.5f * transform.forward.z + (1 - 2 * viewport.center.y) * size);
        }

        private void Update()
        {
            if (lastAspect != boardCamera.aspect || lastSafeArea != Screen.safeArea)
                Layout();
        }

        public void Tap(BuildingInput source)
        {
            if (dragging != null || puzzle.Complete) return;
            int index = source.PlotIndex;
            if (index < 0)
            {
                if (selected >= 0) Build(selected, source.Building);
                else
                {
                    selectedType = selectedType == source.Building ? CityPuzzle.Empty : source.Building;
                    hud.Refresh(puzzle, null, selectedType);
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
                    var area = puzzle.DistrictAt(index);
                    models.Paint(tiles[index], Color.Lerp(area.color, Color.white, .45f));
                    hud.Refresh(puzzle, area, selectedType);
                }
                else hud.Refresh(puzzle, null, selectedType);
            }
        }

        private void ResetSelection()
        {
            if (selected >= 0) models.Paint(tiles[selected], puzzle.DistrictAt(selected).color);
            selected = -1;
            selectedType = CityPuzzle.Empty;
        }

        private void ClearSelection(string message = null)
        {
            ResetSelection();
            hud.Refresh(puzzle, null, selectedType, message);
        }

        public void BeginDrag(BuildingInput source, PointerEventData data)
        {
            if (dragging != null || puzzle.Complete) return;
            int from = source.PlotIndex;
            if (from >= 0 && (puzzle.IsFixed(from) || puzzle.At(from) == CityPuzzle.Empty)) return;

            dragging = source;
            pointerId = data.pointerId;
            bool moving = from >= 0;
            if (moving) buildings[from].SetActive(false);
            ClearSelection(moving ? "Drag back to the tray to remove" : "Release on a plot");
            hud.BeginPreview(moving ? puzzle.At(from) : source.Building);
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
            else if (puzzle.TryMove(from, target))
            {
                // Both models stay attached to their plots and reuse the same mesh.
                UpdateBuilding(from);
                UpdateBuilding(target);
                ClearSelection();
            }
            else ClearSelection("Move cancelled");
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
            if (puzzle.TryPlace(index, type, out string message))
                UpdateBuilding(index);
            ClearSelection(message);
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
            buildings[index] = models.Build(tiles[index].transform, puzzle.At(index),
                puzzle.IsFixed(index), buildings[index]);
        }

        private void Restart()
        {
            StopDrag();
            puzzle = new CityPuzzle(level);
            for (int i = 0; i < tiles.Length; i++)
                if (!puzzle.IsFixed(i)) UpdateBuilding(i);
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
