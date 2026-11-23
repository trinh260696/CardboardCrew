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
        bool _adPending;
        float _timeScaleBeforeAd = 1f;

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
            var ads = Ads;
            if (_adPending || BoosterCatalog.GroupOf(k) != BoosterGroup.Rewarded || ads == null || !ads.IsAvailable)
            {
                done?.Invoke(false);
                return;
            }
            _adPending = true;
            _timeScaleBeforeAd = Time.timeScale;
            Time.timeScale = 0f;
            try
            {
                ads.Show(rewarded =>
                {
                    if (!_adPending) return; // already finished (or controller destroyed)
                    EndAd();
                    if (rewarded)
                    {
                        Inventory.Add(k);
                        Save();
                    }
                    done?.Invoke(rewarded);
                });
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (_adPending)
                {
                    EndAd();
                    done?.Invoke(false);
                }
            }
        }

        void EndAd()
        {
            _adPending = false;
            Time.timeScale = _timeScaleBeforeAd;
        }

        void OnDestroy()
        {
            if (_adPending) EndAd();
        }

        void Save() => Store.Save(Inventory.Serialize());

        T GetOrAdd<T>() where T : Component
        {
            var c = GetComponent<T>();
            return c != null ? c : gameObject.AddComponent<T>();
        }
    }
}
