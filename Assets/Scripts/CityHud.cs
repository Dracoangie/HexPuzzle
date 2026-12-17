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
        private readonly RectTransform tray, sidebar, header;
        private readonly DistrictCard[] cards;
        private readonly Text progress, hint;
        private readonly Image progressFill;
        private readonly Button[] tools = new Button[5];
        private readonly RawImage[] models = new RawImage[4];
        private const string Actions = CityPuzzle.Buildings + ".";
        private static readonly string[] Names = { "House", "Park", "Shop", "Office", "Erase" };

        public CityHud(CityLevel level, CityModels buildings, Action<char> build, Action reset,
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
            Label(header, level.title, Paper, .025f, .22f, .31f, .56f, 27, TextAnchor.MiddleLeft);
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
                cards[i] = new DistrictCard(sidebar, level.districts[i], previews);

            tray = Box(root.transform, "Construction", 0, 0, 1, 1);
            hint = Label(tray, "", Paper, 0, .74f, 1, .24f, 18);
            for (int i = 0; i < tools.Length; i++)
            {
                char type = Actions[i];
                var slot = Panel(tray, Slate, i * .2f + .01f, .05f, .18f, .61f);
                slot.name = Names[i];
                tools[i] = Clickable(slot, () => build(type));
                if (type == CityPuzzle.Empty)
                    Label(slot.transform, "Erase", Paper, .04f, .2f, .92f, .6f, 17);
                else
                    models[i] = Model(slot.transform, previews, type);
            }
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
            float trayWidth = Mathf.Min(width * .92f, .82f / aspect);
            float top = portrait ? .92f : .89f;
            float bottom = portrait ? .48f : .21f;
            Place(header, 0, top, 1, 1 - top);
            Place(tray, (width - trayWidth) / 2, portrait ? .32f : 0, trayWidth, portrait ? .16f : .21f);
            if (portrait) Place(sidebar, .015f, .01f, .97f, .30f);
            else Place(sidebar, width, .025f, side - .023f, top - .025f);

            int columns = portrait ? 2 : 1;
            int rows = Mathf.CeilToInt((float)cards.Length / columns);
            for (int i = 0; i < cards.Length; i++)
                Place(cards[i].Root, (i % columns + .015f) / columns, 1 - (i / columns + .96f) / rows,
                    .97f / columns, .92f / rows);

            return new Rect(.02f, bottom, width - .04f, top - bottom);
        }

        public void Refresh(CityPuzzle puzzle, int index, string message)
        {
            var area = index >= 0 ? puzzle.DistrictAt(index) : null;
            foreach (var card in cards) card.Refresh(puzzle, area);
            progress.text = $"{puzzle.Filled} / {puzzle.Cells.Length}";
            progressFill.rectTransform.anchorMax = new Vector2((float)puzzle.Filled / puzzle.Cells.Length, 1);
            bool available = false;
            for (int i = 0; i < tools.Length; i++)
            {
                bool allowed = index >= 0 && !puzzle.Complete && puzzle.CanPlace(index, Actions[i]);
                tools[i].interactable = allowed;
                tools[i].image.color = allowed ? (i == 4 ? new Color32(180, 77, 70, 255) : Paper) : Slate;
                if (i == 4) continue;
                available |= allowed;
                models[i].color = new Color(1, 1, 1, allowed || index < 0 ? 1 : .28f);
            }
            hint.color = puzzle.Complete ? Mint : area?.color ?? Paper;
            hint.text = puzzle.Complete ? "City complete!" : message ??
                (area == null ? "Select a plot to build" :
                puzzle.IsFixed(index) ? "Fixed building" :
                available ? area.name : puzzle.At(index) == CityPuzzle.Empty ?
                "No valid building here. Change another plot." : "Erase to clear this plot");
        }

        public void Dispose()
        {
            Object.Destroy(root);
            Object.Destroy(previews);
        }
    }
}
