using CardboardCrew.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CardboardCrew.Game
{
    /// <summary>In-game HUD: timer, item counter, NPCs alive, box / hide buttons, on-screen joystick, win/lose panel.</summary>
    public sealed class Hud : MonoBehaviour
    {
        public Text TimerText;
        public Text ItemsText;
        public Text NpcText;
        public Button BoxButton;
        public Button HideButton;
        public GameObject Joystick;
        public GameObject EndPanel;
        public Text EndTitle;
        public Button RestartButton;
        public Color BoxOnColor = new Color(1f, 0.8f, 0.3f);
        public Color BoxOffColor = Color.white;

        PlayerController _player;
        Hideable _playerBody;
        Image _boxImage;

        void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            if (_player != null) _playerBody = _player.GetComponent<Hideable>();
            if (BoxButton != null)
            {
                BoxButton.onClick.AddListener(() => { if (_player != null) _player.ToggleBox(); });
                _boxImage = BoxButton.GetComponent<Image>();
            }
            if (HideButton != null) HideButton.onClick.AddListener(() => { if (_player != null) _player.ToggleHide(); });
            if (RestartButton != null) RestartButton.onClick.AddListener(Restart);
            if (EndPanel != null) EndPanel.SetActive(false);
            if (Joystick != null) Joystick.SetActive(Application.isMobilePlatform || Touchscreen.current != null);
            if (MatchController.Instance != null) MatchController.Instance.Ended += ShowEnd;
        }

        void OnDestroy()
        {
            if (MatchController.Instance != null) MatchController.Instance.Ended -= ShowEnd;
        }

        void Update()
        {
            var match = MatchController.Instance;
            if (match == null || match.Rules == null) return;
            var rules = match.Rules;
            int seconds = Mathf.CeilToInt(rules.TimeLeft);
            if (TimerText != null) TimerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
            if (ItemsText != null) ItemsText.text = $"Vật phẩm {rules.Collected}/{rules.TargetItems}";
            if (NpcText != null) NpcText.text = $"NPC còn: {CountLiveNpcs()}";
            if (HideButton != null && _player != null) HideButton.gameObject.SetActive(_player.CanHide);
            if (_boxImage != null && _playerBody != null) _boxImage.color = _playerBody.UnderBox ? BoxOnColor : BoxOffColor;
        }

        static int CountLiveNpcs()
        {
            int n = 0;
            foreach (var h in ActorRegistry.Hideables) if (h.Kind == TargetKind.Npc && !h.IsDead) n++;
            return n;
        }

        void ShowEnd(MatchState state)
        {
            if (EndPanel == null) return;
            EndPanel.SetActive(true);
            if (EndTitle != null) EndTitle.text = state == MatchState.Won ? "THẮNG!" : "THUA!";
        }

        static void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
