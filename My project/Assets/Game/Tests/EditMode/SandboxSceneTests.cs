using System.Linq;
using CardboardCrew.Core;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CardboardCrew.Tests.EditMode
{
    public class SandboxSceneTests
    {
        const string ScenePath = "Assets/Game/Scenes/Sandbox.unity";

        [SetUp]
        public void Open() => EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        [Test]
        public void Scene_HasEnoughItemsForTarget()
        {
            var match = Object.FindAnyObjectByType<MatchController>();
            Assert.IsNotNull(match);
            Assert.IsNotNull(match.Level);
            Assert.AreEqual(12, match.Level.TargetItems);
            Assert.AreEqual(120f, match.Level.TimeLimitSeconds);
            int items = Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None).Length;
            Assert.GreaterOrEqual(items, match.Level.TargetItems);
            Assert.AreEqual(14, items);
        }

        [Test]
        public void Scene_HasCastFromDesign()
        {
            Assert.AreEqual(1, Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(4, Object.FindObjectsByType<NpcController>(FindObjectsSortMode.None).Length);
            var monsters = Object.FindObjectsByType<MonsterController>(FindObjectsSortMode.None);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, monsters.Select(m => m.Tier.Data.Level).ToArray());
            Assert.IsTrue(monsters.All(m => m.Route != null && m.Route.Points.Length >= 3));
            Assert.AreEqual(4, Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None).Length);
        }

        [Test]
        public void Scene_HasCameraNavMeshAndHud()
        {
            Assert.IsNotNull(Camera.main);
            Assert.IsNotNull(Camera.main.GetComponent<CameraFollow>().Target);
            Assert.IsNotNull(Object.FindAnyObjectByType<Unity.AI.Navigation.NavMeshSurface>().navMeshData);
            Assert.IsNotNull(Object.FindAnyObjectByType<Hud>());
        }

        [Test]
        public void Characters_UseSpineAnimationProfiles()
        {
            foreach (var anim in Object.FindObjectsByType<CharacterAnimator>(FindObjectsSortMode.None))
                Assert.IsNotNull(anim.Profile, anim.name);
            Assert.AreEqual(8, Object.FindObjectsByType<CharacterAnimator>(FindObjectsSortMode.None).Length);
        }
    }
}
