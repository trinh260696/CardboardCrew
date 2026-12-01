# Cardboard Crew — Kế hoạch 5: Reskin UI theo bộ ảnh `Assets/UI` + nhạc nền

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Toàn bộ UI (Menu, popup Chọn level, popup Setting, HUD, Tạm dừng, Kết quả) dùng bộ ảnh trong `Assets/UI`; nhạc và tiếng hiệu ứng bật/tắt riêng; có nhạc nền menu và trong màn.

**Architecture:** UI vẫn được **sinh bằng code** trong `FlowSceneBuilder` / `LevelSceneKit`; thêm `UiImportSetup` (import + 9-slice), `UiSkin` (tra sprite) và `UiKit` (widget popup / nút icon). Logic runtime mới nằm trong các MonoBehaviour nhỏ (`SettingsPopup`, `LevelSelectPopup`, `MusicPlayer`, `MusicCue`, `UiSpin`, `TutorialHand`). `AudioListener.pause` từ nay chỉ dành cho quảng cáo; mute của người chơi là hai cờ trong `ProgressData` v2.

**Tech Stack:** như Kế hoạch 1–4 (Unity 6000.3.28f1, URP, uGUI + `UnityEngine.UI.Text`, Input System, CrazyGames SDK, NUnit EditMode/PlayMode).

**Spec:** `docs/superpowers/specs/2026-12-01-ui-reskin-design.md` (đọc cùng kế hoạch này).

## Global Constraints

- Ràng buộc chung Kế hoạch 1–4 vẫn giữ: Unity `D:/Unity3D/6000.3.28f1/Editor/Unity.exe`; không sửa *nội dung* file có sẵn trong `Assets/MyAsset`, `Assets/Spine*`, `Assets/Audio`, `Assets/CrazySDK` (được **thêm** file mới vào `Assets/Audio/Music/`); không commit `ProjectSettings/ProjectSettings.asset`; test chạy Boot phải đặt `Platform.Installer = null`.
- **Không sửa ảnh trong `Assets/UI`**, chỉ tạo/sửa file `.meta` của chúng (bằng `UiImportSetup`).
- **Chỉ màn ngang**, canvas tham chiếu 1920×1080, `matchWidthOrHeight = 0.5` (giữ nguyên). Không làm safe area / màn dọc.
- Giữ uGUI + `Text` + font `Assets/Game/Fonts/Roboto-Bold.ttf`; mọi chữ hiển thị qua `L` / `Loc` (en + vi).
- **Gán ảnh (spec 6.3):** Play/Next/Resume = `Button/bt_7`; Retry (popup Thua) = `bt_6`; Menu = `bt_5`; Levels, Ngôn ngữ, Box, Hide, nút booster = `bt_8`. Popup = `Popup` + `Tittle_Box` (+ `Bt_close` nếu có đóng). Ô level = `Select_Level_Button/{locked,passed,selected}_level`. Setting = `Setting_Button/Bt_{music,sound}_{on,off}`.
- **Nhạc:** `D:\MyProject\SVN\CatRescue1\CatRescue\Assets\Export\bg\bg_ingame1.mp3` → `Assets/Audio/Music/music_level.mp3`; `...\fx_menu1.mp3` → `Assets/Audio/Music/music_menu.mp3`.
- Ngưỡng cảnh báo giờ: **10 giây**.
- Mọi scene được dựng lại bằng `-executeMethod CardboardCrew.EditorTools.RebuildAllScenes.Run -quit` sau khi đổi builder; scene đã dựng được commit cùng task.

**Lệnh chạy test** (Unity Editor phải **đóng** dự án khi chạy batchmode):
```bash
"D:/Unity3D/6000.3.28f1/Editor/Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/editmode.xml -logFile Logs/editmode.log
```
PlayMode: thay `EditMode` bằng `PlayMode`. Lọc: `-testFilter <TênLớpTest>`. Thành công = mã thoát `0` và XML có `result="Passed"`; lỗi biên dịch → `error CS` trong log.

## Review Focus

1. **Người chơi bản cũ đã tắt tiếng** (`{"Version":1,"Muted":true}`) → sau cập nhật cả nhạc lẫn tiếng vẫn tắt. Test: Task 1 `FromJson_V1Muted_MigratesToBothMuted`.
2. **Đổi mute khi đang quảng cáo** → sau quảng cáo `AudioListener.pause == false`, nhạc theo cờ mới, không bị kẹt im. Test: Task 2 `MusicMutedDuringAd_ListenerResumes_MusicStaysSilent`.
3. **Cloud save đến muộn** sau khi người chơi đã đổi một trong hai cờ → giữ cờ đã đổi, cờ kia lấy từ cloud. Test: Task 1 `Merge_KeepsOnlyTheFlagChangedThisSession`.
4. **Thắng màn cuối** → không có Next, hiện Coming soon; **thắng hết 10 màn** → popup Chọn level hiện cả 10 ô "passed". Test: Task 7 `Win_LastLevel_ShowsComingSoon_NoNext`; Task 4 `StateOf_AllCleared_EveryLevelPassed`.
5. **Esc / mở Setting trong lúc Tạm dừng** → đóng Setting quay về Tạm dừng, thời gian vẫn đứng; Esc lần nữa mới Resume. Test: Task 7 `Pause_SettingsOpen_EscClosesSettingsOnly`.

---

## Cấu trúc file

```
Assets/Game/
  Editor/
    UiImportSetup.cs        (mới)  import Sprite + 9-slice cho Assets/UI
    UiSkin.cs               (mới)  đường dẫn + nạp sprite theo tên
    UiKit.cs                (mới)  IconButton, SkinnedButton, Popup (dựng widget)
    LevelSceneKit.cs        (sửa)  HUD / Pause / Result / BoosterBar dùng UiKit; AudioInstaller(music)
    FlowSceneBuilder.cs     (sửa)  Menu mới + 2 popup + MusicCue
    AudioCatalogBuilder.cs  (sửa)  thêm 2 event nhạc
    RebuildAllScenes.cs     (sửa)  gọi UiImportSetup.Apply + AudioImportSetup.Apply trước
  Scripts/Core/
    ProgressData.cs         (sửa)  v2: MusicMuted, SoundMuted, di trú
    LevelSelect.cs          (mới)  LevelCellState StateOf(index, highest)
  Scripts/Game/
    Audio/MusicPlayer.cs    (mới)  nguồn nhạc loop duy nhất
    Audio/MusicCue.cs       (mới)  component scene: phát bài của scene
    Audio/AudioService.cs   (sửa)  SetMusicMuted / SetSoundMuted
    Platform/AdService.cs   (sửa)  listener chỉ cho quảng cáo
    Platform/SaveService.cs (sửa)  merge + reload theo 2 cờ
    Flow/SettingsPopup.cs   (mới)
    Flow/LevelSelectPopup.cs(mới)
    Flow/MenuController.cs  (sửa)
    Flow/PauseMenu.cs       (sửa)
    Flow/ResultPanel.cs     (sửa)
    Flow/BootController.cs  (sửa)  bỏ AudioListener.pause = Muted
    Presentation/Hud.cs     (sửa)  cảnh báo giờ
    Presentation/BoosterBar.cs (sửa) ads_icon
    Presentation/UiSpin.cs  (mới)
    Presentation/TutorialHand.cs (mới)
    Localization/L.cs + Resources/Localization/{en,vi}.txt (sửa)
Assets/Audio/Music/music_level.mp3, music_menu.mp3 (mới)
```

---

### Task 1: ProgressData v2 và gộp cloud theo hai cờ

**Files:**
- Modify: `Assets/Game/Scripts/Core/ProgressData.cs`, `Assets/Game/Scripts/Game/Platform/SaveService.cs`
- Test: `Assets/Game/Tests/EditMode/ProgressDataTests.cs`, `Assets/Game/Tests/EditMode/CrazyAdapterBehaviourTests.cs` (cập nhật các assert `Muted`)

**Interfaces:**
- Produces: `ProgressData.Version` (mặc định `2`), `bool MusicMuted`, `bool SoundMuted`, `bool Muted` (giữ, chỉ để đọc dữ liệu cũ, `[Obsolete]` không cần); `SaveService.NoteMusicMutedChanged()`, `SaveService.NoteSoundMutedChanged()` (thay `NoteMutedChanged`).

- [ ] **Step 1: Viết test hỏng** trong `ProgressDataTests`:
  - `FromJson_V1Muted_MigratesToBothMuted`: `FromJson("{\"Version\":1,\"Muted\":true}")` → `MusicMuted && SoundMuted`, `Version == 2`.
  - `FromJson_V1Unmuted_BothOn`: `{"Version":1,"Muted":false}` → cả hai `false`.
  - `FromJson_NoVersion_TreatedAsV1`: `{"Muted":true}` → cả hai `true`, `Version == 2` (thay test cũ `Progress_MissingFields_Default`: giữ các assert HighestUnlockedLevel 0, TutorialSeen false).
  - `FromJson_V2_KeepsFlagsIndependent`: `new ProgressData{MusicMuted=true,SoundMuted=false}` round-trip → giữ nguyên.
  - `FromJson_Empty_DefaultsV2Unmuted`: `""` → Version 2, cả hai `false`.
  Trong `CrazyAdapterBehaviourTests` thêm `Merge_KeepsOnlyTheFlagChangedThisSession`: cloud `{MusicMuted=true,SoundMuted=true}`, local `{false,false}`, gọi `NoteSoundMutedChanged()` rồi `Merge` → `MusicMuted == true` (từ cloud), `SoundMuted == false` (local). Sửa 2 test cũ dùng `Muted` sang `SoundMuted`/`MusicMuted`.
- [ ] **Step 2:** Chạy `-testFilter ProgressDataTests;CrazyAdapterBehaviourTests` → FAIL (lỗi biên dịch `MusicMuted`).
- [ ] **Step 3: Cài đặt.** `FromJson`: tạo `new ProgressData { Version = 0 }` trước `FromJsonOverwrite` khi json không rỗng; nếu `Version < 2` thì `MusicMuted = SoundMuted = Muted; Version = 2`. `SaveService`: thay `_mutedChanged` bằng `_musicChanged`, `_soundChanged`; `Merge` lấy từng cờ từ cloud khi cờ đó chưa đổi trong phiên; `ResetForTests` xóa cả hai. Phần `Reload()` đụng `AudioListener` để Task 2 sửa — tạm thời tham chiếu `Progress.SoundMuted` để biên dịch được.
- [ ] **Step 4:** Chạy lại → PASS.
- [ ] **Step 5: Commit** `feat: progress v2 with separate music and sound mute, migrated from v1`.

### Task 2: Tách nhạc / tiếng, MusicPlayer và file nhạc

**Files:**
- Create: `Assets/Game/Scripts/Game/Audio/MusicPlayer.cs`, `Assets/Game/Scripts/Game/Audio/MusicCue.cs`, `Assets/Audio/Music/music_level.mp3`, `Assets/Audio/Music/music_menu.mp3`
- Modify: `Audio/AudioService.cs`, `Platform/AdService.cs`, `Platform/SaveService.cs` (`Reload`), `Flow/BootController.cs`, `Flow/MenuController.cs` (tạm), `Editor/AudioCatalogBuilder.cs`, `Editor/LevelSceneKit.cs` (`AudioInstaller`), `Editor/RebuildAllScenes.cs`
- Test: `Tests/PlayMode/AudioServiceTests.cs`, `Tests/PlayMode/AdServiceTests.cs`, `Tests/PlayMode/GameFlowTests.cs` (`Menu_SoundToggle_...`), `Tests/PlayMode/FinalFixTests.cs`, mới `Tests/PlayMode/MusicPlayerTests.cs`, `Tests/EditMode/AudioCatalogTests.cs`

**Interfaces:**
- Consumes: Task 1 `ProgressData.MusicMuted/SoundMuted`, `SaveService.NoteMusicMutedChanged/NoteSoundMutedChanged`.
- Produces:
  - `AudioService.SetMusicMuted(bool)`, `AudioService.SetSoundMuted(bool)` (lưu + note + `SaveProgress` + `MusicPlayer.ApplyMute()`); `SetMuted` bị xóa.
  - `static class MusicPlayer`: `void Play(AudioEvent track)`, `void ApplyMute()`, `AudioEvent? CurrentTrack {get;}`, `float Volume {get;}` (test hook: 0 khi MusicMuted), `int StartCount {get;}` (test hook: số lần thật sự bắt đầu một bài), `void ResetForTests()`.
  - `sealed class MusicCue : MonoBehaviour { public AudioEvent Track; }` — `Start()` gọi `MusicPlayer.Play(Track)`.
  - `LevelSceneKit.AudioInstaller(AudioEvent music)` — tạo installer và gắn `MusicCue` với `Track = music`.

- [ ] **Step 1: Viết test hỏng.**
  - `MusicPlayerTests.Play_SameTrackTwice_StartsOnce`: catalog có clip giả cho `MusicMenu` → `Play(MusicMenu)` ×2 → `StartCount == 1`, `CurrentTrack == MusicMenu`.
  - `Play_OtherTrack_Switches`: `Play(MusicMenu)` rồi `Play(MusicLevel)` → `StartCount == 2`, `CurrentTrack == MusicLevel`.
  - `MusicMuted_VolumeZero_SoundUnaffected`: `SetMusicMuted(true)` → `MusicPlayer.Volume == 0`; `AudioService.Play(Win)` vẫn `StartedCount` tăng (clip giả).
  - `SoundMuted_DropsEffects_MusicPlays`: `SetSoundMuted(true)` → `Play(Win)` không tăng `StartedCount`; `MusicPlayer.Volume > 0`.
  - `MusicMutedDuringAd_ListenerResumes_MusicStaysSilent` (AdServiceTests, dùng `ManualAdPlatform`): bắt đầu rewarded, `started` → `AudioListener.pause == true`; `SetMusicMuted(true)`; `finished` → `AudioListener.pause == false`, `MusicPlayer.Volume == 0`.
  - `Ad_PlayerUnmuted_ListenerPausedOnlyWhileAdRuns`: listener `false` trước, `true` khi chạy, `false` sau.
  - `AudioCatalogTests.Catalog_HasBothMusicTracks`: catalog asset có clip cho `MusicMenu` và `MusicLevel`.
  - Sửa các test cũ: thay `SetMuted(x)` → `SetSoundMuted(x)`; bỏ assert `AudioListener.pause == muted` ngoài quảng cáo (nay luôn `false`); `GameFlowTests.Menu_SoundToggle_...` tạm assert cả hai cờ đổi theo (MenuController tạm bật/tắt cả hai — Task 6 thay bằng popup Setting).
- [ ] **Step 2:** Chạy `-testFilter MusicPlayerTests;AudioServiceTests;AdServiceTests;GameFlowTests;FinalFixTests` (PlayMode) → FAIL.
- [ ] **Step 3: Cài đặt.**
  - `MusicPlayer`: một `GameObject` `DontDestroyOnLoad` "Music" với một `AudioSource` (`loop = true`, `spatialBlend = 0`, `playOnAwake = false`), tạo lười như pool của `AudioService`. `Play` lấy clip đầu tiên từ `AudioService.Catalog.ClipsFor(track)`; cùng bài đang phát thì bỏ qua; không có clip → dừng nguồn, `CurrentTrack = track`. `ApplyMute` đặt `volume = SaveService.Progress.MusicMuted ? 0 : 1`. `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` gọi `ResetForTests`.
  - `AudioService.Emit` kiểm `AudioListener.pause || SaveService.Progress.SoundMuted`.
  - `AdService`: bỏ `_mutedAtRequest` và `OnMuteChanged`; `End` đặt `AudioListener.pause = false`.
  - `SaveService.Reload`: thay khối mute bằng `MusicPlayer.ApplyMute()`.
  - `BootController.Route`, `MenuController.Start`: xóa dòng `AudioListener.pause = SaveService.Progress.Muted`.
  - `MenuController.ToggleSound` (tạm, đến Task 5): đảo cả hai cờ cùng lúc qua `SetMusicMuted` + `SetSoundMuted`; nhãn dựa trên `SoundMuted`.
  - Chép 2 file nhạc (Global Constraints); `RebuildAllScenes.Run` gọi `AudioImportSetup.Apply()` rồi `AudioCatalogBuilder.Build()` trước khi dựng scene. `AudioCatalogBuilder.Events` thêm `(MusicMenu, "music_menu")`, `(MusicLevel, "music_level")`.
  - `LevelSceneKit.AudioInstaller(AudioEvent music)`: `LevelSceneBuilder` và `SandboxSceneBuilder` truyền `AudioEvent.MusicLevel`.
- [ ] **Step 4:** Chạy `-executeMethod CardboardCrew.EditorTools.RebuildAllScenes.Run -quit` (log không lỗi, có dòng `Catalog: ... events`), rồi chạy lại test → PASS; chạy cả bộ EditMode + PlayMode → PASS.
- [ ] **Step 5: Commit** (kèm 2 mp3 + `.meta`, catalog, scene đã dựng) `feat: separate music and sound mute, looping menu/level music`.

### Task 3: Import bộ ảnh, UiSkin, UiKit và key chữ mới

**Files:**
- Create: `Assets/Game/Editor/UiImportSetup.cs`, `Assets/Game/Editor/UiSkin.cs`, `Assets/Game/Editor/UiKit.cs`, `Assets/UI/**/*.png.meta` (sinh ra)
- Modify: `Editor/LevelSceneKit.cs` (`ButtonWidget`), `Editor/RebuildAllScenes.cs`, `Scripts/Game/Localization/L.cs`, `Resources/Localization/en.txt`, `vi.txt`
- Test: mới `Tests/EditMode/UiSkinTests.cs`; `Tests/EditMode/LocalizationTests.cs` (đã kiểm mọi key có trong mọi file — chỉ cần chạy)

**Interfaces:**
- Produces:
  - `UiImportSetup.Apply()` (`[MenuItem("CardboardCrew/Apply UI Import Settings")]`), `UiImportSetup.Borders : IReadOnlyDictionary<string, Vector4>` (tên file không đuôi → viền L,B,R,T px).
  - `UiSkin.Get(string relativePath) : Sprite` (vd. `"Button/bt_7"`, ném `FileNotFoundException` nếu thiếu); hằng: `Popup, TitleBox, Close, Cancel, Pause, Replay, Setting, Clock, Warning, Ads, Arrow, Hand, Light, LevelComplete, ComingSoon, TextBox1, TextBox2, BtnRed="Button/bt_5", BtnYellow="Button/bt_6", BtnGreen="Button/bt_7", BtnBlue="Button/bt_8", LevelLocked, LevelPassed, LevelSelected, MusicOn, MusicOff, SoundOn, SoundOff`.
  - `LevelSceneKit.ButtonWidget(..., Sprite background = null)` — có sprite thì `Image.type = Sliced` khi sprite có viền, ngược lại `Simple + preserveAspect`; chữ nút màu trắng + `Outline` tối (spec 6.2).
  - `UiKit.IconButton(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, float height) : Button` (rộng theo tỉ lệ ảnh).
  - `UiKit.Popup(Transform parent, string name, Font font, string titleKey, Vector2 size, bool withClose) : PopupParts` với `struct PopupParts { GameObject Root; RectTransform Body; Text Title; Button Close; }` — `Root` là lớp phủ toàn màn màu `(0,0,0,0.6)` chặn bấm, `Body` = `Popup` sliced kích thước `size`, `Tittle_Box` neo mép trên Body (lệch lên ~nửa chiều cao của nó), `Close` = `Bt_close` ở góc trên phải Body (null khi `withClose == false`). `titleKey == null` → không có Tittle_Box.
  - Key mới (`L`): `MenuLevels="menu.levels"`, `LevelsTitle="levels.title"`, `SettingsTitle="settings.title"`, `SettingsMusic="settings.music"`, `SettingsSound="settings.sound"`, `ResultComingSoon="result.coming_soon"`, `TutorialMove="tutorial.move"`.
  - Chữ en/vi: Levels/Màn chơi · SELECT LEVEL/CHỌN MÀN · SETTINGS/CÀI ĐẶT · Music/Nhạc · Sound/Âm thanh · More levels coming soon!/Sắp có màn mới! · Move with WASD or the arrow keys/Di chuyển bằng WASD hoặc phím mũi tên.

- [ ] **Step 1: Viết test hỏng** `UiSkinTests`:
  - `EveryUiPng_ImportsAsSprite`: mọi PNG dưới `Assets/UI` có `TextureImporter.textureType == Sprite`, `spriteImportMode == Single`, `mipmapEnabled == false`.
  - `SlicedImages_HaveBorders`: với mỗi khóa trong `UiImportSetup.Borders`, sprite tương ứng có `border == giá trị bảng` và mọi thành phần > 0 ở trục được cắt.
  - `UiSkin_AllConstantsResolve`: mọi hằng của `UiSkin` (qua reflection các `const string`) → `UiSkin.Get` khác null.
  - `Popup_BuildsOverlayBodyTitleClose`: `UiKit.Popup(canvas, "P", font, L.SettingsTitle, new Vector2(800,600), true)` → `Root` neo kéo dãn toàn màn, `Body.GetComponent<Image>().sprite == UiSkin.Get(UiSkin.Popup)`, `Title` có `LocalizedText` key `settings.title`, `Close.image.sprite == UiSkin.Get(UiSkin.Close)`.
- [ ] **Step 2:** Chạy `-testFilter UiSkinTests;LocalizationTests` (EditMode) → FAIL.
- [ ] **Step 3: Cài đặt.** `UiImportSetup.Apply` đặt kiểu Sprite / Single / không mipmap / Bilinear / `alphaIsTransparency`, và `spriteBorder` theo bảng; `SaveAndReimport` chỉ khi khác. Bảng viền khởi điểm (đo lại trên ảnh nếu góc bo bị kéo): `Popup (60,60,60,60)`, `Tittle_Box (60,0,60,0)`, `bt_5..bt_8 (40,40,40,40)`, `Bt_cancel (40,40,40,40)`, `text_box1 (60,0,60,0)`, `text_box2 (46,0,46,0)`. `RebuildAllScenes.Run` gọi `UiImportSetup.Apply()` đầu tiên. Thêm 7 key vào `L.cs`, `en.txt`, `vi.txt`.
- [ ] **Step 4:** Chạy `-executeMethod CardboardCrew.EditorTools.UiImportSetup.Apply -quit`, rồi test → PASS.
- [ ] **Step 5: Commit** (kèm các `.meta` trong `Assets/UI`) `feat: import UI skin sprites with 9-slice borders, popup and icon button widgets`.

### Task 4: Popup Chọn level và popup Setting (runtime)

**Files:**
- Create: `Assets/Game/Scripts/Core/LevelSelect.cs`, `Assets/Game/Scripts/Game/Flow/LevelSelectPopup.cs`, `Assets/Game/Scripts/Game/Flow/SettingsPopup.cs`
- Test: mới `Tests/EditMode/LevelSelectTests.cs`, `Tests/PlayMode/PopupTests.cs`

**Interfaces:**
- Consumes: Task 2 `AudioService.SetMusicMuted/SetSoundMuted`; `Loc.Next`, `Loc.Changed`, `GameFlow.StartLevel`, `GameFlow.LevelCount`.
- Produces:
  - `enum LevelCellState { Locked, Passed, Current }`; `static class LevelSelect { LevelCellState StateOf(int index, int highestUnlocked); }` — `index < highest → Passed`, `== → Current`, `> → Locked`.
  - `LevelSelectPopup : MonoBehaviour` — trường: `GameObject Root; RectTransform Grid; Button CellTemplate; Button CloseButton; Sprite Locked, Passed, Current;` — `void Open()` (dựng lại ô theo `SaveService.Progress.HighestUnlockedLevel`, hiện Root), `void Close()`, `bool IsOpen`. Ô: `Image.sprite` theo trạng thái, nhãn số ẩn khi Locked, `interactable = state != Locked`, bấm → `GameFlow.StartLevel(index)` (kiểm lại khóa lúc bấm như code cũ).
  - `SettingsPopup : MonoBehaviour` — trường: `GameObject Root; Button MusicButton, SoundButton, LanguageButton, CloseButton; Text LanguageLabel; Sprite MusicOn, MusicOff, SoundOn, SoundOff;` — `void Open()`, `void Close()`, `bool IsOpen`, `event Action Closed`. Bấm Music/Sound đảo cờ và đổi sprite ngay; Language gọi `Loc.Next`, nhãn = `Loc.Get(L.LanguageName)` (cập nhật khi `Loc.Changed`).

- [ ] **Step 1: Viết test hỏng.**
  - `LevelSelectTests`: `StateOf(0,0)==Current`, `StateOf(1,0)==Locked`, `StateOf(2,5)==Passed`, `StateOf(5,5)==Current`, `StateOf_AllCleared_EveryLevelPassed` (`highest = 10` → mọi `index 0..9` là `Passed`).
  - `PopupTests` (dựng GameObject bằng code, không cần scene): `LevelSelect_Open_CellsMatchProgress` (highest=2, 10 level giả → ô 0,1 sprite Passed, ô 2 Current và bấm được, ô 3..9 Locked, `interactable == false`, nhãn ẩn); `Settings_MusicToggle_FlipsFlagAndSprite` (bấm → `MusicMuted == true`, `MusicButton.image.sprite == MusicOff`, `SoundMuted` không đổi); `Settings_SoundToggle_FlipsFlagAndSprite`; `Settings_Open_ReflectsSavedFlags` (lưu `SoundMuted = true` trước → mở popup thấy `SoundOff`); `Settings_Close_RaisesClosed`.
- [ ] **Step 2:** Chạy `-testFilter LevelSelectTests` (EditMode), `-testFilter PopupTests` (PlayMode) → FAIL.
- [ ] **Step 3: Cài đặt** ba file theo Interfaces.
- [ ] **Step 4:** Chạy lại → PASS.
- [ ] **Step 5: Commit** `feat: level select and settings popup behaviour`.

### Task 5: Menu mới

**Files:**
- Modify: `Editor/FlowSceneBuilder.cs` (`BuildMenu`), `Scripts/Game/Flow/MenuController.cs`, `L.cs` + `en.txt` + `vi.txt` (xóa `menu.sound_on/off`), `Assets/Game/Scenes/Menu.unity` (dựng lại)
- Test: `Tests/PlayMode/GameFlowTests.cs`, `MenuLanguageTests.cs`, `LevelProgressionTests.cs`, `FullLoopSmokeTests.cs`, `Tests/EditMode/FinalFixEditTests.cs` (chỗ nào tham chiếu trường cũ)

**Interfaces:**
- Consumes: Task 3 `UiKit.*`, `UiSkin.*`, `ButtonWidget(..., background)`; Task 4 popups; Task 2 `LevelSceneKit.AudioInstaller(AudioEvent)`.
- Produces: `MenuController` trường `Button PlayButton, LevelsButton, SettingsButton; LevelSelectPopup LevelSelect; SettingsPopup Settings;` (xóa `SoundButton, SoundLabel, LanguageButton, LanguageLabel, LevelGrid, LevelButtonTemplate`). Menu scene có `AudioInstaller` + `MusicCue(MusicMenu)`. `LevelSceneKit.BuildSettingsPopup(Transform parent, Font font) : SettingsPopup` — dựng popup Setting (dùng lại ở HUD trong Task 7).

- [ ] **Step 1: Sửa / viết test hỏng.**
  - `GameFlowTests.Menu_SettingsPopup_TogglesMusicAndSoundSeparately` (thay `Menu_SoundToggle_...`): nạp Menu, bấm `SettingsButton` → `Settings.IsOpen`; bấm Music → `MusicMuted` true, `SoundMuted` false, store đã lưu; `AudioListener.pause == false`.
  - `MenuLanguageTests`: nút ngôn ngữ lấy từ `menu.Settings.LanguageButton`/`LanguageLabel`; bỏ assert nhãn Sound; thêm `Assert.AreEqual("Màn chơi", LevelsText)` / `"Levels"`.
  - `LevelProgressionTests` + `FullLoopSmokeTests`: lấy ô level qua `menu.LevelsButton` → `menu.LevelSelect.Open()` rồi `menu.LevelSelect.Grid.GetComponentsInChildren<Button>(false)` trừ `CellTemplate`; bỏ assert `GridLayoutGroup` cũ nếu đổi kích thước ô (giữ 5 cột).
  - Mới `Menu_HasMusicCueForMenuTrack`: Menu scene có `MusicCue.Track == MusicMenu`; sau 1 khung hình `MusicPlayer.CurrentTrack == MusicMenu`.
- [ ] **Step 2:** Chạy các lớp trên (PlayMode) → FAIL.
- [ ] **Step 3: Cài đặt.** `BuildMenu` theo spec 6.4–6.6: tiêu đề giữ chữ "Cardboard Crew"; Play (`BtnGreen`, 420×130) và Levels (`BtnBlue`, 420×130) xếp dọc giữa màn; `IconButton(Setting)` góc trên phải cao 120. Popup Chọn level = `UiKit.Popup(..., L.LevelsTitle, (1000,620), true)`, lưới 5 cột ô 150×155, `CellTemplate` = nút ảnh `LevelSelected` có nhãn số. Popup Setting = `UiKit.Popup(..., L.SettingsTitle, (760,560), true)`: hai `IconButton` (Music, Sound) cao 150 cạnh nhau, nhãn `settings.music` / `settings.sound` dưới mỗi nút, nút ngôn ngữ `BtnBlue` 380×110 bên dưới. Cả hai popup ẩn khi dựng. Thêm `LevelSceneKit.AudioInstaller(AudioEvent.MusicMenu)`. `MenuController.Start` nối Play / Levels (`LevelSelect.Open`) / Settings (`Settings.Open`). Xóa key `menu.sound_on/off`.
- [ ] **Step 4:** `-executeMethod CardboardCrew.EditorTools.FlowSceneBuilder.Build -quit`, rồi chạy test → PASS; cả bộ EditMode + PlayMode → PASS.
- [ ] **Step 5: Commit** `feat: reskinned menu with level select and settings popups`.

### Task 6: HUD, thanh booster và mũi tên chỉ đồ

**Files:**
- Modify: `Editor/LevelSceneKit.cs` (`BuildHud`, `BuildBoosterBar`, `PlayerPrefab`), `Scripts/Game/Presentation/Hud.cs`, `Scripts/Game/Presentation/BoosterBar.cs`, `L.cs` + `en.txt` + `vi.txt` (xóa `booster.watch_ad`)
- Test: mới `Tests/PlayMode/HudSkinTests.cs`; cập nhật test nào assert chữ `+ AD` (`grep BoosterWatchAd`)

**Interfaces:**
- Consumes: Task 3 `UiSkin`, `UiKit`.
- Produces: `Hud.WarningSeconds = 10` (const), `Hud.WarningIcon : GameObject`, `Hud.WarningColor` (đỏ); `BoosterBar.AdIcons : GameObject[]` (song song `Buttons`).

- [ ] **Step 1: Viết test hỏng** `HudSkinTests` (dùng `TestWorld` / Level01 như các test HUD hiện có):
  - `Timer_AtOrBelow10s_ShowsWarningAndPlaysOnce`: đặt `Rules.TimeLeft = 10.5` → `WarningIcon` ẩn; `9.9` → hiện, `TimerText.color == WarningColor`; `AudioService.Recorded` có đúng **một** `TimeWarning` sau vài khung hình.
  - `Booster_Empty_ShowsAdIcon_Stocked_HidesIt`: kho 0 → `AdIcons[i].activeSelf`; thêm 1 → ẩn, caption chứa `"1"`. Adblock → icon ẩn, caption `"-"`.
  - `ItemArrow_UsesSkinArrow`: prefab Player có `ItemPointers.ArrowSprite == UiSkin icon_arrow` (EditMode, nạp prefab).
- [ ] **Step 2:** Chạy → FAIL.
- [ ] **Step 3: Cài đặt.** `BuildHud` (spec 6.7): pause dời sang Task 7; `icon_clock` cao 90 ở trên-giữa, `TimerText` đặt bên phải đồng hồ; `WarningIcon` (`warning_icon`, cao 60) bên phải chữ giờ, ẩn sẵn; Items trong `text_box1`, NPC trong `text_box2` (góc trên trái, chữ nằm giữa hộp); Box / Hide dùng `BtnBlue`; joystick giữ nguyên. `Hud.Update`: khi `0 < seconds <= WarningSeconds` hiện icon, chữ đỏ nhấp nháy theo `Time.unscaledTime`, phát `TimeWarning` một lần mỗi màn; `BoxOnColor/BoxOffColor` giữ cách tô hiện có trên nền mới. `BuildBoosterBar`: nút nền `BtnBlue`; mỗi nút thêm `AdIcon` (`ads_icon`, cao 44, góc trên phải). `BoosterBar.Refresh`: caption = tên + (`n > 0` ? `"\n"+n` : adblock ? `"\n-"` : `""`), `AdIcons[i].SetActive(n == 0 && !adblock)`. `PlayerPrefab`: `ArrowSprite = UiSkin.Get(UiSkin.Arrow)` (ảnh chỉ sang phải — chỉnh góc xoay trong `ItemPointers.MakeArrow` nếu placeholder cũ chỉ hướng khác). Xóa key `booster.watch_ad`.
- [ ] **Step 4:** Dựng lại scene (`RebuildAllScenes.Run`), chạy test mới + cả bộ → PASS.
- [ ] **Step 5: Commit** `feat: reskinned HUD, booster bar ad badges and item arrow`.

### Task 7: Popup Tạm dừng và Kết quả

**Files:**
- Create: `Assets/Game/Scripts/Game/Presentation/UiSpin.cs`
- Modify: `Editor/LevelSceneKit.cs` (`BuildPauseAndResult`), `Scripts/Game/Flow/PauseMenu.cs`, `Scripts/Game/Flow/ResultPanel.cs`
- Test: mới `Tests/PlayMode/PauseResultSkinTests.cs`; cập nhật `LevelProgressionTests`, `FullLoopSmokeTests` nếu dùng `ResultPanel.Title` cho trường hợp thắng

**Interfaces:**
- Consumes: Task 3 `UiKit.Popup/IconButton`; Task 4 `SettingsPopup`; Task 5 `LevelSceneKit.BuildSettingsPopup(Transform, Font)` (HUD có một bản riêng).
- Produces:
  - `UiSpin : MonoBehaviour { public float DegreesPerSecond = 30f; }` — quay theo `Time.unscaledDeltaTime`.
  - `PauseMenu` thêm `Button RetryButton, SettingsButton, CloseButton; SettingsPopup Settings;` — Close = Resume; Retry → `GameFlow.Retry`; Settings → ẩn `Panel`, `Settings.Open()`, khi `Settings.Closed` và `IsOpen` → hiện lại `Panel`. Esc: Setting đang mở → `Settings.Close()`; không thì Resume/Open như cũ.
  - `ResultPanel` thêm `GameObject WinBanner` (chứa `light` + `UiSpin` + `icon_level_complete`), `GameObject ComingSoon` (`icon_comingsoon` + chữ `result.coming_soon`), `Button ReplayButton`; `Title` chỉ dùng cho thua (`Tittle_Box`). `Show(won)`: `WinBanner = won`, `Title.gameObject = !won`, `NextButton = won && HasNext`, `ComingSoon = won && !HasNext`, `ReplayButton = won`, `RetryButton = !won`, `MenuButton` luôn hiện. `ReplayButton` → `GameFlow.Retry`.

- [ ] **Step 1: Viết test hỏng** `PauseResultSkinTests`:
  - `Pause_SettingsOpen_EscClosesSettingsOnly`: mở pause → bấm Settings → `Panel` ẩn, `Settings.IsOpen`; mô phỏng Esc (gọi hàm xử lý Esc tách ra `PauseMenu.OnEscape()`) → Setting đóng, `Panel` hiện, `Time.timeScale == 0`; `OnEscape()` lần nữa → Resume, `timeScale == 1`.
  - `Pause_Close_Resumes`; `Pause_Retry_ReloadsLevel` (scene nạp lại cùng tên).
  - `Win_NotLast_ShowsBannerNextReplay`: `Show(true)` ở màn 1 → `WinBanner`, Next, Replay hiện; Retry, ComingSoon, Title ẩn.
  - `Win_LastLevel_ShowsComingSoon_NoNext`: `GameFlow` ở màn cuối → ComingSoon hiện, Next ẩn.
  - `Lose_ShowsTitleRetryMenu`: `Show(false)` → Title (chữ `result.lose`), Retry, Menu hiện; WinBanner, Next, Replay ẩn.
  - `WinBanner_LightSpinsWhilePaused`: `timeScale = 0`, sau 0.2 s thật góc `light` thay đổi.
- [ ] **Step 2:** Chạy → FAIL.
- [ ] **Step 3: Cài đặt** theo spec 6.8–6.9: nút pause = `IconButton(Pause)` cao 100 trên nền tròn tối mờ (`Panel` màu `(0,0,0,0.35)` 120×120) góc trên phải; Pause popup `UiKit.Popup(..., L.PauseTitle, (760,600), true)` với Resume (`BtnGreen`), Menu (`BtnRed`), hàng icon Replay + Setting. Result: một `UiKit.Popup(..., L.ResultLose, (820,640), false)`; `WinBanner` đè lên vị trí tiêu đề; nút Next `BtnGreen`, Retry `BtnYellow`, Menu `BtnRed`, Replay icon. Settings HUD dùng `BuildSettingsPopup`.
- [ ] **Step 4:** Dựng lại scene, chạy test mới + cả bộ → PASS.
- [ ] **Step 5: Commit** `feat: reskinned pause and result popups with settings, replay and coming soon`.

### Task 8: Bàn tay hướng dẫn ở màn 1

**Files:**
- Create: `Assets/Game/Scripts/Game/Presentation/TutorialHand.cs`
- Modify: `Editor/LevelSceneKit.cs` (`BuildHud`)
- Test: mới `Tests/PlayMode/TutorialHandTests.cs`

**Interfaces:**
- Produces: `TutorialHand : MonoBehaviour { public RectTransform Hand; public GameObject Joystick; public Text Hint; public const float DismissDistance = 0.3f; }` — chỉ bật khi `GameFlow.CurrentLevel == 0 && !SaveService.Progress.TutorialSeen`; có joystick đang hiện → tay nhún (unscaled time) trên joystick, ẩn `Hint`; không có → tay + `Hint` (`tutorial.move`) ở dưới-giữa. Tắt hẳn khi người chơi đi xa vị trí xuất phát > `DismissDistance` m.

- [ ] **Step 1: Viết test hỏng:** `Shown_OnLevel1_FirstTime`; `Hidden_WhenTutorialSeen`; `Hidden_OnOtherLevels`; `Dismissed_AfterPlayerMoves` (dịch transform người chơi 0.5 m → `Hand` ẩn sau 1 khung hình).
- [ ] **Step 2:** Chạy → FAIL.
- [ ] **Step 3: Cài đặt** + builder gắn `TutorialHand` (`icon_hand_guide` cao 160) vào HUD.
- [ ] **Step 4:** Dựng lại scene, chạy test → PASS.
- [ ] **Step 5: Commit** `feat: hand guide on the first level`.

### Task 9: Kiểm tra cuối — ảnh chụp, dung lượng

**Files:**
- Modify: `docs/superpowers/plans/build-size-log.md`
- Create: `docs/superpowers/plans/ui-reskin-screens/*.png` (ảnh chụp)

- [ ] **Step 1:** `RebuildAllScenes.Run`, rồi cả bộ EditMode + PlayMode → PASS (ghi số test).
- [ ] **Step 2:** Chụp (skill `unity-pipeline` hoặc `SandboxCapture`) ở 1920×1080 và 1440×1080 (4:3), cả `en` và `vi`: Menu, popup Chọn level (highest = 3), popup Setting (nhạc tắt), HUD bình thường và còn ≤10 s, Tạm dừng, Setting trong lúc Tạm dừng, Thắng, Thắng màn 10, Thua, tay hướng dẫn. Kiểm bằng mắt: không méo góc bo, chữ không tràn, popup không vượt màn ở 4:3. Lỗi tìm được sửa trong task này rồi chụp lại.
- [ ] **Step 3:** `-executeMethod CardboardCrew.EditorTools.WebBuild.BuildCrazyGamesRelease -quit` rồi `BuildSizeReport.WriteLatest`; thêm một dòng vào `build-size-log.md` (cùng cột như các dòng trước) với mức tăng so với 12.53 MB/người chơi. Vẫn phải ≤ 20 MB.
- [ ] **Step 4: Commit** `docs: UI reskin screenshots and build size`.
