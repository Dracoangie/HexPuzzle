using System.Collections.Generic;

namespace HexPuzzle
{
    // Only player actions cost lives. The level editor can explore CityPuzzle freely.
    public class CityGame
    {
        public const int StartingLives = 3;
        public int Lives { get; private set; }
        public CityPuzzle Puzzle { get; }
        public bool Lost => Lives == 0;
        public bool Finished => Lost || Puzzle.Complete;
        private readonly List<int> blockers = new();
        public IReadOnlyList<int> Blockers => blockers;

        public CityGame(CityLevel level, int lives = StartingLives)
        {
            Lives = lives;
            Puzzle = new CityPuzzle(level);
        }

        public bool TryPlace(int index, char type, out string message)
        {
            message = null;
            blockers.Clear();
            if (Finished || Puzzle.At(index) == type) return false;
            if (Puzzle.TryPlace(index, type, out message, blockers)) return true;

            if (blockers.Count > 0) Lives--;
            return false;
        }

        public bool TryMove(int from, int to) => TryMove(from, to, out _);

        public bool TryMove(int from, int to, out string message)
        {
            message = null;
            blockers.Clear();
            if (Finished || to < 0 || from == to) return false;
            if (Puzzle.TryMove(from, to, out message, blockers)) return true;

            if (blockers.Count > 0) Lives--;
            return false;
        }
    }
}
