using System.Collections;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    public class PlatformLocalTests
    {
        TestWorld _world;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            Platform.ResetForTests();
        }

        [TearDown]
        public void TearDown()
        {
            _world?.Dispose();
            _world = null;
            Time.timeScale = 1f;
            Platform.ResetForTests();
        }

        static IEnumerator WaitUntilRealtime(System.Func<bool> cond, float maxSeconds)
        {
            float end = Time.realtimeSinceStartup + maxSeconds;
            while (!cond() && Time.realtimeSinceStartup < end) yield return null;
        }

        [UnityTest]
        public IEnumerator Match_StartAndEnd_SendOneStartOneStop()
        {
            var local = new LocalPlatform();
            Platform.Use(local);
            _world = new TestWorld();
            var match = _world.Match();
            yield return null;
            Assert.AreEqual(1, local.GameplayStartCount);
            Assert.AreEqual(0, local.GameplayStopCount);

            match.OnPlayerCaught();
            yield return WaitUntilRealtime(() => local.GameplayStopCount > 0, 5f);
            Assert.AreEqual(1, local.GameplayStartCount);
            Assert.AreEqual(1, local.GameplayStopCount);
        }

        [UnityTest]
        public IEnumerator LocalPlatform_RewardedFinishes_AfterRealDelay()
        {
            var local = new LocalPlatform();
            Platform.Use(local);
            Time.timeScale = 0f;
            bool started = false, finished = false;
            float t0 = Time.realtimeSinceStartup;
            local.RequestRewarded(() => started = true, e => Assert.Fail("unexpected error " + e), () => finished = true);
            Assert.IsTrue(started);
            Assert.IsFalse(finished);
            yield return WaitUntilRealtime(() => finished, 5f);
            Assert.IsTrue(finished);
            Assert.GreaterOrEqual(Time.realtimeSinceStartup - t0, local.AdSeconds - 0.05f);
        }

        [UnityTest]
        public IEnumerator LocalPlatform_ErrorPath()
        {
            var local = new LocalPlatform { NextAdError = "unfilled" };
            Platform.Use(local);
            string err = null;
            bool started = false, finished = false;
            local.RequestRewarded(() => started = true, e => err = e, () => finished = true);
            yield return WaitUntilRealtime(() => finished, local.AdSeconds + 0.5f);
            Assert.AreEqual("unfilled", err);
            Assert.IsFalse(finished);
            Assert.IsFalse(started);
        }
    }
}
