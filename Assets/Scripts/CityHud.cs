using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static HexPuzzle.HudWidgets;
using Object = UnityEngine.Object;

namespace HexPuzzle
{
    public class CityHud
    {
        private readonly GameObject root;
        private readonly RenderTexture previews;
        private readonly RectTransform safe, header, tray, bubble;
        private readonly Text progress, hint;
        private readonly Text[] hearts = new Text[CityGame.StartingLives];
        private static readonly Color Coral = new Color32(229, 77, 97, 255);
        private readonly CityMenu menu;
        public bool MenuOpen => menu.Visible;
        private static readonly Color Neutral = new Color32(255, 230, 182, 255);
        private readonly Image progressFill;
        private readonly Image titleCard, trayCard, hintCard;
        private float shakeRemaining;
        private const float ShakeDuration = .42f;
        private readonly RawImage ghost;
        private readonly Image[] choices = new Image[CityPuzzle.Buildings.Length];
        private readonly RawImage[] icons = new RawImage[CityPuzzle.Buildings.Length];
        private readonly RectTransform[] checks = new RectTransform[CityPuzzle.Buildings.Length];
        private static readonly Color Built = new Color32(123, 198, 250, 255);
        private static readonly Color Unavailable = new Color32(178, 176, 184, 255);
        private readonly RectTransform[] ruleRows = new RectTransform[CityPuzzle.Buildings.Length];
        private readonly Image[][] ruleIcons = new Image[CityPuzzle.Buildings.Length][];
        private readonly RectTransform[] markers;
        private static readonly string[] Names = { "House", "Grove", "Market", "Windmill", "Farm", "Church" };
        private readonly string available;

        public CityHud(CityLevel level, CityModels buildings, HexBoardView board, Action reset,
            float angle, Action<float> changeTilt)
        {
            previews = BuildingPreviews.CreateStrip(buildings.Kit);
            root = CreateCanvas("City HUD");
            markers = new RectTransform[string.Concat(level.map).Length];
            safe = Box(root.transform, "Safe area", 0, 0, 1, 1);
            header = Box(safe, "Header", 0, 0, 1, 1);
            titleCard = Card(header, Paper, 0, 0, .8f, 1, 24);
            var title = titleCard.transform;
            Label(title, level.title, Ink, .055f, .29f, .48f, .63f, 23, TextAnchor.MiddleLeft);
            for (int i = 0; i < hearts.Length; i++)
                hearts[i] = Label(title, "♥", Coral, .54f + .076f * i, .29f, .076f, .63f, 28);
            progress = Label(title, "", Ink, .77f, .29f, .18f, .63f, 17, TextAnchor.MiddleRight);
            var track = Card(title, new Color32(226, 218, 196, 255), .06f, .17f, .88f, .095f, 5, 0);
            progressFill = Card(track.transform, Mint, 0, 0, 1, 1, 5, 0);
            var pause = Card(header, Honey, .835f, 0, .165f, 1, 24);
            pause.name = "Pause";
            Clickable(pause, board.OpenMenu);
            for (int i = 0; i < 3; i++)
                Card(pause.transform, Ink, .28f, .29f + i * .17f, .44f, .073f, 4, 0).raycastTarget = false;

            hintCard = Card(safe, Paper, 0, 0, 1, 1, 20);
            bubble = hintCard.rectTransform;
            bubble.name = "Plot details";
            hint = Label(bubble, "", Ink, .03f, .06f, .94f, .88f, 17);
            trayCard = Card(safe, Paper, 0, 0, 1, 1, 28, 6);
            tray = trayCard.rectTransform;
            tray.name = "Building tray";
            available = new string(CityPuzzle.Buildings.Where(type =>
                level.districts.Any(d => d.needs.Contains(type))).ToArray());
            for (int i = 0; i < choices.Length; i++)
            {
                char type = CityPuzzle.Buildings[i];
                int column = available.IndexOf(type);
                if (column < 0) continue;
                ruleRows[i] = Box(bubble, Names[i] + " neighbors", .34f, .14f, .63f, .72f);
                ruleIcons[i] = BuildingRule(ruleRows[i], previews, type, available);
                ruleRows[i].gameObject.SetActive(false);
                float width = 1f / available.Length;
                var slot = Card(tray, Neutral, .014f + (column + .04f) * width * .972f, .13f, .92f * width * .972f, .78f, 18, 3);
                slot.name = Names[i];
                choices[i] = slot;
                var input = slot.gameObject.AddComponent<BuildingInput>();
                input.Board = board;
                input.Building = type;
                icons[i] = Model(Box(slot.transform, "Building", .05f, .09f, .9f, .87f), previews, type);
                var check = checks[i] = Box(slot.transform, "Built", 1, 1, 0, 0);
                check.anchoredPosition = new Vector2(-14, -12);
                check.sizeDelta = new Vector2(14, 12);
                for (int x = 0; x < 6; x++)
                    Panel(check, Ink, x / 7f, Mathf.Abs(x - 2) / 5f, 2f / 7f, .4f).raycastTarget = false;
                check.gameObject.SetActive(false);
            }

            var preview = Box(root.transform, "Drag preview", .5f, .5f, 0, 0);
            preview.gameObject.AddComponent<Canvas>();
            ghost = preview.gameObject.AddComponent<RawImage>();
            ghost.texture = previews;
            ghost.raycastTarget = false;
            ghost.enabled = false;

            menu = new CityMenu(root.transform, reset, angle, changeTilt, board.NextLevel);
        }

        public void OpenMenu(CityGame game) => menu.Open(game);
        public void ShowControls(bool visible) => safe.gameObject.SetActive(visible);

        public void ShowPending(int index, bool pending, Vector3 position)
        {
            if (markers[index] == null)
            {
                if (!pending) return;
                var badge = Card(root.transform, Honey, 0, 0, 0, 0, 9, 2);
                badge.name = "Pending neighbor";
                badge.raycastTarget = false;
                var rect = badge.rectTransform;
                rect.SetAsFirstSibling();
                rect.sizeDelta = Vector2.one * 18;
                Label(rect, "?", Ink, 0, 0, 1, 1, 14);
                markers[index] = rect;
            }
            markers[index].gameObject.SetActive(pending);
            markers[index].anchorMin = markers[index].anchorMax = position;
        }

        private string ShowDistrict(CityPuzzle puzzle, int plot, char choice)
        {
            var district = plot >= 0 ? puzzle.DistrictAt(plot) : null;
            int built = 0;
            for (int i = 0; i < choices.Length; i++)
            {
                if (choices[i] == null) continue;
                char type = CityPuzzle.Buildings[i];
                bool placed = district != null && puzzle.Count(district, type) > 0;
                bool pressed = district != null && !placed && !puzzle.CanPlace(plot, type);
                if (placed) built++;
                var slot = choices[i];
                if (district == null) slot.color = choice == type ? Honey : Neutral;
                else slot.color = placed ? Built : pressed ? Unavailable : Mint;
                slot.rectTransform.anchoredPosition = pressed ? Vector2.down * 3 : Vector2.zero;
                slot.GetComponent<Shadow>().enabled = !pressed;
                icons[i].color = pressed ? new Color(1, 1, 1, .4f) : Color.white;
                checks[i].gameObject.SetActive(placed);
            }

            if (district == null) return choice == CityPuzzle.Empty ? "Tap a plot to see where you can build." : "Neighbors";

            bool showRule = choice != CityPuzzle.Empty || puzzle.At(plot) != CityPuzzle.Empty;
            return showRule ? district.name : $"{district.name}   ·   {built}/{district.needs.Length}";
        }

        private void ShowNeighbors(CityPuzzle puzzle, int plot, char building, int swapFrom)
        {
            int row = CityPuzzle.Buildings.IndexOf(building);
            for (int i = 0; i < ruleRows.Length; i++)
                if (ruleRows[i] != null) ruleRows[i].gameObject.SetActive(i == row);
            Place(hint.rectTransform, .03f, .14f, row < 0 ? .94f : .29f, .76f);
            if (row < 0) return;

            var (types, required) = CityPuzzle.NeighborRule(building, available);
            int matched = 0;
            for (int i = 0; i < types.Length; i++)
            {
                bool present = plot >= 0 && puzzle.MatchesIcon(plot, types, i, swapFrom);
                if (present) matched++;
                ruleIcons[row][i].color = present ? Mint : new Color32(237, 228, 205, 255);
            }

            if (plot >= 0) hint.text += $"\n{Math.Min(matched, required)}/{required} nearby";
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
                Place(tray, right, .065f, width, .125f);
                Place(bubble, right, .205f, width, .115f);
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
                Place(bubble, .02f, .055f, .45f, .115f);
                Place(tray, .49f, .055f, .49f, .115f);
                bottom = .18f;
            }
            else
            {
                Place(tray, .14f, .05f, .72f, .19f * ratio);
                Place(bubble, .14f, .06f + .19f * ratio, .72f, .13f * ratio);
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
            progress.text = $"{puzzle.Filled}/{puzzle.Cells.Length}";
            progressFill.rectTransform.anchorMax = new Vector2((float)puzzle.Filled / puzzle.Cells.Length, 1);
            string details = ShowDistrict(puzzle, plot, choice);
            bubble.gameObject.SetActive(!game.Finished);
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
            hint.text = mistake ? $"−1 ♥   {message}" : message ?? details;
            if (plot >= 0 && building == CityPuzzle.Empty && message == null)
                hint.text += "\nNo repeats within a district";
            ShowNeighbors(puzzle, plot, building, swapFrom);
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

        public void RestorePreviews(CityModels models)
        {
            if (!previews.IsCreated()) BuildingPreviews.Render(models.Kit, previews);
        }

        public bool IsTray(GameObject hit) => hit != null && hit.transform.IsChildOf(tray);

        public void BeginPreview(char type)
        {
            float width = 1f / choices.Length;
            ghost.uvRect = new Rect(CityPuzzle.Buildings.IndexOf(type) * width, 0, width, 1);
            ghost.rectTransform.sizeDelta = Vector2.one * 78;
            ghost.enabled = true;
        }

        public void MovePreview(Vector2 point, bool visible)
        {
            ghost.enabled = visible;
            if (!visible) return;
            ghost.rectTransform.position = point + Vector2.up * (32 * ghost.canvas.scaleFactor);
        }

        public void HidePreview() => ghost.enabled = false;

        public void Dispose()
        {
            Object.Destroy(root);
            Object.Destroy(previews);
        }
    }
}
