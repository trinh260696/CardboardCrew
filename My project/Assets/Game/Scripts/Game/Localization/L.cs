using CardboardCrew.Core;

namespace CardboardCrew.Game
{
    /// <summary>Every text key the game uses. Each one must exist in every Resources/Localization/*.txt (a test checks it).</summary>
    public static class L
    {
        public const string LanguageName = "language.name";
        public const string Loading = "loading";

        public const string MenuPlay = "menu.play";
        public const string MenuSoundOn = "menu.sound_on";
        public const string MenuSoundOff = "menu.sound_off";
        public const string MenuLevels = "menu.levels";

        public const string LevelsTitle = "levels.title";

        public const string SettingsTitle = "settings.title";
        public const string SettingsMusic = "settings.music";
        public const string SettingsSound = "settings.sound";

        public const string TutorialMove = "tutorial.move";

        public const string HudItems = "hud.items";
        public const string HudNpcs = "hud.npcs";
        public const string HudBox = "hud.box";
        public const string HudHide = "hud.hide";

        public const string PauseTitle = "pause.title";
        public const string PauseResume = "pause.resume";
        public const string PauseMenu = "pause.menu";

        public const string ResultWin = "result.win";
        public const string ResultLose = "result.lose";
        public const string ResultNext = "result.next";
        public const string ResultRetry = "result.retry";
        public const string ResultMenu = "result.menu";
        public const string ResultComingSoon = "result.coming_soon";

        public const string BoosterWatchAd = "booster.watch_ad";
        public const string BoosterAdsUnavailable = "booster.ads_unavailable";

        /// <summary>Display name key of a booster, e.g. "booster.SpeedBoost".</summary>
        public static string Booster(BoosterKind kind) => "booster." + kind;
    }
}
