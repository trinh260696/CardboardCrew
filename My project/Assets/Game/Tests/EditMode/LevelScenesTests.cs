using System.Linq;
using CardboardCrew.EditorTools;
using CardboardCrew.Game;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CardboardCrew.Tests.EditMode
{
    public class LevelScenesTests
    {
        static readonly int[] Targets = { 8, 9, 10, 11, 12, 12, 13, 14, 14, 15 };

        static string ScenePath(int n) => $"Assets/Game/Scenes/Levels/Level{n:00}.unity";

        [Test]
        public void Catalog_Has10LevelsInOrder()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/Game/Data/Levels/LevelCatalog.asset");
            Assert.IsNotNull(catalog);
            Assert.AreEqual(10, catalog.Levels.Count);
            for (int i = 0; i < 10; i++)
            {
                Assert.AreEqual($"Level{i + 1:00}", catalog.Levels[i].SceneName);
                Assert.IsNotNull(catalog.Levels[i].Level, "level definition " + (i + 1));
                Assert.AreEqual(Targets[i], catalog.Levels[i].Level.TargetItems, "target " + (i + 1));
                Assert.AreEqual(LevelBlueprints.All[i].TimeLimitSeconds, catalog.Levels[i].Level.TimeLimitSeconds);
            }
        }

        [Test]
        public void EachLevelScene_MatchesBlueprint([NUnit.Framework.Range(1, 10)] int n)
        {
            var b = LevelBlueprints.All[n - 1];
            EditorSceneManager.OpenScene(ScenePath(n), OpenSceneMode.Single);

            Assert.AreEqual(b.Items.Count, Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None).Length, "items");
            Assert.AreEqual(b.Npcs.Count, Object.FindObjectsByType<NpcController>(FindObjectsSortMode.None).Length, "npcs");
            Assert.AreEqual(b.Spots.Count, Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None).Length, "spots");
            Assert.AreEqual(b.Pickups.Count, Object.FindObjectsByType<BoosterPickup>(FindObjectsSortMode.None).Length, "pickups");
            var monsters = Object.FindObjectsByType<MonsterController>(FindObjectsSortMode.None);
            Assert.AreEqual(b.Monsters.Count, monsters.Length, "monsters");
            CollectionAssert.AreEqual(b.Monsters.Select(m => m.Tier).OrderBy(t => t).ToArray(),
                monsters.Select(m => m.Tier.Data.Level).OrderBy(t => t).ToArray(), "monster tiers");
            Assert.IsTrue(monsters.All(m => m.Route != null && m.Route.Points.Length >= 2));
            Assert.AreEqual(1, Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None).Length);

            var match = Object.FindAnyObjectByType<MatchController>();
            Assert.IsNotNull(match);
            Assert.AreEqual(b.TargetItems, match.Level.TargetItems);
            Assert.AreEqual(b.TimeLimitSeconds, match.Level.TimeLimitSeconds);
            Assert.IsTrue(Object.FindObjectsByType<NpcController>(FindObjectsSortMode.None).All(x => x.Skill == match.Level.NpcSkill));

            Assert.IsNotNull(Object.FindAnyObjectByType<Hud>());
            Assert.IsNotNull(Object.FindAnyObjectByType<ResultPanel>());
            Assert.IsNotNull(Object.FindAnyObjectByType<PauseMenu>());
            Assert.IsNotNull(Object.FindAnyObjectByType<BoosterBar>());
            Assert.IsNotNull(Object.FindAnyObjectByType<AudioInstaller>());
            Assert.IsNotNull(Camera.main);
            var surface = Object.FindAnyObjectByType<NavMeshSurface>();
            Assert.IsNotNull(surface);
            Assert.IsNotNull(surface.navMeshData, "baked NavMesh");

            // Decorations are visual only: no colliders anywhere beneath them.
            var decor = GameObject.Find("Decor");
            Assert.IsNotNull(decor);
            Assert.Greater(decor.transform.childCount, 0);
            Assert.AreEqual(0, decor.GetComponentsInChildren<Collider>(true).Length);
        }

        [Test]
        public void BuildSettings_BootMenuLevels()
        {
            var enabled = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
            var expected = new[] { "Assets/Game/Scenes/Boot.unity", "Assets/Game/Scenes/Menu.unity" }
                .Concat(Enumerable.Range(1, 10).Select(ScenePath)).ToList();
            CollectionAssert.AreEqual(expected, enabled);
        }
    }
}
