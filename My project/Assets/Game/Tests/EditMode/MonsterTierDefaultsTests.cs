using System;
using CardboardCrew.Core;
using NUnit.Framework;

namespace CardboardCrew.Tests.EditMode
{
    public class MonsterTierDefaultsTests
    {
        static MonsterTierData T(int level) => MonsterTierDefaults.For(level);

        [TestCase(0, 0f)]
        [TestCase(1, 2f)]
        [TestCase(7, 6f)]
        public void SearchSeconds_PerTier(int level, float seconds)
        {
            Assert.AreEqual(seconds, T(level).SearchSeconds);
        }

        [Test]
        public void OnlyTier7_SeesThroughBox()
        {
            for (int i = 0; i <= 6; i++) Assert.IsTrue(T(i).BlindedByBox, $"tier {i}");
            Assert.IsFalse(T(7).BlindedByBox);
        }

        [Test]
        public void OnlyTier7_DetectsTraps()
        {
            for (int i = 0; i <= 6; i++) Assert.IsTrue(T(i).FooledByTraps, $"tier {i}");
            Assert.IsFalse(T(7).FooledByTraps);
        }

        [Test]
        public void FoodLures_Tiers0To3()
        {
            for (int i = 0; i <= 7; i++) Assert.AreEqual(i <= 3, T(i).LuredByFood, $"tier {i}");
        }

        [Test]
        public void AvoidBombs_Tiers5Plus_SeeHiding_Tiers6Plus()
        {
            for (int i = 0; i <= 7; i++)
            {
                Assert.AreEqual(i >= 5, T(i).AvoidsBombs, $"bombs tier {i}");
                Assert.AreEqual(i >= 6, T(i).SeesThroughHiding, $"hiding tier {i}");
            }
        }

        [Test]
        public void Tier3_SpeedEqualsTier0()
        {
            Assert.AreEqual(T(0).MoveSpeed, T(3).MoveSpeed);
        }

        [Test]
        public void Level_MatchesRequested()
        {
            for (int i = 0; i <= 7; i++) Assert.AreEqual(i, T(i).Level);
        }

        [Test]
        public void OutOfRange_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MonsterTierDefaults.For(8));
            Assert.Throws<ArgumentOutOfRangeException>(() => MonsterTierDefaults.For(-1));
        }
    }
}
