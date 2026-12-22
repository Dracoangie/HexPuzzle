using System;
using System.Collections.Generic;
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
        private readonly int[][] neighbors;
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
            neighbors = Cells.Select(cell => Enumerable.Range(0, Cells.Length)
                .Where(i => cell.IsNeighbor(Cells[i])).ToArray()).ToArray();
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
                if (district.needs.Distinct().Count() != size)
                    throw new ArgumentException($"{district.name} cannot require the same building twice.");
            }

            plots = Enumerable.Repeat(Empty, Cells.Length).ToArray();
            clues = string.Concat(level.clues);
            for (int i = 0; i < plots.Length; i++)
            {
                if (!IsFixed(i)) continue;
                string error = Conflict(i, clues[i]);
                if (error != null)
                    throw new ArgumentException($"Invalid clue at plot {i + 1}. {error}");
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

        public bool CanMove(int from, int to) => MoveConflict(from, to) == null;

        private string MoveConflict(int from, int to, List<int> blockers = null)
        {
            if (from < 0 || from >= plots.Length || to < 0 || to >= plots.Length) return "Invalid move.";
            if (IsFixed(from) || plots[from] == Empty) return "Choose a movable building.";
            if (plots[to] != Empty)
            {
                blockers?.Add(to);
                return "Move to an empty plot.";
            }
            if (districts[from] != districts[to]) return "Stay in the same district.";

            // Removing a building always frees a slot for its neighbors.
            char building = plots[from];
            plots[from] = Empty;
            string error = Conflict(to, building, blockers);
            plots[from] = building;
            return error;
        }

        public bool TryMove(int from, int to) => TryMove(from, to, out _);

        public bool TryMove(int from, int to, out string message, List<int> blockers = null)
        {
            message = MoveConflict(from, to, blockers);
            if (message != null) return false;
            plots[to] = plots[from];
            plots[from] = Empty;
            return true;
        }

        public static string Requirement(char building) => building switch
        {
            'H' => "House · Place next to a Grove.",
            'P' => "Grove · Touch two different building types.",
            'S' => "Market · Place next to a House.",
            'O' => "Windmill · Touch a House and a Grove.",
            _ => null
        };

        public bool Pending(int index) => MissingNeighbors(index, out _) > 0;

        public string NeighborHint(int index)
        {
            int missing = MissingNeighbors(index, out _);
            if (missing == 0) return "All neighbor needs met";
            if (plots[index] == 'P')
                return missing == 2 ? "Needs 2 different neighbor types" : "Needs 1 more type of neighbor";
            if (missing == 2) return "Needs a House and a Grove nearby";
            bool needsGrove = plots[index] == 'H' ||
                (plots[index] == 'O' && neighbors[index].Any(i => plots[i] == 'H'));
            return needsGrove ? "Needs a Grove next door" : "Needs a House next door";
        }

        private int MissingNeighbors(int index, out int spaces)
        {
            spaces = 0;
            bool house = false, grove = false, market = false, windmill = false;
            foreach (int i in neighbors[index])
            {
                switch (plots[i])
                {
                    case Empty: spaces++; break;
                    case 'H': house = true; break;
                    case 'P': grove = true; break;
                    case 'S': market = true; break;
                    case 'O': windmill = true; break;
                }
            }

            int types = (house ? 1 : 0) + (market ? 1 : 0) + (windmill ? 1 : 0);
            return plots[index] switch
            {
                'H' => grove ? 0 : 1,
                'P' => Math.Max(0, 2 - types),
                'S' => house ? 0 : 1,
                'O' => (house ? 0 : 1) + (grove ? 0 : 1),
                _ => 0
            };
        }

        private string BlockedRequirement(int index)
        {
            int missing = MissingNeighbors(index, out int spaces);
            return missing > spaces ? Requirement(plots[index]) : null;
        }

        private string Conflict(int index, char building, List<int> blockers = null)
        {
            if (building == Empty) return null;
            var district = districts[index];
            if (!district.needs.Contains(building)) return "Not needed in this district.";
            for (int i = 0; i < plots.Length; i++)
            {
                if (districts[i] != district || plots[i] != building) continue;
                blockers?.Add(i);
                return "Only one of each building per district.";
            }

            string error = null;
            foreach (int i in neighbors[index])
            {
                if (plots[i] != building) continue;
                blockers?.Add(i);
                error = "Matching buildings cannot touch.";
            }
            if (error != null) return error;

            // Preview the change so replacements and moves use the same local checks.
            char previous = plots[index];
            plots[index] = building;
            error = BlockedRequirement(index);
            if (error != null && blockers != null)
            {
                // A neighbor already satisfying a unique requirement isn't an obstacle.
                int missing = MissingNeighbors(index, out _);
                foreach (int i in neighbors[index])
                {
                    if (plots[i] == Empty) continue;
                    char neighbor = plots[i];
                    plots[i] = Empty;
                    if (MissingNeighbors(index, out _) == missing) blockers.Add(i);
                    plots[i] = neighbor;
                }
            }
            foreach (int i in neighbors[index])
            {
                string blocked = BlockedRequirement(i);
                if (blocked == null) continue;
                error ??= blocked;
                if (blockers != null && !blockers.Contains(i)) blockers.Add(i);
            }
            plots[index] = previous;
            return error;
        }

        public bool TryPlace(int index, char building, out string message, List<int> blockers = null)
        {
            message = null;
            if (IsFixed(index))
            {
                blockers?.Add(index);
                message = "This building is fixed.";
            }
            else if (plots[index] == building) return false;
            else message = Conflict(index, building, blockers);
            if (message != null) return false;

            if (plots[index] == Empty) Filled++;
            if (building == Empty) Filled--;
            plots[index] = building;
            return true;
        }
    }
}
