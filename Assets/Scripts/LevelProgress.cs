using UnityEngine;

namespace HexPuzzle
{
    public static class LevelProgress
    {
        private static string Key(CityLevel level) => "level." + level.name;

        public static int Stars(CityLevel level) => PlayerPrefs.GetInt(Key(level) + ".stars");

        public static void Save(CityLevel level, CityGame game)
        {
            string key = Key(level);
            if (game.Puzzle.Complete)
                PlayerPrefs.SetInt(key + ".stars", Mathf.Max(Stars(level), game.Lives));

            if (game.Finished)
                PlayerPrefs.DeleteKey(key);
            else
            {
                // One digit for hearts, then one building letter per plot.
                var state = new char[game.Puzzle.Cells.Length + 1];
                state[0] = (char)('0' + game.Lives);
                for (int i = 0; i < game.Puzzle.Cells.Length; i++)
                    state[i + 1] = game.Puzzle.At(i);
                PlayerPrefs.SetString(key, new string(state));
            }
            PlayerPrefs.Save();
        }

        public static CityGame Resume(CityLevel level)
        {
            string state = PlayerPrefs.GetString(Key(level));
            int lives = state.Length == 0 ? 0 : state[0] - '0';
            if (lives < 1 || lives > CityGame.StartingLives) return new CityGame(level);

            var game = new CityGame(level, lives);
            var puzzle = game.Puzzle;
            if (state.Length != puzzle.Cells.Length + 1) return new CityGame(level);
            // Replay through the normal rules in case the level has changed.
            for (int i = 0; i < puzzle.Cells.Length; i++)
            {
                char type = state[i + 1];
                if (type != puzzle.At(i) && !puzzle.TryPlace(i, type, out _))
                    return new CityGame(level);
            }
            return puzzle.Complete ? new CityGame(level) : game;
        }
    }
}
