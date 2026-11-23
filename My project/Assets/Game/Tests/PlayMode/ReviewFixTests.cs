using System.Collections;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    /// <summary>Regression tests for the final whole-branch review findings.</summary>
    public class ReviewFixTests
    {
        TestWorld _world;

        [TearDown] public void TearDown() => _world.Dispose();

        TestWorld Baked()
        {
            _world = new TestWorld();
            _world.BakeNavMesh();
            return _world;
        }

        NpcController Npc(Vector3 position)
        {
            var body = _world.NpcBody(position);
            var npc = body.gameObject.AddComponent<NpcController>();
            npc.Configure(NpcSkillData.Mid());
            return npc;
        }

        MonsterController Monster(int tier, Vector3 position, Vector3 facing)
        {
            var go = _world.Agent("Monster", position);
            go.transform.rotation = Quaternion.LookRotation(facing);
            var m = go.AddComponent<MonsterController>();
            m.Configure(MonsterTierDefaults.For(tier));
            return m;
        }

        static IEnumerator WaitUntilOrTimeout(System.Func<bool> condition, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        }

        // Finding 1: caught player must lose immediately, even if the last item is picked during the death animation.
        [UnityTest]
        public IEnumerator PlayerCaught_LosesImmediately_EvenIfLastItemFollows()
        {
            Baked();
            var match = _world.Match(targetItems: 1);
            var player = _world.Player(Vector3.zero);
            yield return null;
            player.GetComponent<Hideable>().Die();
            Assert.AreEqual(MatchState.Lost, match.Rules.State);
            match.OnPickup();
            Assert.AreEqual(MatchState.Lost, match.Rules.State);
            Assert.AreEqual(LoseReason.PlayerCaught, match.Rules.LoseReason);
            Assert.AreEqual(1f, Time.timeScale, "freeze waits for the death animation");
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.AreEqual(0f, Time.timeScale);
        }

        // Finding 3: NPC gives the item up when the player comes next to it while the NPC is on its way.
        [UnityTest]
        public IEnumerator Npc_YieldsClaimedItem_WhenPlayerArrivesNextToIt()
        {
            Baked();
            _world.Match(targetItems: 5);
            var a = _world.Item(new Vector3(5, 0, 0));
            var b = _world.Item(new Vector3(-6, 0, 0));
            var player = _world.NpcBody(new Vector3(-8, 0, 8));
            player.Kind = TargetKind.Player;
            var npc = Npc(Vector3.zero);
            yield return WaitUntilOrTimeout(() => npc.TargetItemId.HasValue, 1f);
            Assert.AreEqual(a.Id, npc.TargetItemId);
            player.GetComponent<NavMeshAgent>().Warp(new Vector3(5, 0, 1));
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(b.Id, npc.TargetItemId);
        }

        // Finding 4a: a hiding spot the NPC cannot walk to is not a refuge.
        [UnityTest]
        public IEnumerator Npc_UnreachableSpot_DucksUnderBox()
        {
            _world = new TestWorld();
            // Closed pen around the spot at (4,0,0).
            _world.Wall(new Vector3(4, 1, 1.5f), new Vector3(3.4f, 2, 0.4f));
            _world.Wall(new Vector3(4, 1, -1.5f), new Vector3(3.4f, 2, 0.4f));
            _world.Wall(new Vector3(2.5f, 1, 0), new Vector3(0.4f, 2, 3.4f));
            _world.Wall(new Vector3(5.5f, 1, 0), new Vector3(0.4f, 2, 3.4f));
            _world.BakeNavMesh();
            var npc = Npc(new Vector3(-1, 0, 0));
            _world.Spot(new Vector3(4, 0, 0));
            Monster(1, new Vector3(-1, 0, 4), Vector3.back);
            yield return WaitUntilOrTimeout(() => npc.Brain.State == NpcState.Boxed, 2f);
            Assert.AreEqual(NpcState.Boxed, npc.Brain.State);
        }

        // Finding 4b: fleeing that makes no progress gives up and ducks under the box.
        [UnityTest]
        public IEnumerator Npc_FleeWithoutProgress_DucksUnderBox()
        {
            Baked();
            var npc = Npc(Vector3.zero);
            _world.Spot(new Vector3(6, 0, 0));
            Monster(1, new Vector3(0, 0, 4.5f), Vector3.back);
            yield return WaitUntilOrTimeout(() => npc.Brain.State == NpcState.Flee, 1f);
            Assert.AreEqual(NpcState.Flee, npc.Brain.State);
            npc.GetComponent<NavMeshAgent>().speed = 0f;
            yield return WaitUntilOrTimeout(() => npc.Brain.State == NpcState.Boxed, 4f);
            Assert.AreEqual(NpcState.Boxed, npc.Brain.State);
        }

        // Finding 5: a dead NPC disappears after its death animation.
        [UnityTest]
        public IEnumerator DeadNpc_Disappears()
        {
            Baked();
            var npc = Npc(Vector3.zero);
            yield return null;
            npc.GetComponent<Hideable>().Die();
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(npc.gameObject.activeInHierarchy);
        }

        // Finding 6a: walking away from the item to go around a wall is progress, not "stuck".
        [UnityTest]
        public IEnumerator Npc_DetourAroundWall_IsNotStuck()
        {
            _world = new TestWorld();
            _world.Wall(new Vector3(0, 1, 1.5f), new Vector3(16f, 2, 0.4f));
            _world.BakeNavMesh();
            var match = _world.Match(targetItems: 5);
            _world.Item(new Vector3(0, 0, 3));
            Npc(Vector3.zero);
            yield return WaitUntilOrTimeout(() => match.Rules.Collected == 1, 12f);
            Assert.AreEqual(1, match.Rules.Collected);
        }

        // Finding 6b: an item marked unreachable is retried later.
        [UnityTest]
        public IEnumerator Npc_UnreachableMark_Expires()
        {
            Baked();
            _world.Match(targetItems: 5);
            var a = _world.Item(new Vector3(5, 0, 0));
            var npc = Npc(Vector3.zero);
            var agent = npc.GetComponent<NavMeshAgent>();
            yield return WaitUntilOrTimeout(() => npc.TargetItemId.HasValue, 1f);
            agent.speed = 0f;
            yield return WaitUntilOrTimeout(() => !npc.TargetItemId.HasValue, 4f);
            Assert.IsFalse(npc.TargetItemId.HasValue);
            agent.speed = 3f;
            yield return WaitUntilOrTimeout(() => npc.TargetItemId == a.Id, NpcController.UnreachableForgetSeconds + 1f);
            Assert.AreEqual(a.Id, npc.TargetItemId);
        }

        // Re-graded minor 1: a monster chasing a visible player does not stop to hit an NPC it brushes against.
        [UnityTest]
        public IEnumerator ChasingPlayer_IgnoresTouchingNpc()
        {
            Baked();
            var npc = _world.NpcBody(new Vector3(0, 0, -1f));
            var player = _world.NpcBody(new Vector3(0, 0, 3f));
            player.Kind = TargetKind.Player;
            var monster = Monster(0, Vector3.zero, Vector3.forward);
            yield return new WaitForSeconds(0.7f);
            Assert.IsFalse(npc.IsDead);
            Assert.AreEqual(player.Id, monster.Brain.TargetId);
        }
    }
}
