namespace HexPuzzle
{
    // Only player actions cost lives. The level editor can explore CityPuzzle freely.
    public class CityGame
    {
        public const int StartingLives = 3;
        public int Lives { get; private set; } = StartingLives;
        public CityPuzzle Puzzle { get; }
        public bool Lost => Lives == 0;
        public bool Finished => Lost || Puzzle.Complete;

        public CityGame(CityLevel level)
        {
            Puzzle = new CityPuzzle(level);
        }

        public bool TryPlace(int index, char type, out string message)
        {
            message = null;
            if (Finished || Puzzle.At(index) == type) return false;
            if (Puzzle.TryPlace(index, type, out message)) return true;

            Lives--;
            return false;
        }

        public bool TryMove(int from, int to) => TryMove(from, to, out _);

        public bool TryMove(int from, int to, out string message)
        {
            message = null;
            if (Finished || to < 0 || from == to) return false;
            if (Puzzle.TryMove(from, to, out message)) return true;

            Lives--;
            return false;
        }
    }
}
