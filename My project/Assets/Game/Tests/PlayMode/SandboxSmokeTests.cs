using System.Collections;
using System.Linq;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    /// <summary>Loads the real sandbox scene and lets the AI run; any error or exception logged fails the test.</summary>
    public class SandboxSmokeTests
    {
        /// <summary>The sandbox scene stays loaded after the test; remove its actors so later tests (alphabetical order) start clean.</summary>
        [UnityTearDown]
        public IEnumerator RemoveSandboxActors()
        {
            Time.timeScale = 1f;
            MusicPlayer.ResetForTests();
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects()) Object.Destroy(root);
            yield return null;
            ActorRegistry.ResetAll();
        }

        /// <summary>Sandbox is no longer in Build Settings (it ships nothing), so it is loaded by asset path in play mode.</summary>
        static IEnumerator LoadSandbox()
        {
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Game/Scenes/Sandbox.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            float end = Time.realtimeSinceStartup + 20f;
            while (!op.isDone && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(op.isDone, "sandbox load timed out");
        }

        [UnityTest]
        public IEnumerator Sandbox_RunsWithoutErrors_AndActorsMove()
        {
            Time.timeScale = 1f;
            yield return LoadSandbox();
            yield return null;

            var monsters = Object.FindObjectsByType<MonsterController>(FindObjectsSortMode.None);
            var npcs = Object.FindObjectsByType<NpcController>(FindObjectsSortMode.None);
            var monsterStart = monsters.Select(m => m.transform.position).ToArray();
            var npcStart = npcs.Select(n => n.transform.position).ToArray();
            Assert.AreEqual(3, monsters.Length);
            Assert.AreEqual(4, npcs.Length);
            Assert.AreEqual(MatchState.Playing, MatchController.Instance.Rules.State);

            yield return new WaitForSecondsRealtime(6f);

            Assert.IsTrue(monsters.Where((m, i) => Vector3.Distance(m.transform.position, monsterStart[i]) > 1f).Any(), "no monster patrolled");
            Assert.IsTrue(npcs.Where((n, i) => n != null && Vector3.Distance(n.transform.position, npcStart[i]) > 1f).Any(), "no NPC moved");
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Sandbox_BoostersUsable_WithoutErrors()
        {
            Time.timeScale = 1f;
            BoosterController.Store = new MemoryStore();
            yield return LoadSandbox();
            yield return null;
            try
            {
                var booster = Object.FindAnyObjectByType<BoosterController>();
                Assert.IsNotNull(booster);
                Assert.IsNotNull(Object.FindAnyObjectByType<BoosterBar>());
                Assert.AreEqual(MatchState.Playing, MatchController.Instance.Rules.State);

                foreach (var k in BoosterCatalog.RewardedKinds)
                {
                    booster.Inventory.Add(k);
                    Assert.IsTrue(booster.Use(k), "Use " + k);
                    Assert.AreEqual(0, booster.Inventory.Count(k), k.ToString());
                }
                Assert.IsTrue(booster.PickUp(BoosterKind.Bomb));
                Assert.IsTrue(booster.UseSlot());

                Time.timeScale = 3f;
                float end = Time.realtimeSinceStartup + 3f;
                while (Time.realtimeSinceStartup < end) yield return null;
            }
            finally
            {
                Time.timeScale = 1f;
                BoosterController.ResetDefaults();
            }
        }

        sealed class MemoryStore : IBoosterStore
        {
            string _data = "";
            public string Load() => _data;
            public void Save(string data) => _data = data;
        }
    }
}
