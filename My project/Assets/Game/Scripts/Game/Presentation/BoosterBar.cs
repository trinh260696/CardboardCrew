using CardboardCrew.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CardboardCrew.Game
{
    /// <summary>
    /// Bottom-center booster row: eight rewarded-booster buttons (count, or "+ QC" when empty = watch an ad) and one
    /// pickup slot button. Refreshes only when the inventory changes.
    /// </summary>
    public sealed class BoosterBar : MonoBehaviour
    {
        public static readonly string[] Labels = { "Nhanh", "Băng", "Kẹp", "Dơi", "Cung", "Tỏi", "Bạch tuộc", "Bản đồ" };
        public const string AdCaption = "+ QC";

        public Button[] Buttons;
        public Text[] Captions;
        public Button SlotButton;
        public Text SlotCaption;
        public Image SlotImage;

        BoosterController _player;
        BoosterInventory _inv;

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

        void OnDestroy()
        {
            if (_inv != null) _inv.Changed -= Refresh;
        }

        void OnRewardedClicked(BoosterKind kind)
        {
            if (_inv.Count(kind) > 0) _player.Use(kind);
            else _player.WatchAdFor(kind, null);
        }

        public void Refresh()
        {
            if (_inv == null) return;
            var kinds = BoosterCatalog.RewardedKinds;
            for (int i = 0; Captions != null && i < Captions.Length && i < kinds.Count; i++)
            {
                int n = _inv.Count(kinds[i]);
                Captions[i].text = Labels[i] + "\n" + (n > 0 ? n.ToString() : AdCaption);
            }
            if (SlotCaption != null) SlotCaption.text = _inv.Slot.HasValue ? SlotName(_inv.Slot.Value) : string.Empty;
            if (SlotImage != null) SlotImage.color = new Color(1f, 1f, 1f, _inv.Slot.HasValue ? 1f : 0.35f);
        }

        static string SlotName(BoosterKind k)
        {
            switch (k)
            {
                case BoosterKind.Bomb: return "Bom";
                case BoosterKind.Wand: return "Gậy";
                case BoosterKind.PoisonSmoke: return "Khói độc";
                case BoosterKind.Food: return "Thức ăn";
                default: return k.ToString();
            }
        }
    }
}
