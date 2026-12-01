using UnityEngine;
using UnityEngine.UI;

namespace CardboardCrew.Game
{
    /// <summary>Menu scene: play, level select grid (locked above the highest unlocked level), sound toggle and language switch. No ads here.</summary>
    public sealed class MenuController : MonoBehaviour
    {
        public LevelCatalog Catalog;
        public Button PlayButton;
        public Button SoundButton;
        public Text SoundLabel;
        /// <summary>Cycles through the shipped languages; its label shows the current language's own name.</summary>
        public Button LanguageButton;
        public Text LanguageLabel;
        public RectTransform LevelGrid;
        public Button LevelButtonTemplate;

        void Start()
        {
            Time.timeScale = 1f;
            if (Catalog != null) GameFlow.Catalog = Catalog;
            if (PlayButton != null) PlayButton.onClick.AddListener(() => GameFlow.StartLevel(GameFlow.PlayableLevel()));
            if (SoundButton != null) SoundButton.onClick.AddListener(ToggleSound);
            if (LanguageButton != null) LanguageButton.onClick.AddListener(Loc.Next);
            Loc.Changed += RefreshTexts;
            BuildGrid();
            RefreshTexts();
        }

        void OnDestroy() => Loc.Changed -= RefreshTexts;

        void RefreshTexts()
        {
            RefreshSound();
            if (LanguageLabel != null) LanguageLabel.text = Loc.Get(L.LanguageName);
        }

        void BuildGrid()
        {
            if (LevelGrid == null || LevelButtonTemplate == null) return;
            LevelButtonTemplate.gameObject.SetActive(false);
            // HighestUnlockedLevel is a 0-based index: level i (0-based) is open when i <= highest.
            int highest = SaveService.Progress.HighestUnlockedLevel;
            for (int i = 0; i < GameFlow.LevelCount; i++)
            {
                var b = Instantiate(LevelButtonTemplate, LevelGrid);
                b.name = "Level" + (i + 1);
                b.gameObject.SetActive(true);
                bool open = i <= highest;
                b.interactable = open;
                var label = b.GetComponentInChildren<Text>(true);
                if (label != null) label.text = (i + 1).ToString();
                var lockIcon = b.transform.Find("Lock");
                if (lockIcon != null) lockIcon.gameObject.SetActive(!open);
                int index = i;
                b.onClick.AddListener(() =>
                {
                    if (index <= SaveService.Progress.HighestUnlockedLevel) GameFlow.StartLevel(index);
                });
            }
        }

        void ToggleSound()
        {
            // Temporary until the Setting popup: one button flips both flags together.
            bool mute = !SaveService.Progress.SoundMuted;
            AudioService.SetMusicMuted(mute);
            AudioService.SetSoundMuted(mute);
            RefreshSound();
        }

        void RefreshSound()
        {
            if (SoundLabel != null) SoundLabel.text = Loc.Get(SaveService.Progress.SoundMuted ? L.MenuSoundOff : L.MenuSoundOn);
        }
    }
}
