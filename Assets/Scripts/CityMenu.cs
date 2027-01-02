using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static HexPuzzle.HudWidgets;

namespace HexPuzzle
{
    // One modal for the game controls and both end states.
    // The buttons and the slider call the public methods from the scene.
    public class CityMenu : MonoBehaviour
    {
        [SerializeField] private RectTransform sheet, home;
        [SerializeField] private Text heading, detail, badge, primaryText, secondaryText, tiltText;
        [SerializeField] private GameObject replay, tilt;
        [SerializeField] private Slider tiltSlider;
        private Action restart, nextLevel;
        private Action<float> changeTilt;
        private bool finished, won;
        public bool Visible => gameObject.activeSelf;

        public void Setup(Action reset, float angle, Action<float> onTilt, Action next)
        {
            restart = reset;
            changeTilt = onTilt;
            nextLevel = next;
            tiltSlider.SetValueWithoutNotify(angle);
            ShowTilt(angle);
        }

        public void Layout(Rect bounds, float ratio)
        {
            float width = Mathf.Min(.86f, .92f / ratio) * bounds.width;
            float height = Mathf.Min(.82f, .77f * ratio) * bounds.height;
            Place(sheet, bounds.center.x - width / 2, bounds.center.y - height / 2, width, height);
        }

        public void Open(CityGame game, string message = null)
        {
            finished = game.Finished;
            won = game.Puzzle.Complete;
            heading.text = won ? "Town complete!" : game.Lost ? "Game over" : "Take a break";
            badge.text = won ? new string('★', game.Lives) : game.Lost ? "♡" : "♥";
            badge.color = won ? new Color32(245, 163, 40, 255) : Peach;
            detail.text = won ? $"{game.Puzzle.Filled} plots built   ·   {game.Lives} / {CityGame.StartingLives} hearts" : message;
            detail.enabled = finished;
            tilt.SetActive(!finished);
            replay.SetActive(!game.Lost);
            secondaryText.text = won ? "View town" : "Restart";
            primaryText.text = won ? "Play again" : game.Lost ? "Try again" : "Resume";
            if (won && nextLevel != null) primaryText.text = "Next level";
            Place(home, game.Lost ? .11f : .52f, .08f, game.Lost ? .78f : .38f, .15f);
            gameObject.SetActive(true);
        }

        public void Primary()
        {
            Close();
            if (won && nextLevel != null) nextLevel();
            else if (finished) restart();
        }

        public void Replay()
        {
            Close();
            if (!won) restart();
        }

        public void GoHome() => SceneManager.LoadScene("MainMenu");

        public void ChangeTilt(float angle)
        {
            ShowTilt(angle);
            changeTilt(angle);
        }

        private void ShowTilt(float angle) => tiltText.text = $"Tilt {angle:0}°";

        private void Close() => gameObject.SetActive(false);
    }
}
