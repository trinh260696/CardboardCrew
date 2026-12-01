using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Boot scene: install and init the platform, load the save, then first run goes straight into level 1, otherwise the menu.</summary>
    public sealed class BootController : MonoBehaviour
    {
        /// <summary>How long to wait for the platform before routing anyway (injectable for tests).</summary>
        public float InitTimeoutSeconds = 15f;

        public LevelCatalog Catalog;

        bool _routed;

        void Start()
        {
            if (Catalog != null) GameFlow.Catalog = Catalog;
            Time.timeScale = 1f;
            try { Platform.Installer?.Invoke(); }
            catch (System.Exception e) { Debug.LogException(e); }
            Invoke(nameof(OnInitTimeout), InitTimeoutSeconds); // never hang on a platform that does not answer
            try { Platform.Current.Init(() => Route(false)); }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                Route(false);
            }
        }

        // The SDK stayed silent: the store is still the empty pre-init one, so never treat the player as new.
        void OnInitTimeout() => Route(!Platform.Current.IsReady);

        void Route(bool forceMenu)
        {
            if (_routed) return;
            _routed = true;
            CancelInvoke();
            SaveService.Load();
            Loc.Refresh(); // the saved choice and the platform locale are both known now
            AudioListener.pause = SaveService.Progress.SoundMuted;
            if (!forceMenu && !SaveService.Progress.TutorialSeen) GameFlow.StartLevel(0);
            else GameFlow.GoToMenu();
        }
    }
}
