using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Marks which character folder (Assets/MyAsset/Folder) supplies this body's voice lines.</summary>
    public sealed class CharacterVoice : MonoBehaviour
    {
        public string Folder;

        /// <summary>Plays a voice line for <paramref name="actor"/> if it has a <see cref="CharacterVoice"/> (rate limited).</summary>
        public static void Say(Component actor, int actorId)
        {
            if (actor == null) return;
            var v = actor.GetComponent<CharacterVoice>();
            if (v != null) AudioService.Voice(v.Folder, actorId);
        }
    }
}
