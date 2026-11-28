using System;

namespace CardboardCrew.Core
{
    /// <summary>Tracks whether gameplay is active and raises events only on real transitions.</summary>
    public sealed class GameplayTracker
    {
        public bool Playing { get; private set; }
        public event Action Started;
        public event Action Stopped;

        public void Start()
        {
            if (Playing) return;
            Playing = true;
            Started?.Invoke();
        }

        public void Stop()
        {
            if (!Playing) return;
            Playing = false;
            Stopped?.Invoke();
        }
    }
}
