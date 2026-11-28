using CardboardCrew.Core;
using NUnit.Framework;

namespace CardboardCrew.Tests.EditMode
{
    public class GameplayTrackerTests
    {
        [Test]
        public void Tracker_FiresOnTransitionsOnly()
        {
            var t = new GameplayTracker();
            int s = 0, p = 0;
            t.Started += () => s++;
            t.Stopped += () => p++;
            t.Start(); t.Start(); t.Stop(); t.Stop(); t.Start();
            Assert.AreEqual(2, s);
            Assert.AreEqual(1, p);
        }

        [Test]
        public void Tracker_IgnoresDuplicateStarts()
        {
            var t = new GameplayTracker();
            int s = 0;
            t.Started += () => s++;
            t.Start(); t.Start(); t.Start();
            Assert.AreEqual(1, s);
            Assert.IsTrue(t.Playing);
        }

        [Test]
        public void Tracker_StopWhilePausedIsNoop()
        {
            var t = new GameplayTracker();
            int p = 0;
            t.Stopped += () => p++;
            t.Stop();
            Assert.AreEqual(0, p);
            Assert.IsFalse(t.Playing);
        }
    }
}
