using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static HexPuzzle.HudWidgets;
using Object = UnityEngine.Object;

namespace HexPuzzle
{
    public class CityHud
    {
        private readonly GameObject root;
        private readonly RenderTexture previews;
        private readonly RectTransform sidebar, header;
        private readonly DistrictCard[] cards;
        private readonly Text progress, hint;
        private readonly Image progressFill;
        private readonly RawImage ghost;

        public CityHud(CityLevel level, CityPuzzle puzzle, CityModels buildings, HexBoardView board, Action reset,
            float tilt, Action<float> changeTilt)
        {
            previews = BuildingPreviews.Create(buildings);
            root = new GameObject("City HUD", typeof(Canvas), typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            if (EventSystem.current == null)
            {
                var events = new GameObject("Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(root.transform);
            }

            header = Box(root.transform, "Header", 0, 0, 1, 1);
            Label(header, level.title, Paper, .025f, .43f, .31f, .51f, 26, TextAnchor.MiddleLeft);
            hint = Label(header, "", Mint, .025f, .06f, .31f, .34f, 15, TextAnchor.MiddleLeft);
            progress = Label(header, "", Mint, .345f, .32f, .13f, .5f, 18);
            var track = Panel(header, Slate, .35f, .23f, .12f, .065f);
            progressFill = Panel(track.transform, Mint, 0, 0, 1, 1);
            AddTiltControl(tilt, changeTilt);
            var restart = Panel(header, Slate, .845f, .2f, .13f, .6f);
            Clickable(restart, reset);
            Label(restart.transform, "Restart", Paper, .04f, .15f, .92f, .7f, 17);

            sidebar = Box(root.transform, "Districts", 0, 0, 1, 1);
            cards = new DistrictCard[level.districts.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = new DistrictCard(sidebar, level.districts[i], previews, board);
                cards[i].BindClues(puzzle);
            }

            var preview = Box(root.transform, "Drag preview", .5f, .5f, 0, 0);
            ghost = preview.gameObject.AddComponent<RawImage>();
            ghost.texture = previews;
            ghost.raycastTarget = false;
            ghost.enabled = false;
        }

        private void AddTiltControl(float angle, Action<float> changeTilt)
        {
            var control = Box(header, "Tilt", .515f, .15f, .29f, .7f);
            var label = Label(control, "", Paper, 0, .15f, .44f, .7f, 16);
            var touchArea = Panel(control, Color.clear, .47f, 0, .53f, 1);
            var track = Panel(touchArea.transform, Slate, 0, .45f, 1, .1f);
            var handle = Panel(track.transform, Mint, 0, 0, 1, 1).rectTransform;
            handle.sizeDelta = new Vector2(15, 16);
            var slider = touchArea.gameObject.AddComponent<Slider>();
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = 30;
            slider.maxValue = 80;
            slider.wholeNumbers = true;
            slider.value = angle;
            label.text = $"Tilt {angle:0}°";
            slider.onValueChanged.AddListener(value =>
            {
                label.text = $"Tilt {value:0}°";
                changeTilt(value);
            });
        }

        public Rect Layout(float aspect)
        {
            bool portrait = aspect < 1;
            float side = Mathf.Clamp(.4f / aspect, .22f, .33f);
            float width = portrait ? 1 : 1 - side;
            float top = portrait ? .91f : .89f;
            float bottom = portrait ? .4f : .024f;
            Place(header, 0, top, 1, 1 - top);
            if (portrait) Place(sidebar, .015f, .01f, .97f, .38f);
            else Place(sidebar, width, .025f, side - .023f, top - .025f);

            int columns = portrait ? 2 : 1;
            int rows = Mathf.CeilToInt((float)cards.Length / columns);
            for (int i = 0; i < cards.Length; i++)
                Place(cards[i].Root, (i % columns + .015f) / columns, 1 - (i / columns + .96f) / rows,
                    .97f / columns, .92f / rows);

            return new Rect(.02f, bottom, width - .04f, top - bottom);
        }

        public void Refresh(CityPuzzle puzzle, District area, string message)
        {
            foreach (var card in cards) card.Refresh(puzzle, area);
            progress.text = $"{puzzle.Filled} / {puzzle.Cells.Length}";
            progressFill.rectTransform.anchorMax = new Vector2((float)puzzle.Filled / puzzle.Cells.Length, 1);
            hint.color = puzzle.Complete ? Mint : area?.color ?? Mint;
            hint.text = puzzle.Complete ? "City complete!" : message ?? "Drag a building to its district";
        }

        public void ShowPreview(RequirementDrag source, Vector2 point, bool returning)
        {
            if (source.PlotIndex >= 0)
            {
                hint.text = returning ? "Release to return the building" : "Move or return to the district card";
                source.GetComponent<Image>().color = returning ? Mint : source.Area.color;
            }
            if (!ghost.enabled)
            {
                ghost.uvRect = source.GetComponentInChildren<RawImage>().uvRect;
                float size = Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) * .14f, 56, 124);
                ghost.rectTransform.sizeDelta = Vector2.one * size;
                ghost.enabled = true;
            }
            // Keep the drop point visible beneath the moving model.
            ghost.rectTransform.position = point + Vector2.up * ghost.rectTransform.sizeDelta.y * .38f;
        }

        public void HidePreview() => ghost.enabled = false;

        public void Dispose()
        {
            Object.Destroy(root);
            Object.Destroy(previews);
        }
    }
}
