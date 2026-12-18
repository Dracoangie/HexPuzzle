using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static HexPuzzle.HudWidgets;

namespace HexPuzzle
{
    [RequireComponent(typeof(Camera))]
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private Material tileMaterial = null;
        private Camera view;
        private Lagoon lagoon;
        private CityModels models;
        private RectTransform safe, logo, actions, help, guide;
        private Transform fan;
        private float aspect;
        private Rect safeArea;

        private void Start()
        {
            view = GetComponent<Camera>();
            lagoon = gameObject.AddComponent<Lagoon>();
            models = new CityModels(tileMaterial);
            CreateIsland();

            var canvas = CreateCanvas("Main menu");
            safe = Box(canvas.transform, "Safe area", 0, 0, 1, 1);
            logo = Box(safe, "Title", 0, 0, 1, 1);
            Title("Hex", Honey, .14f, .43f, .72f, .61f, 6);
            Title("Puzzle", Paper, 0, 0, 1, .61f, -3);
            actions = Box(safe, "Actions", 0, 0, 1, 1);
            MenuButton(actions, "Play", Honey, () => SceneManager.LoadScene("SampleScene"),
                .05f, .54f, .9f, .44f, 34);
            MenuButton(actions, "How to play", Paper, () => help.gameObject.SetActive(true),
                .15f, .05f, .7f, .35f, 21);

            help = Panel(canvas.transform, new Color(.13f, .09f, .22f, .55f), 0, 0, 1, 1).rectTransform;
            guide = Card(help, Paper, 0, 0, 1, 1, 32, 8).rectTransform;
            Label(guide, "How to play", Ink, .05f, .82f, .9f, .13f, 31);
            Label(guide, "Tap a plot to see what its district needs. Drag a building from the tray to place it.", Ink, .08f, .59f, .84f, .2f, 18);
            Label(guide, "Matching buildings cannot touch, even across a border. Three mistakes end the game.", Ink, .08f, .385f, .84f, .2f, 18);
            Label(guide, "Move buildings within a district or drag them back to the tray. Round bases are fixed.", Ink, .08f, .18f, .84f, .2f, 18);
            MenuButton(guide, "Got it", Mint, () => help.gameObject.SetActive(false), .19f, .035f, .62f, .13f);
            help.gameObject.SetActive(false);
            Layout();
        }

        private void Title(string text, Color color, float x, float y, float w, float h, float angle)
        {
            var word = Label(logo, text, color, x, y, w, h, 108);
            word.horizontalOverflow = HorizontalWrapMode.Wrap;
            word.transform.localRotation = Quaternion.Euler(0, 0, angle);
            var outline = word.gameObject.AddComponent<Outline>();
            outline.effectColor = Ink;
            outline.effectDistance = new Vector2(3, -3);
            var shadow = word.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(0, -5);
            shadow.effectColor = Ink;
        }

        private void CreateIsland()
        {
            var island = new GameObject("Village").transform;
            var centers = new System.Collections.Generic.List<Vector3>();
            foreach (var cell in HexBoard.Create(1))
            {
                var point = new Vector3(2 * cell.Q + cell.R, 0, -Mathf.Sqrt(3) * cell.R);
                centers.Add(point);
                models.Decor(island, "hex_grass", point, 1).localScale = new Vector3(1, .52f, 1);
            }
            models.AddShore(island, centers, 1.42f, -.63f);

            models.Decor(island, "building_castle_blue", new Vector3(0, 0, .13f), .89f, 160);
            models.Decor(island, "building_home_A_red", new Vector3(-1, 0, -1.72f), 1.53f, 150);
            models.Decor(island, "building_market_yellow", new Vector3(1, 0, -1.72f), 1, 200);
            var mill = models.Decor(island, "building_windmill_red", new Vector3(2, 0, 0), 1.38f, 210);
            foreach (var part in mill.GetComponentsInChildren<Transform>())
                if (part.name.Contains("fan")) fan = part;
            models.Decor(island, "hills_A_trees", new Vector3(-2, 0, 0), 1.1f);
            models.Decor(island, "trees_A_medium", new Vector3(-1, 0, 1.7f), 1.25f);
            models.Decor(island, "trees_A_medium", new Vector3(1, 0, 1.7f), 1.15f);
            models.Decor(island, "cloud_small", new Vector3(-2.8f, 2.45f, 1.6f), .57f);
            models.Decor(island, "cloud_small", new Vector3(2.6f, 3.2f, 2), .41f);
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
            if (fan != null) fan.Rotate(0, 0, -20f * Time.deltaTime);
        }

        private void OnDestroy() => models?.Dispose();
    }
}
