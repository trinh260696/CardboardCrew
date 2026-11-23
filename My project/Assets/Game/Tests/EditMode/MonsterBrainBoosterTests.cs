using CardboardCrew.Core;
using NUnit.Framework;
using UnityEngine;

namespace CardboardCrew.Tests.EditMode
{
    public class MonsterBrainBoosterTests
    {
        static MonsterTierData T(int level) => MonsterTierDefaults.For(level);
        static SeenTarget Player(int id) => new SeenTarget(id, TargetKind.Player, new Vector3(3, 0, 1), 3f);

        [Test] public void Lure_Tier3_Eats_Tier4_Ignores()
        {
            var a = new MonsterBrain(T(3)); a.Lure(Vector3.one, 8f); Assert.AreEqual(MonsterState.Eat, a.State);
            var b = new MonsterBrain(T(4)); b.Lure(Vector3.one, 8f); Assert.AreEqual(MonsterState.Patrol, b.State);
        }
        [Test] public void Eating_IgnoresTargets_ThenPatrols() { var b = new MonsterBrain(T(0)); b.Lure(Vector3.one, 8f); b.Tick(1f, Player(1)); Assert.AreEqual(MonsterState.Eat, b.State); b.Tick(7.01f, null); Assert.AreEqual(MonsterState.Patrol, b.State); }
        [Test] public void Lure_IgnoredWhileStunned() { var b = new MonsterBrain(T(0)); b.Stun(3f); b.Lure(Vector3.one, 8f); Assert.AreEqual(MonsterState.Stunned, b.State); }
        [Test] public void Stun_InterruptsEating() { var b = new MonsterBrain(T(0)); b.Lure(Vector3.one, 8f); b.Stun(2f); Assert.AreEqual(MonsterState.Stunned, b.State); }
        [Test] public void Stun_KeepsLongerRemaining() { var b = new MonsterBrain(T(0)); b.Stun(15f); b.Stun(5f); b.Tick(10f, null); Assert.AreEqual(MonsterState.Stunned, b.State); b.Tick(5.01f, null); Assert.AreEqual(MonsterState.Patrol, b.State); }
        [Test] public void EndEat_WhileEating_ReturnsToPatrol() { var b = new MonsterBrain(T(0)); b.Lure(Vector3.one, 8f); b.EndEat(); Assert.AreEqual(MonsterState.Patrol, b.State); Assert.IsFalse(b.IsEating); }
        [Test] public void EndEat_WhenNotEating_ChangesNothing() { var b = new MonsterBrain(T(0)); b.Stun(3f); b.EndEat(); Assert.AreEqual(MonsterState.Stunned, b.State); b.Tick(1f, Player(1)); b.Tick(2.01f, null); b.Tick(0.1f, Player(1)); Assert.AreEqual(MonsterState.Chase, b.State); }
    }
}
