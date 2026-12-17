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
        private RequirementDrag dragging;
        private int pointerId;
        private int hovered;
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
                var plot = tile.AddComponent<PlotClick>();
                plot.Index = i;
                plot.Select = () => ClickPlot(plot.Index);
                tiles[i] = tile.AddComponent<MeshRenderer>();
                models.Paint(tiles[i], puzzle.DistrictAt(i).color);
                UpdateBuilding(i);
            }

            DrawBorders();
            hud = new CityHud(level, puzzle, models, this, Restart, tilt, angle =>
            {
                tilt = angle;
                FitCamera();
            });
            FitCamera();
            Select(-1);
        }

        private void DrawBorders()
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                for (int j = i + 1; j < tiles.Length; j++)
                {
                    if (puzzle.DistrictAt(i) == puzzle.DistrictAt(j) ||
                        !puzzle.Cells[i].IsNeighbor(puzzle.Cells[j])) continue;

                    var tile = tiles[i].transform;
                    var direction = tiles[j].transform.position - tile.position;
                    var border = models.Part(tile, new Color32(30, 45, 70, 255),
                        direction / 2 + Vector3.up * .19f, new Vector3(1.06f, .09f, .16f));
                    border.localRotation = Quaternion.LookRotation(direction);
                    border.GetComponent<Collider>().enabled = false;
                }
            }
        }

        private void FitCamera()
        {
            lastAspect = boardCamera.aspect;
            Rect viewport = hud.Layout(lastAspect);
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
            if (lastAspect != boardCamera.aspect) FitCamera();
        }

        private void ClickPlot(int index)
        {
            if (puzzle.Complete || dragging != null) return;
            if (puzzle.IsFixed(index))
                Select(index, "This building is fixed");
            else if (puzzle.At(index) != CityPuzzle.Empty)
                Select(index, "Drag to move or return to its card");
            else
                Select(index, "Choose a building from this district");
        }

        private void Select(int index, string message = null)
        {
            selected = index;
            var area = index < 0 ? null : puzzle.DistrictAt(index);
            for (int i = 0; i < tiles.Length; i++)
            {
                var district = puzzle.DistrictAt(i);
                Color color = district.color;
                if (i == index) color = Color.Lerp(color, Color.white, .76f);
                else if (area != null && area != district) color *= .68f;
                models.Paint(tiles[i], color);
            }
            hud.Refresh(puzzle, area, message);
        }

        public void UseRequirement(RequirementDrag source)
        {
            if (dragging != null || puzzle.Complete) return;
            if (selected < 0) Select(-1, "Drag to a plot or select a plot first");
            else PlaceRequirement(source, selected);
        }

        public void BeginDrag(RequirementDrag source, PointerEventData data)
        {
            if (dragging != null || puzzle.Complete) return;
            dragging = source;
            pointerId = data.pointerId;
            hovered = -2;
            bool moving = source.PlotIndex >= 0;
            if (moving) buildings[source.PlotIndex].SetActive(false);
            hud.Refresh(puzzle, source.Area, moving ? "Move or return to the district card" : "Drop on a highlighted plot");
            PreviewDrag(source, data);
        }

        private static int Target(PointerEventData data)
        {
            var hit = data.pointerCurrentRaycast.gameObject;
            var plot = hit == null ? null : hit.GetComponentInParent<PlotClick>();
            return plot == null ? -1 : plot.Index;
        }

        public void PreviewDrag(RequirementDrag source, PointerEventData data)
        {
            if (dragging != source || pointerId != data.pointerId) return;
            hud.ShowPreview(source, data.position, source.IsReturnTarget(data.pointerCurrentRaycast.gameObject));
            int target = Target(data);
            if (target == hovered) return;
            hovered = target;
            for (int i = 0; i < tiles.Length; i++)
            {
                bool valid = source.PlotIndex >= 0
                    ? puzzle.CanMove(source.PlotIndex, i)
                    : puzzle.CanDrop(i, source.Area, source.Building);
                Color color = puzzle.DistrictAt(i).color;
                if (!valid) color *= .45f;
                else color = Color.Lerp(color, Color.white, .32f);
                if (i == source.PlotIndex) color = source.Area.color;
                else if (i == target) color = valid ? Color.white : new Color32(255, 66, 66, 255);
                models.Paint(tiles[i], color);
            }
        }

        public void EndDrag(RequirementDrag source, PointerEventData data)
        {
            if (dragging != source || pointerId != data.pointerId) return;
            StopDrag();
            int from = source.PlotIndex;
            int target = Target(data);
            if (from < 0)
            {
                PlaceRequirement(source, target);
                return;
            }

            if (source.IsReturnTarget(data.pointerCurrentRaycast.gameObject))
            {
                Build(from, CityPuzzle.Empty);
                return;
            }

            if (puzzle.TryMove(from, target))
            {
                source.PlotIndex = target;
                tiles[from].GetComponent<PlotClick>().Occupant = null;
                tiles[target].GetComponent<PlotClick>().Occupant = source;
                buildings[target] = buildings[from];
                buildings[from] = null;
                buildings[target].transform.SetParent(tiles[target].transform, false);
            }
            Select(-1);
        }

        private void StopDrag()
        {
            if (dragging == null) return;
            if (dragging.PlotIndex >= 0) buildings[dragging.PlotIndex].SetActive(true);
            dragging = null;
            hud.HidePreview();
        }

        private void PlaceRequirement(RequirementDrag source, int index)
        {
            if (index < 0) Select(-1);
            else if (puzzle.DistrictAt(index) != source.Area)
                Select(-1, $"Build in {source.Area.name}");
            else Build(index, source.Building, source);
        }

        private void Build(int index, char type, RequirementDrag source = null)
        {
            if (puzzle.TryPlace(index, type, out string message))
            {
                if (source != null) source.PlotIndex = index;
                UpdateBuilding(index, source);
                if (type != CityPuzzle.Empty) message = "Drag to move or return to its card";
            }
            Select(-1, message);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused || dragging == null) return;
            StopDrag();
            Select(-1);
        }

        private void UpdateBuilding(int index, RequirementDrag source = null)
        {
            tiles[index].GetComponent<PlotClick>().Occupant = source;
            if (buildings[index] != null) Destroy(buildings[index]);
            buildings[index] = models.Build(tiles[index].transform, puzzle.At(index), puzzle.IsFixed(index));
        }

        private void Restart()
        {
            StopDrag();
            puzzle = new CityPuzzle(level);
            for (int i = 0; i < tiles.Length; i++)
                if (!puzzle.IsFixed(i)) UpdateBuilding(i);
            Select(-1);
        }

        private void OnDestroy()
        {
            hud?.Dispose();
            if (board != null) Destroy(board.gameObject);
            Destroy(mesh);
        }
    }
}
