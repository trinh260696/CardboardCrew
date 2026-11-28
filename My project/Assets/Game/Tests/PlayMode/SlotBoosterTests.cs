using System.Collections;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    public class SlotBoosterTests
    {
        sealed class MemoryStore : IBoosterStore
        {
            public string Data = "";
            public string Load() => Data;
            public void Save(string data) => Data = data;
        }

        TestWorld _world;
        readonly System.Collections.Generic.List<Camera> _disabledCameras = new System.Collections.Generic.List<Camera>();

        [SetUp]
        public void SetUp()
        {
            _world = new TestWorld(40f);
            _world.BakeNavMesh();
            BoosterController.Store = new MemoryStore();
        }

        [TearDown]
        public void TearDown()
        {
            // Placed boosters are not tracked by the world; remove them so they cannot affect later tests.
            foreach (var b in Object.FindObjectsByType<Bomb>(FindObjectsSortMode.None)) Object.Destroy(b.gameObject);
            foreach (var f in Object.FindObjectsByType<Food>(FindObjectsSortMode.None)) Object.Destroy(f.gameObject);
            foreach (var s in Object.FindObjectsByType<SmokeScreen>(FindObjectsSortMode.None)) Object.Destroy(s.gameObject);
            foreach (var c in _disabledCameras) if (c != null) c.enabled = true;
            _disabledCameras.Clear();
            _world.Dispose();
            BoosterController.ResetDefaults();
            Platform.ResetForTests();
            AdService.ResetForTests();
            UiBlocker.DestroyForTests();
            AudioListener.pause = false;
            Time.timeScale = 1f;
        }

        /// <summary>Real-time wait (MatchController may freeze Time.timeScale), so it can never hang.</summary>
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

        /// <summary>Waits until game time since <paramref name="t0"/> reaches <paramref name="seconds"/>; bounded in real time.</summary>
        static IEnumerator WaitGameTime(float t0, float seconds, System.Action<bool> reached)
        {
            float end = Time.realtimeSinceStartup + 40f;
            while (Time.realtimeSinceStartup < end)
            {
                if (Time.time - t0 >= seconds) { reached(true); yield break; }
                yield return null;
            }
            reached(false);
        }

        MonsterController Monster(int tier, Vector3 position, Vector3 facing)
        {
            var go = _world.Agent("Monster", position);
            go.transform.rotation = Quaternion.LookRotation(facing);
            var m = go.AddComponent<MonsterController>();
            m.Configure(MonsterTierDefaults.For(tier));
            return m;
        }

        BoosterController WithBoosters(PlayerController player) => player.gameObject.AddComponent<BoosterController>();

        static void MovePlayer(PlayerController p, Vector3 to) => p.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(to);

        [UnityTest]
        public IEnumerator Bomb_ExplodesAfter5s_Stuns15s()
        {
            _world.Match();
            var player = _world.Player(Vector3.zero);
            var boosters = WithBoosters(player);
            var m = Monster(0, new Vector3(2, 0, 0), Vector3.right);
            boosters.PickUp(BoosterKind.Bomb);
            Time.timeScale = 4f;
            float t0 = Time.time;
            Assert.IsTrue(boosters.UseSlot());
            MovePlayer(player, new Vector3(-12, 0, 0));
            bool ok = false;
            yield return WaitGameTime(t0, 4.5f, r => ok = r);
            Assert.IsTrue(ok, "timed out");
            Assert.IsFalse(m.IsStunned, "stunned before the fuse ended");
            yield return WaitGameTime(t0, 5.6f, r => ok = r);
            Assert.IsTrue(ok, "timed out");
            Assert.IsTrue(m.IsStunned, "not stunned after the explosion");
            yield return WaitGameTime(t0, 19.4f, r => ok = r);
            Assert.IsTrue(ok, "timed out");
            Assert.IsTrue(m.IsStunned, "stun ended before 15s");
        }

        [UnityTest]
        public IEnumerator Bomb_OutsideRadius_NoEffect()
        {
            _world.Match();
            var player = _world.Player(Vector3.zero);
            var boosters = WithBoosters(player);
            var m = Monster(0, new Vector3(4, 0, 0), Vector3.right);
            boosters.PickUp(BoosterKind.Bomb);
            Time.timeScale = 4f;
            float t0 = Time.time;
            Assert.IsTrue(boosters.UseSlot());
            MovePlayer(player, new Vector3(-12, 0, 0));
            bool ok = false;
            yield return WaitGameTime(t0, 5.6f, r => ok = r);
            Assert.IsTrue(ok, "timed out");
            Assert.IsFalse(m.IsStunned);
        }

        [UnityTest]
        public IEnumerator Bomb_DoesNotHurtPlayerOrNpc()
        {
            var match = _world.Match();
            var player = _world.Player(Vector3.zero);
            var npc = _world.NpcBody(new Vector3(0.5f, 0, 0));
            var boosters = WithBoosters(player);
            boosters.PickUp(BoosterKind.Bomb);
            Time.timeScale = 4f;
            float t0 = Time.time;
            Assert.IsTrue(boosters.UseSlot());
            bool ok = false;
            yield return WaitGameTime(t0, 6f, r => ok = r);
            Assert.IsTrue(ok, "timed out");
            Assert.IsFalse(player.GetComponent<Hideable>().IsDead);
            Assert.IsFalse(npc.IsDead);
            Assert.AreEqual(MatchState.Playing, match.Rules.State);
        }

        [UnityTest]
        public IEnumerator Bomb_AfterMatchEnd_NoErrors()
        {
            var match = _world.Match();
            var player = _world.Player(Vector3.zero);
            var boosters = WithBoosters(player);
            boosters.PickUp(BoosterKind.Bomb);
            Assert.IsTrue(boosters.UseSlot());
            match.Rules.PlayerCaught();
            yield return Wait(6f);
        }

        [UnityTest]
        public IEnumerator Wand_StunsOnlyMonstersInViewAndRange()
        {
            _world.Match();
            var player = _world.Player(Vector3.zero);
            var boosters = WithBoosters(player);
            foreach (var other in Camera.allCameras)
                if (other.CompareTag("MainCamera")) { other.enabled = false; _disabledCameras.Add(other); }
            var camGo = _world.Track(new GameObject("Cam"));
            camGo.tag = "MainCamera";
            camGo.AddComponent<Camera>();
            camGo.transform.position = new Vector3(0, 1.5f, -6f);
            camGo.transform.LookAt(Vector3.zero);
            var a = Monster(0, new Vector3(0, 0, 5), Vector3.forward);
            var b = Monster(0, new Vector3(0, 0, 15), Vector3.forward);
            var c = Monster(0, new Vector3(0, 0, -12), Vector3.back);
            boosters.PickUp(BoosterKind.Wand);
            Assert.IsTrue(boosters.UseSlot());
            Assert.IsTrue(a.IsStunned, "A (5 m, in view) not stunned");
            Assert.IsFalse(b.IsStunned, "B (15 m) stunned");
            Assert.IsFalse(c.IsStunned, "C (behind camera) stunned");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Smoke_StunsEveryMonster()
        {
            _world.Match();
            var player = _world.Player(Vector3.zero);
            var boosters = WithBoosters(player);
            var ms = new[]
            {
                Monster(0, new Vector3(15, 0, 15), Vector3.forward),
                Monster(2, new Vector3(-15, 0, 15), Vector3.forward),
                Monster(5, new Vector3(15, 0, -15), Vector3.back),
            };
            boosters.PickUp(BoosterKind.PoisonSmoke);
            Assert.IsTrue(boosters.UseSlot());
            foreach (var m in ms) Assert.IsTrue(m.IsStunned);
            Assert.IsNotNull(GameObject.Find("PoisonSmokeScreen"));
            yield return Wait(1.2f);
            Assert.IsNull(GameObject.Find("PoisonSmokeScreen"));
        }

        [UnityTest]
        public IEnumerator Food_DroppedAtFeet_LuresLowTier()
        {
            _world.Match();
            var player = _world.Player(Vector3.zero);
            var boosters = WithBoosters(player);
            var m = Monster(2, new Vector3(6, 0, 0), Vector3.right);
            boosters.PickUp(BoosterKind.Food);
            Assert.IsTrue(boosters.UseSlot());
            Assert.AreEqual(1, ActorRegistry.Foods.Count);
            Assert.LessOrEqual(Vector3.Distance(ActorRegistry.Foods[0].Position, player.transform.position), 0.6f);
            bool eating = false;
            yield return Until(() => m.Brain.State == MonsterState.Eat, 3f, r => eating = r);
            Assert.IsTrue(eating, "tier 2 monster did not go eat");
        }

        [UnityTest]
        public IEnumerator UseSlot_Empty_ReturnsFalse()
        {
            _world.Match();
            var boosters = WithBoosters(_world.Player(Vector3.zero));
            Assert.IsFalse(boosters.UseSlot());
            yield return null;
        }
    }
}
