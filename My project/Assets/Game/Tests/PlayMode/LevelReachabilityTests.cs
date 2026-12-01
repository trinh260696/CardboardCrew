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

        sealed class MemKv : IKeyValueStore
        {
            readonly Dictionary<string, string> _d = new Dictionary<string, string>();
            public bool HasKey(string k) => _d.ContainsKey(k);
            public string GetString(string k, string fallback) => _d.TryGetValue(k, out var v) ? v : fallback;
            public void SetString(string k, string v) => _d[k] = v;
            public void DeleteKey(string k) => _d.Remove(k);
        }

        sealed class MemoryStore : IBoosterStore
        {
            public string Data = "";
            public string Load() => Data;
            public void Save(string data) => Data = data;
        }

        string _prefsBefore;

        [SetUp]
        public void Setup()
        {
            _prefsBefore = PlayerPrefs.GetString(SaveService.ProgressKey, ""); // other suites may have left a value; only changes made by this test count
            Time.timeScale = 1f;
            Platform.Installer = null;
            AdService.ResetForTests();
            Platform.ResetForTests();
            SaveService.ResetForTests();
            GameFlow.ResetForTests();
            ((LocalPlatform)Platform.Current).Store = new MemKv(); // never touch the developer's real PlayerPrefs
            BoosterController.Store = new MemoryStore();
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            AdService.ResetForTests();
            MusicPlayer.ResetForTests();
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects()) Object.Destroy(root);
            yield return null;
            ActorRegistry.ResetAll();
            UiBlocker.DestroyForTests();
            BoosterController.ResetDefaults();
            Platform.Installer = null;
            Platform.ResetForTests();
            SaveService.ResetForTests();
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
                GameFlow.Catalog = catalog;
                GameFlow.StartLevel(n - 1);
                float end = Time.realtimeSinceStartup + 20f;
                while (SceneManager.GetActiveScene().name != $"Level{n:00}" && Time.realtimeSinceStartup < end) yield return null;
                Assert.AreEqual($"Level{n:00}", SceneManager.GetActiveScene().name);
                yield return null;
                Assert.IsNotNull(MatchController.Instance, "Level" + n);

                var actors = Object.FindObjectsByType<MonsterController>(FindObjectsSortMode.None).Select(m => m.transform)
                    .Concat(Object.FindObjectsByType<NpcController>(FindObjectsSortMode.None).Select(c => c.transform)).ToArray();
                var startPos = actors.Select(t => t.position).ToArray();

                end = Time.realtimeSinceStartup + 5f;
                while (Time.realtimeSinceStartup < end) yield return null;
                Assert.IsTrue(actors.Where((t, i) => t != null && Vector3.Distance(t.position, startPos[i]) > 1f).Any(), $"Level{n}: nothing moved in 5 s");
                Assert.AreEqual(_prefsBefore, PlayerPrefs.GetString(SaveService.ProgressKey, ""), "test leaked into real PlayerPrefs");

                // An error log would already have failed the test; the match must be running or legitimately over.
                var state = MatchController.Instance.Rules.State;
                Assert.IsTrue(state == MatchState.Playing || state == MatchState.Won || state == MatchState.Lost, $"Level{n}: state {state}");
                foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects()) Object.Destroy(root);
                yield return null;
                ActorRegistry.ResetAll();
                // A level that ended within the 5 s may have requested a midgame ad / paused time: clear it before the next level.
                Time.timeScale = 1f;
                AudioListener.pause = false;
                AdService.ResetForTests();
                UiBlocker.DestroyForTests();
                SaveService.ResetForTests();
            }
        }

        /// <summary>
        /// The player stands still: the NPCs alone must not win within 10 s nor collect more than three quarters of the target
        /// (half is geometrically impossible on 24 m maps with 4 NPCs at any sane speed). A monster may legitimately catch the idle player.
        /// </summary>
        [UnityTest]
        public IEnumerator EveryLevel_IdlePlayer_NpcsDoNotWinQuickly()
        {
            var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/Game/Data/Levels/LevelCatalog.asset");
            for (int n = 1; n <= 10; n++)
            {
                GameFlow.Catalog = catalog;
                GameFlow.StartLevel(n - 1);
                float end = Time.realtimeSinceStartup + 20f;
                while (SceneManager.GetActiveScene().name != $"Level{n:00}" && Time.realtimeSinceStartup < end) yield return null;
                yield return null;
                var rules = MatchController.Instance.Rules;

                end = Time.realtimeSinceStartup + 10f;
                while (Time.realtimeSinceStartup < end && rules.State == MatchState.Playing) yield return null;

                Assert.AreNotEqual(MatchState.Won, rules.State, $"Level{n}: NPCs alone won within 10 s");
                Assert.LessOrEqual(rules.Collected, rules.TargetItems * 0.75f, $"Level{n}: NPCs alone collected {rules.Collected}/{rules.TargetItems} in 10 s");

                foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects()) Object.Destroy(root);
                yield return null;
                ActorRegistry.ResetAll();
                Time.timeScale = 1f;
                AudioListener.pause = false;
                AdService.ResetForTests();
                UiBlocker.DestroyForTests();
                SaveService.ResetForTests();
            }
        }
    }
}
