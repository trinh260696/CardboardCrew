using System.Collections;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    public class MonsterReactionTests
    {
        sealed class FakeTrap : ITrapMarker { public Vector3 Position { get; set; } public bool Armed { get; set; } = true; }
        sealed class FakeBomb : IBombMarker { public Vector3 Position { get; set; } public bool Armed { get; set; } = true; public float Radius { get; set; } = BoosterTuning.BombRadius; }
        sealed class FakeFood : IFoodMarker { public Vector3 Position { get; set; } public bool Available { get; set; } = true; }

        TestWorld _world;

        [SetUp] public void SetUp() { _world = new TestWorld(); _world.BakeNavMesh(); }
        [TearDown] public void TearDown() => _world.Dispose(); // ResetAll also clears the fake markers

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

        static float Flat(Vector3 a, Vector3 b) => Vector3.Distance(new Vector3(a.x, 0, a.z), new Vector3(b.x, 0, b.z));

        [UnityTest]
        public IEnumerator Stun_StopsMonster_AndShowsStars()
        {
            var m = Patroller(1, new Vector3(-6, 0, 0), new Vector3(6, 0, 0));
            yield return new WaitForSeconds(0.5f);
            m.Stun(2f);
            yield return null;
            var visual = m.GetComponent<StunVisual>();
            Assert.IsNotNull(visual);
            Assert.IsTrue(m.IsStunned);
            var start = m.transform.position;
            yield return new WaitForSeconds(1f);
            Assert.Less(Flat(start, m.transform.position), 0.05f);
            Assert.IsTrue(visual.Visible);
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(m.IsStunned);
            Assert.IsFalse(visual.Visible);
            var resumed = m.transform.position;
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(Flat(resumed, m.transform.position), 0.05f);
        }

        [UnityTest]
        public IEnumerator StunnedMonster_CannotCatch()
        {
            var match = _world.Match();
            var player = _world.Player(Vector3.zero);
            var m = Monster(0, new Vector3(0, 0, 0.5f), Vector3.back);
            m.Stun(3f);
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(MatchState.Playing, match.Rules.State);
            Assert.IsFalse(player.GetComponent<Hideable>().IsDead);
        }

        [UnityTest]
        public IEnumerator Food_LuresTier0_IgnoresPlayer()
        {
            var match = _world.Match();
            var player = _world.Player(new Vector3(0, 0, 3));
            var m = Monster(0, Vector3.zero, Vector3.forward);
            ActorRegistry.Foods.Add(new FakeFood { Position = new Vector3(-6, 0, 0) });
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(MonsterState.Eat, m.Brain.State);
            yield return new WaitForSeconds(2.5f);
            Assert.IsFalse(player.GetComponent<Hideable>().IsDead);
            Assert.AreEqual(MatchState.Playing, match.Rules.State);
        }

        [UnityTest]
        public IEnumerator Food_DoesNotLureTier4()
        {
            _world.Match();
            _world.Player(new Vector3(0, 0, 3));
            var m = Monster(4, Vector3.zero, Vector3.forward);
            ActorRegistry.Foods.Add(new FakeFood { Position = new Vector3(-6, 0, 0) });
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(MonsterState.Chase, m.Brain.State);
        }

        [UnityTest]
        public IEnumerator Tier5_LeavesBombRadius()
        {
            var m = Monster(5, new Vector3(1, 0, 0), Vector3.forward);
            ActorRegistry.Bombs.Add(new FakeBomb { Position = Vector3.zero });
            yield return new WaitForSeconds(2f);
            Assert.Greater(Flat(m.transform.position, Vector3.zero), 3f);
        }

        [UnityTest]
        public IEnumerator Tier4_DoesNotFleeBomb()
        {
            var m = Monster(4, new Vector3(1, 0, 0), Vector3.forward);
            ActorRegistry.Bombs.Add(new FakeBomb { Position = Vector3.zero });
            yield return new WaitForSeconds(2f);
            Assert.Less(Flat(m.transform.position, Vector3.zero), 1.5f);
        }

        IEnumerator MinTrapDistance(int tier, System.Action<float> result)
        {
            var m = Patroller(tier, new Vector3(-5, 0, 0), new Vector3(5, 0, 0));
            ActorRegistry.Traps.Add(new FakeTrap { Position = Vector3.zero });
            float min = float.MaxValue, end = Time.time + 6f;
            while (Time.time < end)
            {
                min = Mathf.Min(min, Flat(m.transform.position, Vector3.zero));
                yield return null;
            }
            result(min);
        }

        [UnityTest]
        public IEnumerator Tier7_WalksAroundTrap()
        {
            float min = 0f;
            yield return MinTrapDistance(7, d => min = d);
            Assert.Greater(min, BoosterTuning.TrapTriggerRadius);
        }

        [UnityTest]
        public IEnumerator Tier6_WalksOverTrap()
        {
            float min = 99f;
            yield return MinTrapDistance(6, d => min = d);
            Assert.Less(min, BoosterTuning.TrapTriggerRadius);
        }

        [UnityTest]
        public IEnumerator Knockback_PushesAndStuns()
        {
            var m = Monster(3, Vector3.zero, Vector3.forward);
            yield return null;
            m.Knockback(new Vector3(0, 0, -1), 3f);
            yield return null;
            Assert.IsTrue(m.IsStunned);
            Assert.GreaterOrEqual(m.transform.position.z, 1f);
        }
    }
}
