using UnityEngine;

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

        public static Rect SafeBounds(Rect pixels)
        {
            if (pixels.width <= 0 || pixels.height <= 0) return new Rect(0, 0, 1, 1);
            return new Rect(pixels.x / Screen.width, pixels.y / Screen.height,
                pixels.width / Screen.width, pixels.height / Screen.height);
        }

        public static void Place(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = new Vector2(x, y);
            rect.anchorMax = new Vector2(x + w, y + h);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
