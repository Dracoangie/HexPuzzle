using UnityEngine;
using static HexPuzzle.HudWidgets;

namespace HexPuzzle
{
    [RequireComponent(typeof(Camera))]
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private CityLevel[] levels;
        [SerializeField] private IslandKit kit;
        [SerializeField] private LevelButton levelButton;
        [Header("Scene objects")]
        [SerializeField] private Lagoon lagoon;
        [SerializeField] private RectTransform safe, logo, actions, guide, selector;
        [SerializeField] private GameObject help;
        [Tooltip("One per building, in the order of CityPuzzle.Buildings")]
        [SerializeField] private BuildingRule[] rules;
        private Camera view;
        private RenderTexture previews;
        private float aspect;
        private Rect safeArea;

        private void Start()
        {
            view = GetComponent<Camera>();
            AddLevelButtons();
            Layout();
        }

        // The list of levels decides how many buttons there are.
        private void AddLevelButtons()
        {
            const int columns = 3;
            float step = .6f / Mathf.CeilToInt((float)levels.Length / columns);
            for (int i = 0; i < levels.Length; i++)
            {
                int row = i / columns;
                int count = Mathf.Min(columns, levels.Length - row * columns);
                float x = .5f - count * .15f + (i % columns) * .3f;
                var button = Instantiate(levelButton, selector, false);
                Place((RectTransform)button.transform, x + .015f, .8f - (row + 1) * step, .27f, step * .87f);
                int index = i;
                button.Setup(i + 1, LevelProgress.Stars(levels[i]), () => HexBoardView.LoadLevel(levels, index));
            }
        }

        // Called by the "How to play" button in the scene.
        public void ShowHelp()
        {
            if (previews == null)
            {
                previews = BuildingPreviews.CreateStrip(kit);
                for (int i = 0; i < rules.Length; i++)
                    rules[i].Setup(CityPuzzle.Buildings[i], previews);
            }
            else if (!previews.IsCreated())
                BuildingPreviews.Render(kit, previews);
            help.SetActive(true);
        }

        private void OnDestroy()
        {
            if (previews != null) Destroy(previews);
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
            float guideHeight = Mathf.Min(.9f * bounds.height, h * 1.32f);
            Place(guide, bounds.center.x - w / 2, bounds.center.y - guideHeight / 2, w, guideHeight);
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
