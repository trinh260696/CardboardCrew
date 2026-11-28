using CardboardCrew.Core;
using NUnit.Framework;

namespace CardboardCrew.Tests.EditMode
{
    public class ProgressDataTests
    {
        [Test] public void Progress_RoundTrip() { var p = new ProgressData(); p.Unlock(3); p.Muted = true; var q = ProgressData.FromJson(p.ToJson()); Assert.AreEqual(3, q.HighestUnlockedLevel); Assert.IsTrue(q.Muted); }
        [Test] public void Progress_CorruptJson_Defaults() { Assert.AreEqual(0, ProgressData.FromJson("{bad").HighestUnlockedLevel); Assert.AreEqual(0, ProgressData.FromJson(null).HighestUnlockedLevel); Assert.AreEqual(0, ProgressData.FromJson("").HighestUnlockedLevel); }
        [Test] public void Progress_UnlockNeverDecreases() { var p = new ProgressData(); p.Unlock(5); p.Unlock(2); Assert.AreEqual(5, p.HighestUnlockedLevel); }
        [Test] public void Progress_NegativeClampedToZero() { Assert.AreEqual(0, ProgressData.FromJson("{\"HighestUnlockedLevel\":-4}").HighestUnlockedLevel); }
        [Test] public void Progress_MissingFields_Default() { var p = ProgressData.FromJson("{\"Muted\":true}"); Assert.AreEqual(1, p.Version); Assert.AreEqual(0, p.HighestUnlockedLevel); Assert.IsFalse(p.TutorialSeen); Assert.IsTrue(p.Muted); }
    }
}
