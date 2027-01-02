using UnityEngine;
using UnityEngine.UI;

namespace HexPuzzle
{
    public class TraySlot : MonoBehaviour
    {
        [SerializeField] private BuildingInput input;
        [SerializeField] private Image card;
        [SerializeField] private Shadow shadow;
        [SerializeField] private RawImage icon;
        [SerializeField] private GameObject check;

        public void Setup(char type, HexBoardView board, Texture strip)
        {
            input.Board = board;
            input.Building = type;
            BuildingPreviews.Show(icon, strip, type);
        }

        public void Show(Color color, bool pressed, bool placed)
        {
            card.color = color;
            card.rectTransform.anchoredPosition = pressed ? Vector2.down * 3 : Vector2.zero;
            shadow.enabled = !pressed;
            icon.color = pressed ? new Color(1, 1, 1, .4f) : Color.white;
            check.SetActive(placed);
        }
    }
}
