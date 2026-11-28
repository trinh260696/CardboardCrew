using UnityEngine;
using UnityEngine.SceneManagement;

namespace CardboardCrew.Game
{
    /// <summary>
    /// Level flow: start / retry / next, level end (unlock, midgame ad, then the result panel) and the way back to the menu.
    /// Ads only ever run at a level end; menu and navigation never show one, and a midgame is never chained to another ad.
    /// </summary>
    public static class GameFlow
    {
        public const string BootScene = "Boot";
        public const string MenuScene = "Menu";

        public static LevelCatalog Catalog;
        public static int CurrentLevel { get; private set; }

        static bool _inLevel;
        static bool _endHandled;

        public static int LevelCount => Catalog != null ? Catalog.Count : 0;
        public static bool HasNext => CurrentLevel + 1 < LevelCount;

        /// <summary>Highest level index the player may start (progress clamped to the catalog).</summary>
        public static int PlayableLevel() => Mathf.Clamp(SaveService.Progress.HighestUnlockedLevel, 0, Mathf.Max(0, LevelCount - 1));

        public static void GoToMenu()
        {
            Time.timeScale = 1f;
            Platform.Gameplay.Stop();
            if (_inLevel && CurrentLevel == 0) MarkTutorialSeen(); // leaving level 1 counts as having seen the intro
            _inLevel = false;
            SceneManager.LoadScene(MenuScene);
        }

        public static void StartLevel(int index)
        {
            if (Catalog == null || Catalog.Count == 0)
            {
                Debug.LogError("[GameFlow] No level catalog.");
                return;
            }
            CurrentLevel = Mathf.Clamp(index, 0, Catalog.Count - 1);
            _inLevel = true;
            _endHandled = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(Catalog.Levels[CurrentLevel].SceneName);
        }

        public static void Retry() => StartLevel(CurrentLevel);

        public static void Next()
        {
            if (HasNext) StartLevel(CurrentLevel + 1);
            else GoToMenu();
        }

        /// <summary>Match finished: unlock on a win, save, then midgame ad, then the result panel.</summary>
        public static void OnLevelEnded(bool won)
        {
            if (_endHandled) return;
            _endHandled = true;
            var progress = SaveService.Progress;
            if (won) progress.Unlock(Mathf.Min(CurrentLevel + 1, LevelCount));
            if (CurrentLevel == 0) progress.TutorialSeen = true; // finished level 1, win or lose
            SaveService.SaveProgress();
            AdService.ShowMidgame(() =>
            {
                var panel = ResultPanel.Current;
                if (panel != null) panel.Show(won);
            });
        }

        static void MarkTutorialSeen()
        {
            var p = SaveService.Progress;
            if (p.TutorialSeen) return;
            p.TutorialSeen = true;
            SaveService.SaveProgress();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnLoad() => ResetForTests();

        public static void ResetForTests()
        {
            Catalog = null;
            CurrentLevel = 0;
            _inLevel = false;
            _endHandled = false;
        }
    }
}
