using System.Collections;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    public class BoosterEffectTests
    {
        sealed class MemoryStore : IBoosterStore
        {
            public string Data = "";
            public string Load() => Data;
            public void Save(string data) => Data = data;
        }

        sealed class DelayedAds : IRewardedAds
        {
            public System.Action<bool> Pending;
            public int Shown;
            public bool IsAvailable => true;
            public void Show(System.Action<bool> onDone) { Shown++; Pending = onDone; }
            public void Complete(bool ok) { var p = Pending; Pending = null; p?.Invoke(ok); }
        }

        sealed class ThrowingAds : IRewardedAds
        {
            public bool IsAvailable => true;
            public void Show(System.Action<bool> onDone) => throw new System.InvalidOperationException("sdk boom");
        }

        sealed class UnavailableAds : IRewardedAds
        {
            public int Shown;
            public bool IsAvailable => false;
            public void Show(System.Action<bool> onDone) { Shown++; onDone?.Invoke(true); }
        }

        static int ActiveNamed(string name)
        {
            int n = 0;
            foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                if (sr.gameObject.name == name) n++;
            return n;
        }

        TestWorld _world;
        MemoryStore _store;
        FakeRewardedAds _ads;

        [SetUp]
        public void SetUp()
        {
            _world = new TestWorld();
            _world.BakeNavMesh();
            _store = new MemoryStore();
            _ads = new FakeRewardedAds();
            BoosterController.Store = _store;
            BoosterController.Ads = _ads;
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
            BoosterController.ResetDefaults();
            Time.timeScale = 1f;
        }

        BoosterController WithBoosters(PlayerController player) => player.gameObject.AddComponent<BoosterController>();

        [UnityTest]
        public IEnumerator SpeedBoost_DoublesSpeed_ThenEnds()
        {
            _world.Match();
            var player = _world.Player(Vector3.zero);
            var boosters = WithBoosters(player);
            boosters.Inventory.Add(BoosterKind.SpeedBoost);
            Assert.IsTrue(boosters.Use(BoosterKind.SpeedBoost));
            Assert.AreEqual(7f, player.CurrentSpeed, 0.001f);
            yield return new WaitForSeconds(8.2f);
            Assert.AreEqual(3.5f, player.CurrentSpeed, 0.001f);
        }

        [UnityTest]
        public IEnumerator SpeedBoost_UnderBox_IsStillHalved()
        {
            _world.Match();
            var player = _world.Player(Vector3.zero);
            var boosters = WithBoosters(player);
            boosters.Inventory.Add(BoosterKind.SpeedBoost);
            Assert.IsTrue(boosters.Use(BoosterKind.SpeedBoost));
            player.ToggleBox();
            Assert.AreEqual(3.5f, player.CurrentSpeed, 0.001f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TimeFreeze_StopsClock()
        {
            var match = _world.Match(5, 60f);
            var player = _world.Player(Vector3.zero);
            var boosters = WithBoosters(player);
            boosters.Inventory.Add(BoosterKind.TimeFreeze);
            Assert.IsTrue(boosters.Use(BoosterKind.TimeFreeze));
            yield return new WaitForSeconds(1f);
            Assert.That(match.Rules.TimeLeft, Is.InRange(59.95f, 60f));
        }

        [UnityTest]
        public IEnumerator MapReveal_PointsAtRemainingItems()
        {
            _world.Match(5, 60f);
            var player = _world.Player(Vector3.zero);
            var a = _world.Item(new Vector3(5, 0, 5));
            _world.Item(new Vector3(-5, 0, 5));
            _world.Item(new Vector3(5, 0, -5));
            var boosters = WithBoosters(player);
            boosters.Inventory.Add(BoosterKind.MapReveal);
            Assert.IsTrue(boosters.Use(BoosterKind.MapReveal));
            var pointers = player.GetComponent<ItemPointers>();
            Assert.AreEqual(3, pointers.ActivePointers);
            Assert.AreEqual(3, ActiveNamed("ItemArrow"));
            Assert.IsTrue(a.TryCollect(player.GetComponent<Hideable>()));
            yield return null;
            Assert.AreEqual(2, pointers.ActivePointers);
            Assert.AreEqual(2, ActiveNamed("ItemArrow"));
            yield return new WaitForSeconds(10.2f);
            Assert.AreEqual(0, pointers.ActivePointers);
            Assert.AreEqual(0, ActiveNamed("ItemArrow"));
        }

        [UnityTest]
        public IEnumerator UseBooster_AfterMatchEnded_DoesNothing()
        {
            var match = _world.Match();
            var player = _world.Player(Vector3.zero);
            var boosters = WithBoosters(player);
            boosters.Inventory.Add(BoosterKind.TimeFreeze);
            match.Rules.PlayerCaught();
            Assert.IsFalse(boosters.Use(BoosterKind.TimeFreeze));
            Assert.AreEqual(1, boosters.Inventory.Count(BoosterKind.TimeFreeze));
            yield return null;
        }

        [UnityTest]
        public IEnumerator UseBooster_WithNone_ReturnsFalse()
        {
            _world.Match();
            var player = _world.Player(Vector3.zero);
            var boosters = WithBoosters(player);
            Assert.IsFalse(boosters.Use(BoosterKind.SpeedBoost));
            Assert.AreEqual(3.5f, player.CurrentSpeed, 0.001f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator UseTrap_WithoutPrefab_ReturnsFalseAndKeepsCount()
        {
            _world.Match();
            var player = _world.Player(Vector3.zero);
            var boosters = WithBoosters(player);
            boosters.Inventory.Add(BoosterKind.TrapBat);
            Assert.IsFalse(boosters.Use(BoosterKind.TrapBat));
            Assert.AreEqual(1, boosters.Inventory.Count(BoosterKind.TrapBat));
            yield return null;
        }

        [UnityTest]
        public IEnumerator WatchAd_GrantsAndSaves_AndRestoresTimeScale()
        {
            _world.Match();
            var player = _world.Player(Vector3.zero);
            var boosters = WithBoosters(player);
            bool? result = null;
            boosters.WatchAdFor(BoosterKind.TrapBat, ok => result = ok);
            yield return null;
            Assert.AreEqual(true, result);
            Assert.AreEqual(1, boosters.Inventory.Count(BoosterKind.TrapBat));
            StringAssert.Contains("TrapBat=1", _store.Load());
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator WatchAd_Failed_GrantsNothing()
        {
            _world.Match();
            var player = _world.Player(Vector3.zero);
            var boosters = WithBoosters(player);
            _ads.NextResult = false;
            boosters.WatchAdFor(BoosterKind.TrapBat, null);
            yield return null;
            Assert.AreEqual(0, boosters.Inventory.Count(BoosterKind.TrapBat));
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator WatchAd_PausesWhileShowing_ThenRestores()
        {
            _world.Match();
            var boosters = WithBoosters(_world.Player(Vector3.zero));
            var ads = new DelayedAds();
            BoosterController.Ads = ads;
            bool? result = null;
            boosters.WatchAdFor(BoosterKind.TrapBat, ok => result = ok);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsNull(result);
            ads.Complete(true);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(true, result);
            Assert.AreEqual(1, boosters.Inventory.Count(BoosterKind.TrapBat));
            yield return null;
        }

        [UnityTest]
        public IEnumerator WatchAd_SecondCallWhilePending_IsRejected()
        {
            _world.Match();
            var boosters = WithBoosters(_world.Player(Vector3.zero));
            var ads = new DelayedAds();
            BoosterController.Ads = ads;
            boosters.WatchAdFor(BoosterKind.TrapBat, null);
            bool? second = null;
            boosters.WatchAdFor(BoosterKind.TrapBat, ok => second = ok);
            Assert.AreEqual(false, second);
            Assert.AreEqual(1, ads.Shown);
            ads.Complete(true);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(1, boosters.Inventory.Count(BoosterKind.TrapBat));
            yield return null;
        }

        [UnityTest]
        public IEnumerator WatchAd_ThrowingSdk_RestoresTimeScaleAndFails()
        {
            _world.Match();
            var boosters = WithBoosters(_world.Player(Vector3.zero));
            BoosterController.Ads = new ThrowingAds();
            bool? result = null;
            LogAssert.ignoreFailingMessages = true;
            try
            {
                boosters.WatchAdFor(BoosterKind.TrapBat, ok => result = ok);
                Assert.AreEqual(false, result);
                Assert.AreEqual(1f, Time.timeScale);
                Assert.AreEqual(0, boosters.Inventory.Count(BoosterKind.TrapBat));
                // the pending guard must be cleared so a later ad works
                BoosterController.Ads = _ads;
                result = null;
                boosters.WatchAdFor(BoosterKind.TrapBat, ok => result = ok);
                Assert.AreEqual(true, result);
            }
            finally { LogAssert.ignoreFailingMessages = false; }
            yield return null;
        }

        [UnityTest]
        public IEnumerator WatchAd_Unavailable_DoesNotPauseOrGrant()
        {
            _world.Match();
            var boosters = WithBoosters(_world.Player(Vector3.zero));
            var ads = new UnavailableAds();
            BoosterController.Ads = ads;
            bool? result = null;
            boosters.WatchAdFor(BoosterKind.TrapBat, ok => result = ok);
            Assert.AreEqual(false, result);
            Assert.AreEqual(0, ads.Shown);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(0, boosters.Inventory.Count(BoosterKind.TrapBat));
            yield return null;
        }

        [UnityTest]
        public IEnumerator WatchAd_ControllerDestroyedMidAd_RestoresTimeScale()
        {
            _world.Match();
            var boosters = WithBoosters(_world.Player(Vector3.zero));
            BoosterController.Ads = new DelayedAds();
            boosters.WatchAdFor(BoosterKind.TrapBat, null);
            Assert.AreEqual(0f, Time.timeScale);
            Object.Destroy(boosters);
            yield return null;
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator DeadPlayer_CannotUseOrPickUp()
        {
            _world.Match();
            var player = _world.Player(Vector3.zero);
            var boosters = WithBoosters(player);
            boosters.Inventory.Add(BoosterKind.SpeedBoost);
            boosters.Inventory.TryPickUp(BoosterKind.Bomb);
            player.GetComponent<Hideable>().Die();
            Assert.IsFalse(boosters.Use(BoosterKind.SpeedBoost));
            Assert.IsFalse(boosters.UseSlot());
            Assert.IsFalse(boosters.PickUp(BoosterKind.Wand));
            Assert.AreEqual(1, boosters.Inventory.Count(BoosterKind.SpeedBoost));
            Assert.AreEqual(BoosterKind.Bomb, boosters.Inventory.Slot);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SlotActions_AfterMatchEnded_ReturnFalse()
        {
            var match = _world.Match();
            var boosters = WithBoosters(_world.Player(Vector3.zero));
            boosters.Inventory.TryPickUp(BoosterKind.Bomb);
            match.Rules.PlayerCaught();
            Assert.IsFalse(boosters.UseSlot());
            Assert.IsFalse(boosters.PickUp(BoosterKind.Wand));
            Assert.AreEqual(BoosterKind.Bomb, boosters.Inventory.Slot);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Use_NonRewardedKind_ReturnsFalseWithoutThrowing()
        {
            _world.Match();
            var boosters = WithBoosters(_world.Player(Vector3.zero));
            Assert.IsFalse(boosters.Use(BoosterKind.Bomb));
            Assert.IsFalse(boosters.Use(BoosterKind.Turtle));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PickUp_Turtle_ReturnsFalseWithoutThrowing()
        {
            _world.Match();
            var boosters = WithBoosters(_world.Player(Vector3.zero));
            Assert.IsFalse(boosters.PickUp(BoosterKind.Turtle));
            Assert.IsNull(boosters.Inventory.Slot);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SpeedBoost_WindTrail_ActiveOnlyWhileBoosted()
        {
            _world.Match();
            var player = _world.Player(Vector3.zero);
            var boosters = WithBoosters(player);
            boosters.Inventory.Add(BoosterKind.SpeedBoost);
            Assert.IsTrue(boosters.Use(BoosterKind.SpeedBoost));
            var trail = player.transform.Find("WindTrail");
            Assert.IsNotNull(trail);
            Assert.IsTrue(trail.gameObject.activeSelf);
            yield return new WaitForSeconds(8.2f);
            Assert.IsFalse(trail.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Trap_WithPrefab_SpawnsAtFeetAndConsumes()
        {
            _world.Match();
            var player = _world.Player(new Vector3(2f, 0f, 3f));
            var boosters = WithBoosters(player);
            var proto = _world.Track(new GameObject("TrapProto"));
            var prefabs = _world.Track(ScriptableObject.CreateInstance<BoosterPrefabs>());
            prefabs.Traps.Add(new BoosterPrefabs.TrapEntry { Kind = BoosterKind.TrapBat, Prefab = proto });
            boosters.Prefabs = prefabs;
            boosters.Inventory.Add(BoosterKind.TrapBat);
            Assert.IsTrue(boosters.Use(BoosterKind.TrapBat));
            Assert.AreEqual(0, boosters.Inventory.Count(BoosterKind.TrapBat));
            var clone = GameObject.Find("TrapProto(Clone)");
            Assert.IsNotNull(clone);
            _world.Track(clone);
            var d = clone.transform.position - player.transform.position;
            d.y = 0f;
            Assert.Less(d.magnitude, 0.6f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TrapBooster_PlacesTrapAtFeet()
        {
            _world.Match();
            var player = _world.Player(new Vector3(2f, 0f, 3f));
            var boosters = WithBoosters(player);
            var proto = _world.Track(new GameObject("TrapProto"));
            proto.AddComponent<Trap>();
            var prefabs = _world.Track(ScriptableObject.CreateInstance<BoosterPrefabs>());
            prefabs.Traps.Add(new BoosterPrefabs.TrapEntry { Kind = BoosterKind.TrapClamp, Prefab = proto });
            boosters.Prefabs = prefabs;
            boosters.Inventory.Add(BoosterKind.TrapClamp);
            Assert.IsTrue(boosters.Use(BoosterKind.TrapClamp));
            Assert.AreEqual(0, boosters.Inventory.Count(BoosterKind.TrapClamp));
            Trap placed = null;
            foreach (var t in Object.FindObjectsByType<Trap>(FindObjectsSortMode.None))
                if (t.gameObject != proto) placed = t;
            Assert.IsNotNull(placed);
            _world.Track(placed.gameObject);
            var d = placed.transform.position - player.transform.position;
            d.y = 0f;
            Assert.Less(d.magnitude, 0.6f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Inventory_LoadsFromStore()
        {
            _store.Data = "MapReveal=2";
            _world.Match();
            var player = _world.Player(Vector3.zero);
            var boosters = WithBoosters(player);
            Assert.AreEqual(2, boosters.Inventory.Count(BoosterKind.MapReveal));
            yield return null;
        }
    }
}
