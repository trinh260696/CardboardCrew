using System;
using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Runs <see cref="MatchRules"/> for the current scene and freezes the game when the match ends.</summary>
    /// <remarks>Runs after other scripts so pickups made this frame count before the timer is ticked.</remarks>
    [DefaultExecutionOrder(100)]
    public sealed class MatchController : MonoBehaviour
    {
        /// <summary>When the player is caught the match is lost at once, but the freeze waits for the death animation.</summary>
        public const float CaughtFreezeDelaySeconds = 1f;

        public static MatchController Instance { get; private set; }

        public LevelDefinition Level;

        public MatchRules Rules { get; private set; }

        public event Action<MatchState> Ended;

        void Awake() => Instance = this;

        void Start()
        {
            if (Rules == null && Level != null) Begin(Level);
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                Platform.Gameplay.Stop();
            }
        }

        public void Begin(LevelDefinition level)
        {
            Level = level;
            Rules = new MatchRules(level.TargetItems, level.TimeLimitSeconds);
            Rules.StateChanged += OnStateChanged;
            Time.timeScale = 1f;
            Platform.Gameplay.Start();
            int items = ActorRegistry.Items.Count;
            if (items > 0 && items < level.TargetItems)
                Debug.LogWarning($"[Match] Only {items} items in scene but target is {level.TargetItems}.");
        }

        void Update() => Rules?.Tick(Time.deltaTime);

        public void OnPickup() => Rules?.RegisterPickup();

        public void OnPlayerCaught() => Rules?.PlayerCaught();

        void OnStateChanged(MatchState state)
        {
            Platform.Gameplay.Stop();
            if (state == MatchState.Lost && Rules.LoseReason == LoseReason.PlayerCaught)
                StartCoroutine(FreezeAfter(CaughtFreezeDelaySeconds, state));
            else
                Freeze(state);
        }

        System.Collections.IEnumerator FreezeAfter(float seconds, MatchState state)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Freeze(state);
        }

        void Freeze(MatchState state)
        {
            Time.timeScale = 0f;
            Ended?.Invoke(state);
        }
    }
}
