using CardboardCrew.Core;
using NUnit.Framework;

namespace CardboardCrew.Tests.EditMode
{
    public class LevelSelectTests
    {
        [Test] public void StateOf_FirstLevelFreshSave_IsCurrent() => Assert.AreEqual(LevelCellState.Current, LevelSelect.StateOf(0, 0));
        [Test] public void StateOf_AboveHighest_IsLocked() => Assert.AreEqual(LevelCellState.Locked, LevelSelect.StateOf(1, 0));
        [Test] public void StateOf_BelowHighest_IsPassed() => Assert.AreEqual(LevelCellState.Passed, LevelSelect.StateOf(2, 5));
        [Test] public void StateOf_EqualsHighest_IsCurrent() => Assert.AreEqual(LevelCellState.Current, LevelSelect.StateOf(5, 5));

        [Test]
        public void StateOf_AllCleared_EveryLevelPassed()
        {
            for (int i = 0; i < 10; i++) Assert.AreEqual(LevelCellState.Passed, LevelSelect.StateOf(i, 10));
        }
    }
}
