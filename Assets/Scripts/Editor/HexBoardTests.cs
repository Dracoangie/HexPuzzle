using System.Linq;
using NUnit.Framework;

namespace HexPuzzle.Tests
{
    public class HexBoardTests
    {
        [TestCase(0, 1)]
        [TestCase(1, 7)]
        [TestCase(2, 19)]
        [TestCase(3, 37)]
        public void CreatesDistinctCells(int radius, int count)
        {
            var cells = HexBoard.Create(radius).ToArray();
            Assert.AreEqual(count, cells.Length);
            CollectionAssert.AllItemsAreUnique(cells);
        }

        [TestCase(0, 0, 6)]
        [TestCase(3, -1, 4)]
        [TestCase(3, 0, 3)]
        public void CountsNeighborsAtCenterEdgeAndCorner(int q, int r, int expected)
        {
            var cell = new HexCell(q, r);
            Assert.AreEqual(expected, HexBoard.Create(3).Count(cell.IsNeighbor));
        }
    }
}
