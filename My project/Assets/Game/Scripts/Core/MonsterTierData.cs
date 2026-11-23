using System;

namespace CardboardCrew.Core
{
    /// <summary>Tunable data for one monster intelligence tier (0–7). Fields are public so they serialize in a ScriptableObject.</summary>
    [Serializable]
    public sealed class MonsterTierData
    {
        public int Level;
        public float MoveSpeed;
        public float SightRange;
        public float SightAngleDegrees;
        public float SearchSeconds;
        public bool BlindedByBox;
        public bool LuredByFood;
        public bool AvoidsBombs;
        public bool FooledByTraps;
        public bool SeesThroughHiding;
    }

    /// <summary>Starting values for the 8 tiers described in the design (section 5.4). Speeds and ranges are tuned in playtests.</summary>
    public static class MonsterTierDefaults
    {
        public const int MinLevel = 0;
        public const int MaxLevel = 7;
        const float DefaultSightAngle = 100f;

        //                                      level:   0     1     2     3     4     5     6     7
        static readonly float[] Speeds   =          { 2.0f, 2.4f, 2.8f, 2.0f, 2.0f, 3.2f, 3.2f, 3.2f };
        static readonly float[] Sight    =          { 4f,   4f,   6f,   8f,   8f,   9f,   10f,  10f  };
        static readonly float[] Search   =          { 0f,   2f,   3f,   3f,   4f,   4f,   5f,   6f   };

        public static MonsterTierData For(int level)
        {
            if (level < MinLevel || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
            return new MonsterTierData
            {
                Level = level,
                MoveSpeed = Speeds[level],
                SightRange = Sight[level],
                SightAngleDegrees = DefaultSightAngle,
                SearchSeconds = Search[level],
                BlindedByBox = level <= 6,
                LuredByFood = level <= 3,
                AvoidsBombs = level >= 5,
                FooledByTraps = level <= 6,
                SeesThroughHiding = level >= 6,
            };
        }
    }
}
