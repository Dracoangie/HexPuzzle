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
                int index = i;
                tile.AddComponent<PlotClick>().Select = () =>
                {
                    if (!puzzle.Complete) Select(index);
                };
                tiles[i] = tile.AddComponent<MeshRenderer>();
                models.Paint(tiles[i], puzzle.DistrictAt(i).color);
                UpdateBuilding(i);
            }

            DrawBorders();
            hud = new CityHud(level, models, Build, Restart, tilt, angle =>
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

        private void Select(int index)
        {
            selected = index;
            for (int i = 0; i < tiles.Length; i++)
            {
                var area = puzzle.DistrictAt(i);
                Color color = area.color;
                if (i == index) color = Color.Lerp(color, Color.white, .76f);
                else if (index >= 0 && area != puzzle.DistrictAt(index)) color *= .68f;
                models.Paint(tiles[i], color);
            }
            hud.Refresh(puzzle, selected, null);
        }

        private void Build(char type)
        {
            if (selected < 0 || puzzle.Complete) return;
            if (puzzle.TryPlace(selected, type, out string message))
                UpdateBuilding(selected);
            if (puzzle.Complete) Select(-1);
            else hud.Refresh(puzzle, selected, message);
        }

        private void UpdateBuilding(int index)
        {
            if (buildings[index] != null) Destroy(buildings[index]);
            buildings[index] = models.Build(tiles[index].transform, puzzle.At(index), puzzle.IsFixed(index));
        }

        private void Restart()
        {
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
