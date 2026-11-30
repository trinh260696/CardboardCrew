using CardboardCrew.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CardboardCrew.Game
{
    /// <summary>Win / lose panel shown after the level-end midgame ad. Hands the match result to <see cref="GameFlow"/>.</summary>
    public sealed class ResultPanel : MonoBehaviour
    {
        public static ResultPanel Current { get; private set; }

        public GameObject Panel;
        public Text Title;
        public Button NextButton;
        public Button RetryButton;
        public Button MenuButton;

        MatchController _match;

        public bool IsVisible => Panel != null && Panel.activeSelf;

        void Awake() => Current = this;

        void Start()
        {
            if (NextButton != null) NextButton.onClick.AddListener(GameFlow.Next);
            if (RetryButton != null) RetryButton.onClick.AddListener(GameFlow.Retry);
            if (MenuButton != null) MenuButton.onClick.AddListener(GameFlow.GoToMenu);
            if (Panel != null) Panel.SetActive(false);
            _match = MatchController.Instance;
            if (_match != null) _match.Ended += OnEnded;
        }

        void OnDestroy()
        {
            if (_match != null) _match.Ended -= OnEnded;
            if (Current == this) Current = null;
        }

        void OnEnded(MatchState state) => GameFlow.OnLevelEnded(state == MatchState.Won);

        public void Show(bool won)
        {
            if (Panel == null) return;
            Panel.SetActive(true);
            AudioService.Play(won ? AudioEvent.Win : AudioEvent.Lose);
            if (Title != null) Title.text = Loc.Get(won ? L.ResultWin : L.ResultLose);
            if (NextButton != null) NextButton.gameObject.SetActive(won && GameFlow.HasNext);
            if (RetryButton != null) RetryButton.gameObject.SetActive(true);
        }
    }
}
