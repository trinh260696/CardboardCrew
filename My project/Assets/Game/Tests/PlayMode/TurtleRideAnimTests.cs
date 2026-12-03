using System.Collections;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CardboardCrew.Tests.PlayMode
{
    /// <summary>The turtle shows "idle" when it appears and while still, "run" while the rider moves, "attack" when it leaves.</summary>
    public class TurtleRideAnimTests
    {
        GameObject _rider;

        [TearDown]
        public void TearDown()
        {
            if (_rider != null) Object.Destroy(_rider);
        }

        [UnityTest]
        public IEnumerator Turtle_IdleThenRunThenAttack()
        {
            _rider = new GameObject("Rider");
            var ride = _rider.AddComponent<TurtleRide>();
            ride.Ride(0.6f);
            Assert.AreEqual(TurtleRide.IdleAnim, ride.CurrentAnim, "appears with idle");

            yield return null;
            yield return null;
            Assert.AreEqual(TurtleRide.IdleAnim, ride.CurrentAnim, "standing still stays idle");

            for (int i = 0; i < 5; i++)
            {
                _rider.transform.position += Vector3.right * 0.2f;
                yield return null;
            }
            Assert.AreEqual(TurtleRide.RunAnim, ride.CurrentAnim, "moving plays run");

            float until = Time.realtimeSinceStartup + 2f;
            while (ride.Riding && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsFalse(ride.Riding);
            Assert.AreEqual(TurtleRide.LeaveAnim, ride.CurrentAnim, "leaving plays attack");
        }

        [UnityTest]
        public IEnumerator Turtle_RideAgainWhileLeaving_ShowsIdle()
        {
            _rider = new GameObject("Rider");
            var ride = _rider.AddComponent<TurtleRide>();
            ride.Ride(0.1f);
            float until = Time.realtimeSinceStartup + 2f;
            while (ride.Riding && Time.realtimeSinceStartup < until) yield return null;
            Assert.AreEqual(TurtleRide.LeaveAnim, ride.CurrentAnim);

            ride.Ride(1f);
            Assert.IsTrue(ride.Riding);
            Assert.IsFalse(ride.Leaving);
            Assert.AreEqual(TurtleRide.IdleAnim, ride.CurrentAnim);
            Assert.IsTrue(_rider.transform.Find("TurtleRide").gameObject.activeSelf);
        }
    }
}
