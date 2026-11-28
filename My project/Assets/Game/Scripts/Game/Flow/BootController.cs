using UnityEngine;

namespace CardboardCrew.Game
{
    /// <summary>Boot scene: install and init the platform, load the save, then first run goes straight into level 1, otherwise the menu.</summary>
    public sealed class BootController : MonoBehaviour
    {
        const float InitTimeoutSeconds = 15f;

        public LevelCatalog Catalog;

        bool _routed;

        void Start()
        {
            if (Catalog != null) GameFlow.Catalog = Catalog;
            Time.timeScale = 1f;
            try { Platform.Installer?.Invoke(); }
            catch (System.Exception e) { Debug.LogException(e); }
            Invoke(nameof(Route), InitTimeoutSeconds); // never hang on a platform that does not answer
            try { Platform.Current.Init(Route); }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                Route();
            }
        }

        void Route()
        {
            if (_routed) return;
            _routed = true;
            CancelInvoke();
            SaveService.Load();
            AudioListener.pause = SaveService.Progress.Muted;
            if (!SaveService.Progress.TutorialSeen) GameFlow.StartLevel(0);
            else GameFlow.GoToMenu();
        }
    }
}
