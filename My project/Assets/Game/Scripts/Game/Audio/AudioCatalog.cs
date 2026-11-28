using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Maps sound events and character folders to clips. Built by the editor (AudioCatalogBuilder).</summary>
    public sealed class AudioCatalog : ScriptableObject
    {
        [Serializable] public sealed class EventEntry { public AudioEvent Event; public AudioClip[] Clips; }
        [Serializable] public sealed class VoiceEntry { public string Folder; public AudioClip[] Clips; }

        public List<EventEntry> Events = new List<EventEntry>();
        public List<VoiceEntry> Voices = new List<VoiceEntry>();

        static readonly AudioClip[] None = new AudioClip[0];

        public AudioClip[] ClipsFor(AudioEvent e)
        {
            foreach (var entry in Events)
                if (entry != null && entry.Event == e && entry.Clips != null) return entry.Clips;
            return None;
        }

        public AudioClip[] VoicesFor(string characterFolder)
        {
            if (string.IsNullOrEmpty(characterFolder)) return None;
            foreach (var entry in Voices)
                if (entry != null && entry.Clips != null &&
                    string.Equals(entry.Folder, characterFolder, StringComparison.OrdinalIgnoreCase)) return entry.Clips;
            return None;
        }
    }
}
