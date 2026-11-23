using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>A bush, crate, well or wardrobe that holds one player or NPC.</summary>
    public sealed class HidingSpot : MonoBehaviour
    {
        /// <summary>How close the player must stand to use the spot.</summary>
        public float UseRadius = 1.2f;

        Hideable _occupant;

        public bool IsFree => _occupant == null;
        public Vector3 EntryPoint => transform.position;

        void OnEnable() { if (!ActorRegistry.Spots.Contains(this)) ActorRegistry.Spots.Add(this); }
        void OnDisable() => ActorRegistry.Spots.Remove(this);

        public bool TryOccupy(Hideable h)
        {
            if (h == null || !IsFree) return false;
            _occupant = h;
            return true;
        }

        public void Release(Hideable h)
        {
            if (_occupant == h) _occupant = null;
        }
    }
}
