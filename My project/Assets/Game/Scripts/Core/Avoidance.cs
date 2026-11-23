using System.Collections.Generic;
using UnityEngine;

namespace CardboardCrew.Core
{
    /// <summary>Pure XZ geometry: detour around traps on a straight path.</summary>
    public static class TrapAvoidance
    {
        public static Vector3? Detour(Vector3 from, Vector3 to, IReadOnlyList<Vector3> traps, float radius)
        {
            if (traps == null) return null;
            var a = new Vector2(from.x, from.z);
            var b = new Vector2(to.x, to.z);
            Vector2 seg = b - a;
            float len2 = seg.sqrMagnitude;
            if (len2 < 1e-8f) return null;

            int best = -1;
            float bestDist = float.MaxValue;
            for (int i = 0; i < traps.Count; i++)
            {
                var c = new Vector2(traps[i].x, traps[i].z);
                float t = Mathf.Clamp01(Vector2.Dot(c - a, seg) / len2);
                if ((a + seg * t - c).magnitude >= radius) continue;
                float d = (c - a).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = i; }
            }
            if (best < 0) return null;

            var center = new Vector2(traps[best].x, traps[best].z);
            Vector2 dir = seg.normalized;
            var right = new Vector2(dir.y, -dir.x);
            float side = Vector2.Dot(right, a - center);
            if (Mathf.Abs(side) < 1e-4f) side = 1f;
            Vector2 p = center + right * Mathf.Sign(side) * (radius + 1f);
            return new Vector3(p.x, from.y, p.y);
        }
    }

    /// <summary>Pure XZ geometry: where a monster should run to leave a bomb's blast radius.</summary>
    public static class BombAvoidance
    {
        public static Vector3? EscapePoint(Vector3 monster, Vector3 bomb, float radius)
        {
            var m = new Vector2(monster.x, monster.z);
            var b = new Vector2(bomb.x, bomb.z);
            Vector2 off = m - b;
            if (off.magnitude > radius + 0.5f) return null;
            Vector2 dir = off.sqrMagnitude < 1e-8f ? Vector2.right : off.normalized;
            Vector2 p = b + dir * (radius + 1.5f);
            return new Vector3(p.x, monster.y, p.y);
        }
    }
}
