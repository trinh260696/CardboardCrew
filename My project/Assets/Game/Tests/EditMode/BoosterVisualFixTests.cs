using System.Linq;
using CardboardCrew.Core;
using CardboardCrew.EditorTools;
using CardboardCrew.Game;
using NUnit.Framework;
using Spine.Unity;
using UnityEditor;

namespace CardboardCrew.Tests
{
    /// <summary>Octopus trap uses the "Rong biển" Spine art; char_1 points ("chi_tay") while riding the turtle; turtle idle/run/attack.</summary>
    public class BoosterVisualFixTests
    {
        const string SeaweedFolder = "Assets/MyAsset/Rong biển/";

        [Test]
        public void OctopusTrap_UsesSeaweedSpine()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(BoosterAssetBuilder.PrefabDir + "/Trap_Bach_tuoc.prefab");
            Assert.IsNotNull(prefab);
            var skeleton = prefab.GetComponentInChildren<SkeletonAnimation>(true);
            Assert.IsNotNull(skeleton);
            StringAssert.StartsWith(SeaweedFolder, AssetDatabase.GetAssetPath(skeleton.skeletonDataAsset));
            Assert.AreEqual("open", skeleton.AnimationName);
        }

        [Test]
        public void OctopusTrap_AnimationsExistInSeaweedSpine()
        {
            var def = AssetDatabase.LoadAssetAtPath<TrapDefinition>(BoosterAssetBuilder.TrapDataDir + "/Trap_Bach_tuoc.asset");
            Assert.IsNotNull(def);
            Assert.AreEqual(BoosterKind.TrapOctopus, def.Kind);
            Assert.AreEqual("open", def.IdleAnim);
            Assert.AreEqual("chup", def.FireAnim);
            var skeleton = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(BoosterAssetBuilder.PrefabDir + "/Trap_Bach_tuoc.prefab")
                .GetComponentInChildren<SkeletonAnimation>(true);
            var data = skeleton.skeletonDataAsset.GetSkeletonData(true);
            Assert.IsNotNull(data.FindAnimation(def.IdleAnim));
            Assert.IsNotNull(data.FindAnimation(def.FireAnim));
        }

        [Test]
        public void ResolveExact_DoesNotFallBack()
        {
            var map = AnimationResolver.DefaultCandidates;
            Assert.IsNull(AnimationResolver.ResolveExact(AnimKey.Ride, map, new[] { "idle", "run", "chi_tay" }));
            Assert.AreEqual("idle", AnimationResolver.Resolve(AnimKey.Ride, map, new[] { "idle", "run" }));
        }

        [Test]
        public void Char1Profile_RidePlaysChiTay()
        {
            var profile = AssetDatabase.LoadAssetAtPath<AnimationProfile>($"{DataAssetGenerator.DataRoot}/Animation/Anim_char_1.asset");
            Assert.IsNotNull(profile);
            var map = profile.ToMap();
            Assert.IsTrue(map.ContainsKey(AnimKey.Ride));
            CollectionAssert.AreEqual(new[] { "chi_tay" }, map[AnimKey.Ride]);

            var data = AssetDatabase.FindAssets("t:SkeletonDataAsset", new[] { "Assets/MyAsset/char_1" })
                .Select(g => AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(AssetDatabase.GUIDToAssetPath(g)))
                .First().GetSkeletonData(true);
            var names = data.Animations.Select(a => a.Name).ToList();
            Assert.AreEqual("chi_tay", AnimationResolver.ResolveExact(AnimKey.Ride, map, names));
        }

        [TestCase(0f, "idle")]
        [TestCase(0.05f, "idle")]
        [TestCase(3.5f, "run")]
        public void TurtleRideAnim_FollowsSpeed(float speed, string expected) =>
            Assert.AreEqual(expected, TurtleRide.RideAnim(speed));

        [Test]
        public void TurtleRidePrefab_HasIdleRunAndAttack()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(BoosterAssetBuilder.PrefabDir + "/TurtleRide.prefab");
            Assert.IsNotNull(prefab);
            var data = prefab.GetComponentInChildren<SkeletonAnimation>(true).skeletonDataAsset.GetSkeletonData(true);
            foreach (var anim in new[] { TurtleRide.IdleAnim, TurtleRide.RunAnim, TurtleRide.LeaveAnim })
                Assert.IsNotNull(data.FindAnimation(anim), anim);
        }

        [Test]
        public void TurtleRide_DrawsAbovePlayerBody()
        {
            var turtle = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(BoosterAssetBuilder.PrefabDir + "/TurtleRide.prefab")
                .GetComponentInChildren<UnityEngine.MeshRenderer>(true);
            var player = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>($"{LevelSceneKit.PrefabDir}/Player.prefab")
                .GetComponentInChildren<SkeletonAnimation>(true).GetComponent<UnityEngine.MeshRenderer>();
            Assert.AreEqual(BoosterAssetBuilder.TurtleRideSortingOrder, turtle.sortingOrder);
            Assert.Greater(turtle.sortingOrder, player.sortingOrder);
        }

        [Test]
        public void OtherPlayerProfiles_HaveNoRidePose()
        {
            foreach (var folder in new[] { "Char_2", "Char_3", "Char_4", "Char_5" })
            {
                var profile = AssetDatabase.LoadAssetAtPath<AnimationProfile>($"{DataAssetGenerator.DataRoot}/Animation/Anim_{folder}.asset");
                Assert.IsNotNull(profile, folder);
                Assert.IsFalse(profile.ToMap()[AnimKey.Ride].Contains("chi_tay"), folder);
            }
        }
    }
}
