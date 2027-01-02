using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static HexPuzzle.HudWidgets;

namespace HexPuzzle
{
    public class CityHud : MonoBehaviour
    {
        [SerializeField] private RectTransform safe, header;
        [SerializeField] private Text levelNumber, hint;
        [SerializeField] private Text[] hearts;
        [SerializeField] private Image progressFill, titleCard, trayCard, hintCard;
        [SerializeField] private RawImage ghost;
        [SerializeField] private CityMenu menu;
        [SerializeField] private RectTransform pendingMarker;
        [Header("One per building, in the order of CityPuzzle.Buildings")]
        [SerializeField] private TraySlot[] slots;
        [SerializeField] private BuildingRule[] rules;

        private static readonly Color Coral = new Color32(229, 77, 97, 255);
        private static readonly Color Neutral = new Color32(255, 230, 182, 255);
        private static readonly Color Built = new Color32(123, 198, 250, 255);
        private static readonly Color Unavailable = new Color32(178, 176, 184, 255);
        private const float ShakeDuration = .42f;
        private IslandKit kit;
        private RenderTexture previews;
        private RectTransform[] markers;
        private string available;
        private float shakeRemaining;
        private RectTransform Tray => trayCard.rectTransform;
        private RectTransform Bubble => hintCard.rectTransform;
        public bool MenuOpen => menu.Visible;

        // The scene holds every control. Only the buildings used by the level vary.
        public void Setup(CityLevel level, IslandKit buildings, HexBoardView board, Action reset,
            float angle, Action<float> changeTilt)
        {
            kit = buildings;
            previews = BuildingPreviews.CreateStrip(kit);
            markers = new RectTransform[string.Concat(level.map).Length];
            levelNumber.text = board.LevelNumber.ToString();
            available = new string(CityPuzzle.Buildings.Where(type =>
                level.districts.Any(d => d.needs.Contains(type))).ToArray());
            float width = .972f / available.Length;
            for (int i = 0; i < slots.Length; i++)
            {
                char type = CityPuzzle.Buildings[i];
                int column = available.IndexOf(type);
                slots[i].gameObject.SetActive(column >= 0);
                if (column < 0) continue;
                Place((RectTransform)slots[i].transform, .014f + (column + .04f) * width, .13f, .92f * width, .78f);
                slots[i].Setup(type, board, previews);
                rules[i].Setup(type, previews, available);
            }
            menu.Setup(reset, angle, changeTilt, board.NextLevel);
        }

        public void OpenMenu(CityGame game) => menu.Open(game);
        public void ShowControls(bool visible) => safe.gameObject.SetActive(visible);

        public void ShowPending(int index, bool pending, Vector3 position)
        {
            if (markers[index] == null)
            {
                if (!pending) return;
                markers[index] = Instantiate(pendingMarker, transform, false);
                markers[index].SetAsFirstSibling();
            }
            markers[index].gameObject.SetActive(pending);
            markers[index].anchorMin = markers[index].anchorMax = position;
        }

        private void UpdateTray(CityPuzzle puzzle, int plot, char choice)
        {
            var district = plot >= 0 ? puzzle.DistrictAt(plot) : null;
            for (int i = 0; i < slots.Length; i++)
            {
                char type = CityPuzzle.Buildings[i];
                bool placed = district != null && puzzle.Count(district, type) > 0;
                bool pressed = district != null && !placed && !puzzle.CanPlace(plot, type);
                Color color;
                if (district == null) color = choice == type ? Honey : Neutral;
                else color = placed ? Built : pressed ? Unavailable : Mint;
                slots[i].Show(color, pressed, placed);
            }
        }

        private void ShowNeighbors(CityPuzzle puzzle, int plot, char building, int swapFrom)
        {
            int row = CityPuzzle.Buildings.IndexOf(building);
            for (int i = 0; i < rules.Length; i++)
                rules[i].gameObject.SetActive(i == row);
            bool hasError = !string.IsNullOrEmpty(hint.text);
            hint.gameObject.SetActive(hasError);
            if (hasError) Place(hint.rectTransform, .03f, .14f, row < 0 ? .94f : .29f, .76f);
            if (row < 0) return;

            Place((RectTransform)rules[row].transform, hasError ? .34f : .06f, .14f, hasError ? .63f : .88f, .72f);
            var (types, _) = CityPuzzle.NeighborRule(building, available);
            for (int i = 0; i < types.Length; i++)
                rules[row].SetPresent(i, plot >= 0 && puzzle.MatchesIcon(plot, types, i, swapFrom));
        }

        public Rect Layout(float aspect, Rect safePixels)
        {
            var bounds = SafeBounds(safePixels);
            Place(safe, bounds.x, bounds.y, bounds.width, bounds.height);
            float ratio = aspect * bounds.width / bounds.height;
            menu.Layout(bounds, ratio);
            if (ratio >= 1.2f)
            {
                // Keep the controls in the corners instead of reserving two full sidebars.
                float width = .43f / ratio;
                bool wide = ratio >= 1.65f;
                float right = .985f - width;
                Place(header, wide ? .015f : right, .90f, width, .08f);
                Place(Tray, right, .065f, width, .125f);
                Place(Bubble, right, .205f, width, .115f);
                float margin = width + .025f;
                float left = wide ? margin : 0;
                return new Rect(bounds.x + left * bounds.width, bounds.y,
                    (1 - left - margin) * bounds.width, bounds.height);
            }
            float headerHeight = Mathf.Min(.08f, ratio * .108f);
            float top = .985f - headerHeight;
            Place(header, .16f, top, .68f, headerHeight);
            float bottom;
            if (ratio >= .85f)
            {
                Place(Bubble, .02f, .055f, .45f, .115f);
                Place(Tray, .49f, .055f, .49f, .115f);
                bottom = .18f;
            }
            else
            {
                Place(Tray, .14f, .05f, .72f, .19f * ratio);
                Place(Bubble, .14f, .06f + .19f * ratio, .72f, .13f * ratio);
                bottom = .07f + .32f * ratio;
            }
            return new Rect(bounds.x, bounds.y + bottom * bounds.height,
                bounds.width, (top - bottom - .01f) * bounds.height);
        }

        public void Refresh(CityGame game, int plot, char choice, string message = null, bool mistake = false,
            int swapFrom = -1)
        {
            var puzzle = game.Puzzle;
            for (int i = 0; i < hearts.Length; i++)
                hearts[i].color = i < game.Lives ? Coral : new Color32(219, 205, 196, 255);
            progressFill.rectTransform.anchorMax = new Vector2((float)puzzle.Filled / puzzle.Cells.Length, 1);
            UpdateTray(puzzle, plot, choice);
            if (mistake) SetFeedback(ShakeDuration);
            else if (shakeRemaining > 0) SetFeedback(0);
            char building = plot >= 0 && choice == CityPuzzle.Empty ? puzzle.At(plot) : choice;
            if (message != null)
            {
                building = CityPuzzle.Empty;
                foreach (char type in available)
                    if (message == CityPuzzle.Requirement(type))
                    {
                        building = type;
                        message = "No room for neighbors.";
                        break;
                    }
            }
            bool showDetails = !game.Finished && (building != CityPuzzle.Empty || message != null);
            Bubble.gameObject.SetActive(showDetails);
            if (showDetails)
            {
                hint.text = mistake ? $"−1 ♥   {message}" : message;
                ShowNeighbors(puzzle, plot, building, swapFrom);
            }
            if (game.Lost) menu.Open(game, message);
        }

        public void UpdateFeedback()
        {
            if (shakeRemaining > 0) SetFeedback(Mathf.Max(0, shakeRemaining - Time.unscaledDeltaTime));
        }

        private void SetFeedback(float remaining)
        {
            shakeRemaining = remaining;
            float strength = remaining / ShakeDuration;
            safe.anchoredPosition = Vector2.right * (Mathf.Sin(strength * Mathf.PI * 8) * 9 * strength);
            titleCard.color = trayCard.color = Color.Lerp(Paper, Coral, strength);
            hintCard.color = Color.Lerp(Paper, new Color32(193, 38, 59, 255), strength);
            hint.color = strength > .58f ? Color.white : Ink;
        }

        public void RestorePreviews()
        {
            if (previews != null && !previews.IsCreated()) BuildingPreviews.Render(kit, previews);
        }

        public bool IsTray(GameObject hit) => hit != null && hit.transform.IsChildOf(Tray);

        public void BeginPreview(char type)
        {
            BuildingPreviews.Show(ghost, previews, type);
            ghost.enabled = true;
        }

        public void MovePreview(Vector2 point, bool visible)
        {
            ghost.enabled = visible;
            if (!visible) return;
            ghost.rectTransform.position = point + Vector2.up * (32 * ghost.canvas.scaleFactor);
        }

        public void HidePreview() => ghost.enabled = false;

        private void OnDestroy() => Destroy(previews);
    }
}
