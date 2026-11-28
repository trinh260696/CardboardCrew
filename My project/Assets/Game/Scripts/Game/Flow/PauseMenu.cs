using CardboardCrew.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CardboardCrew.Game
{
    /// <summary>In-level pause: button and Esc. Freezes time and tells the platform gameplay stopped.</summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        public Button PauseButton;
        public GameObject Panel;
        public Button ResumeButton;
        public Button MenuButton;

        public bool IsOpen { get; private set; }

        void Start()
        {
            if (PauseButton != null) PauseButton.onClick.AddListener(Open);
            if (ResumeButton != null) ResumeButton.onClick.AddListener(Resume);
            if (MenuButton != null) MenuButton.onClick.AddListener(GameFlow.GoToMenu);
            if (Panel != null) Panel.SetActive(false);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
            if (IsOpen) Resume(); else Open();
        }

        static bool MatchPlaying()
        {
            var m = MatchController.Instance;
            return m != null && m.Rules != null && m.Rules.State == MatchState.Playing;
        }

        public void Open()
        {
            if (IsOpen || AdService.Busy || !MatchPlaying()) return;
            IsOpen = true;
            Time.timeScale = 0f;
            Platform.Gameplay.Stop();
            if (Panel != null) Panel.SetActive(true);
        }

        public void Resume()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (Panel != null) Panel.SetActive(false);
            if (!MatchPlaying()) return;
            Time.timeScale = 1f;
            Platform.Gameplay.Start();
        }
    }
}
