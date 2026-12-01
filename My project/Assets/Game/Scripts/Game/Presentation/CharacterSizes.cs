using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>
    /// Visual size of the characters. <see cref="Scale"/> is the one knob: every height below (and what is drawn
    /// relative to a body) follows it. Heights are as seen on screen (camera-facing); characters stand upright
    /// (<see cref="Billboard.Upright"/>), so their world height is <see cref="UprightStretch"/> times taller.
    /// Gameplay sizes (NavMesh agent radius, catch distance, monster eye height) deliberately do not follow, so level
    /// balance is unchanged. Scene builders read these when the scenes are rebuilt.
    /// </summary>
    public static class CharacterSizes
    {
        /// <summary>70% of the original look (player 1.6 m, NPC 1.5 m, monster 1.8 m).</summary>
        public const float Scale = 0.7f;

        public const float PlayerHeight = 1.6f * Scale;
        public const float NpcHeight = 1.5f * Scale;
        public const float MonsterHeight = 1.8f * Scale;
        /// <summary>The cardboard box a player or NPC hides under.</summary>
        public const float BoxHeight = 1.2f * Scale;
        /// <summary>How far the rider sits above the ground on the turtle.</summary>
        public const float TurtleBodyLift = 0.5f * Scale;

        /// <summary>Downward pitch of the game camera (CameraFollow offset 0, 9, -7).</summary>
        public const float CameraPitch = 52f;

        /// <summary>World height of an upright character over its on-screen height: 1 / cos(52°) ≈ 1.62.</summary>
        public static readonly float UprightStretch = 1f / Mathf.Cos(CameraPitch * Mathf.Deg2Rad);

        /// <summary>Stun stars ring the top of an (upright) monster's head.</summary>
        public static readonly float StunStarsHeight = MonsterHeight * UprightStretch;
    }
}
