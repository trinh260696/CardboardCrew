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
        public Text Title; // lose title only; the win banner replaces it on a win
        public GameObject WinBanner, ComingSoon, TitleBox; // TitleBox: the title plaque, hidden together with Title on a win
        public Button ReplayButton;
        public Button NextButton;
        public Button RetryButton;
        public Button MenuButton;
        /// <summary>Menu button x on a win (beside the Replay icon); on a lose Replay is hidden and Menu is centred (x = 0).</summary>
        public float MenuWinX = 60f;

        MatchController _match;

        public bool IsVisible => Panel != null && Panel.activeSelf;

        void Awake() => Current = this;

        void Start()
        {
            if (NextButton != null) NextButton.onClick.AddListener(GameFlow.Next);
            if (RetryButton != null) RetryButton.onClick.AddListener(GameFlow.Retry);
            if (ReplayButton != null) ReplayButton.onClick.AddListener(GameFlow.Retry);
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
            if (WinBanner != null) WinBanner.SetActive(won);
            if (Title != null)
            {
                Title.text = Loc.Get(L.ResultLose);
                Title.gameObject.SetActive(!won);
                if (TitleBox != null) TitleBox.SetActive(!won);
            }
            if (NextButton != null) NextButton.gameObject.SetActive(won && GameFlow.HasNext);
            if (ComingSoon != null) ComingSoon.SetActive(won && !GameFlow.HasNext);
            if (ReplayButton != null) ReplayButton.gameObject.SetActive(won);
            if (RetryButton != null) RetryButton.gameObject.SetActive(!won);
            if (MenuButton != null)
            {
                MenuButton.gameObject.SetActive(true);
                var rt = (RectTransform)MenuButton.transform;
                rt.anchoredPosition = new Vector2(won ? MenuWinX : 0f, rt.anchoredPosition.y);
            }
        }
    }
}
