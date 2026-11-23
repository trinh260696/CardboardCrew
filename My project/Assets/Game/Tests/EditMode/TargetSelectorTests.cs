using System;
using CardboardCrew.Core;
using NUnit.Framework;
using UnityEngine;

namespace CardboardCrew.Tests.EditMode
{
    public class TargetSelectorTests
    {
        [Test]
        public void PrefersPlayerOverCloserNpc()
        {
            var c = TargetSelector.Choose(new[]
            {
                new SeenTarget(2, TargetKind.Npc, Vector3.zero, 1f),
                new SeenTarget(1, TargetKind.Player, Vector3.zero, 6f),
            });
            Assert.AreEqual(1, c.Value.Id);
        }

        [Test]
        public void NearestNpcWhenNoPlayer()
        {
            var c = TargetSelector.Choose(new[]
            {
                new SeenTarget(3, TargetKind.Npc, Vector3.zero, 5f),
                new SeenTarget(4, TargetKind.Npc, Vector3.zero, 2f),
            });
            Assert.AreEqual(4, c.Value.Id);
        }

        [Test]
        public void EmptyReturnsNull() => Assert.IsNull(TargetSelector.Choose(Array.Empty<SeenTarget>()));
    }
}
