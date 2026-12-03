using System.Collections.Generic;

namespace CardboardCrew.Core
{
    /// <summary>Game-side animation states; each character maps them to its own Spine animation names.</summary>
    public enum AnimKey { Idle, Walk, Run, Scared, Stunned, Attack, Die, Win, Lose, Eat, Ride }

    /// <summary>
    /// Picks the Spine animation to play for a state. The character assets do not all have the same animations
    /// (e.g. Enemy_2 has no "attack", Char_5 has no "die"), so every state has a ranked list of candidates and
    /// falls back to Idle, then to whatever the skeleton has.
    /// </summary>
    public static class AnimationResolver
    {
        public static readonly IReadOnlyDictionary<AnimKey, string[]> DefaultCandidates = new Dictionary<AnimKey, string[]>
        {
            [AnimKey.Idle] = new[] { "idle" },
            [AnimKey.Walk] = new[] { "walk", "walk2", "run" },
            [AnimKey.Run] = new[] { "run", "run2", "run1", "walk" },
            [AnimKey.Scared] = new[] { "run_scare", "scare", "scare2", "shock", "shocked" },
            [AnimKey.Stunned] = new[] { "shocked", "shock", "scare", "burned", "idle" },
            [AnimKey.Attack] = new[] { "attack", "attack1", "attack2", "shock", "angry" },
            [AnimKey.Die] = new[] { "die", "lose", "lose_burned", "cry", "scare" },
            [AnimKey.Win] = new[] { "win", "happy", "vay_tay", "ok" },
            [AnimKey.Lose] = new[] { "lose", "cry", "scare" },
            [AnimKey.Eat] = new[] { "eat", "eat_pho_mai" },
            // Riding the turtle. Only profiles that name a pose use it (char_1: "chi_tay"); others keep run/idle.
            [AnimKey.Ride] = new[] { "ride" },
        };

        public static string Resolve(AnimKey key, IReadOnlyDictionary<AnimKey, string[]> map, ICollection<string> available)
        {
            if (available == null || available.Count == 0) return null;
            var hit = FirstAvailable(key, map, available) ?? FirstAvailable(AnimKey.Idle, map, available);
            if (hit != null) return hit;
            foreach (var name in available) return name;
            return null;
        }

        /// <summary>The first candidate of <paramref name="key"/> the skeleton has, without falling back to other states.</summary>
        public static string ResolveExact(AnimKey key, IReadOnlyDictionary<AnimKey, string[]> map, ICollection<string> available) =>
            available == null ? null : FirstAvailable(key, map, available);

        static string FirstAvailable(AnimKey key, IReadOnlyDictionary<AnimKey, string[]> map, ICollection<string> available)
        {
            if (map == null || !map.TryGetValue(key, out var candidates) || candidates == null) return null;
            foreach (var c in candidates)
                if (available.Contains(c)) return c;
            return null;
        }
    }
}
