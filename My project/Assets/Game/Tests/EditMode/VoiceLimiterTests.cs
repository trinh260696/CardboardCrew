using CardboardCrew.Core;
using NUnit.Framework;

namespace CardboardCrew.Tests.EditMode
{
    public class VoiceLimiterTests
    {
        [Test]
        public void VoiceLimiter_RateLimitsPerActor()
        {
            var l = new VoiceLimiter(2.5f);
            Assert.IsTrue(l.TryUse(1, 0f));
            Assert.IsFalse(l.TryUse(1, 2f));
            Assert.IsTrue(l.TryUse(2, 2f));
            Assert.IsTrue(l.TryUse(1, 2.6f));
        }
    }
}
