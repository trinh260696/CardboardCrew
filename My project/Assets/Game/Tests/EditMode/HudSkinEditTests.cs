using CardboardCrew.EditorTools;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace CardboardCrew.Tests
{
    public class HudSkinEditTests
    {
        SceneSetup[] _sceneSetup;

        [SetUp]
        public void SaveScenes() => _sceneSetup = EditorSceneManager.GetSceneManagerSetup();

        [TearDown]
        public void RestoreScenes()
        {
            // Put back whatever was open before (an untitled scene has no path and cannot be restored: open an empty one).
            if (_sceneSetup != null && _sceneSetup.Length > 0 && System.Array.TrueForAll(_sceneSetup, s => !string.IsNullOrEmpty(s.path)))
                EditorSceneManager.RestoreSceneManagerSetup(_sceneSetup);
            else
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void ItemArrow_UsesSkinArrow()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>($"{LevelSceneKit.PrefabDir}/Player.prefab");
            Assert.IsNotNull(prefab);
            Assert.AreSame(UiSkin.Get(UiSkin.Arrow), prefab.GetComponent<ItemPointers>().ArrowSprite);
        }

        [Test]
        public void PickupSlot_UsesBlueButtonSprite()
        {
            EditorSceneManager.OpenScene("Assets/Game/Scenes/Levels/Level01.unity");
            var bar = UnityEngine.Object.FindAnyObjectByType<BoosterBar>();
            Assert.AreSame(UiSkin.Get(UiSkin.BtnBlue), bar.SlotImage.sprite);
        }
    }
}
