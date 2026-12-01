using CardboardCrew.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CardboardCrew.Game
{
    /// <summary>
    /// Bottom-center booster row: eight rewarded-booster buttons (count, or an ad badge when empty = watch an ad) and one
    /// pickup slot button. Refreshes only when the inventory changes.
    /// </summary>
    public sealed class BoosterBar : MonoBehaviour
    {
        /// <summary>Display name of a booster in the current language.</summary>
        public static string Name(BoosterKind kind) => Loc.Get(L.Booster(kind));

        public Button[] Buttons;
        public Text[] Captions;
        /// <summary>Optional badges parallel to <see cref="Buttons"/>; shown while a booster is out of stock and an ad can refill it.</summary>
        public GameObject[] AdIcons;
        public Button SlotButton;
        public Text SlotCaption;
        public Image SlotImage;
        /// <summary>Optional; created at runtime (above the bar) when the platform reports an ad blocker.</summary>
        public Text AdblockNotice;

        BoosterController _player;
        BoosterInventory _inv;
        bool _adblockShown;

        void Start()
        {
            _player = FindAnyObjectByType<BoosterController>();
            if (_player == null) return;
            _inv = _player.Inventory;
            var kinds = BoosterCatalog.RewardedKinds;
            for (int i = 0; Buttons != null && i < Buttons.Length && i < kinds.Count; i++)
            {
                var kind = kinds[i];
                Buttons[i].onClick.AddListener(() => OnRewardedClicked(kind));
            }
            if (SlotButton != null) SlotButton.onClick.AddListener(() => _player.UseSlot());
            _inv.Changed += Refresh;
            Refresh();
        }

        void Update()
        {
            if (_inv != null && Platform.Current.AdblockDetected != _adblockShown) Refresh();
        }

        void OnDestroy()
        {
            if (_inv != null) _inv.Changed -= Refresh;
        }

        void OnRewardedClicked(BoosterKind kind)
        {
            if (_inv.Count(kind) > 0) _player.Use(kind);
            else if (!Platform.Current.AdblockDetected) _player.WatchAdFor(kind, null);
        }

        public void Refresh()
        {
            if (_inv == null) return;
            var kinds = BoosterCatalog.RewardedKinds;
            bool adblock = Platform.Current.AdblockDetected;
            _adblockShown = adblock;
            for (int i = 0; Buttons != null && i < Buttons.Length && i < kinds.Count; i++)
                Buttons[i].interactable = !adblock || _inv.Count(kinds[i]) > 0;
            UpdateNotice(adblock);
            for (int i = 0; Captions != null && i < Captions.Length && i < kinds.Count; i++)
            {
                int n = _inv.Count(kinds[i]);
                Captions[i].text = Name(kinds[i]) + (n > 0 ? "\n" + n : adblock ? "\n-" : "");
                if (AdIcons != null && i < AdIcons.Length && AdIcons[i] != null) AdIcons[i].SetActive(n == 0 && !adblock);
            }
            if (SlotCaption != null) SlotCaption.text = _inv.Slot.HasValue ? Name(_inv.Slot.Value) : string.Empty;
            if (SlotImage != null) SlotImage.color = new Color(1f, 1f, 1f, _inv.Slot.HasValue ? 1f : 0.35f);
        }

        void UpdateNotice(bool show)
        {
            if (AdblockNotice == null && show)
            {
                var go = new GameObject("AdblockNotice", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(0f, 40f);
                var t = go.AddComponent<Text>();
                t.alignment = TextAnchor.MiddleCenter;
                t.fontSize = 22;
                t.color = Color.white;
                t.raycastTarget = false;
                t.font = Captions != null && Captions.Length > 0 && Captions[0] != null
                    ? Captions[0].font
                    : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                AdblockNotice = t;
            }
            if (AdblockNotice == null) return;
            AdblockNotice.text = Loc.Get(L.BoosterAdsUnavailable);
            AdblockNotice.gameObject.SetActive(show);
        }
    }
}
