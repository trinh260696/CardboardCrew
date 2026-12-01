using CardboardCrew.Core;
using NUnit.Framework;

namespace CardboardCrew.Tests.EditMode
{
    public class ProgressDataTests
    {
        [Test] public void Progress_RoundTrip() { var p = new ProgressData(); p.Unlock(3); p.SoundMuted = true; var q = ProgressData.FromJson(p.ToJson()); Assert.AreEqual(3, q.HighestUnlockedLevel); Assert.IsTrue(q.SoundMuted); }
        [Test] public void Progress_CorruptJson_Defaults() { Assert.AreEqual(0, ProgressData.FromJson("{bad").HighestUnlockedLevel); Assert.AreEqual(0, ProgressData.FromJson(null).HighestUnlockedLevel); Assert.AreEqual(0, ProgressData.FromJson("").HighestUnlockedLevel); }
        [Test] public void Progress_UnlockNeverDecreases() { var p = new ProgressData(); p.Unlock(5); p.Unlock(2); Assert.AreEqual(5, p.HighestUnlockedLevel); }
        [Test] public void Progress_NegativeClampedToZero() { Assert.AreEqual(0, ProgressData.FromJson("{\"HighestUnlockedLevel\":-4}").HighestUnlockedLevel); }
        [Test] public void FromJson_V1Muted_MigratesToBothMuted() { var p = ProgressData.FromJson("{\"Version\":1,\"Muted\":true}"); Assert.IsTrue(p.MusicMuted && p.SoundMuted); Assert.AreEqual(2, p.Version); }
        [Test] public void FromJson_V1Unmuted_BothOn() { var p = ProgressData.FromJson("{\"Version\":1,\"Muted\":false}"); Assert.IsFalse(p.MusicMuted); Assert.IsFalse(p.SoundMuted); }
        [Test] public void FromJson_NoVersion_TreatedAsV1() { var p = ProgressData.FromJson("{\"Muted\":true}"); Assert.IsTrue(p.MusicMuted && p.SoundMuted); Assert.AreEqual(2, p.Version); Assert.AreEqual(0, p.HighestUnlockedLevel); Assert.IsFalse(p.TutorialSeen); }
        [Test] public void FromJson_V2_KeepsFlagsIndependent() { var q = ProgressData.FromJson(new ProgressData { MusicMuted = true, SoundMuted = false }.ToJson()); Assert.IsTrue(q.MusicMuted); Assert.IsFalse(q.SoundMuted); Assert.AreEqual(2, q.Version); }
        [Test] public void FromJson_Empty_DefaultsV2Unmuted() { var p = ProgressData.FromJson(""); Assert.AreEqual(2, p.Version); Assert.IsFalse(p.MusicMuted); Assert.IsFalse(p.SoundMuted); }
    }
}
