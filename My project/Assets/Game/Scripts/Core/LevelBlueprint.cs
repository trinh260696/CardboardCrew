using System.Collections.Generic;
using UnityEngine;

namespace CardboardCrew.Core
{
    public enum HidingKind { Bush, Crate, Well, Wardrobe }

    public struct SpotDef { public HidingKind Kind; public Vector3 Position; }

    public struct NpcDef { public string Folder; public Vector3 Spawn; }

    /// <summary>A patrolling monster. Route is walked as a loop (last point back to the first).</summary>
    public struct MonsterDef { public string Folder; public int Tier; public Vector3[] Route; }

    public struct PickupDef { public BoosterKind Kind; public Vector3 Position; }

    /// <summary>
    /// Pure-data description of one level. The map is a square ground of <see cref="MapSize"/> metres centred at the
    /// origin; the scene builder adds the perimeter walls. <see cref="Walls"/> are axis-aligned rectangles on the XZ
    /// plane (Rect.x/y = min X/min Z, width/height = size along X/Z).
    /// </summary>
    public sealed class LevelBlueprint
    {
        public int Number;
        public TerrainKind Terrain;
        public float MapSize;
        public float TimeLimitSeconds;
        public int TargetItems;
        public List<Vector3> Items = new List<Vector3>();
        public List<SpotDef> Spots = new List<SpotDef>();
        public List<Rect> Walls = new List<Rect>();
        public Vector3 PlayerSpawn;
        public List<NpcDef> Npcs = new List<NpcDef>();
        /// <summary>"Low" | "Mid" | "High" (see <see cref="NpcSkillData"/>).</summary>
        public string NpcSkill;
        public List<MonsterDef> Monsters = new List<MonsterDef>();
        public List<PickupDef> Pickups = new List<PickupDef>();
    }

    public static class LevelBlueprintRules
    {
        public const int MaxNpcs = 4;
        public const int ExtraItems = 2;
        public const float EdgeMargin = 1f;
        public const float MinSeparation = 1f;
        /// <summary>Walking speed of every level NPC (player is 3.5 m/s); slow enough that helpers cannot hoover the map instantly.</summary>
        public const float NpcSpeed = 2.0f;
        /// <summary>The NPCs alone must need at least this long to collect the target (see <see cref="IdleCollectionSeconds"/>).</summary>
        public const float MinIdleCollectionSeconds = 15f;
        /// <summary>Items, hiding spots and pickups must keep at least this XZ distance from every wall rectangle.</summary>
        public const float MinWallClearance = 0.5f;

        static readonly Dictionary<int, string[]> Tiers = new Dictionary<int, string[]>
        {
            { 0, new[] { "Enemy_2", "Enemy_3" } },
            { 1, new[] { "Enemy_4", "Enemy_5" } },
            { 2, new[] { "Shark" } },
            { 3, new[] { "Snake" } },
            { 4, new[] { "Ca_sau" } },
            { 5, new[] { "Dracula" } },
            { 6, new[] { "Bach_tuoc" } },
            { 7, new[] { "Mad_King" } },
        };

        static readonly string[] NpcFolders = { "Char_2", "Char_3", "Char_4", "Char_5" };
        static readonly string[] Skills = { "Low", "Mid", "High" };

        /// <summary>Monster tier -> allowed character folders (user-approved mapping, plan 4).</summary>
        public static IReadOnlyDictionary<int, string[]> TierFolders => Tiers;

        public static IEnumerable<string> Validate(LevelBlueprint b)
        {
            string L = $"Level {b.Number}";
            var items = b.Items ?? new List<Vector3>();
            var spots = b.Spots ?? new List<SpotDef>();
            var walls = b.Walls ?? new List<Rect>();
            var npcs = b.Npcs ?? new List<NpcDef>();
            var monsters = b.Monsters ?? new List<MonsterDef>();
            var pickups = b.Pickups ?? new List<PickupDef>();

            if (b.MapSize <= 2 * EdgeMargin) yield return $"{L}: map size {b.MapSize} is too small";
            if (b.TimeLimitSeconds <= 0) yield return $"{L}: time limit must be positive";
            if (b.TargetItems < 1) yield return $"{L}: target items must be at least 1";
            if (items.Count == 0) yield return $"{L}: no items placed";
            if (items.Count < b.TargetItems + ExtraItems)
                yield return $"{L}: only {items.Count} items placed, need at least {b.TargetItems + ExtraItems} (target + {ExtraItems})";
            if (System.Array.IndexOf(Skills, b.NpcSkill) < 0) yield return $"{L}: NPC skill '{b.NpcSkill}' is not Low/Mid/High";

            if (npcs.Count > MaxNpcs) yield return $"{L}: NPC count {npcs.Count} is more than {MaxNpcs}";
            foreach (var n in npcs)
                if (System.Array.IndexOf(NpcFolders, n.Folder) < 0)
                    yield return $"{L}: NPC folder '{n.Folder}' is not one of Char_2..Char_5";

            if (monsters.Count == 0) yield return $"{L}: no monsters";
            foreach (var m in monsters)
            {
                if (!Tiers.TryGetValue(m.Tier, out var folders))
                    yield return $"{L}: monster '{m.Folder}' has unknown tier {m.Tier}";
                else if (System.Array.IndexOf(folders, m.Folder) < 0)
                    yield return $"{L}: monster '{m.Folder}' is not a tier {m.Tier} folder ({string.Join(", ", folders)})";
                if (m.Route == null || m.Route.Length < 2)
                    yield return $"{L}: monster '{m.Folder}' route has fewer than 2 points";
            }

            // Every placed point must lie inside the playable square and not inside a wall.
            float limit = b.MapSize / 2f - EdgeMargin;
            foreach (var (label, p) in Points(b, items, spots, npcs, monsters, pickups))
            {
                if (Mathf.Abs(p.x) > limit || Mathf.Abs(p.z) > limit)
                    yield return $"{L}: {label} {p} is outside the map (±{limit})";
                foreach (var w in walls)
                    if (InRect(w, p))
                    {
                        yield return $"{L}: {(label == "player spawn" ? "Player spawn" : label)} {p} is inside wall {w}";
                        break;
                    }
            }

            // Items, hiding spots and pickups keep clear of walls (not jammed against a fence or house).
            foreach (var (label, p) in GameplayPoints(items, spots, pickups))
                foreach (var w in walls)
                {
                    float d = DistanceToRect(w, p);
                    if (d < MinWallClearance)
                    {
                        yield return $"{L}: {label} {p} is {d:F2} m from wall {w} (must not be within {MinWallClearance} m of wall)";
                        break;
                    }
                }

            // Every item must be walkable from the player spawn and from every NPC spawn in the path model.
            if (items.Count > 0)
            {
                var grid = new PathGrid(b);
                var starts = new List<(string, float[])> { ("the player spawn", grid.Distances(b.PlayerSpawn)) };
                foreach (var n in npcs) starts.Add(($"NPC '{n.Folder}' spawn", grid.Distances(n.Spawn)));
                for (int i = 0; i < items.Count; i++)
                    foreach (var (from, field) in starts)
                        if (grid.At(field, items[i]) >= PathGrid.Unreachable)
                        {
                            yield return $"{L}: item #{i} {items[i]} is unreachable from {from}";
                            break;
                        }
            }

            if (items.Count >= b.TargetItems && b.TargetItems >= 1 && npcs.Count > 0)
            {
                float idle = IdleCollectionSeconds(b);
                if (float.IsPositiveInfinity(idle))
                    yield return $"{L}: idle NPCs can never reach {b.TargetItems} items in the path model (unreachable items)";
                else if (idle < MinIdleCollectionSeconds)
                    yield return $"{L}: idle NPCs would collect the target in {idle:F1} s (minimum {MinIdleCollectionSeconds} s): items are too close to the NPC spawns";
            }

            // Items and hiding spots must not overlap each other.
            var placed = new List<(string, Vector3)>();
            for (int i = 0; i < items.Count; i++) placed.Add(($"item #{i}", items[i]));
            for (int i = 0; i < spots.Count; i++) placed.Add(($"spot #{i} ({spots[i].Kind})", spots[i].Position));
            for (int i = 0; i < placed.Count; i++)
                for (int j = i + 1; j < placed.Count; j++)
                    if (FlatDistance(placed[i].Item2, placed[j].Item2) < MinSeparation)
                        yield return $"{L}: {placed[i].Item1} and {placed[j].Item1} are within 1 m";
        }

        static IEnumerable<(string, Vector3)> Points(LevelBlueprint b, List<Vector3> items, List<SpotDef> spots,
            List<NpcDef> npcs, List<MonsterDef> monsters, List<PickupDef> pickups)
        {
            yield return ("player spawn", b.PlayerSpawn);
            for (int i = 0; i < items.Count; i++) yield return ($"item #{i}", items[i]);
            for (int i = 0; i < spots.Count; i++) yield return ($"spot #{i} ({spots[i].Kind})", spots[i].Position);
            foreach (var n in npcs) yield return ($"NPC '{n.Folder}' spawn", n.Spawn);
            foreach (var m in monsters)
                if (m.Route != null)
                    for (int i = 0; i < m.Route.Length; i++) yield return ($"monster '{m.Folder}' route point #{i}", m.Route[i]);
            foreach (var p in pickups) yield return ($"pickup {p.Kind}", p.Position);
        }

        static IEnumerable<(string, Vector3)> GameplayPoints(List<Vector3> items, List<SpotDef> spots, List<PickupDef> pickups)
        {
            for (int i = 0; i < items.Count; i++) yield return ($"item #{i}", items[i]);
            for (int i = 0; i < spots.Count; i++) yield return ($"spot #{i} ({spots[i].Kind})", spots[i].Position);
            foreach (var p in pickups) yield return ($"pickup {p.Kind}", p.Position);
        }

        /// <summary>XZ distance from a point to an axis-aligned XZ rectangle (0 inside).</summary>
        public static float DistanceToRect(Rect r, Vector3 p)
        {
            float dx = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax);
            float dz = Mathf.Max(r.yMin - p.z, 0f, p.z - r.yMax);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        const float GridCell = 0.5f;
        const float AgentRadius = 0.5f;
        const float PickupReach = 0.6f;

        /// <summary>
        /// Optimistic model of the NPCs collecting alone: each NPC repeatedly walks (shortest path around walls, no monsters, no
        /// fleeing) to the nearest remaining item at <see cref="NpcSpeed"/>, stopping <see cref="PickupReach"/> short.
        /// Returns the time at which the target count is reached, or +Infinity when it cannot be reached (no NPCs, too few
        /// items, or items unreachable in the model); <see cref="Validate"/> reports those cases as errors.
        /// </summary>
        public static float IdleCollectionSeconds(LevelBlueprint b)
        {
            if (b.Npcs == null || b.Npcs.Count == 0) return float.PositiveInfinity;
            var grid = new PathGrid(b);
            var remaining = new List<Vector3>(b.Items);
            var pos = new List<Vector3>();
            foreach (var n in b.Npcs) pos.Add(n.Spawn);
            var fields = new Dictionary<Vector3, float[]>();
            float[] Field(Vector3 p)
            {
                if (!fields.TryGetValue(p, out var f)) fields[p] = f = grid.Distances(p);
                return f;
            }
            var clock = new float[pos.Count];
            float last = 0f;
            for (int collected = 0; collected < b.TargetItems; collected++)
            {
                if (remaining.Count == 0) return float.PositiveInfinity;
                int who = 0;
                for (int i = 1; i < clock.Length; i++) if (clock[i] < clock[who]) who = i;
                var field = Field(pos[who]);
                int pick = 0;
                float best = grid.At(field, remaining[0]);
                for (int j = 1; j < remaining.Count; j++)
                {
                    float d = grid.At(field, remaining[j]);
                    if (d < best) { best = d; pick = j; }
                }
                if (best >= PathGrid.Unreachable) return float.PositiveInfinity;
                clock[who] += Mathf.Max(0f, best - PickupReach) / NpcSpeed;
                pos[who] = remaining[pick];
                remaining.RemoveAt(pick);
                last = Mathf.Max(last, clock[who]);
            }
            return last;
        }

        /// <summary>Coarse walkability grid (agent radius already subtracted) with Dijkstra distance fields.</summary>
        sealed class PathGrid
        {
            public const float Unreachable = 1e8f;
            readonly int _n;
            readonly float _half;
            readonly bool[] _blocked;

            public PathGrid(LevelBlueprint b)
            {
                _n = Mathf.Max(1, Mathf.RoundToInt(b.MapSize / GridCell));
                _half = b.MapSize / 2f;
                _blocked = new bool[_n * _n];
                for (int i = 0; i < _n; i++)
                    for (int j = 0; j < _n; j++)
                    {
                        float x = -_half + (i + 0.5f) * GridCell, z = -_half + (j + 0.5f) * GridCell;
                        bool blocked = Mathf.Abs(x) > _half - 0.25f - AgentRadius || Mathf.Abs(z) > _half - 0.25f - AgentRadius;
                        if (!blocked && b.Walls != null)
                            foreach (var w in b.Walls)
                                if (x >= w.xMin - AgentRadius && x <= w.xMax + AgentRadius && z >= w.yMin - AgentRadius && z <= w.yMax + AgentRadius)
                                { blocked = true; break; }
                        _blocked[i * _n + j] = blocked;
                    }
            }

            int Cell(Vector3 p)
            {
                int i = Mathf.Clamp((int)((p.x + _half) / GridCell), 0, _n - 1);
                int j = Mathf.Clamp((int)((p.z + _half) / GridCell), 0, _n - 1);
                if (!_blocked[i * _n + j]) return i * _n + j;
                int best = i * _n + j, bestD = int.MaxValue;
                for (int di = -3; di <= 3; di++)
                    for (int dj = -3; dj <= 3; dj++)
                    {
                        int a = i + di, c = j + dj;
                        if (a < 0 || c < 0 || a >= _n || c >= _n || _blocked[a * _n + c]) continue;
                        int d = di * di + dj * dj;
                        if (d < bestD) { bestD = d; best = a * _n + c; }
                    }
                return best;
            }

            public float At(float[] field, Vector3 p) => field[Cell(p)];

            public float[] Distances(Vector3 from)
            {
                var dist = new float[_n * _n];
                for (int k = 0; k < dist.Length; k++) dist[k] = Unreachable;
                int start = Cell(from);
                dist[start] = 0f;
                var open = new List<(float, int)> { (0f, start) };
                while (open.Count > 0)
                {
                    int bi = 0;
                    for (int k = 1; k < open.Count; k++) if (open[k].Item1 < open[bi].Item1) bi = k;
                    var (d, cell) = open[bi];
                    open.RemoveAt(bi);
                    if (d > dist[cell]) continue;
                    int ci = cell / _n, cj = cell % _n;
                    for (int di = -1; di <= 1; di++)
                        for (int dj = -1; dj <= 1; dj++)
                        {
                            if (di == 0 && dj == 0) continue;
                            int a = ci + di, c = cj + dj;
                            if (a < 0 || c < 0 || a >= _n || c >= _n || _blocked[a * _n + c]) continue;
                            if (di != 0 && dj != 0 && (_blocked[(ci + di) * _n + cj] || _blocked[ci * _n + cj + dj])) continue;
                            float nd = d + GridCell * (di != 0 && dj != 0 ? 1.4142f : 1f);
                            int idx = a * _n + c;
                            if (nd < dist[idx]) { dist[idx] = nd; open.Add((nd, idx)); }
                        }
                }
                return dist;
            }
        }

        /// <summary>True when the XZ projection of <paramref name="p"/> lies inside the XZ rectangle (edges included).</summary>
        public static bool InRect(Rect r, Vector3 p) =>
            p.x >= r.xMin && p.x <= r.xMax && p.z >= r.yMin && p.z <= r.yMax;

        /// <summary>Distance on the XZ plane (height ignored).</summary>
        public static float FlatDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        /// <summary>XZ distance from a point to the segment a-b.</summary>
        public static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = new Vector2(b.x - a.x, b.z - a.z);
            var ap = new Vector2(p.x - a.x, p.z - a.z);
            float l2 = ab.sqrMagnitude;
            float t = l2 > 0f ? Mathf.Clamp01(Vector2.Dot(ap, ab) / l2) : 0f;
            return (ap - ab * t).magnitude;
        }

        /// <summary>XZ distance from a point to a patrol loop (segments between consecutive points plus last -> first).</summary>
        public static float DistanceToRoute(Vector3 p, IReadOnlyList<Vector3> route)
        {
            if (route == null || route.Count == 0) return float.PositiveInfinity;
            if (route.Count == 1) return FlatDistance(p, route[0]);
            float best = float.PositiveInfinity;
            for (int i = 0; i < route.Count; i++)
                best = Mathf.Min(best, DistanceToSegment(p, route[i], route[(i + 1) % route.Count]));
            return best;
        }
    }
}
