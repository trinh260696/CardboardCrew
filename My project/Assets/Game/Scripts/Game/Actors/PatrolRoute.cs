using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Waypoints a monster walks in order, looping.</summary>
    public sealed class PatrolRoute : MonoBehaviour
    {
        public Transform[] Points = new Transform[0];
    }
}
