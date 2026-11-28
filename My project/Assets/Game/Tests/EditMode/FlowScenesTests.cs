using CardboardCrew.Game;
using NUnit.Framework;
using UnityEditor;

namespace CardboardCrew.Tests.EditMode
{
    public class FlowScenesTests
    {
        [Test]
        public void BuildSettings_BootMenuSandboxInOrder()
        {
            var scenes = EditorBuildSettings.scenes;
            Assert.GreaterOrEqual(scenes.Length, 3);
            Assert.AreEqual("Assets/Game/Scenes/Boot.unity", scenes[0].path);
            Assert.AreEqual("Assets/Game/Scenes/Menu.unity", scenes[1].path);
            Assert.AreEqual("Assets/Game/Scenes/Sandbox.unity", scenes[2].path);
            Assert.IsTrue(scenes[0].enabled && scenes[1].enabled && scenes[2].enabled);
            for (int i = 3; i < scenes.Length; i++) Assert.IsFalse(scenes[i].enabled, "extra scene enabled: " + scenes[i].path);
        }

        [Test]
        public void Catalog_HasSandboxLevel()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/Game/Data/Levels/LevelCatalog.asset");
            Assert.IsNotNull(catalog);
            Assert.AreEqual(1, catalog.Levels.Count);
            Assert.AreEqual("Sandbox", catalog.Levels[0].SceneName);
            Assert.IsNotNull(catalog.Levels[0].Level);
        }
    }
}
