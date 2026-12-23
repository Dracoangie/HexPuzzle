using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static HexPuzzle.HudWidgets;

namespace HexPuzzle
{
    // One modal for the game controls and both end states.
    public class CityMenu
    {
        private readonly RectTransform overlay, sheet, tilt, home;
        private readonly Text heading, detail, badge, primaryText, secondaryText;
        private readonly Action restart, nextLevel;
        private readonly Button replay;
        private bool finished, won;
        public bool Visible => overlay.gameObject.activeSelf;

        public CityMenu(Transform root, Action reset, float angle, Action<float> changeTilt, Action next)
        {
            restart = reset;
            nextLevel = next;
            overlay = Panel(root, new Color(.13f, .09f, .22f, .55f), 0, 0, 1, 1).rectTransform;
            overlay.name = "Game menu";
            sheet = Card(overlay, Paper, 0, 0, 1, 1, 36, 9).rectTransform;
            badge = Label(sheet, "", Peach, .05f, .79f, .9f, .17f, 42);
            heading = Label(sheet, "", Ink, .04f, .64f, .92f, .15f, 34);
            detail = Label(sheet, "", Ink, .06f, .49f, .88f, .12f, 18);
            tilt = AddTiltControl(angle, changeTilt);
            var primary = MenuButton(sheet, "Resume", Honey, Primary, .11f, .30f, .78f, .16f, 24);
            primaryText = primary.GetComponentInChildren<Text>();
            replay = MenuButton(sheet, "Restart", Mint, () => { Close(); if (!won) restart(); },
                .1f, .08f, .38f, .15f, 18);
            secondaryText = replay.GetComponentInChildren<Text>();
            home = MenuButton(sheet, "Main menu", Peach, () => SceneManager.LoadScene("MainMenu"),
                .52f, .08f, .38f, .15f, 18).GetComponent<RectTransform>();
            Close();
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
            tilt.gameObject.SetActive(!finished);
            replay.gameObject.SetActive(!game.Lost);
            secondaryText.text = won ? "View town" : "Restart";
            primaryText.text = won ? "Play again" : game.Lost ? "Try again" : "Resume";
            if (won && nextLevel != null) primaryText.text = "Next level";
            Place(home, game.Lost ? .11f : .52f, .08f, game.Lost ? .78f : .38f, .15f);
            overlay.gameObject.SetActive(true);
        }

        private void Primary()
        {
            Close();
            if (won && nextLevel != null) nextLevel();
            else if (finished) restart();
        }

        private void Close() => overlay.gameObject.SetActive(false);

        private RectTransform AddTiltControl(float angle, Action<float> changeTilt)
        {
            var control = Box(sheet, "Tilt", .1f, .48f, .8f, .14f);
            var label = Label(control, $"Tilt {angle:0}°", Ink, 0, 0, .35f, 1, 17);
            var touchArea = Panel(control, Color.clear, .4f, 0, .57f, 1);
            var track = Card(touchArea.transform, Ink, 0, .44f, 1, .12f, 4, 0);
            var handle = Card(track.transform, Peach, 0, 0, 1, 1, 12, 2).rectTransform;
            handle.sizeDelta = new Vector2(24, 18);
            var slider = touchArea.gameObject.AddComponent<Slider>();
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = 30;
            slider.maxValue = 80;
            slider.wholeNumbers = true;
            slider.value = angle;
            slider.onValueChanged.AddListener(value =>
            {
                label.text = $"Tilt {value:0}°";
                changeTilt(value);
            });
            return control;
        }
    }
}
