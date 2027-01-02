using UnityEngine;
using UnityEngine.UI;
using static HexPuzzle.HudWidgets;

namespace HexPuzzle
{
    // A building, an arrow and the neighbors it needs. The icons depend on the level.
    public class BuildingRule : MonoBehaviour
    {
        [SerializeField] private RawImage building;
        [SerializeField] private GameObject any;
        [SerializeField] private Image[] neighbors;
        [SerializeField] private RawImage[] models;
        private static readonly Color Missing = new Color32(237, 228, 205, 255);

        public void Setup(char type, Texture strip, string available = CityPuzzle.Buildings)
        {
            BuildingPreviews.Show(building, strip, type);
            var (types, required) = CityPuzzle.NeighborRule(type, available);
            bool alternatives = required < types.Length;
            any.SetActive(alternatives);
            float start = alternatives ? .25f : 0f;
            float width = Mathf.Min(.36f, (1 - start) / types.Length);
            start += (1 - start - types.Length * width) / 2;
            for (int i = 0; i < neighbors.Length; i++)
            {
                neighbors[i].gameObject.SetActive(i < types.Length);
                if (i >= types.Length) continue;
                Place(neighbors[i].rectTransform, start + width * i + .012f, 0, width - .024f, 1);
                BuildingPreviews.Show(models[i], strip, types[i]);
            }
        }

        public void SetPresent(int neighbor, bool present) =>
            neighbors[neighbor].color = present ? Mint : Missing;
    }
}
