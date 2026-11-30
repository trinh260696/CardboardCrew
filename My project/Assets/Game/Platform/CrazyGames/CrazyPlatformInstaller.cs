using CrazyGames;
using UnityEngine;

namespace CardboardCrew.Game
{
    public static class CrazyPlatformInstaller
    {
        /// <summary>Installs the CrazyGames platform when the SDK is available (Editor, CrazyGames, localhost) or the URL says so.</summary>
        public static bool TryInstall()
        {
            var url = Application.absoluteURL;
            if (!CrazySDK.IsAvailable && !(!string.IsNullOrEmpty(url) && url.Contains("isCrazyGames=true"))) return false;
            Platform.Use(new CrazyGamesPlatform());
            Loc.LocaleSource = SdkLocale;
            return true;
        }

        /// <summary>CrazyGames asks games to pick the language from systemInfo.locale; null (= English) until the SDK is ready.</summary>
        static string SdkLocale()
        {
            try { return CrazySDK.IsInitialized ? CrazySDK.User.SystemInfo?.locale : null; }
            catch (System.Exception e) { Debug.LogException(e); return null; }
        }

        // Only assigns the delegate; the SDK is not touched here (it uses its own BeforeSceneLoad for sitelock).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Platform.Installer = TryInstall;
    }
}
