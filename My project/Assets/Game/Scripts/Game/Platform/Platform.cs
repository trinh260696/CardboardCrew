using System;
using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Static access point to the active <see cref="IGamePlatform"/>.</summary>
    public static class Platform
    {
        /// <summary>Assigned by the SDK bootstrap; returns true when it installed a real platform. Null = keep Local.</summary>
        public static Func<bool> Installer;

        public static IGamePlatform Current { get; private set; } = new LocalPlatform();
        public static GameplayTracker Gameplay { get; private set; } = NewTracker();

        public static void Use(IGamePlatform p)
        {
            Current = p ?? new LocalPlatform();
            SaveService.Invalidate();
            AdService.OnPlatformChanged();
        }

        static GameplayTracker NewTracker()
        {
            var t = new GameplayTracker();
            t.Started += () => Current.GameplayStart();
            t.Stopped += () => Current.GameplayStop();
            return t;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnLoad() => ResetForTests();

        /// <summary>Back to a fresh LocalPlatform and tracker (also used by tests).</summary>
        public static void ResetForTests()
        {
            (Current as LocalPlatform)?.Dispose();
            Current = new LocalPlatform();
            SaveService.Invalidate();
            Gameplay = NewTracker();
            AdService.OnPlatformChanged();
        }
    }
}
