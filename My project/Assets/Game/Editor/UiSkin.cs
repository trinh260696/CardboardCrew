using System.IO;
using UnityEditor;
using UnityEngine;

namespace CardboardCrew.EditorTools
{
    /// <summary>Sprite lookup for the UI image set in Assets/UI (editor-time; the builders bake the sprites into scenes).</summary>
    public static class UiSkin
    {
        public const string Popup = "Popup";
        public const string TitleBox = "Tittle_Box"; // spelled as in the art folder
        public const string Close = "Bt_close";
        public const string Cancel = "Bt_cancel";
        public const string Pause = "Btn_Pause";
        public const string Replay = "bt_replay";
        public const string Setting = "bt_setting";
        public const string Clock = "icon_clock";
        public const string Warning = "warning_icon";
        public const string Ads = "ads_icon";
        public const string Arrow = "icon_arrow";
        public const string Hand = "icon_hand_guide";
        public const string Light = "light";
        public const string LevelComplete = "icon_level_complete";
        public const string ComingSoon = "icon_comingsoon";
        public const string TextBox1 = "text_box1";
        public const string TextBox2 = "text_box2";

        public const string BtnRed = "Button/bt_5";
        public const string BtnYellow = "Button/bt_6";
        public const string BtnGreen = "Button/bt_7";
        public const string BtnBlue = "Button/bt_8";

        public const string LevelLocked = "Select_Level_Button/locked_level";
        public const string LevelPassed = "Select_Level_Button/passed_level";
        public const string LevelSelected = "Select_Level_Button/selected_level";

        public const string MusicOn = "Setting_Button/Bt_music_on";
        public const string MusicOff = "Setting_Button/Bt_music_off";
        public const string SoundOn = "Setting_Button/Bt_sound_on";
        public const string SoundOff = "Setting_Button/Bt_sound_off";

        /// <summary>Sprite for a path relative to Assets/UI without extension, e.g. "Button/bt_7".</summary>
        public static Sprite Get(string relativePath)
        {
            var path = $"{UiImportSetup.UiDir}/{relativePath}.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new FileNotFoundException("UI sprite missing or not imported as Sprite: " + path);
            return sprite;
        }
    }
}
