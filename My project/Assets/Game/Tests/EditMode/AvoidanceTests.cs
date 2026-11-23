using CardboardCrew.Core;
using NUnit.Framework;
using UnityEngine;

namespace CardboardCrew.Tests.EditMode
{
    public class AvoidanceTests
    {
        [Test] public void Detour_NoTrapOnPath_Null() => Assert.IsNull(TrapAvoidance.Detour(Vector3.zero, new Vector3(10, 0, 0), new[] { new Vector3(5, 0, 3) }, 0.7f));
        [Test] public void Detour_TrapOnPath_PointBesideIt()
        {
            var d = TrapAvoidance.Detour(Vector3.zero, new Vector3(10, 0, 0), new[] { new Vector3(5, 0, 0.2f) }, 0.7f).Value;
            Assert.AreEqual(5f, d.x, 0.01f); Assert.AreEqual(1.7f, Mathf.Abs(d.z - 0.2f), 0.01f);
        }
        [Test] public void Escape_OutsideRadius_Null() => Assert.IsNull(BombAvoidance.EscapePoint(new Vector3(5, 0, 0), Vector3.zero, 3f));
        [Test] public void Escape_Inside_PointsAway() { var e = BombAvoidance.EscapePoint(new Vector3(1, 0, 0), Vector3.zero, 3f).Value; Assert.AreEqual(4.5f, e.x, 0.01f); Assert.AreEqual(0f, e.z, 0.01f); }
    }
}
