using UnityEngine;
using UnityEngine.UI;

namespace CardboardCrew.Game
{
    /// <summary>Menu scene: play, level select grid (locked above the highest unlocked level) and the sound toggle. No ads here.</summary>
    public sealed class MenuController : MonoBehaviour
    {
        public LevelCatalog Catalog;
        public Button PlayButton;
        public Button SoundButton;
        public Text SoundLabel;
        public RectTransform LevelGrid;
        public Button LevelButtonTemplate;

        void Start()
        {
            Time.timeScale = 1f;
            if (Catalog != null) GameFlow.Catalog = Catalog;
            AudioListener.pause = SaveService.Progress.Muted;
            if (PlayButton != null) PlayButton.onClick.AddListener(() => GameFlow.StartLevel(GameFlow.PlayableLevel()));
            if (SoundButton != null) SoundButton.onClick.AddListener(ToggleSound);
            BuildGrid();
            RefreshSound();
        }

        void BuildGrid()
        {
            if (LevelGrid == null || LevelButtonTemplate == null) return;
            LevelButtonTemplate.gameObject.SetActive(false);
            int highest = SaveService.Progress.HighestUnlockedLevel;
            for (int i = 0; i < GameFlow.LevelCount; i++)
            {
                var b = Instantiate(LevelButtonTemplate, LevelGrid);
                b.name = "Level" + (i + 1);
                b.gameObject.SetActive(true);
                bool open = i <= highest;
                b.interactable = open;
                var label = b.GetComponentInChildren<Text>();
                if (label != null) label.text = open ? (i + 1).ToString() : "Khóa";
                int index = i;
                b.onClick.AddListener(() => GameFlow.StartLevel(index));
            }
        }

        void ToggleSound()
        {
            var p = SaveService.Progress;
            p.Muted = !p.Muted;
            SaveService.SaveProgress();
            AudioListener.pause = p.Muted;
            RefreshSound();
        }

        void RefreshSound()
        {
            if (SoundLabel != null) SoundLabel.text = SaveService.Progress.Muted ? "Âm thanh: Tắt" : "Âm thanh: Bật";
        }
    }
}
