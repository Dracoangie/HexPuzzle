using System;
using UnityEngine;
using UnityEngine.UI;

namespace HexPuzzle
{
    // All coordinates are fractions of the parent, measured from the bottom left.
    public static class HudWidgets
    {
        public static readonly Color Ink = new Color32(18, 35, 54, 255);
        public static readonly Color Paper = new Color32(250, 248, 238, 255);
        public static readonly Color Slate = new Color32(42, 63, 85, 255);
        public static readonly Color Mint = new Color32(109, 232, 189, 255);

        public static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Place(rect, x, y, w, h);
            return rect;
        }

        public static void Place(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = new Vector2(x, y);
            rect.anchorMax = new Vector2(x + w, y + h);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public static Image Panel(Transform parent, Color color, float x, float y, float w, float h)
        {
            var image = Box(parent, "Panel", x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Text Label(Transform parent, string value, Color color, float x, float y,
            float w, float h, int maxSize = 22, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var label = Box(parent, "Label", x, y, w, h).gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontStyle = FontStyle.Bold;
            label.alignment = alignment;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 6;
            label.resizeTextMaxSize = maxSize;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.color = color;
            label.text = value;
            label.raycastTarget = false;
            return label;
        }

        public static Button Clickable(Image background, Action action)
        {
            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.highlightedColor = new Color(.65f, .98f, .85f);
            colors.disabledColor = Color.white;
            button.colors = colors;
            button.onClick.AddListener(() => action());
            return button;
        }

        public static RawImage Model(Transform parent, RenderTexture strip, char type)
        {
            var rect = Box(parent, "Model", 0, 0, 1, 1);
            var fit = rect.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = 1;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            var icon = rect.gameObject.AddComponent<RawImage>();
            icon.texture = strip;
            float width = 1f / CityPuzzle.Buildings.Length;
            icon.uvRect = new Rect(CityPuzzle.Buildings.IndexOf(type) * width, 0, width, 1);
            icon.raycastTarget = false;
            return icon;
        }
    }
}
