using System.Collections.Generic;

namespace CardboardCrew.Core
{
    /// <summary>Allows an actor's voice line at most once per cooldown (pure; the caller supplies the clock).</summary>
    public sealed class VoiceLimiter
    {
        readonly float _cooldown;
        readonly Dictionary<int, float> _last = new Dictionary<int, float>();

        public VoiceLimiter(float cooldown) => _cooldown = cooldown;

        public bool TryUse(int actorId, float now)
        {
            if (_last.TryGetValue(actorId, out var last) && now - last < _cooldown) return false;
            _last[actorId] = now;
            return true;
        }

        public void Clear() => _last.Clear();
    }
}
