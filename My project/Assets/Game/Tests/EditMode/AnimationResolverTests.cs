using System;
using CardboardCrew.Core;
using NUnit.Framework;

namespace CardboardCrew.Tests.EditMode
{
    public class AnimationResolverTests
    {
        static readonly System.Collections.Generic.IReadOnlyDictionary<AnimKey, string[]> Map = AnimationResolver.DefaultCandidates;

        [Test]
        public void PicksFirstAvailableCandidate() =>
            Assert.AreEqual("shocked", AnimationResolver.Resolve(AnimKey.Stunned, Map, new[] { "idle", "shocked", "scare" }));

        [Test]
        public void Enemy2_AttackFallsBackToShock() =>
            Assert.AreEqual("shock", AnimationResolver.Resolve(AnimKey.Attack, Map,
                new[] { "cry", "cry2", "eat", "happy", "happy2", "idle", "run", "scare", "shock", "walk" }));

        [Test]
        public void Char5_DieFallsBackToIdle() =>
            Assert.AreEqual("idle", AnimationResolver.Resolve(AnimKey.Die, Map,
                new[] { "call", "chi_tay", "dua_tien", "idle", "run", "walk" }));

        [Test]
        public void NoIdle_UsesFirstAvailable() =>
            Assert.AreEqual("animation", AnimationResolver.Resolve(AnimKey.Run, Map, new[] { "animation" }));

        [Test]
        public void EmptyAvailable_ReturnsNull() =>
            Assert.IsNull(AnimationResolver.Resolve(AnimKey.Idle, Map, Array.Empty<string>()));

        [Test]
        public void DefaultCandidates_CoverEveryKey()
        {
            foreach (AnimKey k in Enum.GetValues(typeof(AnimKey)))
                Assert.IsTrue(Map.ContainsKey(k) && Map[k].Length > 0, k.ToString());
        }
    }
}
