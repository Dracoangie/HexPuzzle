using System;
using System.Collections.Generic;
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
        private readonly RectTransform safe, header, title, tilt, restart, tray;
        private readonly Text progress, hint;
        private readonly Text[] hearts = new Text[CityGame.StartingLives];
        private static readonly Color Coral = new Color32(255, 116, 117, 255);
        private readonly RectTransform defeat, dialog;
        private readonly Text reason;
        private readonly Image progressFill;
        private readonly RawImage ghost;
        private readonly Image[] choices = new Image[CityPuzzle.Buildings.Length];
        private readonly Dictionary<District, string> goals = new();
        private static readonly string[] Names = { "House", "Park", "Shop", "Office" };

        public CityHud(CityLevel level, CityModels buildings, HexBoardView board, Action reset,
            float angle, Action<float> changeTilt)
        {
            previews = new RenderTexture(128 * choices.Length, 128, 24, RenderTextureFormat.ARGB32)
            {
                name = "Building previews",
                antiAliasing = 2
            };
            RestorePreviews(buildings);
            root = new GameObject("City HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(500, 500);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (EventSystem.current == null)
            {
                var events = new GameObject("Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(root.transform);
                if (Application.isMobilePlatform && Screen.dpi > 0)
                    events.GetComponent<EventSystem>().pixelDragThreshold = Mathf.Clamp(Mathf.RoundToInt(Screen.dpi / 20), 6, 40);
            }

            safe = Box(root.transform, "Safe area", 0, 0, 1, 1);
            header = Box(safe, "Header", 0, 0, 1, 1);
            title = Box(header, "Level", 0, 0, 1, 1);
            Label(title, level.title, Paper, 0, .28f, .55f, .64f, 25, TextAnchor.MiddleLeft);
            for (int i = 0; i < hearts.Length; i++)
                hearts[i] = Label(title, "♥", Coral, .57f + .08f * i, .28f, .08f, .64f, 27);
            progress = Label(title, "", Mint, .82f, .28f, .18f, .64f, 17, TextAnchor.MiddleRight);
            var track = Panel(title, Slate, 0, .12f, 1, .06f);
            progressFill = Panel(track.transform, Mint, 0, 0, 1, 1);
            tilt = AddTiltControl(angle, changeTilt);
            var button = Panel(header, Slate, 0, 0, 1, 1);
            restart = button.rectTransform;
            Clickable(button, reset);
            Label(restart, "Restart", Paper, .06f, .1f, .88f, .8f, 17);

            foreach (var area in level.districts) goals[area] = Describe(area);
            hint = Label(safe, "", Mint, 0, 0, 1, 1, 17);
            tray = Panel(safe, Slate, 0, 0, 1, 1).rectTransform;
            tray.name = "Building tray";
            for (int i = 0; i < choices.Length; i++)
            {
                char type = CityPuzzle.Buildings[i];
                float width = 1f / choices.Length;
                var slot = Panel(tray, Paper, (i + .045f) * width, .08f, .91f * width, .84f);
                slot.name = Names[i];
                choices[i] = slot;
                var input = slot.gameObject.AddComponent<BuildingInput>();
                input.Board = board;
                input.Building = type;
                Model(slot.transform, previews, type);
            }

            var preview = Box(root.transform, "Drag preview", .5f, .5f, 0, 0);
            preview.gameObject.AddComponent<Canvas>();
            ghost = preview.gameObject.AddComponent<RawImage>();
            ghost.texture = previews;
            ghost.raycastTarget = false;
            ghost.enabled = false;

            defeat = Panel(root.transform, new Color(0, .03f, .08f, .8f), 0, 0, 1, 1).rectTransform;
            defeat.name = "Game over";
            dialog = Panel(defeat, Slate, 0, 0, 1, 1).rectTransform;
            Label(dialog, "Game over", Paper, .05f, .68f, .9f, .23f, 32);
            Label(dialog, "No lives left", Coral, .05f, .53f, .9f, .15f, 19);
            reason = Label(dialog, "", Paper, .04f, .34f, .92f, .18f, 16);
            var retry = Panel(dialog, Mint, .18f, .08f, .64f, .23f);
            Clickable(retry, reset);
            Label(retry.transform, "Try again", Ink, .06f, .1f, .88f, .8f, 20);
            defeat.gameObject.SetActive(false);
        }

        private static string Describe(District area)
        {
            var types = new List<string>();
            for (int i = 0; i < Names.Length; i++)
            {
                int count = 0;
                foreach (char type in area.needs)
                    if (type == CityPuzzle.Buildings[i]) count++;
                if (count > 0) types.Add(count == 1 ? Names[i] : $"{count} {Names[i]}s");
            }
            return area.name + "   /   " + string.Join("  ·  ", types);
        }

        private RectTransform AddTiltControl(float angle, Action<float> changeTilt)
        {
            var control = Box(header, "Tilt", 0, 0, 1, 1);
            var label = Label(control, "", Paper, 0, .1f, .38f, .8f, 17);
            var touchArea = Panel(control, Color.clear, .43f, 0, .57f, 1);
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
            return control;
        }

        public Rect Layout(float aspect, Rect safePixels)
        {
            var bounds = new Rect(safePixels.x / Screen.width, safePixels.y / Screen.height,
                safePixels.width / Screen.width, safePixels.height / Screen.height);
            if (bounds.width <= 0 || bounds.height <= 0) bounds = new Rect(0, 0, 1, 1);
            Place(safe, bounds.x, bounds.y, bounds.width, bounds.height);
            float ratio = aspect * bounds.width / bounds.height;
            float dialogWidth = Mathf.Min(.86f, .82f / ratio) * bounds.width;
            float dialogHeight = Mathf.Min(.48f, .51f * ratio) * bounds.height;
            Place(dialog, bounds.center.x - dialogWidth / 2, bounds.center.y - dialogHeight / 2,
                dialogWidth, dialogHeight);
            bool narrow = ratio < 1;
            float top = narrow ? .86f : .89f;
            Place(header, .04f, top, .92f, 1 - top);
            Place(title, 0, narrow ? .51f : .07f, narrow ? 1 : .45f, narrow ? .48f : .86f);
            Place(tilt, narrow ? 0 : .49f, .04f, narrow ? .62f : .31f, narrow ? .44f : .92f);
            Place(restart, narrow ? .71f : .84f, narrow ? .04f : .1f, narrow ? .29f : .16f, narrow ? .44f : .8f);

            float trayHeight = Mathf.Min(.17f, ratio * .24f);
            float trayWidth = Mathf.Min(.92f, 3.8f * trayHeight / ratio);
            Place(tray, (1 - trayWidth) / 2, .024f, trayWidth, trayHeight);
            Place(hint.rectTransform, .03f, trayHeight + .034f, .94f, .046f);
            float bottom = trayHeight + .09f;
            return new Rect(bounds.x + .025f * bounds.width, bounds.y + bottom * bounds.height,
                .95f * bounds.width, (top - bottom) * bounds.height);
        }

        public void Refresh(CityGame game, District area, char choice, string message = null, bool mistake = false)
        {
            var puzzle = game.Puzzle;
            for (int i = 0; i < hearts.Length; i++)
                hearts[i].color = i < game.Lives ? Coral : Slate;
            defeat.gameObject.SetActive(game.Lost);
            if (game.Lost) reason.text = message;
            progress.text = $"{puzzle.Filled} / {puzzle.Cells.Length}";
            progressFill.rectTransform.anchorMax = new Vector2((float)puzzle.Filled / puzzle.Cells.Length, 1);
            for (int i = 0; i < choices.Length; i++)
                choices[i].color = CityPuzzle.Buildings[i] == choice ? Mint : Paper;
            hint.color = mistake ? Coral : area?.color ?? Mint;
            hint.text = puzzle.Complete ? "City complete!" : message ??
                (area != null ? goals[area] : choice != CityPuzzle.Empty ? "Tap a plot" : "Tap a plot or drag a building");
        }

        public void RestorePreviews(CityModels models)
        {
            if (!previews.IsCreated()) BuildingPreviews.Render(models, previews);
        }

        public bool IsTray(GameObject hit) => hit != null && hit.transform.IsChildOf(tray);

        public void BeginPreview(char type)
        {
            float width = 1f / choices.Length;
            ghost.uvRect = new Rect(CityPuzzle.Buildings.IndexOf(type) * width, 0, width, 1);
            ghost.rectTransform.sizeDelta = Vector2.one * 78;
            ghost.enabled = true;
        }

        public void MovePreview(Vector2 point)
        {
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
