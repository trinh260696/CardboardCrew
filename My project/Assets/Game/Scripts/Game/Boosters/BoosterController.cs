using System;
using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>On the player: spends / collects boosters, runs rewarded ads and saves the inventory.</summary>
    public sealed class BoosterController : MonoBehaviour
    {
        public static IRewardedAds Ads = new FakeRewardedAds();
        public static IBoosterStore Store = new PlayerPrefsBoosterStore();

        public BoosterPrefabs Prefabs;
        public BoosterInventory Inventory { get; private set; }

        Hideable _body;

        public static void ResetDefaults()
        {
            Ads = new FakeRewardedAds();
            Store = new PlayerPrefsBoosterStore();
        }

        void Awake()
        {
            _body = GetComponent<Hideable>();
            Inventory = BoosterInventory.Deserialize(Store.Load());
        }

        bool CanAct()
        {
            if (_body != null && _body.IsDead) return false;
            var match = MatchController.Instance;
            return match != null && match.Rules != null && match.Rules.State == MatchState.Playing;
        }

        /// <summary>Spends one rewarded booster and applies its effect. False when it cannot be used now.</summary>
        public bool Use(BoosterKind k)
        {
            if (!CanAct() || BoosterCatalog.GroupOf(k) != BoosterGroup.Rewarded || Inventory.Count(k) <= 0) return false;

            GameObject trap = null;
            if (BoosterCatalog.IsTrap(k))
            {
                trap = Prefabs != null ? Prefabs.TrapFor(k) : null;
                if (trap == null) return false;
            }

            if (!Inventory.TryUse(k)) return false;
            switch (k)
            {
                case BoosterKind.SpeedBoost:
                    GetOrAdd<SpeedBoost>().Activate(BoosterTuning.SpeedBoostSeconds);
                    break;
                case BoosterKind.TimeFreeze:
                    MatchController.Instance.Rules.FreezeTimer(BoosterTuning.TimeFreezeSeconds);
                    break;
                case BoosterKind.MapReveal:
                    GetOrAdd<ItemPointers>().Show(BoosterTuning.MapRevealSeconds);
                    break;
                default:
                    if (trap != null)
                    {
                        var pos = transform.position;
                        pos.y = 0f;
                        Instantiate(trap, pos, Quaternion.identity);
                    }
                    break;
            }
            Save();
            return true;
        }

        /// <summary>Uses the pickup slot. Slot effects arrive in later tasks; for now it only consumes the slot.</summary>
        public bool UseSlot()
        {
            if (!CanAct()) return false;
            return Inventory.TryUseSlot(out _);
        }

        public bool PickUp(BoosterKind k)
        {
            if (!CanAct()) return false;
            return BoosterCatalog.GoesInSlot(k) && Inventory.TryPickUp(k);
        }

        /// <summary>Shows a rewarded ad (game paused meanwhile); on reward adds one <paramref name="k"/> and saves.</summary>
        public void WatchAdFor(BoosterKind k, Action<bool> done)
        {
            if (BoosterCatalog.GroupOf(k) != BoosterGroup.Rewarded || Ads == null || !Ads.IsAvailable)
            {
                done?.Invoke(false);
                return;
            }
            float previous = Time.timeScale;
            Time.timeScale = 0f;
            Ads.Show(rewarded =>
            {
                Time.timeScale = previous;
                if (rewarded)
                {
                    Inventory.Add(k);
                    Save();
                }
                done?.Invoke(rewarded);
            });
        }

        void Save() => Store.Save(Inventory.Serialize());

        T GetOrAdd<T>() where T : Component
        {
            var c = GetComponent<T>();
            return c != null ? c : gameObject.AddComponent<T>();
        }
    }
}
