using System;
using CardboardCrew.Core;
using NUnit.Framework;
using UnityEngine;

namespace CardboardCrew.Tests.EditMode
{
    public class NpcItemPickerTests
    {
        static readonly NpcSkillData Mid = NpcSkillData.Mid();
        static readonly Vector3 FarPlayer = new Vector3(100, 0, 100);
        static ItemCandidate Item(int id, float x, bool reachable = true, int claimedBy = -1) =>
            new ItemCandidate(id, new Vector3(x, 0, 0), reachable, claimedBy);

        [Test]
        public void Choose_Nearest()
        {
            var items = new[] { Item(1, 6), Item(2, 2) };
            Assert.AreEqual(2, NpcItemPicker.Choose(10, Vector3.zero, FarPlayer, items, Array.Empty<Vector3>(), Mid));
        }

        [Test]
        public void Choose_YieldsItemNextToPlayer()
        {
            var items = new[] { Item(1, 1), Item(2, 8) };
            Assert.AreEqual(2, NpcItemPicker.Choose(10, Vector3.zero, new Vector3(1.5f, 0, 0), items, Array.Empty<Vector3>(), Mid));
        }

        [Test]
        public void Choose_SkipsUnreachable()
        {
            var items = new[] { Item(1, 1, reachable: false), Item(2, 9) };
            Assert.AreEqual(2, NpcItemPicker.Choose(10, Vector3.zero, FarPlayer, items, Array.Empty<Vector3>(), Mid));
        }

        [Test]
        public void Choose_SkipsClaimedByOtherNpc_KeepsOwnClaim()
        {
            var items = new[] { Item(1, 1, claimedBy: 11), Item(2, 4, claimedBy: 10), Item(3, 6) };
            Assert.AreEqual(2, NpcItemPicker.Choose(10, Vector3.zero, FarPlayer, items, Array.Empty<Vector3>(), Mid));
        }

        [Test]
        public void Choose_AvoidsGuardedItem()
        {
            var items = new[] { Item(1, 2), Item(2, 5) };
            var monsters = new[] { new Vector3(0, 0, -2) }; // 2.8 m from item 1, 5.4 m from item 2
            Assert.AreEqual(2, NpcItemPicker.Choose(10, Vector3.zero, FarPlayer, items, monsters, Mid));
        }

        [Test]
        public void Choose_NoneLeft_ReturnsNull()
        {
            Assert.IsNull(NpcItemPicker.Choose(10, Vector3.zero, FarPlayer, Array.Empty<ItemCandidate>(), Array.Empty<Vector3>(), Mid));
        }
    }
}
