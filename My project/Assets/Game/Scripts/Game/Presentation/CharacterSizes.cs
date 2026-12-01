namespace CardboardCrew.Game
{
    /// <summary>
    /// Visual size of the characters. <see cref="Scale"/> is the one knob: every height below (and what is drawn
    /// relative to a body) follows it. Gameplay sizes (NavMesh agent radius, catch distance, monster eye height)
    /// deliberately do not, so level balance is unchanged. Scene builders read these when the scenes are rebuilt.
    /// </summary>
    public static class CharacterSizes
    {
        /// <summary>70% of the original look (player 1.6 m, NPC 1.5 m, monster 1.8 m), so characters sit lower than the walls.</summary>
        public const float Scale = 0.7f;

        public const float PlayerHeight = 1.6f * Scale;
        public const float NpcHeight = 1.5f * Scale;
        public const float MonsterHeight = 1.8f * Scale;
        /// <summary>The cardboard box a player or NPC hides under.</summary>
        public const float BoxHeight = 1.2f * Scale;
        /// <summary>Stun stars spinning above a monster's head.</summary>
        public const float StunStarsHeight = 2.2f * Scale;
        /// <summary>How far the rider sits above the ground on the turtle.</summary>
        public const float TurtleBodyLift = 0.5f * Scale;
    }
}
