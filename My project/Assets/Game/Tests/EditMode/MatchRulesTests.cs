using System;
using CardboardCrew.Core;
using NUnit.Framework;

namespace CardboardCrew.Tests.EditMode
{
    public class MatchRulesTests
    {
        [Test]
        public void RegisterPickup_ReachingTarget_Wins()
        {
            var r = new MatchRules(2, 60f);
            r.RegisterPickup();
            r.RegisterPickup();
            Assert.AreEqual(MatchState.Won, r.State);
            Assert.AreEqual(2, r.Collected);
        }

        [Test]
        public void Tick_ToZero_LosesTimeUp()
        {
            var r = new MatchRules(5, 10f);
            r.Tick(10f);
            Assert.AreEqual(MatchState.Lost, r.State);
            Assert.AreEqual(LoseReason.TimeUp, r.LoseReason);
            Assert.AreEqual(0f, r.TimeLeft);
        }

        [Test]
        public void PlayerCaught_Loses()
        {
            var r = new MatchRules(5, 10f);
            r.PlayerCaught();
            Assert.AreEqual(MatchState.Lost, r.State);
            Assert.AreEqual(LoseReason.PlayerCaught, r.LoseReason);
        }

        [Test]
        public void Tick_AfterWin_DoesNotLose()
        {
            var r = new MatchRules(1, 1f);
            r.RegisterPickup();
            r.Tick(5f);
            Assert.AreEqual(MatchState.Won, r.State);
        }

        [Test]
        public void PlayerCaught_AfterWin_Ignored()
        {
            var r = new MatchRules(1, 1f);
            r.RegisterPickup();
            r.PlayerCaught();
            Assert.AreEqual(MatchState.Won, r.State);
            Assert.AreEqual(LoseReason.None, r.LoseReason);
        }

        [Test]
        public void StateChanged_FiresOnce()
        {
            var r = new MatchRules(1, 5f);
            int n = 0;
            r.StateChanged += _ => n++;
            r.RegisterPickup();
            r.RegisterPickup();
            r.Tick(9f);
            Assert.AreEqual(1, n);
        }

        [Test]
        public void Ctor_InvalidArgs_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MatchRules(0, 5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MatchRules(3, 0f));
        }

        [Test]
        public void Tick_PartialTime_Counts()
        {
            var r = new MatchRules(5, 10f);
            r.Tick(4f);
            Assert.AreEqual(6f, r.TimeLeft, 1e-4);
            Assert.AreEqual(MatchState.Playing, r.State);
        }
    }
}
