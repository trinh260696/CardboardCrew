using System;
using CardboardCrew.Core;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Runs <see cref="MatchRules"/> for the current scene and freezes the game when the match ends.</summary>
    public sealed class MatchController : MonoBehaviour
    {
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
            if (Instance == this) Instance = null;
        }

        public void Begin(LevelDefinition level)
        {
            Level = level;
            Rules = new MatchRules(level.TargetItems, level.TimeLimitSeconds);
            Rules.StateChanged += OnStateChanged;
            Time.timeScale = 1f;
            int items = ActorRegistry.Items.Count;
            if (items > 0 && items < level.TargetItems)
                Debug.LogWarning($"[Match] Only {items} items in scene but target is {level.TargetItems}.");
        }

        void Update() => Rules?.Tick(Time.deltaTime);

        public void OnPickup() => Rules?.RegisterPickup();

        public void OnPlayerCaught() => Rules?.PlayerCaught();

        void OnStateChanged(MatchState state)
        {
            Time.timeScale = 0f;
            Ended?.Invoke(state);
        }
    }
}
