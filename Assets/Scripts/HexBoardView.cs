using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HexPuzzle
{
    [RequireComponent(typeof(Camera))]
    public class HexBoardView : MonoBehaviour
    {
        [SerializeField] private CityLevel level = null;
        [SerializeField] private Material tileMaterial = null;
        [SerializeField, Range(30, 80)] private float tilt = 42;

        private Camera boardCamera;
        private Lagoon lagoon;
        private CityGame game;
        private CityPuzzle Puzzle => game.Puzzle;
        private CityModels models;
        private CityHud hud;
        private Transform board;
        private MeshRenderer[] castle;
        private VictoryShow victory;
        private bool celebrating;
        private float normalSize;
        private PlotView[] tiles;
        private int selected = -1;
        private bool swapping;
        private BuildingInput dragging;
        private readonly Dictionary<char, GameObject> previews = new();
        private GameObject preview, swapPreview;
        private MeshRenderer[] hiddenParts;
        private char selectedType = CityPuzzle.Empty;
        private int pointerId;
        private Rect lastSafeArea;
        private Rect viewport;
        private float lastAspect;

        private static CityLevel[] pendingLevels;
        private static int pendingIndex;
        public int LevelNumber { get; private set; } = 1;
        public System.Action NextLevel { get; private set; }

        public static void LoadLevel(CityLevel[] levels, int index)
        {
            pendingLevels = levels;
            pendingIndex = index;
            SceneManager.LoadScene("SampleScene");
        }

        private void Start()
        {
            // Opening the scene directly uses the level assigned in the Inspector.
            if (pendingLevels != null)
            {
                var levels = pendingLevels;
                level = levels[pendingIndex];
                LevelNumber = pendingIndex + 1;
                int next = LevelNumber;
                if (next < levels.Length) NextLevel = () => LoadLevel(levels, next);
                pendingLevels = null;
            }
            boardCamera = GetComponent<Camera>();
            lagoon = gameObject.AddComponent<Lagoon>();
            if (!TryGetComponent<PhysicsRaycaster>(out _))
                gameObject.AddComponent<PhysicsRaycaster>();
            game = LevelProgress.Resume(level);
            models = new CityModels(tileMaterial);
            board = new GameObject("Hex Board").transform;
            tiles = new PlotView[Puzzle.Cells.Length];
            var centers = new List<Vector3>(tiles.Length);
            for (int i = 0; i < tiles.Length; i++)
            {
                var cell = Puzzle.Cells[i];
                var tile = Instantiate(models.Kit.plot, board, false);
                tile.name = $"{Puzzle.DistrictAt(i).name} ({cell.Q}, {cell.R})";
                float x = Mathf.Sqrt(3f) * (cell.Q + cell.R * .5f);
                tile.transform.localPosition = new Vector3(x, 0, -1.5f * cell.R);
                centers.Add(tile.transform.localPosition);
                tile.input.PlotIndex = i;
                tile.input.Board = this;
                tile.fixedBase.SetActive(Puzzle.IsFixed(i));
                tiles[i] = tile;
                models.PaintTile(tile.ground, Puzzle.DistrictAt(i).color);
                UpdateBuilding(i);
            }

            var meadow = new Meadow(centers, Puzzle, level.riverside, level.roads);
            if (meadow.Trails != null) models.SetTrails(meadow.Trails);
            var grounds = CastleIsland.Create(models, board, centers, level.map.Length / 2, meadow);
            castle = grounds.GetComponentsInChildren<MeshRenderer>();
            victory = new VictoryShow(grounds, models, tiles);
            hud = new CityHud(level, models, this, Restart, tilt, angle =>
            {
                tilt = angle;
                FitCamera();
            });
            Layout();
            RefreshLife(false);
            ClearSelection();
            if (Puzzle.Complete) StartCoroutine(Celebrate());
        }

        // Only committed moves can change the town. Hovering never starts an effect.
        private void RefreshLife(bool celebrate = true)
        {
            for (int i = 0; i < tiles.Length; i++)
                tiles[i].SetWorking(Puzzle.At(i) != CityPuzzle.Empty && !Puzzle.Pending(i), celebrate);
        }

        private void HighlightDistrict(int index, bool active)
        {
            var district = Puzzle.DistrictAt(index);
            for (int i = 0; i < tiles.Length; i++)
            {
                var area = Puzzle.DistrictAt(i);
                bool neighbor = Puzzle.Cells[index].IsNeighbor(Puzzle.Cells[i]);
                if (area != district && !neighbor) continue;
                if (neighbor) tiles[i].HighlightNeighbor(active && dragging != null);
                Color color = area.color;
                if (active)
                {
                    bool hovering = dragging != null;
                    bool blue = hovering ? neighbor : area == district;
                    bool glow = hovering ? area == district : neighbor;
                    if (blue) color = new Color32(104, 207, 246, 255);
                    Color light = hovering ? new Color32(255, 247, 178, 255) : Color.white;
                    if (i == index) color = Color.Lerp(color, light, .65f);
                    else if (glow) color = Color.Lerp(color, light, hovering ? .38f : .32f);
                }
                models.PaintTile(tiles[i].ground, color);
            }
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
            const float padding = .12f;
            float size = Mathf.Max(((top - bottom) * .5f + padding) / viewport.height,
                (halfWidth + padding) / (viewport.width * lastAspect));
            normalSize = boardCamera.orthographicSize = size;
            lagoon.Fit(boardCamera);
            transform.position += transform.right * ((1 - 2 * viewport.center.x) * size * lastAspect);
            transform.position += transform.up * ((top + bottom) * .5f + (1 - 2 * viewport.center.y) * size);
            RefreshMarkers();
        }

        private void RefreshMarkers()
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                Vector3 corner = tiles[i].transform.position + new Vector3(.54f, .4f, -.4f);
                bool visible = !swapping && Puzzle.Pending(i) && (dragging == null || dragging.PlotIndex != i)
                    && (i != selected || preview == null || !preview.activeSelf);
                hud.ShowPending(i, visible, boardCamera.WorldToViewportPoint(corner));
            }
        }

        private void Update()
        {
            if (lastAspect != boardCamera.aspect || lastSafeArea != Screen.safeArea)
                Layout();
            hud.UpdateFeedback();
        }

        public void Tap(BuildingInput source)
        {
            if (swapping || dragging != null || game.Finished || hud.MenuOpen) return;
            int index = source.PlotIndex;
            if (index < 0)
                selectedType = selectedType == source.Building ? CityPuzzle.Empty : source.Building;
            else
            {
                int next = selected == index ? -1 : index;
                ResetSelection();
                selected = next;
                if (selected >= 0) HighlightDistrict(index, true);
            }
            hud.Refresh(game, selected, selectedType);
        }

        private void ResetSelection()
        {
            if (selected >= 0) HighlightDistrict(selected, false);
            selected = -1;
            selectedType = CityPuzzle.Empty;
        }

        private void ClearSelection(string message = null)
        {
            ResetSelection();
            RefreshMarkers();
            bool mistake = message != null && game.Blockers.Count > 0;
            if (mistake)
                foreach (int i in game.Blockers) tiles[i].FlashError();
            hud.Refresh(game, selected, selectedType, message, mistake);
        }

        public void BeginDrag(BuildingInput source, PointerEventData data)
        {
            if (swapping || dragging != null || game.Finished || hud.MenuOpen) return;
            int from = source.PlotIndex;
            if (from >= 0 && (Puzzle.IsFixed(from) || Puzzle.At(from) == CityPuzzle.Empty)) return;

            dragging = source;
            pointerId = data.pointerId;
            bool moving = from >= 0;
            if (moving) tiles[from].Occupant.SetActive(false);
            ClearSelection();
            selectedType = moving ? Puzzle.At(from) : source.Building;
            preview = GetPreview(selectedType);
            hud.Refresh(game, -1, selectedType);
            hud.BeginPreview(selectedType);
            PreviewDrag(source, data);
        }

        private static int PlotUnderPointer(GameObject hit)
        {
            var input = hit == null ? null : hit.GetComponentInParent<BuildingInput>();
            return input == null ? -1 : input.PlotIndex;
        }

        public void PreviewDrag(BuildingInput source, PointerEventData data)
        {
            if (dragging != source || pointerId != data.pointerId) return;
            int target = PlotUnderPointer(data.pointerCurrentRaycast.gameObject);
            if (target != selected)
            {
                ClearHover();
                selected = target;
                if (target >= 0)
                {
                    HighlightDistrict(target, true);
                    ShowPreview(target);
                }
                RefreshMarkers();
                int swapFrom = swapPreview != null ? source.PlotIndex : -1;
                hud.Refresh(game, selected, selectedType, swapFrom: swapFrom);
            }
            hud.MovePreview(data.position, !preview.activeSelf);
        }

        private GameObject GetPreview(char type)
        {
            if (!previews.TryGetValue(type, out var model))
            {
                model = BuildingPreviews.CreateGhost(models.Kit, type, board);
                previews.Add(type, model);
            }
            return model;
        }

        private void ShowPreview(int target)
        {
            int from = dragging.PlotIndex;
            if (from >= 0 && Puzzle.DistrictAt(from) != Puzzle.DistrictAt(target)) return;
            var tile = tiles[target];
            if (tile.Occupant != null && target != from)
            {
                if (Puzzle.IsFixed(target)) return;
                if (from >= 0)
                {
                    swapPreview = GetPreview(Puzzle.At(target));
                    swapPreview.transform.position = tiles[from].anchor.position + Vector3.up * .08f;
                    swapPreview.SetActive(true);
                }
                // Leave colliders active so the drop target stays stable.
                hiddenParts = tile.Occupant.GetComponentsInChildren<MeshRenderer>();
                foreach (var part in hiddenParts) part.forceRenderingOff = true;
            }
            preview.transform.position = tile.anchor.position + Vector3.up * .08f;
            preview.SetActive(true);
        }

        private void ClearHover()
        {
            if (selected >= 0) HighlightDistrict(selected, false);
            selected = -1;
            preview.SetActive(false);
            if (swapPreview != null) swapPreview.SetActive(false);
            swapPreview = null;
            if (hiddenParts == null) return;
            foreach (var part in hiddenParts) part.forceRenderingOff = false;
            hiddenParts = null;
        }

        public void EndDrag(BuildingInput source, PointerEventData data)
        {
            if (dragging != source || pointerId != data.pointerId) return;
            StopDrag();
            var hit = data.pointerCurrentRaycast.gameObject;
            int target = PlotUnderPointer(hit);
            int from = source.PlotIndex;
            if (from >= 0 && hud.IsTray(hit))
                Build(from, CityPuzzle.Empty);
            else if (target < 0 || target == from)
                ClearSelection();
            else if (from < 0)
                Build(target, source.Building);
            else if (game.TryMove(from, target, out string message))
            {
                bool exchanged = Puzzle.At(from) != CityPuzzle.Empty;
                bool movingWorked = tiles[from].Working;
                bool returningWorked = tiles[target].Working;
                UpdateBuilding(from);
                UpdateBuilding(target, !exchanged);
                tiles[target].SetWorking(movingWorked, false);
                tiles[from].SetWorking(returningWorked, false);
                if (exchanged) StartCoroutine(JumpAcross(from, target));
                else RefreshLife();
                ClearSelection();
            }
            else ClearSelection(message);
            LevelProgress.Save(level, game);
            if (Puzzle.Complete) StartCoroutine(Celebrate());
        }

        private IEnumerator Celebrate()
        {
            celebrating = true;
            hud.ShowControls(false);
            // Listen for a new press, never the release that placed the final building.
            bool skipped = false;
            using var skip = new InputAction(type: InputActionType.Button, binding: "<Pointer>/press");
            skip.performed += _ => skipped = true;
            skip.Enable();
            for (float time = 0; !skipped && time < VictoryShow.Duration; time += Time.deltaTime)
            {
                victory.Draw(time, Puzzle, boardCamera);
                float zoom = Mathf.Clamp01(time / .85f) * Mathf.Clamp01((VictoryShow.Duration - time) / .7f);
                boardCamera.orthographicSize = normalSize * Mathf.SmoothStep(1, 1.19f, zoom);
                lagoon.Fit(boardCamera);
                yield return null;
            }
            victory.Finish(Puzzle);
            FitCamera();
            celebrating = false;
            hud.ShowControls(true);
            hud.OpenMenu(game);
        }

        private IEnumerator JumpAcross(int from, int to)
        {
            swapping = true;
            // Both plots already own their new models. Start them at their old positions.
            var outgoing = tiles[to].anchor;
            var returning = tiles[from].anchor;
            Vector3 start = returning.position, end = outgoing.position;
            Vector3 side = Vector3.Cross(end - start, Vector3.up).normalized;
            if (side.z < 0) side = -side;
            const float duration = .26f;
            for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
            {
                float t = time / duration;
                float arc = 4 * t * (1 - t);
                outgoing.position = Vector3.Lerp(start, end, t) + arc * (Vector3.up * 1.05f + side * .52f);
                returning.position = Vector3.Lerp(end, start, t) + arc * (Vector3.up * .52f - side * .52f);
                yield return null;
            }
            // Compress on contact, then spring up once and settle.
            Vector3 outgoingScale = outgoing.localScale;
            Vector3 returningScale = returning.localScale;
            const float landing = .14f;
            for (float time = 0; time < landing; time += Time.unscaledDeltaTime)
            {
                float t = time / landing;
                float spring = Mathf.Sin(2 * Mathf.PI * t) * (1 - t);
                float width = 1 + .085f * spring;
                var stretch = new Vector3(width, 1 - .16f * spring, width);
                var lift = Vector3.up * (.09f * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.3f, 1, t)));
                outgoing.position = end + lift;
                returning.position = start + lift;
                outgoing.localScale = Vector3.Scale(outgoingScale, stretch);
                returning.localScale = Vector3.Scale(returningScale, stretch);
                yield return null;
            }
            outgoing.position = end;
            returning.position = start;
            outgoing.localScale = outgoingScale;
            returning.localScale = returningScale;
            swapping = false;
            RefreshLife();
            RefreshMarkers();
        }

        private void StopDrag()
        {
            if (dragging == null) return;
            ClearHover();
            preview = null;
            if (dragging.PlotIndex >= 0) tiles[dragging.PlotIndex].Occupant.SetActive(true);
            dragging = null;
            hud.HidePreview();
        }

        private void Build(int index, char type)
        {
            if (game.TryPlace(index, type, out string message))
            {
                UpdateBuilding(index, true);
                RefreshLife();
            }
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

        private void UpdateBuilding(int index, bool animate = false)
        {
            tiles[index].Show(models, Puzzle.At(index), animate);
        }

        public void OpenMenu()
        {
            if (celebrating || hud.MenuOpen || game.Lost) return;
            CancelDrag();
            ClearSelection();
            hud.OpenMenu(game);
        }

        private void Restart()
        {
            StopDrag();
            victory.Reset();
            FitCamera();
            game = new CityGame(level);
            LevelProgress.Save(level, game);
            for (int i = 0; i < tiles.Length; i++)
                UpdateBuilding(i);
            RefreshLife(false);
            ClearSelection();
        }

        private void OnDestroy()
        {
            victory?.Dispose();
            hud?.Dispose();
            models?.Dispose();
            if (board != null) Destroy(board.gameObject);
        }
    }
}
