using CardboardCrew.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CardboardCrew.Game
{
    /// <summary>In-game HUD: timer, item counter, NPCs alive, box / hide buttons, on-screen joystick (the end panel lives in ResultPanel).</summary>
    public sealed class Hud : MonoBehaviour
    {
        public Text TimerText;
        public Text ItemsText;
        public Text NpcText;
        public Button BoxButton;
        public Button HideButton;
        public GameObject Joystick;
        public Color BoxOnColor = new Color(1f, 0.8f, 0.3f);
        public Color BoxOffColor = Color.white;
        /// <summary>Seconds left at (and below) which the timer warns.</summary>
        public const int WarningSeconds = 10;
        public GameObject WarningIcon;
        public Color WarningColor = new Color(1f, 0.25f, 0.2f);

        PlayerController _player;
        Hideable _playerBody;
        Image _boxImage;
        Color _timerColor = Color.white;
        bool _warned;
        int _shownItems = -1, _shownTarget = -1, _shownNpcs = -1;

        void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            if (_player != null) _playerBody = _player.GetComponent<Hideable>();
            if (TimerText != null) _timerColor = TimerText.color;
            if (WarningIcon != null) WarningIcon.SetActive(false);
            if (BoxButton != null)
            {
                BoxButton.onClick.AddListener(() => { if (_player != null) _player.ToggleBox(); });
                _boxImage = BoxButton.GetComponent<Image>();
            }
            if (HideButton != null) HideButton.onClick.AddListener(() => { if (_player != null) _player.ToggleHide(); });
            if (Joystick != null) Joystick.SetActive(Application.isMobilePlatform || Touchscreen.current != null);
        }

        void Update()
        {
            var match = MatchController.Instance;
            if (match == null || match.Rules == null) return;
            var rules = match.Rules;
            int seconds = Mathf.CeilToInt(rules.TimeLeft);
            if (TimerText != null) TimerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
            UpdateWarning(seconds);
            int npcs = CountLiveNpcs();
            // Rebuilt only when a number changes, not every frame.
            if (rules.Collected != _shownItems || rules.TargetItems != _shownTarget || npcs != _shownNpcs)
            {
                _shownItems = rules.Collected;
                _shownTarget = rules.TargetItems;
                _shownNpcs = npcs;
                if (ItemsText != null) ItemsText.text = Loc.Format(L.HudItems, rules.Collected, rules.TargetItems);
                if (NpcText != null) NpcText.text = Loc.Format(L.HudNpcs, npcs);
            }
            if (HideButton != null && _player != null) HideButton.gameObject.SetActive(_player.CanHide);
            if (_boxImage != null && _playerBody != null) _boxImage.color = _playerBody.UnderBox ? BoxOnColor : BoxOffColor;
        }

        void UpdateWarning(int seconds)
        {
            bool warn = seconds > 0 && seconds <= WarningSeconds;
            if (WarningIcon != null) WarningIcon.SetActive(warn);
            if (TimerText != null)
                TimerText.color = warn && Mathf.FloorToInt(Time.unscaledTime * 4f) % 2 == 0 ? WarningColor : _timerColor;
            if (warn && !_warned) AudioService.Play(AudioEvent.TimeWarning);
            if (warn) _warned = true;
        }

        static int CountLiveNpcs()
        {
            int n = 0;
            foreach (var h in ActorRegistry.Hideables) if (h.Kind == TargetKind.Npc && !h.IsDead) n++;
            return n;
        }
    }
}
