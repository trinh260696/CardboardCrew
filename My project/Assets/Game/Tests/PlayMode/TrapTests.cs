using System.Collections;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    public class TrapTests
    {
        TestWorld _world;

        [SetUp] public void SetUp() { _world = new TestWorld(); _world.BakeNavMesh(); }
        [TearDown] public void TearDown() { _world.Dispose(); Time.timeScale = 1f; }

        /// <summary>Real-time wait (MatchController may freeze Time.timeScale), so it can never hang.</summary>
        static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        /// <summary>Waits (bounded, real time) until <paramref name="cond"/> holds; reports false on timeout.</summary>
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

        MonsterController Patroller(int tier, Vector3 a, Vector3 b)
        {
            var m = Monster(tier, a, (b - a).normalized);
            var route = _world.Track(new GameObject("Route")).AddComponent<PatrolRoute>();
            var pa = _world.Track(new GameObject("A")).transform; pa.position = a;
            var pb = _world.Track(new GameObject("B")).transform; pb.position = b;
            route.Points = new[] { pa, pb };
            m.Route = route;
            return m;
        }

        Trap MakeTrap(BoosterKind kind, TrapTrigger trigger, float radius, Vector3 position, bool arrow = false, bool smoke = false)
        {
            var def = _world.Track(ScriptableObject.CreateInstance<TrapDefinition>());
            def.Kind = kind;
            def.Trigger = trigger;
            def.Radius = radius;
            def.StunSeconds = BoosterTuning.TrapStunSeconds;
            def.SpawnsArrow = arrow;
            def.SmokeEffect = smoke;
            var go = _world.Track(new GameObject("Trap"));
            go.transform.position = position;
            var trap = go.AddComponent<Trap>();
            trap.Definition = def;
            return trap;
        }

        Trap StepTrap(Vector3 position) =>
            MakeTrap(BoosterKind.TrapClamp, TrapTrigger.Step, BoosterTuning.TrapTriggerRadius, position);

        [UnityTest]
        public IEnumerator StepTrap_StunsFooledMonsterOnce()
        {
            var trap = StepTrap(new Vector3(2, 0, 0));
            var first = Patroller(0, new Vector3(-3, 0, 0), new Vector3(8, 0, 0));
            bool stunned = false;
            yield return Until(() => first.IsStunned, 4f, r => stunned = r);
            Assert.IsTrue(stunned, "monster walking over the trap was not stunned within 4s");
            Assert.IsTrue(trap == null || !trap.Armed);
            yield return Wait(1.2f); // the trap removes itself after its animation
            var second = Monster(0, new Vector3(2, 0, 0), Vector3.forward);
            yield return Wait(0.6f);
            Assert.IsFalse(second.IsStunned);
        }

        [UnityTest]
        public IEnumerator StepTrap_IgnoredByTier7()
        {
            var trap = StepTrap(new Vector3(2, 0, 0));
            var m = Monster(7, new Vector3(-3, 0, 0), Vector3.right);
            m.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(new Vector3(2, 0, 0));
            yield return Wait(0.5f);
            Assert.IsFalse(m.IsStunned);
            Assert.IsTrue(trap.Armed);
        }

        [UnityTest]
        public IEnumerator StepTrap_NotTriggeredByPlayerOrNpc()
        {
            var trap = StepTrap(new Vector3(2, 0, 0));
            _world.Player(new Vector3(2, 0, 0));
            _world.NpcBody(new Vector3(2.2f, 0, 0));
            yield return Wait(1f);
            Assert.IsTrue(trap.Armed);
        }

        [UnityTest]
        public IEnumerator Bow_ShootsMonsterWithin2m()
        {
            MakeTrap(BoosterKind.TrapBow, TrapTrigger.Ranged, BoosterTuning.BowRadius, Vector3.zero, arrow: true);
            var near = Monster(2, new Vector3(1.8f, 0, 0), Vector3.back);
            var far = Monster(2, new Vector3(0, 0, 2.5f), Vector3.forward);
            bool stunned = false;
            yield return Until(() => near.IsStunned, 1f, r => stunned = r);
            Assert.IsTrue(stunned, "monster at 1.8 m was not shot within 1s");
            Assert.IsFalse(far.IsStunned);
        }

        [UnityTest]
        public IEnumerator Garlic_StunsAllMonstersWithin1m()
        {
            MakeTrap(BoosterKind.TrapGarlic, TrapTrigger.Area, BoosterTuning.GarlicRadius, Vector3.zero, smoke: true);
            var a = Monster(1, new Vector3(0.8f, 0, 0), Vector3.back);
            var b = Monster(1, new Vector3(0, 0, 0.9f), Vector3.forward);
            var c = Monster(1, new Vector3(-1.6f, 0, 0), Vector3.left);
            yield return Wait(0.5f);
            Assert.IsTrue(a.IsStunned);
            Assert.IsTrue(b.IsStunned);
            Assert.IsFalse(c.IsStunned);
        }

        [UnityTest]
        public IEnumerator Trap_StunLasts5Seconds()
        {
            StepTrap(Vector3.zero);
            var m = Monster(0, new Vector3(0.3f, 0, 0), Vector3.back);
            bool stunned = false;
            yield return Until(() => m.IsStunned, 2f, r => stunned = r);
            Assert.IsTrue(stunned);
            yield return Wait(4.8f);
            Assert.IsTrue(m.IsStunned, "stun ended before 4.8s");
            yield return Wait(0.5f);
            Assert.IsFalse(m.IsStunned, "stun still active after 5.3s");
        }
    }
}
