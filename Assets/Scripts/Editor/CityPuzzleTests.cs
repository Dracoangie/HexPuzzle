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

        [Test]
        public void ProgressRestoresHeartsAndPlotsAndKeepsTheBestWin()
        {
            var level = UnityEngine.Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<CityLevel>("Assets/Levels/New Beginnings.asset"));
            level.name = System.Guid.NewGuid().ToString();
            try
            {
                var game = new CityGame(level);
                Assert.IsTrue(game.TryPlace(1, 'H', out _));
                Assert.IsFalse(game.TryPlace(3, 'H', out _));
                LevelProgress.Save(level, game);
                var resumed = LevelProgress.Resume(level);
                Assert.AreEqual(2, resumed.Lives);
                Assert.AreEqual('H', resumed.Puzzle.At(1));
                Assert.AreEqual(0, LevelProgress.Stars(level));
                for (int i = 0; i < 2; i++) resumed.TryPlace(3, 'H', out _);
                Assert.IsTrue(resumed.Lost);
                LevelProgress.Save(level, resumed);
                Assert.AreEqual(4, LevelProgress.Resume(level).Puzzle.Filled);

                const string solution = "PSOHOHPOPSOHHOHPSPS";
                foreach (int lives in new[] { 2, 3, 1 })
                {
                    var run = new CityGame(level, lives);
                    for (int i = 0; i < solution.Length; i++)
                        if (!run.Puzzle.IsFixed(i)) Assert.IsTrue(run.TryPlace(i, solution[i], out _));
                    LevelProgress.Save(level, run);
                    Assert.AreEqual(lives == 2 ? 2 : 3, LevelProgress.Stars(level));
                    Assert.AreEqual(4, LevelProgress.Resume(level).Puzzle.Filled);
                }
            }
            finally
            {
                UnityEngine.PlayerPrefs.DeleteKey("level." + level.name);
                UnityEngine.PlayerPrefs.DeleteKey("level." + level.name + ".stars");
                UnityEngine.Object.DestroyImmediate(level);
            }
        }

        private static CityGame SmallTown(string left, string right, string bottom)
        {
            var level = UnityEngine.ScriptableObject.CreateInstance<CityLevel>();
            level.map = new[] { "12", "312", "33" };
            level.clues = new[] { "..", "...", ".." };
            level.districts = new[] { new District { needs = left }, new District { needs = right },
                new District { needs = bottom } };
            try { return new CityGame(level); }
            finally { UnityEngine.Object.DestroyImmediate(level); }
        }

        [Test]
        public void RepeatedBuildingRequirementsAreInvalid()
        {
            Assert.Throws<System.ArgumentException>(() => SmallTown("HH", "SP", "HPO"));
        }

        [Test]
        public void SameDistrictBlocksDuplicatesEvenWhenPlotsDoNotTouch()
        {
            var game = NewSession();
            Assert.IsFalse(game.Puzzle.Cells[1].IsNeighbor(game.Puzzle.Cells[3]));
            Assert.IsTrue(game.TryPlace(1, 'H', out _));
            Assert.IsFalse(game.TryPlace(3, 'H', out _));
            CollectionAssert.AreEqual(new[] { 1 }, game.Blockers);
            Assert.AreEqual(2, game.Lives);
            Assert.IsTrue(game.TryMove(1, 3));
            Assert.AreEqual(1, game.Puzzle.Count(game.Puzzle.DistrictAt(3), 'H'));
        }

        [Test]
        public void GroveNeedsTwoDistinctTypes()
        {
            var puzzle = SmallTown("PS", "HS", "HPO").Puzzle;
            Assert.IsTrue(puzzle.TryPlace(0, 'P', out _));
            Assert.IsTrue(puzzle.TryPlace(1, 'H', out _));
            Assert.IsTrue(puzzle.TryPlace(2, 'H', out _));
            Assert.IsTrue(puzzle.Pending(0));
            Assert.IsTrue(puzzle.TryPlace(3, 'S', out _));
            Assert.IsFalse(puzzle.Pending(0));
            Assert.IsFalse(puzzle.Pending(3));
            Assert.IsTrue(puzzle.TryPlace(3, '.', out _));
            Assert.IsTrue(puzzle.Pending(0));
        }

        [Test]
        public void FixedWindmillCountsNeighborsFromAnotherDistrict()
        {
            var puzzle = NewGame();
            Assert.IsTrue(puzzle.TryPlace(1, 'H', out _));
            Assert.IsTrue(puzzle.Pending(2));
            Assert.IsTrue(puzzle.HasNeighbor(2, 'H'));
            Assert.IsFalse(puzzle.HasNeighbor(2, 'P'));
            Assert.AreNotSame(puzzle.DistrictAt(1), puzzle.DistrictAt(2));
            Assert.IsTrue(puzzle.TryPlace(5, 'P', out _));
            Assert.IsTrue(puzzle.HasNeighbor(2, 'P'));
            Assert.IsFalse(puzzle.Pending(2));
        }

        [Test]
        public void BlockedWindmillRejectsMovesAndReplacementsWithoutChangingTheBoard()
        {
            var game = SmallTown("OH", "SH", "SHP");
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
            var puzzle = SmallTown("SP", "HO", "HPS").Puzzle;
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
            var puzzle = SmallTown("HS", "HO", "HSO").Puzzle;
            Assert.AreEqual(0, CityLevelEditor.CountSolutions(puzzle));
            Assert.AreEqual(0, puzzle.Filled);
        }

        [Test]
        public void DistrictGuidanceDoesNotCostLives()
        {
            var game = NewSession();
            Assert.IsFalse(game.TryPlace(5, 'S', out string message));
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
            var game = SmallTown("HP", "HS", "HPO");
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
            var game = SmallTown("OH", "SH", "SHP");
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
            Assert.IsFalse(game.TryPlace(16, 'H', out _));
            CollectionAssert.AreEqual(new[] { 16 }, game.Blockers);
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
        public void SwapMovesBothBuildingsWithoutChangingProgressOrLives()
        {
            var game = NewSession();
            Assert.IsTrue(game.TryPlace(1, 'H', out _));
            Assert.IsTrue(game.TryPlace(3, 'S', out _));
            Assert.IsTrue(game.Puzzle.CanMove(1, 3));
            Assert.AreEqual('H', game.Puzzle.At(1));
            Assert.IsTrue(game.TryMove(1, 3));
            Assert.AreEqual('S', game.Puzzle.At(1));
            Assert.AreEqual('H', game.Puzzle.At(3));
            Assert.AreEqual(6, game.Puzzle.Filled);
            Assert.AreEqual(3, game.Lives);
            Assert.IsEmpty(game.Blockers);
        }

        [Test]
        public void SwapsCannotBreakRulesOrMoveCluesAndNeverCostLives()
        {
            var game = NewSession();
            Assert.IsTrue(game.TryPlace(1, 'H', out _));
            Assert.IsTrue(game.TryPlace(3, 'O', out _));
            Assert.IsFalse(game.TryMove(1, 3)); // The returning windmill would touch the fixed one.
            Assert.IsFalse(game.TryMove(3, 1));
            Assert.IsFalse(game.TryMove(1, 0)); // Fixed in this district.
            Assert.IsFalse(game.TryMove(1, 2)); // Fixed in a different district.
            Assert.IsTrue(game.TryPlace(13, 'O', out _));
            Assert.IsFalse(game.TryMove(1, 13));
            Assert.IsEmpty(game.Blockers);
            Assert.AreEqual('H', game.Puzzle.At(1));
            Assert.AreEqual('O', game.Puzzle.At(3));
            Assert.AreEqual('O', game.Puzzle.At(13));
            Assert.AreEqual(3, game.Lives);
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
        public void FarmNeedsAWindmillAndChurchCountsEachHouseOnce()
        {
            var puzzle = new CityPuzzle(AssetDatabase.LoadAssetAtPath<CityLevel>("Assets/Levels/Chapel Green.asset"));
            Assert.IsTrue(puzzle.Pending(4));
            Assert.IsTrue(puzzle.TryPlace(1, 'O', out _));
            Assert.IsFalse(puzzle.Pending(4));
            Assert.IsTrue(puzzle.TryPlace(9, 'C', out _));
            var (types, required) = CityPuzzle.NeighborRule('C');
            Assert.AreEqual(3, required);
            Assert.IsTrue(puzzle.MatchesIcon(9, types, 0));
            Assert.IsFalse(puzzle.MatchesIcon(9, types, 1));
            Assert.IsTrue(puzzle.TryPlace(5, 'H', out _));
            Assert.IsTrue(puzzle.Pending(9));
            Assert.IsTrue(puzzle.TryPlace(8, 'H', out _));
            Assert.IsFalse(puzzle.Pending(9));
        }

        [TestCase("New Beginnings", 19, 4)]
        [TestCase("Amber Fields", 19, 3)]
        [TestCase("Crown Heights", 37, 8)]
        [TestCase("Golden Harvest", 19, 4)]
        [TestCase("Chapel Green", 19, 4)]
        public void LevelHasOneSolution(string title, int plots, int clues)
        {
            var level = AssetDatabase.LoadAssetAtPath<CityLevel>($"Assets/Levels/{title}.asset");
            var puzzle = new CityPuzzle(level);
            Assert.AreEqual(plots, puzzle.Cells.Length);
            Assert.AreEqual(clues, puzzle.Filled);
            Assert.AreEqual(1, CityLevelEditor.CountSolutions(puzzle));
        }

        [Test]
        public void ConstructionOptionsFollowLocalRulesWithoutChangingTheBoard()
        {
            var puzzle = NewGame();
            Assert.IsFalse(puzzle.CanPlace(0, '.'));
            Assert.IsFalse(puzzle.CanPlace(13, 'H'));
            Assert.IsTrue(puzzle.CanPlace(13, 'P'));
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
            Assert.IsFalse(puzzle.TryPlace(16, 'O', out _));
            Assert.IsTrue(puzzle.TryPlace(13, 'O', out _));
            Assert.IsFalse(puzzle.TryPlace(17, 'O', out _));
            Assert.IsFalse(puzzle.TryPlace(18, 'O', out _));
            Assert.IsTrue(puzzle.TryPlace(13, '.', out _));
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
            Assert.IsTrue(puzzle.TryPlace(18, 'S', out _));
            Assert.IsFalse(puzzle.TryMove(13, 9));  // Different district.
            Assert.IsFalse(puzzle.TryMove(13, 18)); // The market would touch the fixed market.
            Assert.IsFalse(puzzle.TryMove(13, -1));
            Assert.IsFalse(puzzle.TryMove(16, 17)); // Fixed shop.
            Assert.IsFalse(puzzle.TryMove(13, 16));
            Assert.IsFalse(puzzle.TryMove(17, 13));
            Assert.AreEqual('O', puzzle.At(13));
            Assert.AreEqual('S', puzzle.At(16));
            Assert.AreEqual('.', puzzle.At(17));
            Assert.AreEqual('S', puzzle.At(18));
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
            const string solution = "PSO" + "HOHP" + "OPSOH" + "HOHP" + "SPS";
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
