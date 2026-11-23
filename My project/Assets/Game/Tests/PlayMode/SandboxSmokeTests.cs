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
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects()) Object.Destroy(root);
            yield return null;
            ActorRegistry.ResetAll();
        }

        [UnityTest]
        public IEnumerator Sandbox_RunsWithoutErrors_AndActorsMove()
        {
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync("Sandbox", LoadSceneMode.Single);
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
    }
}
