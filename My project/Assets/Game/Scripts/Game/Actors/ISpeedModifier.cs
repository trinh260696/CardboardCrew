namespace CardboardCrew.Game
{
    /// <summary>A component on the player that scales movement speed (1 = no change).</summary>
    public interface ISpeedModifier
    {
        float SpeedMultiplier { get; }
    }
}
