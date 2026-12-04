using System.Linq;
using CardboardCrew.Core;
using CardboardCrew.EditorTools;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEditor;

namespace CardboardCrew.Tests
{
    /// <summary>Character size (70% of the original heights) and which Spine art is drawn facing the other way.</summary>
    public class CharacterVisualsTests
    {
        // ---- facing ---------------------------------------------------------------------------------------------

        [TestCase(-2f, false, -1f)]   // normal art (char_*): moving left mirrors it
        [TestCase(2f, false, 1f)]
        [TestCase(-2f, true, 1f)]     // enemy art is drawn the other way round: the rule flips
        [TestCase(2f, true, -1f)]
        public void FacingScaleX_FollowsMovement(float vx, bool artOpposite, float expected) =>
            Assert.AreEqual(expected, CharacterAnimator.FacingScaleX(vx, artOpposite, 99f));

        [Test]
        public void FacingScaleX_StandingStill_KeepsLastFacing()
        {
            Assert.AreEqual(-1f, CharacterAnimator.FacingScaleX(0f, false, -1f));
            Assert.AreEqual(1f, CharacterAnimator.FacingScaleX(0.005f, true, 1f));
        }

        [Test]
        public void RestingFacing_EveryoneLooksTheSameWayBeforeMoving()
        {
            Assert.AreEqual(1f, CharacterAnimator.RestingScaleX(false));
            Assert.AreEqual(-1f, CharacterAnimator.RestingScaleX(true));
            // At rest an enemy shows the same screen direction as a player that last moved right.
            Assert.AreEqual(CharacterAnimator.FacingScaleX(1f, true, 0f), CharacterAnimator.RestingScaleX(true));
        }

        // Dracula is an enemy but its art is drawn facing the same way as the player art.
        static readonly string[] Enemies = { "Enemy_2", "Enemy_3", "Enemy_4", "Enemy_5", "Shark", "Snake", "Ca_sau", "Bach_tuoc", "Mad_King" };
        static readonly string[] DrawnForward = { "char_1", "Char_2", "Char_3", "Char_4", "Char_5", "Rua", "Dracula" };

        static AnimationProfile Profile(string folder)
        {
            var p = AssetDatabase.LoadAssetAtPath<AnimationProfile>($"{DataAssetGenerator.DataRoot}/Animation/Anim_{folder}.asset");
            Assert.IsNotNull(p, "missing profile for " + folder);
            return p;
        }

        [Test]
        public void EnemyProfiles_AreMarkedArtFacesOpposite()
        {
            foreach (var f in Enemies) Assert.IsTrue(Profile(f).ArtFacesOpposite, f);
            foreach (var f in DrawnForward) Assert.IsFalse(Profile(f).ArtFacesOpposite, f);
        }

        [Test]
        public void GeneratorList_MatchesEnemyFolders() =>
            CollectionAssert.AreEquivalent(Enemies, DataAssetGenerator.ArtFacesOppositeFolders);

        // ---- size -----------------------------------------------------------------------------------------------

        [Test]
        public void Heights_Are70PercentOfTheOriginals()
        {
            Assert.AreEqual(0.7f, CharacterSizes.Scale, 1e-6f);
            Assert.AreEqual(1.12f, CharacterSizes.PlayerHeight, 1e-4f);
            Assert.AreEqual(1.05f, CharacterSizes.NpcHeight, 1e-4f);
            Assert.AreEqual(1.26f, CharacterSizes.MonsterHeight, 1e-4f);
            Assert.AreEqual(0.84f, CharacterSizes.BoxHeight, 1e-4f);
            Assert.AreEqual(1.12f, CharacterSizes.TurtleBodyLift, 1e-4f);
        }

        [Test]
        public void UprightStretch_MatchesTheCameraPitch()
        {
            // Camera pitched 52 degrees down: its up vector is (0, cos52, sin52).
            var up = UnityEngine.Quaternion.Euler(52f, 0f, 0f) * UnityEngine.Vector3.up;
            Assert.AreEqual(1f / UnityEngine.Mathf.Cos(52f * UnityEngine.Mathf.Deg2Rad), Billboard.UprightStretch(up), 1e-4f);
            Assert.AreEqual(Billboard.UprightStretch(up), CharacterSizes.UprightStretch, 1e-4f);
            Assert.AreEqual(1f, Billboard.UprightStretch(UnityEngine.Vector3.up), 1e-6f, "a level camera needs no stretch");
            Assert.AreEqual(5f, Billboard.UprightStretch(UnityEngine.Vector3.forward), 1e-4f, "capped for a top-down camera");
        }

        [Test]
        public void PlayerAndNpcs_AreShorterThanEveryWall()
        {
            float lowest = new[] { TerrainKind.Village, TerrainKind.Forest, TerrainKind.Warehouse }.Min(k => TerrainThemes.For(k).WallHeight);
            Assert.Less(CharacterSizes.PlayerHeight, lowest);
            Assert.Less(CharacterSizes.NpcHeight, lowest);
            Assert.Less(CharacterSizes.BoxHeight, lowest);
        }

        [Test]
        public void StunStars_SitAboveTheMonsterHead() =>
            Assert.Greater(CharacterSizes.StunStarsHeight, CharacterSizes.MonsterHeight);
    }
}
