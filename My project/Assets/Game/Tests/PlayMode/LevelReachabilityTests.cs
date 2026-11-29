using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    public class LevelReachabilityTests
    {
        static string ScenePath(int n) => $"Assets/Game/Scenes/Levels/Level{n:00}.unity";

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            Time.timeScale = 1f;
            Platform.Installer = null;
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects()) Object.Destroy(root);
            yield return null;
            ActorRegistry.ResetAll();
            GameFlow.ResetForTests();
        }

        static IEnumerator Load(int n)
        {
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath(n),
                new LoadSceneParameters(LoadSceneMode.Single));
            float end = Time.realtimeSinceStartup + 20f;
            while (!op.isDone && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(op.isDone, "scene load timed out: Level" + n);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryLevel_AllPointsReachableFromSpawn()
        {
            for (int n = 1; n <= 10; n++)
            {
                yield return Load(n);
                var start = Object.FindAnyObjectByType<PlayerController>().transform.position;
                Assert.IsTrue(NavMesh.SamplePosition(start, out var s, 1f, NavMesh.AllAreas), $"Level{n}: spawn not on NavMesh");

                var targets = new List<(string, Vector3)>();
                foreach (var c in Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None)) targets.Add(("item", c.transform.position));
                foreach (var h in Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None)) targets.Add(("spot " + h.name, h.transform.position));
                foreach (var p in Object.FindObjectsByType<BoosterPickup>(FindObjectsSortMode.None)) targets.Add(("pickup", p.transform.position));
                foreach (var m in Object.FindObjectsByType<MonsterController>(FindObjectsSortMode.None))
                    foreach (var pt in m.Route.Points) targets.Add(("route " + m.name, pt.position));
                foreach (var nc in Object.FindObjectsByType<NpcController>(FindObjectsSortMode.None)) targets.Add(("npc", nc.transform.position));
                Assert.Greater(targets.Count, 20, "Level" + n + ": too few points collected");

                var path = new NavMeshPath();
                foreach (var (label, pos) in targets)
                {
                    Assert.IsTrue(NavMesh.SamplePosition(pos, out var hit, 1.2f, NavMesh.AllAreas), $"Level{n}: {label} {pos} off NavMesh");
                    Assert.IsTrue(NavMesh.CalculatePath(s.position, hit.position, NavMesh.AllAreas, path), $"Level{n}: no path to {label} {pos}");
                    Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"Level{n}: {label} {pos} unreachable");
                }

                if (n == 10)
                {
                    // Reviewer note: row 1 leaves a ~2 m lane at the west edge; it must be walkable through to the aisle north of it.
                    foreach (var z in new[] { -10.5f, -8f, -5.5f })
                    {
                        var lane = new Vector3(-14.9f, 0f, z);
                        Assert.IsTrue(NavMesh.SamplePosition(lane, out var hit, 0.3f, NavMesh.AllAreas), $"Level10: west lane {lane} is not walkable");
                        Assert.IsTrue(NavMesh.CalculatePath(s.position, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete,
                            $"Level10: west lane {lane} unreachable");
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator EveryLevel_Runs5SecondsWithoutErrors()
        {
            var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/Game/Data/Levels/LevelCatalog.asset");
            for (int n = 1; n <= 10; n++)
            {
                Platform.Installer = null;
                GameFlow.Catalog = catalog;
                GameFlow.StartLevel(n - 1);
                float end = Time.realtimeSinceStartup + 20f;
                while (SceneManager.GetActiveScene().name != $"Level{n:00}" && Time.realtimeSinceStartup < end) yield return null;
                Assert.AreEqual($"Level{n:00}", SceneManager.GetActiveScene().name);
                yield return null;
                Assert.IsNotNull(MatchController.Instance, "Level" + n);

                end = Time.realtimeSinceStartup + 5f;
                while (Time.realtimeSinceStartup < end) yield return null;

                // An error log would already have failed the test; the match must be running or legitimately over.
                var state = MatchController.Instance.Rules.State;
                Assert.IsTrue(state == MatchState.Playing || state == MatchState.Won || state == MatchState.Lost, $"Level{n}: state {state}");
                foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects()) Object.Destroy(root);
                yield return null;
                ActorRegistry.ResetAll();
            }
        }
    }
}
