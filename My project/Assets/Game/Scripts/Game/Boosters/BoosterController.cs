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

        /// <summary>Uses the pickup slot and applies its effect (bomb, wand, poison smoke, food). False when empty or not allowed now.</summary>
        public bool UseSlot()
        {
            if (!CanAct()) return false;
            // The wand needs the camera for its view check; keep it in the slot when there is none.
            if (Inventory.Slot == BoosterKind.Wand && Camera.main == null) return false;
            if (!Inventory.TryUseSlot(out var kind)) return false;
            switch (kind)
            {
                case BoosterKind.Bomb:
                    PlaceAtFeet(Prefabs != null ? Prefabs.BombPrefab : null, "Bomb", typeof(Bomb));
                    break;
                case BoosterKind.Food:
                    PlaceAtFeet(Prefabs != null ? Prefabs.FoodPrefab : null, "Food", typeof(Food));
                    break;
                case BoosterKind.Wand:
                    StunMonsters(BoosterTuning.WandStunSeconds, true);
                    break;
                case BoosterKind.PoisonSmoke:
                    StunMonsters(BoosterTuning.SmokeStunSeconds, false);
                    new GameObject("PoisonSmokeScreen").AddComponent<SmokeScreen>();
                    break;
            }
            return true;
        }

        void PlaceAtFeet(GameObject prefab, string objectName, Type fallback)
        {
            var pos = transform.position;
            pos.y = 0f;
            if (prefab != null) Instantiate(prefab, pos, Quaternion.identity);
            else new GameObject(objectName, fallback).transform.position = pos;
        }

        void StunMonsters(float seconds, bool inViewAndRange)
        {
            var cam = inViewAndRange ? Camera.main : null;
            if (inViewAndRange && cam == null) return;
            var targets = new System.Collections.Generic.List<MonsterController>();
            foreach (var sight in ActorRegistry.Monsters)
            {
                var m = sight as MonsterController;
                if (m == null) continue;
                if (inViewAndRange)
                {
                    float dx = m.transform.position.x - transform.position.x, dz = m.transform.position.z - transform.position.z;
                    if (Mathf.Sqrt(dx * dx + dz * dz) > BoosterTuning.WandRange) continue;
                    var v = cam.WorldToViewportPoint(m.transform.position);
                    if (v.z <= 0f || v.x < 0f || v.x > 1f || v.y < 0f || v.y > 1f) continue;
                }
                targets.Add(m);
            }
            foreach (var m in targets) m.Stun(seconds);
        }

        public bool PickUp(BoosterKind k)
        {
            if (!CanAct()) return false;
            if (k == BoosterKind.Turtle)
            {
                var ride = GetOrAdd<TurtleRide>();
                if (ride.RidePrefab == null && Prefabs != null) ride.RidePrefab = Prefabs.TurtleRidePrefab;
                ride.Ride(BoosterTuning.TurtleSeconds);
                return true;
            }
            return BoosterCatalog.GoesInSlot(k) && Inventory.TryPickUp(k);
        }

        /// <summary>Shows a rewarded ad (game paused meanwhile); on reward adds one <paramref name="k"/> and saves.</summary>
        public void WatchAdFor(BoosterKind k, Action<bool> done)
        {
            var ads = Ads;
            var match = MatchController.Instance;
            bool matchOver = match != null && match.Rules != null && match.Rules.State != MatchState.Playing;
            if (_adPending || matchOver || BoosterCatalog.GroupOf(k) != BoosterGroup.Rewarded || ads == null || !ads.IsAvailable)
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
            // If the match ended while the ad was showing, the end-of-match freeze wins over the saved time scale.
            var match = MatchController.Instance;
            bool matchOver = match != null && match.Rules != null && match.Rules.State != MatchState.Playing;
            Time.timeScale = matchOver ? 0f : _timeScaleBeforeAd;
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
