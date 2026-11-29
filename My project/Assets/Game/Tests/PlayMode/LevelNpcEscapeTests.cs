using System.Collections;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    /// <summary>
    /// Level NPCs walk at <see cref="LevelBlueprintRules.NpcSpeed"/>; that must stay fast enough to escape the slowest (tier 0) monster,
    /// otherwise helpers are helpless and the levels become unwinnable.
    /// </summary>
    public class LevelNpcEscapeTests
    {
        TestWorld _world;

        [SetUp] public void SetUp() { _world = new TestWorld(30f); _world.BakeNavMesh(); }
        [TearDown] public void TearDown() => _world.Dispose();

        NpcController LevelNpc(Vector3 position)
        {
            var body = _world.NpcBody(position);
            var npc = body.gameObject.AddComponent<NpcController>();
            npc.MoveSpeed = LevelBlueprintRules.NpcSpeed;
            body.GetComponent<NavMeshAgent>().speed = LevelBlueprintRules.NpcSpeed;
            npc.Configure(NpcSkillData.Low()); // the weakest level skill
            return npc;
        }

        MonsterController Tier0(Vector3 position, Vector3 facing)
        {
            var go = _world.Agent("Monster", position);
            go.transform.rotation = Quaternion.LookRotation(facing);
            var m = go.AddComponent<MonsterController>();
            m.Configure(MonsterTierDefaults.For(0));
            return m;
        }

        static IEnumerator WaitUntilOrTimeout(System.Func<bool> condition, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        }

        [UnityTest]
        public IEnumerator LevelNpc_ChasedByTier0_ReachesHidingSpotAlive()
        {
            var npc = LevelNpc(Vector3.zero);
            _world.Spot(new Vector3(5, 0, 0));
            Tier0(new Vector3(0, 0, 3), Vector3.back);
            var body = npc.GetComponent<Hideable>();
            yield return WaitUntilOrTimeout(() => body.InHiding || body.IsDead, 8f);
            Assert.IsFalse(body.IsDead, "NPC caught before reaching the hiding spot");
            Assert.IsTrue(body.InHiding, "NPC never reached the hiding spot");
        }

        [UnityTest]
        public IEnumerator LevelNpc_NoFreeSpot_DucksUnderBoxAndSurvivesTier0()
        {
            var npc = LevelNpc(Vector3.zero);
            Tier0(new Vector3(0, 0, 3), Vector3.back);
            var body = npc.GetComponent<Hideable>();
            yield return WaitUntilOrTimeout(() => body.UnderBox || body.IsDead, 4f);
            Assert.IsTrue(body.UnderBox, "NPC did not duck under its box");
            yield return new WaitForSeconds(4f);
            Assert.IsFalse(body.IsDead, "boxed NPC was caught by a tier-0 monster");
        }
    }
}
