using CardboardCrew.EditorTools;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEditor;

namespace CardboardCrew.Tests
{
    public class HudSkinEditTests
    {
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
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Game/Scenes/Levels/Level01.unity");
            var bar = UnityEngine.Object.FindAnyObjectByType<BoosterBar>();
            Assert.AreSame(UiSkin.Get(UiSkin.BtnBlue), bar.SlotImage.sprite);
        }
    }
}
