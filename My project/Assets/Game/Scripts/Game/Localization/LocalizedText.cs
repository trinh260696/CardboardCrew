using UnityEngine;
using UnityEngine.UI;

namespace CardboardCrew.Game
{
    /// <summary>Shows the text for <see cref="Key"/> in the current language and follows language changes.</summary>
    [RequireComponent(typeof(Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        public string Key;

        Text _text;

        void OnEnable()
        {
            Loc.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => Loc.Changed -= Refresh;

        public void Refresh()
        {
            if (string.IsNullOrEmpty(Key)) return;
            if (_text == null) _text = GetComponent<Text>();
            _text.text = Loc.Get(Key);
        }
    }
}
