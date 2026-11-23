using System.Collections.Generic;

namespace CardboardCrew.Core
{
    public enum BoosterKind
    {
        SpeedBoost, TimeFreeze, TrapClamp, TrapBat, TrapBow, TrapGarlic, TrapOctopus, MapReveal,
        Turtle, Bomb, Wand, PoisonSmoke, Food
    }

    public enum BoosterGroup { Rewarded, Pickup }

    public static class BoosterCatalog
    {
        static readonly BoosterKind[] Rewarded =
        {
            BoosterKind.SpeedBoost, BoosterKind.TimeFreeze, BoosterKind.TrapClamp, BoosterKind.TrapBat,
            BoosterKind.TrapBow, BoosterKind.TrapGarlic, BoosterKind.TrapOctopus, BoosterKind.MapReveal
        };

        public static IReadOnlyList<BoosterKind> RewardedKinds => Rewarded;

        public static BoosterGroup GroupOf(BoosterKind k)
        {
            switch (k)
            {
                case BoosterKind.Turtle:
                case BoosterKind.Bomb:
                case BoosterKind.Wand:
                case BoosterKind.PoisonSmoke:
                case BoosterKind.Food:
                    return BoosterGroup.Pickup;
                default:
                    return BoosterGroup.Rewarded;
            }
        }

        public static bool GoesInSlot(BoosterKind k) =>
            GroupOf(k) == BoosterGroup.Pickup && k != BoosterKind.Turtle;

        public static bool IsTrap(BoosterKind k) =>
            k == BoosterKind.TrapClamp || k == BoosterKind.TrapBat || k == BoosterKind.TrapBow ||
            k == BoosterKind.TrapGarlic || k == BoosterKind.TrapOctopus;
    }
}
