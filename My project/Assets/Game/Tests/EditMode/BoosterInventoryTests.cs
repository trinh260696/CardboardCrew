using System;
using CardboardCrew.Core;
using NUnit.Framework;

namespace CardboardCrew.Tests.EditMode
{
    public class BoosterInventoryTests
    {
        [Test]
        public void Catalog_Groups()
        {
            Assert.AreEqual(BoosterGroup.Rewarded, BoosterCatalog.GroupOf(BoosterKind.TrapBow));
            Assert.AreEqual(BoosterGroup.Pickup, BoosterCatalog.GroupOf(BoosterKind.Turtle));
            Assert.IsFalse(BoosterCatalog.GoesInSlot(BoosterKind.Turtle));
            Assert.IsTrue(BoosterCatalog.GoesInSlot(BoosterKind.Food));
            Assert.AreEqual(8, BoosterCatalog.RewardedKinds.Count);
        }

        [Test]
        public void Add_ThenUse_Decrements()
        {
            var i = new BoosterInventory();
            i.Add(BoosterKind.TimeFreeze, 2);
            Assert.IsTrue(i.TryUse(BoosterKind.TimeFreeze));
            Assert.AreEqual(1, i.Count(BoosterKind.TimeFreeze));
        }

        [Test]
        public void TryUse_Zero_ReturnsFalse_NoNegative()
        {
            var i = new BoosterInventory();
            Assert.IsFalse(i.TryUse(BoosterKind.SpeedBoost));
            Assert.AreEqual(0, i.Count(BoosterKind.SpeedBoost));
        }

        [Test]
        public void Add_PickupKind_Throws() =>
            Assert.Throws<ArgumentException>(() => new BoosterInventory().Add(BoosterKind.Bomb));

        [Test]
        public void PickUp_SlotFull_Refused()
        {
            var i = new BoosterInventory();
            Assert.IsTrue(i.TryPickUp(BoosterKind.Bomb));
            Assert.IsFalse(i.TryPickUp(BoosterKind.Wand));
            Assert.AreEqual(BoosterKind.Bomb, i.Slot);
        }

        [Test]
        public void UseSlot_EmptiesIt()
        {
            var i = new BoosterInventory();
            i.TryPickUp(BoosterKind.Food);
            Assert.IsTrue(i.TryUseSlot(out var k));
            Assert.AreEqual(BoosterKind.Food, k);
            Assert.IsNull(i.Slot);
            Assert.IsFalse(i.TryUseSlot(out _));
        }

        [Test]
        public void Serialize_RoundTrips_CountsOnly()
        {
            var i = new BoosterInventory();
            i.Add(BoosterKind.TrapBat, 3);
            i.Add(BoosterKind.MapReveal);
            i.TryPickUp(BoosterKind.Bomb);
            var j = BoosterInventory.Deserialize(i.Serialize());
            Assert.AreEqual(3, j.Count(BoosterKind.TrapBat));
            Assert.AreEqual(1, j.Count(BoosterKind.MapReveal));
            Assert.IsNull(j.Slot);
        }

        [Test]
        public void Deserialize_Garbage_IsEmpty()
        {
            Assert.AreEqual(0, BoosterInventory.Deserialize("%%nope").Count(BoosterKind.TrapBat));
            Assert.AreEqual(0, BoosterInventory.Deserialize(null).Count(BoosterKind.TrapBat));
        }

        [Test]
        public void Changed_FiresOnAddUsePickUp()
        {
            var i = new BoosterInventory();
            int n = 0;
            i.Changed += () => n++;
            i.Add(BoosterKind.SpeedBoost);
            Assert.AreEqual(1, n);
            Assert.IsTrue(i.TryUse(BoosterKind.SpeedBoost));
            Assert.AreEqual(2, n);
            Assert.IsFalse(i.TryUse(BoosterKind.SpeedBoost));
            Assert.AreEqual(2, n);
            Assert.IsTrue(i.TryPickUp(BoosterKind.Bomb));
            Assert.AreEqual(3, n);
            Assert.IsFalse(i.TryPickUp(BoosterKind.Wand));
            Assert.AreEqual(3, n);
            Assert.IsTrue(i.TryUseSlot(out _));
            Assert.AreEqual(4, n);
            Assert.IsFalse(i.TryUseSlot(out _));
            Assert.AreEqual(4, n);
        }
    }
}
