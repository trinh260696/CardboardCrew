namespace CardboardCrew.Core
{
    public enum LevelCellState { Locked, Passed, Current }

    /// <summary>Pure rule for how a level cell in the Level Select popup looks and behaves.</summary>
    public static class LevelSelect
    {
        /// <summary>highestUnlocked is the 0-based progress index (equals the level count once all are cleared).</summary>
        public static LevelCellState StateOf(int index, int highestUnlocked)
        {
            if (index < highestUnlocked) return LevelCellState.Passed;
            return index == highestUnlocked ? LevelCellState.Current : LevelCellState.Locked;
        }
    }
}
