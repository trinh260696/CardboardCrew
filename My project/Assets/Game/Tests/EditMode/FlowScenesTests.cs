using CardboardCrew.Game;
using NUnit.Framework;
using UnityEditor;

namespace CardboardCrew.Tests.EditMode
{
    public class FlowScenesTests
    {
        [Test]
        public void BuildSettings_BootMenuLevelsInOrder()
        {
            var scenes = EditorBuildSettings.scenes;
            Assert.GreaterOrEqual(scenes.Length, 12);
            Assert.AreEqual("Assets/Game/Scenes/Boot.unity", scenes[0].path);
            Assert.AreEqual("Assets/Game/Scenes/Menu.unity", scenes[1].path);
            for (int i = 1; i <= 10; i++) Assert.AreEqual($"Assets/Game/Scenes/Levels/Level{i:00}.unity", scenes[i + 1].path);
            for (int i = 0; i < 12; i++) Assert.IsTrue(scenes[i].enabled, scenes[i].path);
            for (int i = 12; i < scenes.Length; i++) Assert.IsFalse(scenes[i].enabled, "extra scene enabled: " + scenes[i].path);
        }

        [Test]
        public void Catalog_StartsWithLevel01()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/Game/Data/Levels/LevelCatalog.asset");
            Assert.IsNotNull(catalog);
            Assert.AreEqual(10, catalog.Levels.Count);
            Assert.AreEqual("Level01", catalog.Levels[0].SceneName);
            Assert.IsNotNull(catalog.Levels[0].Level);
        }
    }
}
