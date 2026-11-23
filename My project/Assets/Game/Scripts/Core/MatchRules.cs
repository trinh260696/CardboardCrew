using System;

namespace CardboardCrew.Core
{
    public enum MatchState { Playing, Won, Lost }

    public enum LoseReason { None, TimeUp, PlayerCaught }

    /// <summary>
    /// Rules of one level: a countdown and a shared item counter (player + NPCs).
    /// Win when the counter reaches the target; lose when time runs out or the player is caught.
    /// Once the match has ended every further call is ignored.
    /// </summary>
    public sealed class MatchRules
    {
        public MatchRules(int targetItems, float timeLimitSeconds)
        {
            if (targetItems <= 0) throw new ArgumentOutOfRangeException(nameof(targetItems));
            if (timeLimitSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(timeLimitSeconds));
            TargetItems = targetItems;
            TimeLeft = timeLimitSeconds;
        }

        public int TargetItems { get; }
        public int Collected { get; private set; }
        public float TimeLeft { get; private set; }
        public float FrozenSecondsLeft { get; private set; }
        public MatchState State { get; private set; } = MatchState.Playing;
        public LoseReason LoseReason { get; private set; } = LoseReason.None;

        public event Action<MatchState> StateChanged;

        public void RegisterPickup()
        {
            if (State != MatchState.Playing) return;
            Collected++;
            if (Collected >= TargetItems) End(MatchState.Won, LoseReason.None);
        }

        public void Tick(float deltaSeconds)
        {
            if (State != MatchState.Playing) return;
            if (FrozenSecondsLeft > 0f)
            {
                float used = Math.Min(FrozenSecondsLeft, deltaSeconds);
                FrozenSecondsLeft -= used;
                deltaSeconds -= used;
                if (deltaSeconds <= 0f) return;
            }
            TimeLeft = Math.Max(0f, TimeLeft - deltaSeconds);
            if (TimeLeft <= 0f) End(MatchState.Lost, LoseReason.TimeUp);
        }

        public void FreezeTimer(float seconds)
        {
            if (State != MatchState.Playing || seconds <= 0f) return;
            FrozenSecondsLeft += seconds;
        }

        public void PlayerCaught()
        {
            if (State != MatchState.Playing) return;
            End(MatchState.Lost, LoseReason.PlayerCaught);
        }

        void End(MatchState state, LoseReason reason)
        {
            State = state;
            LoseReason = reason;
            StateChanged?.Invoke(state);
        }
    }
}
