using System;
using System.Text;

namespace CardboardCrew.Core
{
    /// <summary>
    /// Persistent counts of rewarded boosters (group A) plus a single in-level pickup slot (group B, not saved).
    /// </summary>
    public sealed class BoosterInventory
    {
        readonly int[] _counts = new int[Enum.GetValues(typeof(BoosterKind)).Length];

        public BoosterKind? Slot { get; private set; }

        public event Action Changed;

        public int Count(BoosterKind k) => _counts[(int)k];

        public void Add(BoosterKind k, int n = 1)
        {
            RequireRewarded(k);
            if (n <= 0) throw new ArgumentOutOfRangeException(nameof(n));
            _counts[(int)k] += n;
            Changed?.Invoke();
        }

        public bool TryUse(BoosterKind k)
        {
            RequireRewarded(k);
            if (_counts[(int)k] <= 0) return false;
            _counts[(int)k]--;
            Changed?.Invoke();
            return true;
        }

        public bool TryPickUp(BoosterKind k)
        {
            if (!BoosterCatalog.GoesInSlot(k))
                throw new ArgumentException($"{k} does not go in the pickup slot", nameof(k));
            if (Slot.HasValue) return false;
            Slot = k;
            Changed?.Invoke();
            return true;
        }

        public bool TryUseSlot(out BoosterKind used)
        {
            if (!Slot.HasValue)
            {
                used = default;
                return false;
            }
            used = Slot.Value;
            Slot = null;
            Changed?.Invoke();
            return true;
        }

        public string Serialize()
        {
            var sb = new StringBuilder();
            foreach (var k in BoosterCatalog.RewardedKinds)
            {
                int c = _counts[(int)k];
                if (c <= 0) continue;
                if (sb.Length > 0) sb.Append(';');
                sb.Append(k).Append('=').Append(c);
            }
            return sb.ToString();
        }

        public static BoosterInventory Deserialize(string s)
        {
            var inv = new BoosterInventory();
            if (string.IsNullOrEmpty(s)) return inv;
            var parsed = new int[inv._counts.Length];
            foreach (var part in s.Split(';'))
            {
                var kv = part.Split('=');
                if (kv.Length != 2 ||
                    !Enum.TryParse(kv[0], false, out BoosterKind k) || !Enum.IsDefined(typeof(BoosterKind), k) ||
                    BoosterCatalog.GroupOf(k) != BoosterGroup.Rewarded ||
                    !int.TryParse(kv[1], out int c) || c < 0)
                    return new BoosterInventory();
                parsed[(int)k] = c;
            }
            Array.Copy(parsed, inv._counts, parsed.Length);
            return inv;
        }

        static void RequireRewarded(BoosterKind k)
        {
            if (BoosterCatalog.GroupOf(k) != BoosterGroup.Rewarded)
                throw new ArgumentException($"{k} is a pickup booster, not an inventory booster", nameof(k));
        }
    }
}
