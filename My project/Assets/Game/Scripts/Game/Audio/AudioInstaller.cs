using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Scene component that hands the baked <see cref="AudioCatalog"/> to <see cref="AudioService"/>.</summary>
    public sealed class AudioInstaller : MonoBehaviour
    {
        public AudioCatalog Catalog;

        void Awake() { if (Catalog != null) AudioService.Catalog = Catalog; }
    }
}
