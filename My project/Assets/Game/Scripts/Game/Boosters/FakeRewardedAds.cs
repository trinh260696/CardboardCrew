using System;

namespace CardboardCrew.Game
{
    /// <summary>Stand-in for a real ad SDK: always available, finishes at once with <see cref="NextResult"/>.</summary>
    public sealed class FakeRewardedAds : IRewardedAds
    {
        public bool NextResult = true;

        public bool IsAvailable => true;

        public void Show(Action<bool> onDone) => onDone?.Invoke(NextResult);
    }
}
