using CardboardCrew.Core;
using NUnit.Framework;

namespace CardboardCrew.Tests.EditMode
{
    public class SmokeTests
    {
        [Test]
        public void CoreAssemblyLoads()
        {
            Assert.IsNotNull(typeof(MatchRules));
        }
    }
}
