using System.Collections;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    public class PickupTests
    {
        sealed class MemoryStore : IBoosterStore
        {
            public string Data = "";
            public string Load() => Data;
            public void Save(string data) => Data = data;
        }

        TestWorld _world;

        [SetUp]
        public void SetUp()
        {
            _world = new TestWorld();
            _world.BakeNavMesh();
            BoosterController.Store = new MemoryStore();
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
            BoosterController.ResetDefaults();
            Platform.ResetForTests();
            AdService.ResetForTests();
            UiBlocker.DestroyForTests();
            AudioListener.pause = false;
            Time.timeScale = 1f;
        }

        /// <summary>Real-time wait (the match freezes Time.timeScale when the player is caught).</summary>
        static IEnumerator Wait(float seconds, System.Func<bool> abort = null)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                if (abort != null && abort()) yield break;
                yield return null;
            }
        }

        BoosterPickup Pickup(BoosterKind kind, Vector3 position)
        {
            var go = _world.Track(new GameObject("Pickup_" + kind));
            go.transform.position = position;
            var p = go.AddComponent<BoosterPickup>();
            p.Kind = kind;
            return p;
        }

        PlayerController PlayerWithBoosters(Vector3 position, out BoosterController boosters)
        {
            var player = _world.Player(position);
            boosters = player.gameObject.AddComponent<BoosterController>();
            return player;
        }

        [UnityTest]
        public IEnumerator Pickup_ByPlayer_FillsSlot()
        {
            _world.Match();
            PlayerWithBoosters(Vector3.zero, out var boosters);
            var pickup = Pickup(BoosterKind.Bomb, new Vector3(0.3f, 0, 0));
            yield return Wait(0.5f, () => !pickup.gameObject.activeSelf);
            Assert.AreEqual(BoosterKind.Bomb, boosters.Inventory.Slot);
            Assert.IsFalse(pickup.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Pickup_SlotFull_StaysOnMap()
        {
            _world.Match();
            PlayerWithBoosters(Vector3.zero, out var boosters);
            Assert.IsTrue(boosters.PickUp(BoosterKind.Wand));
            var pickup = Pickup(BoosterKind.Food, new Vector3(0.3f, 0, 0));
            yield return Wait(0.5f);
            Assert.AreEqual(BoosterKind.Wand, boosters.Inventory.Slot);
            Assert.IsTrue(pickup.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Pickup_IgnoredByNpc()
        {
            _world.Match();
            // The NPC even has a BoosterController, so only the player-only Kind check can keep it out.
            var npc = _world.NpcBody(Vector3.zero);
            var npcBoosters = npc.gameObject.AddComponent<BoosterController>();
            var pickup = Pickup(BoosterKind.Bomb, new Vector3(0.3f, 0, 0));
            yield return Wait(0.5f);
            Assert.IsTrue(pickup.gameObject.activeSelf);
            Assert.IsNull(npcBoosters.Inventory.Slot);
        }

        [UnityTest]
        public IEnumerator Turtle_DoublesSpeed_ForTenSeconds()
        {
            _world.Match();
            var player = PlayerWithBoosters(Vector3.zero, out _);
            Pickup(BoosterKind.Turtle, new Vector3(0.3f, 0, 0));
            yield return Wait(0.5f, () => player.GetComponent<TurtleRide>() != null);
            var ride = player.GetComponent<TurtleRide>();
            Assert.IsNotNull(ride);
            Assert.IsTrue(ride.Riding);
            Assert.AreEqual(7f, player.CurrentSpeed, 0.001f);
            yield return Wait(10.2f);
            Assert.IsFalse(ride.Riding);
            Assert.AreEqual(3.5f, player.CurrentSpeed, 0.001f);
        }

        [UnityTest]
        public IEnumerator Turtle_SecondPickup_ExtendsRide()
        {
            _world.Match();
            var player = PlayerWithBoosters(Vector3.zero, out var boosters);
            Assert.IsTrue(boosters.PickUp(BoosterKind.Turtle));
            yield return Wait(5f);
            Assert.IsTrue(boosters.PickUp(BoosterKind.Turtle));
            Assert.That(player.GetComponent<TurtleRide>().SecondsLeft, Is.InRange(14.8f, 15.1f));
        }

        [UnityTest]
        public IEnumerator Turtle_KnocksMonsterInsteadOfDying()
        {
            var match = _world.Match();
            var player = PlayerWithBoosters(new Vector3(0, 0, 3), out var boosters);
            Assert.IsTrue(boosters.PickUp(BoosterKind.Turtle));
            var go = _world.Agent("Monster", Vector3.zero);
            go.transform.rotation = Quaternion.LookRotation(Vector3.forward);
            var monster = go.AddComponent<MonsterController>();
            monster.Configure(MonsterTierDefaults.For(0));

            bool stunned = false;
            float end = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < end)
            {
                Assert.AreEqual(MatchState.Playing, match.Rules.State, "player was caught while riding");
                stunned |= monster.IsStunned;
                yield return null;
            }
            Assert.IsFalse(player.GetComponent<Hideable>().IsDead);
            Assert.IsTrue(stunned, "monster was never stunned");
        }

        [UnityTest]
        public IEnumerator Turtle_DisablesBox()
        {
            _world.Match();
            var player = PlayerWithBoosters(Vector3.zero, out var boosters);
            Assert.IsTrue(boosters.PickUp(BoosterKind.Turtle));
            player.ToggleBox();
            Assert.IsFalse(player.GetComponent<Hideable>().UnderBox);
            yield return null;
        }
    }
}
