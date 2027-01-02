using System;
using UnityEngine;
using UnityEngine.UI;

namespace HexPuzzle
{
    public class LevelButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Text number;
        [SerializeField] private Text[] stars;

        public void Setup(int level, int earned, Action open)
        {
            name = $"Level {level}";
            number.text = level.ToString();
            for (int i = 0; i < stars.Length; i++)
                if (i < earned) stars[i].color = HudWidgets.Honey;
            button.onClick.AddListener(() => open());
        }
    }
}
