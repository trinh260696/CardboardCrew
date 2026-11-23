using System.Reflection;
using CardboardCrew.Game;
using NUnit.Framework;
using UnityEngine;

namespace CardboardCrew.Tests.EditMode
{
    public class ExecutionOrderTests
    {
        static int OrderOf(System.Type t) => t.GetCustomAttribute<DefaultExecutionOrder>()?.order ?? 0;

        // Finding 2: pickups made this frame must count before the timer is ticked.
        [Test]
        public void MatchController_TicksAfterCollectibles() =>
            Assert.Greater(OrderOf(typeof(MatchController)), OrderOf(typeof(Collectible)));
    }
}
