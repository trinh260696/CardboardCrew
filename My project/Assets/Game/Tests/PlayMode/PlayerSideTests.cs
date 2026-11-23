using System.Collections;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    public class PlayerSideTests
    {
        TestWorld _world;

        [SetUp] public void SetUp() { _world = new TestWorld(); _world.BakeNavMesh(); }
        [TearDown] public void TearDown() => _world.Dispose();

        [UnityTest]
        public IEnumerator Collectible_CountsOnlyFirstCollector()
        {
            var match = _world.Match(targetItems: 3);
            var player = _world.Player(new Vector3(0, 0, 0));
            var npc = _world.NpcBody(new Vector3(1, 0, 0));
            var item = _world.Item(new Vector3(5, 0, 5));
            yield return null;

            Assert.IsTrue(item.TryCollect(player.GetComponent<Hideable>()));
            Assert.IsFalse(item.TryCollect(npc));
            Assert.AreEqual(1, match.Rules.Collected);
        }

        [UnityTest]
        public IEnumerator Collectible_PickedUpByWalkingOverIt()
        {
            var match = _world.Match(targetItems: 3);
            _world.Player(new Vector3(0, 0, 0));
            var item = _world.Item(new Vector3(0.3f, 0, 0));
            yield return null;
            yield return null;
            Assert.IsTrue(item.Taken);
            Assert.AreEqual(1, match.Rules.Collected);
        }

        [UnityTest]
        public IEnumerator Box_HalvesPlayerSpeed()
        {
            _world.Match();
            var player = _world.Player(Vector3.zero);
            yield return null;
            Assert.AreEqual(PlayerController.BaseSpeed, player.CurrentSpeed);
            player.ToggleBox();
            Assert.IsTrue(player.GetComponent<Hideable>().UnderBox);
            Assert.AreEqual(1.75f, player.CurrentSpeed, 1e-4);
            player.ToggleBox();
            Assert.IsFalse(player.GetComponent<Hideable>().UnderBox);
        }

        [UnityTest]
        public IEnumerator HidingSpot_HoldsOnlyOne()
        {
            var spot = _world.Spot(new Vector3(3, 0, 3));
            var a = _world.NpcBody(new Vector3(2, 0, 2));
            var b = _world.NpcBody(new Vector3(4, 0, 4));
            yield return null;
            Assert.IsTrue(spot.TryOccupy(a));
            Assert.IsFalse(spot.TryOccupy(b));
            spot.Release(a);
            Assert.IsTrue(spot.TryOccupy(b));
        }

        [UnityTest]
        public IEnumerator Player_HidesOnlyNearFreeSpot()
        {
            _world.Match();
            var player = _world.Player(Vector3.zero);
            var spot = _world.Spot(new Vector3(6, 0, 0));
            yield return null;
            Assert.IsFalse(player.CanHide);
            player.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(new Vector3(5.5f, 0, 0));
            yield return null;
            Assert.IsTrue(player.CanHide);
            player.ToggleHide();
            Assert.IsTrue(player.GetComponent<Hideable>().InHiding);
            Assert.IsFalse(spot.IsFree);
            player.ToggleHide();
            Assert.IsFalse(player.GetComponent<Hideable>().InHiding);
            Assert.IsTrue(spot.IsFree);
        }

        [UnityTest]
        public IEnumerator PlayerDeath_EndsMatchLost()
        {
            var match = _world.Match();
            var player = _world.Player(Vector3.zero);
            yield return null;
            player.GetComponent<Hideable>().Die();
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.AreEqual(MatchState.Lost, match.Rules.State);
            Assert.AreEqual(LoseReason.PlayerCaught, match.Rules.LoseReason);
            Assert.AreEqual(0f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Hideable_DiesOnlyOnce()
        {
            var npc = _world.NpcBody(Vector3.zero);
            int died = 0;
            npc.Died += () => died++;
            yield return null;
            npc.Die();
            npc.Die();
            Assert.AreEqual(1, died);
            Assert.IsTrue(npc.IsDead);
        }
    }
}
