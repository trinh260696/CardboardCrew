using System;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>An item on the map. Counts once, for whoever touches it first (player or NPC).</summary>
    public sealed class Collectible : MonoBehaviour
    {
        public float PickupRadius = 0.6f;

        public int Id { get; private set; }
        public bool Taken { get; private set; }

        public event Action<Collectible, Hideable> Collected;

        void Awake() => Id = ActorRegistry.NextId();
        void OnEnable() { if (!Taken && !ActorRegistry.Items.Contains(this)) ActorRegistry.Items.Add(this); }
        void OnDisable() => ActorRegistry.Items.Remove(this);

        void Update()
        {
            if (Taken) return;
            var hideables = ActorRegistry.Hideables;
            for (int i = 0; i < hideables.Count; i++)
            {
                var h = hideables[i];
                if (FlatDistance(h.transform.position, transform.position) <= PickupRadius && TryCollect(h)) return;
            }
        }

        public bool TryCollect(Hideable by)
        {
            if (Taken || by == null || by.IsDead || by.InHiding) return false;
            Taken = true;
            ActorRegistry.Items.Remove(this);
            if (MatchController.Instance != null) MatchController.Instance.OnPickup();
            AudioService.Play(AudioEvent.ItemPickup);
            CharacterVoice.Say(by, by.Id);
            Collected?.Invoke(this, by);
            gameObject.SetActive(false);
            return true;
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
