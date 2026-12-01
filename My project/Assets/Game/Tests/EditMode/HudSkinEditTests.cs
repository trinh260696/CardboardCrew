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
    }
}
