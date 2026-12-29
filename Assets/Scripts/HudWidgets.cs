using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace HexPuzzle
{
    // All coordinates are fractions of the parent, measured from the bottom left.
    public static class HudWidgets
    {
        public static readonly Color Ink = new Color32(43, 35, 67, 255);
        public static readonly Color Paper = new Color32(255, 240, 197, 255);
        public static readonly Color Peach = new Color32(255, 139, 111, 255);
        public static readonly Color Honey = new Color32(255, 207, 87, 255);
        public static readonly Color Mint = new Color32(118, 222, 169, 255);
        public static readonly Color Shade = new Color32(39, 31, 62, 215);
        private static Sprite frame;
        private static Font pixelFont;

        public static GameObject CreateCanvas(string name)
        {
            var root = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root.GetComponent<Canvas>().pixelPerfect = true;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(500, 500);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (EventSystem.current == null)
            {
                var events = new GameObject("Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(root.transform, false);
                if (Application.isMobilePlatform && Screen.dpi > 0)
                    events.GetComponent<EventSystem>().pixelDragThreshold = Mathf.Clamp(Mathf.RoundToInt(Screen.dpi / 20), 6, 40);
            }
            return root;
        }

        public static Rect SafeBounds(Rect pixels)
        {
            if (pixels.width <= 0 || pixels.height <= 0) return new Rect(0, 0, 1, 1);
            return new Rect(pixels.x / Screen.width, pixels.y / Screen.height,
                pixels.width / Screen.width, pixels.height / Screen.height);
        }

        // A single nine-slice keeps corners, highlights and shadows on the pixel grid.
        private static Sprite PixelFrame()
        {
            if (frame != null) return frame;
            const int size = 17;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int dx = Mathf.Min(x, size - 1 - x);
                int dy = Mathf.Min(y, size - 1 - y);
                int edge = Mathf.Min(dx, dy, dx + dy - 3);
                Color pixel = Color.white;
                if (edge < 0) pixel = Color.clear;
                else if (edge == 0) pixel = Ink;
                else if (y <= 2 || x == size - 2) pixel = new Color32(182, 152, 172, 255);
                else if (edge > 1) pixel = new Color32(255, 247, 232, 255);
                texture.SetPixel(x, y, pixel);
            }
            texture.Apply(false, true);
            frame = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f,
                100, 0, SpriteMeshType.FullRect, Vector4.one * 6);
            return frame;
        }

        public static Image Card(Transform parent, Color color, float x, float y, float w, float h,
            float radius = 18, float depth = 4)
        {
            var image = Panel(parent, color, x, y, w, h);
            image.sprite = PixelFrame();
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f / Mathf.Clamp(radius / 10f, 1f, 3f);
            if (depth > 0)
            {
                var shadow = image.gameObject.AddComponent<Shadow>();
                shadow.effectDistance = new Vector2(0, -depth);
                shadow.effectColor = Shade;
            }
            return image;
        }

        public static Button MenuButton(Transform parent, string text, Color color, Action click,
            float x, float y, float width, float height, int size = 22)
        {
            var card = Card(parent, color, x, y, width, height, 30, 5);
            card.name = text;
            Label(card.transform, text, Ink, .05f, .12f, .9f, .76f, size);
            return Clickable(card, click);
        }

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
            if (pixelFont == null) pixelFont = Resources.Load<Font>("IslandPixel");
            label.font = pixelFont;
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
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(.88f, .85f, .81f);
            colors.disabledColor = Color.white;
            button.colors = colors;
            button.onClick.AddListener(() => action());
            return button;
        }

        public static Image[] BuildingRule(RectTransform row, RenderTexture strip, char building,
            string available = CityPuzzle.Buildings)
        {
            var source = Card(row, Honey, 0, 0, .21f, 1, 10, 0);
            Model(source.transform, strip, building);
            for (int i = 0; i < 3; i++)
                Panel(row, Ink, .235f + i * .017f, .29f + i * .07f, .018f, .42f - i * .14f).raycastTarget = false;
            return NeighborIcons(Box(row, "Neighbors", .31f, 0, .69f, 1), strip, building, available);
        }

        private static Image[] NeighborIcons(RectTransform row, RenderTexture strip, char building,
            string available = CityPuzzle.Buildings)
        {
            var (types, required) = CityPuzzle.NeighborRule(building, available);
            bool alternatives = required < types.Length;
            float start = alternatives ? .25f : 0f;
            if (alternatives) Label(row, $"Any {required}", Ink, 0, 0, start, 1, 15);
            float width = Mathf.Min(.36f, (1 - start) / types.Length);
            start += (1 - start - types.Length * width) / 2;
            var icons = new Image[types.Length];
            for (int i = 0; i < types.Length; i++)
            {
                var icon = Card(row, new Color32(237, 228, 205, 255),
                    start + width * i + .012f, 0, width - .024f, 1, 10, 0);
                icon.name = $"Neighbor {types[i]}";
                icon.raycastTarget = false;
                Model(icon.transform, strip, types[i]);
                icons[i] = icon;
            }
            return icons;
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
