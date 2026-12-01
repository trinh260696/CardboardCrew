using UnityEngine;
using UnityEngine.UI;

namespace CardboardCrew.Game
{
    /// <summary>Menu scene: Play, the Level Select popup and the Settings popup. The popups wire their own buttons. No ads here.</summary>
    public sealed class MenuController : MonoBehaviour
    {
        public LevelCatalog Catalog;
        public Button PlayButton;
        public Button LevelsButton;
        public Button SettingsButton;
        public LevelSelectPopup LevelSelect;
        public SettingsPopup Settings;

        void Start()
        {
            Time.timeScale = 1f;
            if (Catalog != null) GameFlow.Catalog = Catalog;
            if (PlayButton != null) PlayButton.onClick.AddListener(() => GameFlow.StartLevel(GameFlow.PlayableLevel()));
            if (LevelsButton != null && LevelSelect != null) LevelsButton.onClick.AddListener(LevelSelect.Open);
            if (SettingsButton != null && Settings != null) SettingsButton.onClick.AddListener(Settings.Open);
        }
    }
}
