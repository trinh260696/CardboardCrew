namespace CardboardCrew.Game
{
    /// <summary>Sound events. Events without a clip in the <see cref="AudioCatalog"/> are silent.</summary>
    public enum AudioEvent
    {
        PlayerVoice, NpcVoice, MonsterAlert, MonsterStunned, TrapClampHit, TrapClampClose, BombExplode, Win, Lose,
        ItemPickup, BoxToggle, MonsterAttack, NpcDie, PlayerDie, BowShoot, GarlicSmoke, BatAttack, OctopusAttack,
        TurtleRide, SpeedBoost, TimeFreeze, WandCast, PoisonSmoke, FoodDrop, TimeWarning, UiClick, AdReward,
        MusicMenu, MusicLevel,
    }
}
