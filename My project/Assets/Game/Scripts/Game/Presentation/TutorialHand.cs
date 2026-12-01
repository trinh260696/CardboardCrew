using UnityEngine;
using UnityEngine.UI;

namespace CardboardCrew.Game
{
    /// <summary>
    /// First-time hint on level 1: a bobbing hand over the on-screen joystick (touch), or a hand plus the move hint
    /// at the bottom centre (keyboard). Gone for good once the player walks away from the start position.
    /// </summary>
    public sealed class TutorialHand : MonoBehaviour
    {
        public RectTransform Hand;
        public GameObject Joystick;
        public Text Hint;
        public const float DismissDistance = 0.3f;

        const float BobAmplitude = 18f;
        const float BobSpeed = 4f;

        PlayerController _player;
        Vector3 _start;
        bool _hasStart, _dismissed;
        Vector2 _handBase;
        Vector2 _handKeyboardPos, _keyboardAnchor;
        bool _onStick;

        void Awake()
        {
            if (Hand != null) { _handKeyboardPos = Hand.anchoredPosition; _keyboardAnchor = Hand.anchorMin; }
        }

        void Update()
        {
            bool active = !_dismissed && GameFlow.CurrentLevel == 0 && !SaveService.Progress.TutorialSeen;
            if (active)
            {
                if (_player == null) _player = FindAnyObjectByType<PlayerController>();
                if (_player != null)
                {
                    if (!_hasStart) { _start = _player.transform.position; _hasStart = true; }
                    else if ((_player.transform.position - _start).sqrMagnitude > DismissDistance * DismissDistance)
                    {
                        _dismissed = true;
                        active = false;
                    }
                }
            }
            Apply(active);
        }

        void Apply(bool active)
        {
            if (Hand == null) return;
            if (!active)
            {
                Hand.gameObject.SetActive(false);
                if (Hint != null) Hint.gameObject.SetActive(false);
                return;
            }
            bool onStick = Joystick != null && Joystick.activeInHierarchy;
            if (onStick != _onStick || !Hand.gameObject.activeSelf)
            {
                _onStick = onStick;
                var stick = onStick ? (RectTransform)Joystick.transform : null;
                Hand.anchorMin = Hand.anchorMax = onStick ? stick.anchorMin : _keyboardAnchor;
                _handBase = onStick ? stick.anchoredPosition : _handKeyboardPos;
            }
            Hand.gameObject.SetActive(true);
            if (Hint != null) Hint.gameObject.SetActive(!onStick);
            Hand.anchoredPosition = _handBase + Vector2.up * (Mathf.Sin(Time.unscaledTime * BobSpeed) * BobAmplitude);
        }
    }
}
