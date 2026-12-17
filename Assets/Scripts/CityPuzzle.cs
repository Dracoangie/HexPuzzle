using System;
using System.Linq;

namespace HexPuzzle
{
    public class CityPuzzle
    {
        public const string Buildings = "HPSO";
        public const char Empty = '.';
        public HexCell[] Cells { get; }
        public int Filled { get; private set; }
        public bool Complete => Filled == Cells.Length;

        private readonly District[] districts;
        private readonly string clues;
        private readonly char[] plots;

        public CityPuzzle(CityLevel level)
        {
            if (level == null || level.map == null || level.clues == null || level.districts == null)
                throw new ArgumentException("Assign a level with a map, clues and districts.");
            int radius = level.map.Length / 2;
            if (level.map.Length != 2 * radius + 1 || level.clues.Length != level.map.Length)
                throw new ArgumentException("Map and clues must have the same odd number of rows.");

            for (int row = 0; row < level.map.Length; row++)
            {
                int width = 2 * radius + 1 - Math.Abs(row - radius);
                if (level.map[row]?.Length != width || level.clues[row]?.Length != width)
                    throw new ArgumentException($"Row {row + 1} must have {width} plots.");
            }

            Cells = HexBoard.Create(radius).ToArray();
            districts = string.Concat(level.map).Select(id =>
            {
                int index = "123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ".IndexOf(id);
                if (index < 0 || index >= level.districts.Length)
                    throw new ArgumentException($"Unknown district '{id}'.");
                return level.districts[index];
            }).ToArray();

            foreach (var district in level.districts)
            {
                int size = districts.Count(d => d == district);
                if (size == 0 || district.needs?.Length != size || district.needs.Any(c => !Buildings.Contains(c)))
                    throw new ArgumentException($"Check the requirements for {district.name}.");
            }

            plots = Enumerable.Repeat(Empty, Cells.Length).ToArray();
            clues = string.Concat(level.clues);
            for (int i = 0; i < plots.Length; i++)
            {
                if (!IsFixed(i)) continue;
                if (Conflict(i, clues[i]) != null)
                    throw new ArgumentException($"Invalid clue at plot {i + 1}.");
                plots[i] = clues[i];
                Filled++;
            }
        }

        public District DistrictAt(int i) => districts[i];
        public char At(int i) => plots[i];
        public bool IsFixed(int i) => clues[i] != Empty;

        public int Count(District district, char building)
        {
            int count = 0;
            for (int i = 0; i < plots.Length; i++)
                if (districts[i] == district && plots[i] == building) count++;
            return count;
        }

        public bool CanPlace(int index, char building)
        {
            return !IsFixed(index) && plots[index] != building && Conflict(index, building) == null;
        }

        public bool CanDrop(int index, District source, char building)
        {
            return index >= 0 && index < plots.Length && districts[index] == source &&
                building != Empty && CanPlace(index, building);
        }

        public bool CanMove(int from, int to)
        {
            if (from < 0 || from >= plots.Length || to < 0 || to >= plots.Length) return false;
            if (IsFixed(from) || plots[from] == Empty || plots[to] != Empty) return false;

            // Moving within a district preserves its quotas. The old plot will be empty.
            return districts[from] == districts[to] && !HasMatchingNeighbor(to, plots[from], from);
        }

        public bool TryMove(int from, int to)
        {
            if (!CanMove(from, to)) return false;
            plots[to] = plots[from];
            plots[from] = Empty;
            return true;
        }

        private bool HasMatchingNeighbor(int index, char building, int ignore = -1)
        {
            for (int i = 0; i < plots.Length; i++)
                if (i != ignore && plots[i] == building && Cells[index].IsNeighbor(Cells[i]))
                    return true;
            return false;
        }

        private string Conflict(int index, char building)
        {
            if (building == Empty) return null;
            var district = districts[index];
            if (!district.needs.Contains(building)) return "Not needed in this district.";
            if (Count(district, building) >= district.needs.Count(c => c == building))
                return "District quota already met.";

            if (HasMatchingNeighbor(index, building)) return "Matching buildings cannot touch.";
            return null;
        }

        public bool TryPlace(int index, char building, out string message)
        {
            message = null;
            if (IsFixed(index)) message = "This building is fixed.";
            else if (plots[index] == building) return false;
            else message = Conflict(index, building);
            if (message != null) return false;

            if (plots[index] == Empty) Filled++;
            if (building == Empty) Filled--;
            plots[index] = building;
            return true;
        }
    }
}
