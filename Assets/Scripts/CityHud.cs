using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HexPuzzle
{
    public class CityHud
    {
        private readonly Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        private readonly Color ink = new Color32(19, 34, 52, 255);
        private readonly Color paper = new Color32(244, 246, 239, 255);
        private readonly Text progress, district, hint;
        private readonly Image accent;
        private readonly Button[] buttons = new Button[5];
        private readonly string[] labels = { "House", "Park", "Shop", "Office", "Erase" };
        private const string Actions = CityPuzzle.Buildings + ".";
        public GameObject Root { get; }

        public CityHud(string title, Action<char> build, Action reset)
        {
            Root = new GameObject("City HUD", typeof(Canvas), typeof(GraphicRaycaster));
            Root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            if (EventSystem.current == null)
            {
                var events = new GameObject("Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(Root.transform);
            }

            var header = Panel(Root.transform, ink, 0, .91f, 1, 1);
            Label(header, title, paper, 0, .12f, .5f, .88f);
            progress = Label(header, "", paper, .51f, .12f, .77f, .88f);
            MakeButton(header, "Restart", .79f, .98f, reset);

            var footer = Panel(Root.transform, ink, 0, 0, 1, .21f);
            accent = Panel(footer, paper, 0, .97f, 1, 1).GetComponent<Image>();
            district = Label(footer, "", paper, 0, .55f, .37f, .94f);
            hint = Label(footer, "", paper, .37f, .55f, .99f, .94f);

            var bar = Panel(footer, ink, .01f, .01f, .99f, .56f);
            for (int i = 0; i < buttons.Length; i++)
            {
                char action = Actions[i];
                buttons[i] = MakeButton(bar, labels[i], i * .2f + .006f, i * .2f + .194f,
                    () => build(action));
            }
        }

        public void Refresh(CityPuzzle puzzle, int index, string message)
        {
            bool won = puzzle.Complete;
            bool editable = index >= 0 && !puzzle.IsFixed(index) && !won;
            var area = index >= 0 ? puzzle.DistrictAt(index) : null;
            progress.text = $"{puzzle.Filled} / {puzzle.Cells.Length} built";
            district.text = won ? "City complete!" : area?.name ?? "City plan";
            district.color = accent.color = won ? Color.cyan : area?.color ?? paper;
            hint.text = won ? "All districts complete!" : message ??
                (area == null ? "Select a plot to build." :
                editable ? "Meet the targets. No matching neighbors." : "Fixed building. Select another plot.");

            for (int i = 0; i < buttons.Length; i++)
            {
                char type = Actions[i];
                bool erase = type == CityPuzzle.Empty;
                int target = area?.needs.Count(c => c == type) ?? 0;
                int count = area == null ? 0 : puzzle.Count(area, type);
                buttons[i].interactable = editable && (erase ? puzzle.At(index) != CityPuzzle.Empty : count < target);
                buttons[i].GetComponentInChildren<Text>().text = area == null || erase ? labels[i] :
                    $"{labels[i]}\n{count} / {target}";
            }
        }

        private Button MakeButton(Transform parent, string title, float left, float right, Action click)
        {
            var rect = Panel(parent, paper, left, .09f, right, .91f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            var colors = button.colors;
            colors.disabledColor = new Color(.55f, .62f, .69f, 1);
            colors.highlightedColor = new Color(.64f, .94f, .87f);
            button.colors = colors;
            button.onClick.AddListener(() => click());
            Label(rect, title, ink, .04f, .05f, .96f, .95f);
            return button;
        }

        private Text Label(Transform parent, string value, Color color, float x, float y, float right, float top)
        {
            var label = Rect(parent, "Label", x, y, right, top).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 7;
            label.resizeTextMaxSize = 24;
            label.color = color;
            label.text = value;
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform Panel(Transform parent, Color color, float x, float y, float right, float top)
        {
            var rect = Rect(parent, "Panel", x, y, right, top);
            rect.gameObject.AddComponent<Image>().color = color;
            return rect;
        }

        private static RectTransform Rect(Transform parent, string name, float x, float y, float right, float top)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(x, y);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
    }
}
