using CardboardCrew.Core;
using NUnit.Framework;

namespace CardboardCrew.Tests.EditMode
{
    public class FreezeTimerTests
    {
        [Test] public void Freeze_StopsCountdown() { var r = new MatchRules(5, 30f); r.FreezeTimer(15f); r.Tick(10f); Assert.AreEqual(30f, r.TimeLeft, 1e-4); r.Tick(10f); Assert.AreEqual(25f, r.TimeLeft, 1e-4); }
        [Test] public void Freeze_Stacks() { var r = new MatchRules(5, 30f); r.FreezeTimer(15f); r.Tick(5f); r.FreezeTimer(15f); Assert.AreEqual(25f, r.FrozenSecondsLeft, 1e-4); }
        [Test] public void Freeze_StillAllowsCaught() { var r = new MatchRules(5, 30f); r.FreezeTimer(15f); r.PlayerCaught(); Assert.AreEqual(MatchState.Lost, r.State); }
        [Test] public void Freeze_AfterEnd_Ignored() { var r = new MatchRules(1, 30f); r.RegisterPickup(); r.FreezeTimer(15f); Assert.AreEqual(0f, r.FrozenSecondsLeft); }
    }
}
