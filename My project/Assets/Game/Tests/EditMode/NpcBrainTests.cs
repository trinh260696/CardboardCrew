using CardboardCrew.Core;
using NUnit.Framework;

namespace CardboardCrew.Tests.EditMode
{
    public class NpcBrainTests
    {
        static readonly NpcSkillData Mid = NpcSkillData.Mid();

        static NpcSituation S(bool chased = false, bool free = true, bool reached = false, float nearest = 100f) =>
            new NpcSituation { BeingChased = chased, HasFreeHidingSpot = free, ReachedHidingSpot = reached, NearestMonsterDistance = nearest };

        static NpcBrain Hidden()
        {
            var b = new NpcBrain(Mid);
            b.Tick(0.1f, S(chased: true));
            b.Tick(0.1f, S(chased: true, reached: true));
            return b;
        }

        [Test] public void StartsSeeking() => Assert.AreEqual(NpcState.SeekItem, new NpcBrain(Mid).State);

        [Test]
        public void Danger_WithFreeSpot_Flees()
        {
            var b = new NpcBrain(Mid);
            b.Tick(0.1f, S(chased: true, free: true));
            Assert.AreEqual(NpcState.Flee, b.State);
        }

        [Test]
        public void Danger_NoFreeSpot_GoesBoxed()
        {
            var b = new NpcBrain(Mid);
            b.Tick(0.1f, S(chased: true, free: false));
            Assert.AreEqual(NpcState.Boxed, b.State);
        }

        [Test]
        public void Flee_SpotTakenMeanwhile_GoesBoxed()
        {
            var b = new NpcBrain(Mid);
            b.Tick(0.1f, S(chased: true, free: true));
            b.Tick(0.1f, S(chased: true, free: false));
            Assert.AreEqual(NpcState.Boxed, b.State);
        }

        [Test]
        public void Hide_CalmsDown_ThenSeeks()
        {
            var b = Hidden();
            Assert.AreEqual(NpcState.Hide, b.State);
            b.Tick(1.9f, S());
            Assert.AreEqual(NpcState.Hide, b.State);
            b.Tick(0.11f, S());
            Assert.AreEqual(NpcState.SeekItem, b.State);
        }

        [Test]
        public void Hide_DangerResetsCalmTimer()
        {
            var b = Hidden();
            b.Tick(1.5f, S());
            b.Tick(0.1f, S(chased: true));
            b.Tick(1.5f, S());
            Assert.AreEqual(NpcState.Hide, b.State);
        }

        [Test]
        public void Boxed_CalmsDown_ThenSeeks()
        {
            var b = new NpcBrain(Mid);
            b.Tick(0.1f, S(chased: true, free: false));
            b.Tick(2.01f, S(free: false));
            Assert.AreEqual(NpcState.SeekItem, b.State);
        }

        [Test]
        public void AlertRadius_TriggersWithoutChase()
        {
            var near = new NpcBrain(Mid);
            near.Tick(0.1f, S(nearest: 4.9f));
            Assert.AreEqual(NpcState.Flee, near.State);

            var far = new NpcBrain(Mid);
            far.Tick(0.1f, S(nearest: 5.1f));
            Assert.AreEqual(NpcState.SeekItem, far.State);
        }

        [Test]
        public void Dead_IsFinal()
        {
            var b = new NpcBrain(Mid);
            b.Kill();
            b.Tick(1f, S(chased: true, free: true));
            Assert.AreEqual(NpcState.Dead, b.State);
        }

        [Test]
        public void SkillPresets_MatchDesignValues()
        {
            Assert.AreEqual(3f, NpcSkillData.Low().AlertRadius);
            Assert.AreEqual(5f, NpcSkillData.Mid().AlertRadius);
            Assert.AreEqual(7f, NpcSkillData.High().AlertRadius);
            Assert.AreEqual(2f, NpcSkillData.High().YieldRadius);
        }
    }
}
