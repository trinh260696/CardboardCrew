using System;
using UnityEngine;
using UnityEngine.UI;

namespace CardboardCrew.Game
{
    /// <summary>Settings popup: music and sound toggles (sprite swaps) and the language cycle button.</summary>
    public sealed class SettingsPopup : MonoBehaviour
    {
        public GameObject Root;
        public Button MusicButton, SoundButton, LanguageButton, CloseButton;
        public Text LanguageLabel;
        public Sprite MusicOn, MusicOff, SoundOn, SoundOff;

        public event Action Closed;

        bool _wired;

        public bool IsOpen => Root != null && Root.activeSelf;

        void Wire()
        {
            if (_wired) return;
            _wired = true;
            if (MusicButton != null) MusicButton.onClick.AddListener(() =>
            {
                AudioService.SetMusicMuted(!SaveService.Progress.MusicMuted);
                Refresh();
            });
            if (SoundButton != null) SoundButton.onClick.AddListener(() =>
            {
                AudioService.SetSoundMuted(!SaveService.Progress.SoundMuted);
                Refresh();
            });
            if (LanguageButton != null) LanguageButton.onClick.AddListener(Loc.Next);
            if (CloseButton != null) CloseButton.onClick.AddListener(Close);
            Loc.Changed += Refresh;
        }

        void OnDestroy()
        {
            if (_wired) Loc.Changed -= Refresh;
        }

        public void Open()
        {
            Wire();
            Refresh();
            if (Root != null) Root.SetActive(true);
        }

        public void Close()
        {
            if (!IsOpen) return;
            Root.SetActive(false);
            Closed?.Invoke();
        }

        void Refresh()
        {
            var p = SaveService.Progress;
            if (MusicButton != null && MusicButton.image != null) MusicButton.image.sprite = p.MusicMuted ? MusicOff : MusicOn;
            if (SoundButton != null && SoundButton.image != null) SoundButton.image.sprite = p.SoundMuted ? SoundOff : SoundOn;
            if (LanguageLabel != null) LanguageLabel.text = Loc.Get(L.LanguageName);
        }
    }
}
