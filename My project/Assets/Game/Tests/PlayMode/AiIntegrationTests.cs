using System.Collections;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    public class AiIntegrationTests
    {
        TestWorld _world;

        [SetUp] public void SetUp() { _world = new TestWorld(); _world.BakeNavMesh(); }
        [TearDown] public void TearDown() => _world.Dispose();

        MonsterController Monster(int tier, Vector3 position, Vector3 facing)
        {
            var go = _world.Agent("Monster", position);
            go.transform.rotation = Quaternion.LookRotation(facing);
            var m = go.AddComponent<MonsterController>();
            m.Configure(MonsterTierDefaults.For(tier));
            return m;
        }

        NpcController Npc(Vector3 position)
        {
            var body = _world.NpcBody(position);
            var npc = body.gameObject.AddComponent<NpcController>();
            npc.Configure(NpcSkillData.Mid());
            return npc;
        }

        Hideable StillPlayer(Vector3 position)
        {
            var body = _world.NpcBody(position);
            body.Kind = TargetKind.Player;
            return body;
        }

        static IEnumerator WaitUntilOrTimeout(System.Func<bool> condition, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        }

        [UnityTest]
        public IEnumerator Monster_SeesAndCatchesPlayer()
        {
            var match = _world.Match();
            _world.Player(Vector3.zero);
            Monster(0, new Vector3(0, 0, 3), Vector3.back);
            yield return WaitUntilOrTimeout(() => match.Rules.State != MatchState.Playing, 5f);
            Assert.AreEqual(LoseReason.PlayerCaught, match.Rules.LoseReason);
        }

        [UnityTest]
        public IEnumerator Monster_PrefersPlayerOverNpc()
        {
            var npc = _world.NpcBody(new Vector3(0.5f, 0, 2));
            var player = StillPlayer(new Vector3(-0.5f, 0, 3.5f));
            var monster = Monster(0, Vector3.zero, Vector3.forward);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(player.Id, monster.Brain.TargetId);
            Assert.IsFalse(npc.IsDead);
        }

        [UnityTest]
        public IEnumerator BoxedPlayer_IgnoredByTier0()
        {
            var match = _world.Match();
            var player = _world.Player(Vector3.zero);
            yield return null;
            player.ToggleBox();
            Monster(0, new Vector3(0, 0, 2), Vector3.back);
            yield return new WaitForSeconds(5f);
            Assert.AreEqual(MatchState.Playing, match.Rules.State);
            Assert.IsFalse(player.GetComponent<Hideable>().IsDead);
        }

        [UnityTest]
        public IEnumerator BoxedPlayer_CaughtByTier7()
        {
            var match = _world.Match();
            var player = _world.Player(Vector3.zero);
            yield return null;
            player.ToggleBox();
            Monster(7, new Vector3(0, 0, 2), Vector3.back);
            yield return WaitUntilOrTimeout(() => match.Rules.State != MatchState.Playing, 5f);
            Assert.AreEqual(LoseReason.PlayerCaught, match.Rules.LoseReason);
        }

        [UnityTest]
        public IEnumerator Monster_TouchFromBehind_KillsNpc()
        {
            var npc = _world.NpcBody(new Vector3(0, 0, -0.5f));
            Monster(0, Vector3.zero, Vector3.forward);
            yield return WaitUntilOrTimeout(() => npc.IsDead, 2f);
            Assert.IsTrue(npc.IsDead);
        }

        [UnityTest]
        public IEnumerator Npc_FleesIntoFreeHidingSpot()
        {
            var npc = Npc(Vector3.zero);
            _world.Spot(new Vector3(3, 0, 0));
            Monster(1, new Vector3(0, 0, 4), Vector3.back);
            yield return WaitUntilOrTimeout(() => npc.Brain.State == NpcState.Hide, 4f);
            Assert.AreEqual(NpcState.Hide, npc.Brain.State);
            Assert.IsTrue(npc.GetComponent<Hideable>().InHiding);
            Assert.IsFalse(npc.GetComponent<Hideable>().IsDead);
        }

        [UnityTest]
        public IEnumerator Npc_NoFreeSpot_DucksUnderBox()
        {
            var npc = Npc(Vector3.zero);
            Monster(1, new Vector3(0, 0, 4), Vector3.back);
            yield return WaitUntilOrTimeout(() => npc.Brain.State == NpcState.Boxed, 2f);
            Assert.IsTrue(npc.GetComponent<Hideable>().UnderBox);
        }

        [UnityTest]
        public IEnumerator Npc_TargetItemTaken_Retargets()
        {
            _world.Match(targetItems: 5);
            var a = _world.Item(new Vector3(4, 0, 0));
            var b = _world.Item(new Vector3(-6, 0, 0));
            var other = _world.NpcBody(new Vector3(8, 0, 8));
            var npc = Npc(Vector3.zero);
            yield return WaitUntilOrTimeout(() => npc.TargetItemId.HasValue, 1f);
            Assert.AreEqual(a.Id, npc.TargetItemId);
            a.TryCollect(other);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(b.Id, npc.TargetItemId);
        }

        [UnityTest]
        public IEnumerator Npc_StuckTimeout_PicksAnotherItem()
        {
            _world.Match(targetItems: 5);
            var a = _world.Item(new Vector3(4, 0, 0));
            var b = _world.Item(new Vector3(-6, 0, 0));
            var npc = Npc(Vector3.zero);
            yield return WaitUntilOrTimeout(() => npc.TargetItemId.HasValue, 1f);
            Assert.AreEqual(a.Id, npc.TargetItemId);
            npc.GetComponent<NavMeshAgent>().speed = 0f; // simulate being blocked
            yield return new WaitForSeconds(3.5f);
            Assert.AreEqual(b.Id, npc.TargetItemId);
        }

        [UnityTest]
        public IEnumerator Npc_YieldsItemToNearbyPlayer()
        {
            _world.Match(targetItems: 5);
            var a = _world.Item(new Vector3(4, 0, 0));
            var b = _world.Item(new Vector3(-6, 0, 0));
            StillPlayer(new Vector3(4, 0, 1));
            var npc = Npc(Vector3.zero);
            yield return WaitUntilOrTimeout(() => npc.TargetItemId.HasValue, 1f);
            Assert.AreEqual(b.Id, npc.TargetItemId);
            Assert.IsFalse(a.Taken);
        }

        [UnityTest]
        public IEnumerator Npc_CollectsItemsForTheTeam()
        {
            var match = _world.Match(targetItems: 5);
            _world.Item(new Vector3(3, 0, 0));
            Npc(Vector3.zero);
            yield return WaitUntilOrTimeout(() => match.Rules.Collected == 1, 4f);
            Assert.AreEqual(1, match.Rules.Collected);
        }
    }
}
