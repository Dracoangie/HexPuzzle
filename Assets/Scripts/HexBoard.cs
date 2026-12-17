using System;
using System.Collections.Generic;

namespace HexPuzzle
{
    public readonly struct HexCell
    {
        public int Q { get; }
        public int R { get; }
        public int S => -Q - R;

        public HexCell(int q, int r)
        {
            Q = q;
            R = r;
        }

        public bool IsNeighbor(HexCell other)
        {
            int distance = Math.Abs(Q - other.Q) + Math.Abs(R - other.R) + Math.Abs(S - other.S);
            return distance == 2;
        }
    }

    public static class HexBoard
    {
        public static IEnumerable<HexCell> Create(int radius)
        {
            if (radius < 0)
                throw new ArgumentOutOfRangeException(nameof(radius));

            // All three axes must stay within the same distance from the center.
            for (int r = -radius; r <= radius; r++)
            {
                for (int q = -radius; q <= radius; q++)
                {
                    var cell = new HexCell(q, r);
                    if (Math.Abs(cell.S) <= radius)
                        yield return cell;
                }
            }
        }
    }
}
