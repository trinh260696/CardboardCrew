using System;
using System.Linq;
using CardboardCrew.Game;
using NUnit.Framework;

namespace CardboardCrew.Tests.EditMode
{
    public class CrazyAdapterCompileTests
    {
        // The adapter lives in Assembly-CSharp (it needs the SDK), which an asmdef cannot reference: find it by name.
        static Type Find(string name) =>
            AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == name);

        [Test]
        public void CrazyPlatform_ExistsAndImplementsInterface()
        {
            var t = Find("CrazyGamesPlatform");
            Assert.IsNotNull(t, "CrazyGamesPlatform not found");
            Assert.IsTrue(typeof(IGamePlatform).IsAssignableFrom(t));
        }

        [Test]
        public void CrazyStore_ImplementsKeyValueStore()
        {
            var t = Find("CrazyGamesStore");
            Assert.IsNotNull(t);
            Assert.IsTrue(typeof(IKeyValueStore).IsAssignableFrom(t));
        }

        [Test]
        public void Installer_HasTryInstall()
        {
            var t = Find("CrazyPlatformInstaller");
            Assert.IsNotNull(t);
            Assert.IsNotNull(t.GetMethod("TryInstall"));
        }
    }
}
