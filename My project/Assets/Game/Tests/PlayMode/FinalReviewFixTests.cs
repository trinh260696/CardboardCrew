using System.Collections;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    /// <summary>Regression tests for the final whole-branch review of the boosters plan. All waits are bounded in real time.</summary>
    public class FinalReviewFixTests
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
            public bool IsAvailable => true;
            public void Show(System.Action<bool> onDone) { Pending = onDone; }
            public void Complete(bool ok) { var p = Pending; Pending = null; p?.Invoke(ok); }
        }

        TestWorld _world;
        readonly System.Collections.Generic.List<Camera> _disabledCameras = new System.Collections.Generic.List<Camera>();

        [SetUp]
        public void SetUp()
        {
            _world = new TestWorld(40f);
            _world.BakeNavMesh();
            BoosterController.Store = new MemoryStore();
            BoosterController.Ads = new FakeRewardedAds();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var f in Object.FindObjectsByType<Food>(FindObjectsSortMode.None)) Object.Destroy(f.gameObject);
            foreach (var c in _disabledCameras) if (c != null) c.enabled = true;
            _disabledCameras.Clear();
            _world.Dispose();
            BoosterController.ResetDefaults();
            Time.timeScale = 1f;
        }

        static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        static IEnumerator Until(System.Func<bool> cond, float timeout, System.Action<bool> result)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (Time.realtimeSinceStartup < end)
            {
                if (cond()) { result(true); yield break; }
                yield return null;
            }
            result(cond());
        }

        MonsterController Monster(int tier, Vector3 position, Vector3 facing)
        {
            var go = _world.Agent("Monster", position);
            go.transform.rotation = Quaternion.LookRotation(facing);
            var m = go.AddComponent<MonsterController>();
            m.Configure(MonsterTierDefaults.For(tier));
            return m;
        }

        Food DropFood(Vector3 position)
        {
            var go = new GameObject("Food", typeof(Food));
            go.transform.position = position;
            return go.GetComponent<Food>();
        }

        // 1 ---------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator StunnedMonster_DoesNotWitnessHide_PlayerSurvivesAfterStun()
        {
            var match = _world.Match();
            var player = _world.Player(Vector3.zero);
            var body = player.GetComponent<Hideable>();
            _world.Spot(new Vector3(0.4f, 0, 0));
            var m = Monster(6, new Vector3(0, 0, 5), Vector3.back); // looks straight at the player, well inside its 10 m cone
            Assert.IsTrue(m.CanSeeNow(body), "setup: an awake tier 6 monster sees the player");
            m.Stun(1.5f);
            Assert.IsTrue(m.IsStunned);

            player.ToggleHide();
            Assert.IsTrue(body.InHiding);
            Assert.IsFalse(body.SeenEnteringHiding, "a stunned monster witnessed the hide");

            bool awake = false;
            yield return Until(() => !m.IsStunned, 5f, r => awake = r);
            Assert.IsTrue(awake, "stun never ended");
            yield return Wait(2f);
            Assert.IsFalse(body.IsDead, "player was caught after the stun");
            Assert.AreEqual(MatchState.Playing, match.Rules.State);
        }

        // 2 ---------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator AdFinishingAfterMatchEnd_KeepsTimeFrozen()
        {
            var match = _world.Match();
            var boosters = _world.Player(Vector3.zero).gameObject.AddComponent<BoosterController>();
            var ads = new DelayedAds();
            BoosterController.Ads = ads;
            bool? result = null;
            boosters.WatchAdFor(BoosterKind.TrapBat, ok => result = ok);
            Assert.AreEqual(0f, Time.timeScale);

            match.Rules.Tick(1000f); // time runs out while the ad is showing; the match freezes time
            Assert.AreEqual(MatchState.Lost, match.Rules.State);
            Assert.AreEqual(0f, Time.timeScale);

            ads.Complete(true);
            Assert.IsTrue(result.HasValue);
            Assert.AreEqual(0f, Time.timeScale, "ad end un-froze the finished match");
            yield return null;
            Assert.AreEqual(0f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Ad_NotStartedWhenMatchIsOver()
        {
            var match = _world.Match();
            var boosters = _world.Player(Vector3.zero).gameObject.AddComponent<BoosterController>();
            match.Rules.Tick(1000f);
            Time.timeScale = 1f; // as if something had un-frozen it
            bool? result = null;
            boosters.WatchAdFor(BoosterKind.TrapBat, ok => result = ok);
            Assert.AreEqual(false, result);
            Assert.AreEqual(0, boosters.Inventory.Count(BoosterKind.TrapBat));
            Assert.AreEqual(1f, Time.timeScale, "a refused ad must not touch the time scale");
            yield return null;
        }

        // 3 ---------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Monster_StopsEating_WhenFoodIsGone()
        {
            _world.Match();
            var food = DropFood(new Vector3(0, 0, 0));
            var m = Monster(0, new Vector3(2, 0, 0), Vector3.right);
            bool eating = false;
            yield return Until(() => m.Brain.State == MonsterState.Eat, 3f, r => eating = r);
            Assert.IsTrue(eating, "monster never started eating");
            Object.Destroy(food.gameObject);
            bool left = false;
            yield return Until(() => m.Brain.State != MonsterState.Eat, 0.5f, r => left = r);
            Assert.IsTrue(left, "monster kept eating after the food was gone");
        }

        [UnityTest]
        public IEnumerator Monster_StunnedMidMeal_IsLuredAgainBySameFood()
        {
            _world.Match();
            DropFood(new Vector3(0, 0, 0));
            var m = Monster(0, new Vector3(2, 0, 0), Vector3.right);
            bool eating = false;
            yield return Until(() => m.Brain.State == MonsterState.Eat, 3f, r => eating = r);
            Assert.IsTrue(eating, "monster never started eating");
            m.Stun(1f);
            Assert.IsTrue(m.IsStunned);
            bool awake = false;
            yield return Until(() => !m.IsStunned, 4f, r => awake = r);
            Assert.IsTrue(awake, "stun never ended");
            bool again = false;
            yield return Until(() => m.Brain.State == MonsterState.Eat, 1f, r => again = r);
            Assert.IsTrue(again, "the interrupted meal food no longer lures the monster");
        }

        // 4 ---------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator TurtleRider_StunsEatingMonster()
        {
            _world.Match();
            var player = _world.Player(new Vector3(0, 0, 8));
            var boosters = player.gameObject.AddComponent<BoosterController>();
            Assert.IsTrue(boosters.PickUp(BoosterKind.Turtle));
            DropFood(new Vector3(0, 0, 0));
            var m = Monster(0, new Vector3(1, 0, 0), Vector3.right);
            bool eating = false;
            yield return Until(() => m.Brain.State == MonsterState.Eat, 3f, r => eating = r);
            Assert.IsTrue(eating, "monster never started eating");
            Assert.IsFalse(m.IsStunned);

            player.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(m.transform.position + new Vector3(0, 0, 1f));
            bool stunned = false;
            yield return Until(() => m.IsStunned, 1.5f, r => stunned = r);
            Assert.IsTrue(stunned, "the turtle rider did not stun the eating monster");
            Assert.IsFalse(player.GetComponent<Hideable>().IsDead);
        }

        // 8 ---------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Wand_WithoutCamera_KeepsItemInSlot()
        {
            _world.Match();
            foreach (var cam in Camera.allCameras)
                if (cam.CompareTag("MainCamera")) { cam.enabled = false; _disabledCameras.Add(cam); }
            Assert.IsNull(Camera.main, "setup: no main camera");
            var boosters = _world.Player(Vector3.zero).gameObject.AddComponent<BoosterController>();
            Assert.IsTrue(boosters.PickUp(BoosterKind.Wand));
            Assert.IsFalse(boosters.UseSlot(), "wand reported success without a camera");
            Assert.AreEqual(BoosterKind.Wand, boosters.Inventory.Slot, "the wand was consumed without any effect");
            yield return null;
        }
    }
}
