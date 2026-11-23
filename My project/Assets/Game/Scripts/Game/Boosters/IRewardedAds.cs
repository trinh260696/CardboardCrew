using System;

namespace CardboardCrew.Game
{
    public interface IRewardedAds
    {
        bool IsAvailable { get; }
        /// <summary>Shows a rewarded ad; <paramref name="onDone"/>(true) means the player earned the reward.</summary>
        void Show(Action<bool> onDone);
    }
}
