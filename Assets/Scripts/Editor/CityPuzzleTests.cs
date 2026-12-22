using NUnit.Framework;
using UnityEditor;
using HexPuzzle.Editor;

namespace HexPuzzle.Tests
{
    public class CityPuzzleTests
    {
        private static CityGame NewSession()
        {
            var level = AssetDatabase.LoadAssetAtPath<CityLevel>("Assets/Levels/New Beginnings.asset");
            return new CityGame(level);
        }

        private static CityPuzzle NewGame() => NewSession().Puzzle;

        private static CityGame SmallTown(string needs)
        {
            var level = UnityEngine.ScriptableObject.CreateInstance<CityLevel>();
            level.map = new[] { "11", "111", "11" };
            level.clues = new[] { "..", "...", ".." };
            level.districts = new[] { new District { needs = needs } };
            var game = new CityGame(level);
            UnityEngine.Object.DestroyImmediate(level);
            return game;
        }

        [Test]
        public void GroveNeedsTwoDistinctTypes()
        {
            var puzzle = NewGame();
            Assert.IsTrue(puzzle.TryPlace(1, 'H', out _));
            Assert.IsTrue(puzzle.TryPlace(3, 'H', out _));
            Assert.IsTrue(puzzle.Pending(0));
            Assert.IsTrue(puzzle.TryPlace(4, 'S', out _));
            Assert.IsFalse(puzzle.Pending(0));
            Assert.IsFalse(puzzle.Pending(4));
            Assert.IsTrue(puzzle.TryPlace(4, '.', out _));
            Assert.IsTrue(puzzle.Pending(0));
        }

        [Test]
        public void FixedWindmillCountsNeighborsFromAnotherDistrict()
        {
            var puzzle = NewGame();
            Assert.IsTrue(puzzle.TryPlace(1, 'H', out _));
            Assert.IsTrue(puzzle.Pending(2));
            Assert.AreNotSame(puzzle.DistrictAt(1), puzzle.DistrictAt(2));
            Assert.IsTrue(puzzle.TryPlace(5, 'P', out _));
            Assert.IsFalse(puzzle.Pending(2));
        }

        [Test]
        public void BlockedWindmillRejectsMovesAndReplacementsWithoutChangingTheBoard()
        {
            var game = SmallTown("OSSHHPP");
            Assert.IsTrue(game.TryPlace(0, 'O', out _));
            Assert.IsTrue(game.TryPlace(1, 'S', out _));
            Assert.IsTrue(game.TryPlace(6, 'S', out _));
            Assert.AreEqual(3, game.Lives);
            Assert.IsFalse(game.TryMove(6, 2, out string error));
            CollectionAssert.AreEqual(new[] { 0 }, game.Blockers);
            Assert.AreEqual(CityPuzzle.Requirement('O'), error);
            Assert.AreEqual('S', game.Puzzle.At(6));
            Assert.AreEqual('.', game.Puzzle.At(2));
            Assert.AreEqual(2, game.Lives);
            Assert.IsTrue(game.TryPlace(6, '.', out _));
            Assert.IsTrue(game.TryPlace(2, 'H', out _));
            Assert.IsFalse(game.TryPlace(2, 'S', out error));
            Assert.AreEqual('H', game.Puzzle.At(2));
            Assert.AreEqual(1, game.Lives);
        }

        [Test]
        public void MarketAndHouseUpdateWhenNeighborsChange()
        {
            var puzzle = SmallTown("SHPOHPS").Puzzle;
            Assert.IsTrue(puzzle.TryPlace(0, 'S', out _));
            Assert.IsTrue(puzzle.Pending(0));
            Assert.IsTrue(puzzle.TryPlace(1, 'H', out _));
            Assert.IsFalse(puzzle.Pending(0));
            Assert.IsTrue(puzzle.Pending(1));
            Assert.IsTrue(puzzle.TryPlace(3, 'P', out _));
            Assert.IsFalse(puzzle.Pending(1));
            Assert.IsTrue(puzzle.TryPlace(1, '.', out _));
            Assert.IsTrue(puzzle.Pending(0));
        }

        [Test]
        public void SolverRejectsDistrictWithNoGroveForItsHouses()
        {
            var puzzle = SmallTown("HHHSSSO").Puzzle;
            Assert.AreEqual(0, CityLevelEditor.CountSolutions(puzzle));
            Assert.AreEqual(0, puzzle.Filled);
        }

        [Test]
        public void DistrictGuidanceDoesNotCostLives()
        {
            var game = NewSession();
            Assert.IsFalse(game.TryPlace(1, 'O', out string message));
            Assert.IsNotNull(message);
            Assert.IsTrue(game.TryPlace(13, 'O', out _));
            Assert.IsFalse(game.TryMove(13, 9));
            Assert.IsEmpty(game.Blockers);
            Assert.AreEqual(3, game.Lives);
            Assert.AreEqual('O', game.Puzzle.At(13));
        }

        [Test]
        public void MatchingNeighborsCostOneLifeAndClearOnNextAction()
        {
            var game = SmallTown("HHHPSPO");
            Assert.IsTrue(game.TryPlace(1, 'H', out _));
            Assert.IsTrue(game.TryPlace(2, 'H', out _));
            Assert.IsFalse(game.TryPlace(0, 'H', out _));
            CollectionAssert.AreEquivalent(new[] { 1, 2 }, game.Blockers);
            Assert.AreEqual(2, game.Lives);
            Assert.IsTrue(game.TryPlace(0, 'P', out _));
            Assert.IsEmpty(game.Blockers);
        }

        [Test]
        public void WindmillOnlyMarksNeighborsThatLeaveNoRoomForAGrove()
        {
            var game = SmallTown("HHSSOOP");
            Assert.IsTrue(game.TryPlace(1, 'S', out _));
            Assert.IsTrue(game.TryPlace(2, 'S', out _));
            Assert.IsTrue(game.TryPlace(3, 'H', out _));
            Assert.IsFalse(game.TryPlace(0, 'O', out _));
            CollectionAssert.AreEquivalent(new[] { 1, 2 }, game.Blockers);
            Assert.AreEqual('.', game.Puzzle.At(0));
            Assert.AreEqual(2, game.Lives);
        }

        [Test]
        public void ThirdMistakeStopsPlayUntilRestart()
        {
            var game = NewSession();
            Assert.AreEqual(3, game.Lives);
            Assert.IsFalse(game.TryPlace(1, 'P', out _));
            CollectionAssert.AreEqual(new[] { 0 }, game.Blockers);
            Assert.AreEqual(2, game.Lives);
            Assert.IsTrue(game.TryPlace(13, 'O', out _));
            Assert.IsFalse(game.TryMove(13, 14));
            CollectionAssert.AreEqual(new[] { 14 }, game.Blockers);
            Assert.AreEqual(1, game.Lives);
            Assert.IsFalse(game.Finished);
            Assert.IsFalse(game.TryPlace(17, 'O', out _));
            Assert.IsTrue(game.Lost);
            Assert.IsTrue(game.Finished);
            Assert.IsFalse(game.TryMove(13, 17));
            Assert.IsFalse(game.TryPlace(13, '.', out _));
            Assert.AreEqual(0, game.Lives);
            Assert.AreEqual('O', game.Puzzle.At(13));
            Assert.AreEqual(3, NewSession().Lives);
        }

        [Test]
        public void CancellingMovingAndReturningDoNotCostLives()
        {
            var game = NewSession();
            Assert.IsTrue(game.TryPlace(13, 'O', out _));
            Assert.IsFalse(game.TryPlace(13, 'O', out _));
            Assert.IsFalse(game.TryMove(13, 13));
            Assert.IsFalse(game.TryMove(13, -1));
            Assert.IsTrue(game.TryMove(13, 17));
            Assert.IsTrue(game.TryPlace(17, '.', out _));
            Assert.AreEqual(3, game.Lives);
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
        public void PaletteUsesTheDestinationDistrictAndChecksRulesOnRelease()
        {
            var puzzle = NewGame();
            Assert.IsFalse(puzzle.TryPlace(1, 'O', out _));
            Assert.IsFalse(puzzle.TryPlace(14, 'O', out _));
            Assert.IsTrue(puzzle.TryPlace(13, 'O', out _));
            Assert.IsFalse(puzzle.TryPlace(17, 'O', out _));
            Assert.IsTrue(puzzle.TryPlace(18, 'O', out _));
            Assert.IsTrue(puzzle.TryPlace(18, '.', out _));
            Assert.IsTrue(puzzle.TryPlace(18, 'O', out _));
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
            Assert.IsFalse(puzzle.TryMove(13, 17)); // Next to the other windmill.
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
            for (int i = 0; i < solution.Length; i++)
                Assert.IsFalse(puzzle.Pending(i));
        }
    }
}
