using UnityEngine;
using UnityEngine.UI;
using static HexPuzzle.HudWidgets;

namespace HexPuzzle
{
    [RequireComponent(typeof(Camera))]
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private GameObject village = null;
        [SerializeField] private CityLevel[] levels;
        private Camera view;
        private RenderTexture previews;
        private Lagoon lagoon;
        private RectTransform safe, logo, actions, help, guide, selector;
        private float aspect;
        private Rect safeArea;

        private void Start()
        {
            view = GetComponent<Camera>();
            lagoon = gameObject.AddComponent<Lagoon>();
            Instantiate(village);

            var canvas = CreateCanvas("Main menu");
            safe = Box(canvas.transform, "Safe area", 0, 0, 1, 1);
            logo = Box(safe, "Title", 0, 0, 1, 1);
            Title("HEX", Honey, .14f, .45f, .72f, .55f);
            Title("PUZZLE", Paper, 0, 0, 1, .52f);
            actions = Box(safe, "Actions", 0, 0, 1, 1);
            MenuButton(actions, "Play", Honey, () => selector.parent.gameObject.SetActive(true),
                .05f, .54f, .9f, .44f, 34);
            MenuButton(actions, "How to play", Paper, ShowHelp,
                .15f, .05f, .7f, .35f, 21);

            CreateLevelMenu(canvas.transform);
            help = Panel(canvas.transform, new Color(.13f, .09f, .22f, .55f), 0, 0, 1, 1).rectTransform;
            guide = Card(help, Paper, 0, 0, 1, 1, 32, 8).rectTransform;
            Label(guide, "How to play", Ink, .05f, .86f, .9f, .11f, 30);
            Label(guide, "Tap a plot. Drag in a building marked Needed. No repeats in a district. Round bases are fixed.", Ink, .07f, .72f, .86f, .14f, 17);
            Label(guide, "Drag to swap inside the blue district. Neighbors light up across borders. Matching buildings cannot touch.", Ink, .07f, .59f, .86f, .13f, 17);
            Label(guide, "Tap a building to see its neighbors. Green means present. A red flash costs one heart.", Ink, .07f, .17f, .86f, .095f, 15);
            MenuButton(guide, "Got it", Mint, () => help.gameObject.SetActive(false), .19f, .035f, .62f, .13f);
            help.gameObject.SetActive(false);
            Layout();
        }

        private void CreateLevelMenu(Transform root)
        {
            var overlay = Panel(root, new Color(.13f, .09f, .22f, .55f), 0, 0, 1, 1);
            overlay.name = "Level menu";
            selector = Card(overlay.transform, Paper, 0, 0, 1, 1, 32, 8).rectTransform;
            Label(selector, "Choose a level", Ink, .05f, .81f, .9f, .15f, 30);
            float step = .6f / levels.Length;
            for (int i = 0; i < levels.Length; i++)
            {
                var level = levels[i];
                var row = Card(selector, Mint, .07f, .8f - (i + 1) * step, .86f, step * .87f, 20, 5);
                row.name = level.title;
                int index = i;
                Clickable(row, () => HexBoardView.LoadLevel(levels, index));
                var badge = Card(row.transform, Honey, .035f, .16f, .14f, .68f, 12, 0);
                Label(badge.transform, (i + 1).ToString(), Ink, 0, 0, 1, 1, 24);
                Label(row.transform, level.title, Ink, .21f, .45f, .54f, .47f, 21, TextAnchor.MiddleLeft);
                int plots = string.Concat(level.map).Length;
                Label(row.transform, $"{plots} plots  ·  {level.districts.Length} districts", Ink,
                    .21f, .09f, .54f, .34f, 14, TextAnchor.MiddleLeft);
                int stars = LevelProgress.Stars(level);
                var score = Card(row.transform, Ink, .76f, .26f, .21f, .48f, 10, 0);
                for (int star = 0; star < CityGame.StartingLives; star++)
                    Label(score.transform, "★", star < stars ? Honey : new Color32(115, 107, 124, 255),
                        .05f + star * .3f, .05f, .3f, .9f, 18);
            }
            MenuButton(selector, "Back", Honey, () => overlay.gameObject.SetActive(false), .26f, .045f, .48f, .115f);
            overlay.gameObject.SetActive(false);
        }

        private void ShowHelp()
        {
            if (previews == null)
            {
                previews = BuildingPreviews.CreateStrip(Resources.Load<IslandKit>("IslandKit"));
                RuleRow(.51f, 'H', "House");
                RuleRow(.43f, 'P', "Grove");
                RuleRow(.35f, 'S', "Market");
                RuleRow(.27f, 'O', "Windmill");
            }
            else if (!previews.IsCreated())
                BuildingPreviews.Render(Resources.Load<IslandKit>("IslandKit"), previews);
            help.gameObject.SetActive(true);
        }

        private void RuleRow(float y, char type, string name)
        {
            var tag = Card(guide, Honey, .07f, y, .26f, .068f, 10, 0);
            Label(tag.transform, name, Ink, .04f, 0, .92f, 1, 16);
            NeighborIcons(Box(guide, name + " neighbors", .36f, y, .56f, .068f), previews, type);
        }

        private void OnDestroy()
        {
            if (previews != null) Destroy(previews);
        }

        private void Title(string text, Color color, float x, float y, float w, float h)
        {
            var word = Label(logo, text, color, x, y, w, h, 108);
            word.horizontalOverflow = HorizontalWrapMode.Wrap;
            var outline = word.gameObject.AddComponent<Outline>();
            outline.effectColor = Ink;
            outline.effectDistance = new Vector2(3, -3);
            var shadow = word.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(0, -5);
            shadow.effectColor = Ink;
        }

        private void Layout()
        {
            aspect = view.aspect;
            safeArea = Screen.safeArea;
            Rect bounds = SafeBounds(safeArea);
            Place(safe, bounds.x, bounds.y, bounds.width, bounds.height);
            float ratio = bounds.width * aspect / bounds.height;
            bool wide = ratio > 1.1f;
            if (wide)
            {
                Place(logo, .035f, .51f, .41f, .4f);
                Place(actions, .055f, .1f, .37f, .34f);
            }
            else
            {
                Place(logo, .1f, .735f, .8f, .22f);
                Place(actions, .14f, .052f, .72f, .18f);
            }
            float w = Mathf.Min(.9f, .92f / ratio) * bounds.width;
            float h = Mathf.Min(.9f, ratio * .99f) * bounds.height;
            Place(guide, bounds.center.x - w / 2, bounds.center.y - h / 2, w, h);
            Place(selector, bounds.center.x - w * .46f, bounds.center.y - h * .45f, w * .92f, h * .9f);

            float size = Mathf.Max(3.55f / (ratio * (wide ? .5f : .94f)), 3.12f / (wide ? .85f : .48f)) / bounds.height;
            view.orthographicSize = size;
            transform.rotation = Quaternion.Euler(28, 0, 0);
            float x = bounds.x + bounds.width * (wide ? .722f : .5f);
            transform.position = Vector3.up * 1.15f - transform.forward * 16
                + transform.right * ((1 - 2 * x) * size * aspect)
                + transform.up * ((1 - 2 * bounds.center.y) * size);
            lagoon.Fit(view);
        }

        private void Update()
        {
            if (aspect != view.aspect || safeArea != Screen.safeArea) Layout();
        }
    }
}
