using CardboardCrew.Core;
using NUnit.Framework;
using UnityEngine;

namespace CardboardCrew.Tests.EditMode
{
    public class PerceptionTests
    {
        static MonsterTierData T(int level) => MonsterTierDefaults.For(level);
        static TargetState At(float x, float z) => new TargetState { Position = new Vector3(x, 0f, z) };

        [Test] public void SeesTargetInFront() =>
            Assert.IsTrue(Perception.CanSee(T(0), Vector3.zero, Vector3.forward, At(0, 3), true));

        [Test] public void NotBeyondRange() =>
            Assert.IsFalse(Perception.CanSee(T(0), Vector3.zero, Vector3.forward, At(0, 4.5f), true));

        [Test] public void NotBehind() =>
            Assert.IsFalse(Perception.CanSee(T(7), Vector3.zero, Vector3.forward, At(0, -2), true));

        [Test] public void NotOutsideViewAngle() =>
            Assert.IsFalse(Perception.CanSee(T(7), Vector3.zero, Vector3.forward, At(3, 0.5f), true));

        [Test] public void NotThroughWalls() =>
            Assert.IsFalse(Perception.CanSee(T(7), Vector3.zero, Vector3.forward, At(0, 2), false));

        [Test] public void IgnoresHeightDifference() =>
            Assert.IsTrue(Perception.CanSee(T(0), new Vector3(0, 1.5f, 0), Vector3.forward, At(0, 3), true));

        [Test]
        public void Box_BlindsTier6_NotTier7()
        {
            var t = At(0, 2); t.UnderBox = true;
            Assert.IsFalse(Perception.CanSee(T(6), Vector3.zero, Vector3.forward, t, true));
            Assert.IsTrue(Perception.CanSee(T(7), Vector3.zero, Vector3.forward, t, true));
        }

        [Test]
        public void Hiding_Unseen_NobodyFinds()
        {
            var t = At(0, 2); t.InHiding = true;
            Assert.IsFalse(Perception.CanSee(T(7), Vector3.zero, Vector3.forward, t, true));
            Assert.IsFalse(Perception.CanCatch(T(7), t));
        }

        [Test]
        public void Hiding_SeenEntering_Tier6Catches_Tier5Fooled()
        {
            var t = At(0, 2); t.InHiding = true; t.SeenEnteringHiding = true;
            Assert.IsTrue(Perception.CanCatch(T(6), t));
            Assert.IsFalse(Perception.CanCatch(T(5), t));
            Assert.IsTrue(Perception.CanSee(T(6), Vector3.zero, Vector3.forward, t, true));
        }

        [Test]
        public void BlindedMonsterBumpingBox_IsSafe()
        {
            var t = At(0, 0.5f); t.UnderBox = true;
            Assert.IsFalse(Perception.CanCatch(T(0), t));
            Assert.IsTrue(Perception.CanCatch(T(7), t));
        }

        [Test] public void OpenTarget_CanBeCaught() => Assert.IsTrue(Perception.CanCatch(T(0), At(0, 0.5f)));
    }
}
