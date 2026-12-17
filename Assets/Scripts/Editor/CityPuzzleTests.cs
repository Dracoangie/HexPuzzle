using NUnit.Framework;
using UnityEditor;
using HexPuzzle.Editor;

namespace HexPuzzle.Tests
{
    public class CityPuzzleTests
    {
        private static CityPuzzle NewGame()
        {
            var level = AssetDatabase.LoadAssetAtPath<CityLevel>("Assets/Levels/New Beginnings.asset");
            return new CityPuzzle(level);
        }

        [Test]
        public void NewBeginningsHasOneSolution()
        {
            var puzzle = NewGame();
            Assert.AreEqual(19, puzzle.Cells.Length);
            Assert.AreEqual(4, puzzle.Filled);
            Assert.AreEqual(1, CityLevelEditor.CountSolutions(puzzle));
        }

        [Test]
        public void ConstructionOptionsFollowLocalRulesWithoutChangingTheBoard()
        {
            var puzzle = NewGame();
            Assert.IsFalse(puzzle.CanPlace(0, '.'));
            Assert.IsFalse(puzzle.CanPlace(13, 'H'));
            Assert.IsFalse(puzzle.CanPlace(13, 'P'));
            Assert.IsFalse(puzzle.CanPlace(13, 'S'));
            Assert.IsTrue(puzzle.CanPlace(13, 'O'));
            Assert.AreEqual(4, puzzle.Filled);
            Assert.IsTrue(puzzle.TryPlace(13, 'O', out _));
            Assert.IsFalse(puzzle.CanPlace(13, 'O'));
            Assert.IsTrue(puzzle.CanPlace(13, '.'));
        }

        [Test]
        public void DropsRespectTheSourceDistrictAndExistingBuildings()
        {
            var puzzle = NewGame();
            var business = puzzle.DistrictAt(13);
            Assert.IsFalse(puzzle.CanDrop(-1, business, 'O'));
            Assert.IsFalse(puzzle.CanDrop(13, puzzle.DistrictAt(9), 'O'));
            Assert.IsFalse(puzzle.CanDrop(14, business, 'O'));
            Assert.IsFalse(puzzle.CanDrop(13, business, 'H'));
            Assert.IsTrue(puzzle.CanDrop(13, business, 'O'));
            Assert.IsTrue(puzzle.TryPlace(13, 'O', out _));
            Assert.IsFalse(puzzle.CanDrop(17, business, 'O'));
            Assert.IsTrue(puzzle.CanDrop(18, business, 'O'));
        }

        [Test]
        public void MovingToAnAdjacentPlotIgnoresTheOriginAndPreservesTheQuota()
        {
            var puzzle = NewGame();
            Assert.IsTrue(puzzle.TryPlace(1, 'S', out _));
            Assert.IsTrue(puzzle.CanMove(1, 4));
            Assert.IsTrue(puzzle.TryMove(1, 4));
            Assert.AreEqual('.', puzzle.At(1));
            Assert.AreEqual('S', puzzle.At(4));
            Assert.AreEqual(5, puzzle.Filled);
            Assert.AreEqual(1, puzzle.Count(puzzle.DistrictAt(4), 'S'));
        }

        [Test]
        public void InvalidMovesLeaveBothBuildingsAndCluesInPlace()
        {
            var puzzle = NewGame();
            Assert.IsTrue(puzzle.TryPlace(13, 'O', out _));
            Assert.IsTrue(puzzle.TryPlace(18, 'O', out _));
            Assert.IsFalse(puzzle.TryMove(13, 17)); // Next to the other office.
            Assert.IsFalse(puzzle.TryMove(13, 9));  // Different district.
            Assert.IsFalse(puzzle.TryMove(13, 18)); // Occupied.
            Assert.IsFalse(puzzle.TryMove(13, -1));
            Assert.IsFalse(puzzle.TryMove(14, 17)); // Fixed shop.
            Assert.IsFalse(puzzle.TryMove(13, 14));
            Assert.IsFalse(puzzle.TryMove(17, 13));
            Assert.AreEqual('O', puzzle.At(13));
            Assert.AreEqual('S', puzzle.At(14));
            Assert.AreEqual('.', puzzle.At(17));
            Assert.AreEqual('O', puzzle.At(18));
            Assert.AreEqual(6, puzzle.Filled);
        }

        [Test]
        public void FixedPlotsNeighborsAndTargetsAreEnforced()
        {
            var puzzle = NewGame();
            Assert.IsFalse(puzzle.TryPlace(0, '.', out _));
            Assert.IsFalse(puzzle.TryPlace(2, 'H', out _));
            Assert.IsFalse(puzzle.TryPlace(13, 'H', out _));
            Assert.IsFalse(puzzle.TryPlace(1, 'P', out _));
            Assert.IsFalse(puzzle.TryPlace(1, 'O', out _));
            Assert.IsTrue(puzzle.TryPlace(1, 'S', out _));
            Assert.IsTrue(puzzle.TryPlace(1, 'H', out _));
            Assert.AreEqual(5, puzzle.Filled);
            Assert.IsTrue(puzzle.TryPlace(1, '.', out _));
            Assert.AreEqual(4, puzzle.Filled);
        }

        [Test]
        public void KnownLayoutCompletesTheCity()
        {
            var puzzle = NewGame();
            const string solution = "PHO" + "HSPH" + "OPHOS" + "HOSP" + "PHO";
            for (int i = 0; i < solution.Length; i++)
            {
                if (!puzzle.IsFixed(i))
                    Assert.IsTrue(puzzle.TryPlace(i, solution[i], out string error), error);
                Assert.AreEqual(solution[i], puzzle.At(i));
            }
            Assert.IsTrue(puzzle.Complete);
        }
    }
}
