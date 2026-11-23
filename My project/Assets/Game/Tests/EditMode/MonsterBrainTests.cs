using CardboardCrew.Core;
using NUnit.Framework;
using UnityEngine;

namespace CardboardCrew.Tests.EditMode
{
    public class MonsterBrainTests
    {
        static MonsterTierData T(int level) => MonsterTierDefaults.For(level);
        static SeenTarget Npc(int id) => new SeenTarget(id, TargetKind.Npc, new Vector3(1, 0, 2), 2f);
        static SeenTarget Player(int id) => new SeenTarget(id, TargetKind.Player, new Vector3(3, 0, 1), 3f);

        [Test]
        public void StartsInPatrol() => Assert.AreEqual(MonsterState.Patrol, new MonsterBrain(T(0)).State);

        [Test]
        public void SeeingTarget_StartsChase()
        {
            var b = new MonsterBrain(T(1));
            b.Tick(0.1f, Npc(5));
            Assert.AreEqual(MonsterState.Chase, b.State);
            Assert.AreEqual(5, b.TargetId);
            Assert.AreEqual(new Vector3(1, 0, 2), b.LastKnownPosition);
        }

        [Test]
        public void Tier0_LosingTarget_ReturnsToPatrol()
        {
            var b = new MonsterBrain(T(0));
            b.Tick(0.1f, Npc(5));
            b.Tick(0.1f, null);
            Assert.AreEqual(MonsterState.Patrol, b.State);
            Assert.IsNull(b.TargetId);
        }

        [Test]
        public void Tier1_LosingTarget_SearchesThenPatrols()
        {
            var b = new MonsterBrain(T(1));
            b.Tick(0.1f, Npc(5));
            b.Tick(0.1f, null);
            Assert.AreEqual(MonsterState.Search, b.State);
            b.Tick(2.01f, null);
            Assert.AreEqual(MonsterState.Patrol, b.State);
        }

        [Test]
        public void Search_SeeingTargetAgain_Chases()
        {
            var b = new MonsterBrain(T(2));
            b.Tick(0.1f, Npc(5));
            b.Tick(0.1f, null);
            b.Tick(0.1f, Npc(5));
            Assert.AreEqual(MonsterState.Chase, b.State);
        }

        [Test]
        public void ChasingNpc_SwitchesToPlayer()
        {
            var b = new MonsterBrain(T(2));
            b.Tick(0.1f, Npc(5));
            b.Tick(0.1f, Player(1));
            Assert.AreEqual(1, b.TargetId);
            Assert.AreEqual(new Vector3(3, 0, 1), b.LastKnownPosition);
        }

        [Test]
        public void Attack_LandsAfterDuration()
        {
            var b = new MonsterBrain(T(0));
            int hit = -1;
            b.AttackLanded += id => hit = id;
            b.Tick(0.1f, Npc(5));
            b.BeginAttack(5);
            Assert.AreEqual(MonsterState.Attack, b.State);
            b.Tick(0.5f, null);
            Assert.AreEqual(-1, hit);
            b.Tick(0.11f, null);
            Assert.AreEqual(5, hit);
            Assert.AreEqual(MonsterState.Patrol, b.State);
        }

        [Test]
        public void BeginAttack_OnlyWhileChasing()
        {
            var b = new MonsterBrain(T(0));
            b.BeginAttack(5);
            Assert.AreEqual(MonsterState.Patrol, b.State);
        }

        [Test]
        public void Stun_CancelsAttack()
        {
            var b = new MonsterBrain(T(0));
            bool hit = false;
            b.AttackLanded += _ => hit = true;
            b.Tick(0.1f, Npc(5));
            b.BeginAttack(5);
            b.Stun(2f);
            b.Tick(1f, null);
            Assert.IsFalse(hit);
            Assert.AreEqual(MonsterState.Stunned, b.State);
            b.Tick(1.01f, null);
            Assert.AreEqual(MonsterState.Patrol, b.State);
        }

        [Test]
        public void Stunned_IgnoresTargets()
        {
            var b = new MonsterBrain(T(0));
            b.Stun(1f);
            b.Tick(0.1f, Player(1));
            Assert.AreEqual(MonsterState.Stunned, b.State);
        }
    }
}
