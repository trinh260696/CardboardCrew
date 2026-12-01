# Thiết kế: Reskin UI theo bộ ảnh `Assets/UI` + nhạc nền

Ngày: 2026-12-01 · Nhánh gốc: `feature/character-visuals`

Ký hiệu: **[Người dùng]** = người dùng đã quyết; **[Claude]** = Claude đề xuất, người dùng có thể sửa.

## 1. Ý định và lý do

Game đang dùng UI tạm (khối màu trơn + chữ). Người dùng đã vẽ bộ ảnh UI hoàn chỉnh trong `Assets/UI` và muốn
toàn bộ giao diện dùng bộ ảnh này, cộng thêm nhạc nền cho menu và trong màn chơi. Mục tiêu là game trông như
một sản phẩm hoàn thiện khi phát hành lên CrazyGames.

## 2. Mục tiêu / Không làm / Thất bại dù chạy được

**Mục tiêu**
- Mọi nút, popup, ô chọn level, HUD dùng ảnh trong `Assets/UI` theo quy ước đặt tên của người dùng (mục 4).
- Có popup Setting với nút nhạc và nút tiếng hiệu ứng **bật/tắt riêng** **[Người dùng]**.
- Chọn level thành popup **[Người dùng — hướng B]**.
- Dùng hết các icon trong bộ ảnh vào chỗ hợp lý (mục 6).
- Nhạc nền: `bg_ingame1.mp3` trong màn chơi, `fx_menu1.mp3` ở menu **[Người dùng]**.

**Không làm**
- Không đổi lối chơi, độ khó, luồng quảng cáo, logic lưu tiến trình (ngoài phần tách cờ âm thanh).
- Không chuyển sang TextMeshPro hay UI Toolkit; giữ uGUI + `Text` + font Roboto-Bold hiện có (đã hỗ trợ tiếng Việt).
- Không hỗ trợ màn hình dọc **[Người dùng]**: chỉ thiết kế cho màn ngang (tham chiếu 1920×1080). Không làm UI
  co giãn/xếp lại theo tỉ lệ màn, không xử lý safe area.
- Không vẽ thêm ảnh mới. Chỗ nào bộ ảnh không có thì dùng ảnh gần nhất hoặc giữ kiểu hiện tại.

**Thất bại dù chạy được**
- Ảnh bị méo/kéo giãn viền khi nút đổi kích thước (phải cắt 9-slice).
- Chữ dịch (vi dài hơn en) tràn ra khỏi nút/tiêu đề.
- Tắt nhạc mà vẫn nghe nhạc, hoặc tắt tiếng mà nhạc cũng tắt theo (và ngược lại).
- Nhạc tiếp tục kêu trong lúc quảng cáo chạy, hoặc không quay lại sau quảng cáo.
- Người chơi cũ (đã tắt tiếng ở bản trước) mở bản mới lại bị bật tiếng.
- Build web phình to đáng kể vì nhạc.

## 3. Ràng buộc

- **UI được sinh bằng code.** Scene Menu và các scene màn chơi được dựng lại bởi `Editor/FlowSceneBuilder.cs` và
  `Editor/LevelSceneKit.cs` (menu `CardboardCrew/...`, `RebuildAllScenes`). Mọi thay đổi bố cục/ảnh phải nằm trong
  các builder này; sửa tay trong scene sẽ bị ghi đè lần dựng sau.
- Canvas tham chiếu 1920×1080 (theo chú thích trong `BuildBoosterBar`).
- Đích là WebGL (CrazyGames): giới hạn dung lượng build, `AudioListener.pause` đang được dùng để tắt tiếng khi
  quảng cáo chạy (`AdService`), và cờ `Muted` được đồng bộ với cloud save (`SaveService` dòng ~67–93).
- Ảnh trong `Assets/UI` chưa có file `.meta` (Unity chưa import). Cần thiết lập import bằng code (giống
  `AudioImportSetup`) để kết quả lặp lại được.
- Các test EditMode/PlayMode hiện có (`FlowScenesTests`, `MenuLanguageTests`, `ShippedScenesTests`,
  `AdServiceTests`, `SaveServiceTests`, `AudioServiceTests`…) phải tiếp tục qua, hoặc được cập nhật có chủ đích.

## 4. Quy ước dùng ảnh **[Người dùng]**

| Thư mục / ảnh | Dùng cho |
|---|---|
| Ảnh nằm ngoài cùng `Assets/UI` | Nút, icon dùng chung |
| `Button/bt_5..bt_8` | Nền cho nút có chữ theo từng chức năng |
| `Select_Level_Button/` | Ô level: `locked_level`, `passed_level`, `selected_level` |
| `Popup` + `Tittle_Box` | Mọi popup: nền + thanh tiêu đề |
| `Bt_close` | Nút đóng popup (khi cần) |
| `Setting_Button/` | `Bt_music_on/off`, `Bt_sound_on/off` trong popup Setting |

## 5. Các cách đã cân nhắc

- **A — Chỉ thay skin:** giữ bố cục hiện tại, chỉ gắn sprite. Nhanh, nhưng bỏ phí ảnh Setting/icon và vẫn chỉ có
  một nút tắt tiếng chung.
- **B — Theo bộ ảnh (được chọn) [Người dùng]:** thêm popup Setting, tách nhạc/tiếng, chọn level thành popup,
  gắn icon vào HUD/kết quả/hướng dẫn, thêm nhạc nền. Dùng trọn bộ ảnh; tốn thêm phần sửa code âm thanh.
- **C — Dựng lại UI bằng prefab làm tay:** bỏ builder, làm prefab trong Editor. Loại vì đi ngược kiến trúc
  hiện tại (scene sinh bằng code, có test kiểm tra scene).

## 6. Thiết kế

### 6.1 Import ảnh **[Claude]**

- Thêm `Editor/UiImportSetup.cs` (AssetPostprocessor hoặc lệnh menu chạy trong `RebuildAllScenes`): mọi PNG dưới
  `Assets/UI` → Texture Type Sprite (2D and UI), Single, không mipmap, filter Bilinear, nén phù hợp web.
- Đặt viền 9-slice (`spriteBorder`) cho ảnh co giãn: `Popup`, `Tittle_Box`, `Button/bt_5..8`, `Bt_cancel`,
  `text_box1`, `text_box2`. Giá trị viền do người xây dựng đo trên ảnh (bo góc + viền tối), sao cho góc bo không bị kéo.
- Các ảnh còn lại (icon, ô level, nút tròn/vuông) dùng nguyên tỉ lệ (`preserveAspect`).
- Một lớp tra cứu tĩnh trong Editor (vd. `UiSkin`) nạp sprite theo đường dẫn, để builder gọi `UiSkin.Popup`,
  `UiSkin.Button(Kind)`... thay vì rải đường dẫn chuỗi.

### 6.2 Widget dùng chung trong `LevelSceneKit` **[Claude]**

- `ButtonWidget` nhận thêm sprite nền (Image type Sliced) — giữ nhãn co chữ (best fit) như hiện tại.
- `IconButton(sprite, size)`: nút chỉ có ảnh, không chữ (pause, setting, replay, close, music, sound).
- `Popup(parent, name, titleKey, size, withClose)`: tạo lớp phủ tối toàn màn (chặn bấm xuyên) + nền `Popup` +
  `Tittle_Box` đè lên mép trên với chữ tiêu đề đã localize + tùy chọn `Bt_close` ở góc trên phải. Mọi popup dưới
  đây đều dựng bằng hàm này.
- Màu chữ trên nút: trắng có viền tối (đọc được trên cả 4 màu nền). Chữ tiêu đề trên `Tittle_Box`: trắng viền nâu.

### 6.3 Gán màu nút **[Claude]**

| Nút | Ảnh nền | Lý do |
|---|---|---|
| Play (menu), Next (thắng), Resume (tạm dừng) | `bt_7` xanh lá | Hành động chính, đi tiếp |
| Retry (kết quả) | `bt_6` vàng | Hành động phụ tích cực |
| Menu / Thoát ra menu (tạm dừng, kết quả) | `bt_5` đỏ | Rời màn chơi |
| Ngôn ngữ (popup Setting), Box/Hide (HUD) | `bt_8` xanh dương | Nút thao tác trung tính |
| `Bt_cancel` (xám) | Hiện chưa popup nào cần nút hủy dạng chữ → chưa dùng; giữ sẵn trong `UiSkin` **[Claude]** | — |

Popup Thắng dùng icon `bt_replay` để chơi lại (không dùng nút chữ Retry `bt_6`); nút chữ Retry `bt_6` chỉ có ở popup Thua.

### 6.4 Màn Menu

```
 ┌───────────────────────────────────────────── [⚙] ┐   ⚙ = bt_setting (góc trên phải)
 │                 Cardboard Crew                    │
 │                                                   │
 │                 [   PLAY   ]  (bt_7)              │
 │                 [  LEVELS  ]  (bt_8)              │
 └───────────────────────────────────────────────────┘
```

- Bỏ lưới level, nút Sound và nút Language đang nằm trên màn menu.
- **Play** vào thẳng level chơi được cao nhất (như hiện tại). **Levels** mở popup Chọn level. **[Claude]**
- **⚙** mở popup Setting.

### 6.5 Popup Chọn level **[Người dùng: dùng `Select_Level_Button`; Claude: bố cục]**

- `Popup` + `Tittle_Box` "Chọn màn" (key localize mới) + `Bt_close`.
- Lưới 5×2 (10 level), mỗi ô 126×129 gốc, phóng ~1.2×.
  - Level đã thắng (`index < HighestUnlockedLevel`) → `passed_level` + số level.
  - Level đang mở cao nhất (`index == HighestUnlockedLevel`) → `selected_level` + số level.
  - Level khóa → `locked_level` (ảnh đã có ổ khóa, không hiện số), không bấm được.
  - Bỏ sprite ổ khóa placeholder (`PlaceholderArt "lock_icon"`) khỏi menu.
- Khi đã thắng hết (HighestUnlockedLevel == LevelCount): mọi ô là `passed_level`.

### 6.6 Popup Setting **[Người dùng: có music/sound riêng; Claude: vị trí và nội dung]**

```
        ┌────[  CÀI ĐẶT  ]────┐ (x)
        │   [♪]        [🔊]   │   Bt_music_on/off · Bt_sound_on/off
        │   Nhạc       Âm thanh│
        │   [ Tiếng Việt ]    │   nút ngôn ngữ (bt_8)
        └─────────────────────┘
```

- Mở từ: nút ⚙ ở menu và nút ⚙ trong popup Tạm dừng.
- Nút nhạc đổi ảnh on/off theo cờ `MusicMuted`; nút tiếng theo `SoundMuted`. Có nhãn chữ nhỏ bên dưới mỗi nút.
- Nút ngôn ngữ chuyển từ màn menu vào đây (giữ hành vi `Loc.Next`, nhãn là tên ngôn ngữ hiện tại).
- Đóng bằng `Bt_close`. Mở trong lúc tạm dừng: thời gian vẫn đứng; đóng thì quay về popup Tạm dừng.

### 6.7 Trong màn chơi (HUD)

- Nút tạm dừng: `Btn_Pause` (góc trên phải). Ảnh chỉ có hai vạch trắng — đặt trên nền tròn tối mờ để nổi trên mọi
  địa hình **[Claude]**.
- Đồng hồ: `icon_clock` bên trái, số giờ đặt **bên cạnh** đồng hồ (ảnh to 287×313 nên thu nhỏ ~90px) **[Claude]**.
- Khi còn ≤ 10 giây: hiện `warning_icon` cạnh đồng hồ, chữ giờ chuyển đỏ và nhấp nháy **[Claude]**. (Đã có
  `AudioEvent.TimeWarning`; nếu đã có chỗ phát thì dùng cùng ngưỡng.)
- Bộ đếm vật phẩm và NPC: mỗi dòng nằm trong một `text_box1` (vật phẩm) / `text_box2` (NPC).
- Nút Box / Hide: nền `bt_8`.
- Thanh booster: nút nền `bt_8` nhỏ; khi hết lượt (đang hiện "+ AD") hiện `ads_icon` ở góc nút thay cho chữ "AD"
  **[Claude]**. Ô vật phẩm nhặt được giữ kiểu mờ hiện tại nhưng dùng cùng nền.
- Mũi tên chỉ đồ (`ItemPointers.ArrowSprite`): đổi sang `icon_arrow` **[Claude]**.
- Joystick: giữ hình tròn mờ hiện tại (bộ ảnh không có joystick).

### 6.8 Popup Tạm dừng

- `Popup` + `Tittle_Box` "Tạm dừng" + `Bt_close` (= Resume).
- Nút: Resume (`bt_7`), Menu (`bt_5`), và hàng icon: `bt_replay` (chơi lại màn) + `bt_setting` (mở Setting).
- Retry từ tạm dừng gọi `GameFlow.Retry` (luồng hiện có).

### 6.9 Popup Kết quả

- **Thắng:** `light` xoay chậm phía sau `icon_level_complete` (thay chữ "Thắng" làm tiêu đề), nút Next (`bt_7`),
  `bt_replay`, Menu (`bt_5`).
- **Thắng level cuối (không còn Next):** hiện `icon_comingsoon` + chữ "Sắp có màn mới" (key mới) thay cho Next.
- **Thua:** `Popup` + `Tittle_Box` chữ "Thua" (giữ key hiện có), nút Retry (`bt_6`), Menu (`bt_5`).
- Không có `Bt_close` (người chơi phải chọn một hướng).

### 6.10 Hướng dẫn level 1 **[Claude]**

- Chỉ ở level 1 khi `TutorialSeen == false`: `icon_hand_guide` nhún lên xuống chỉ vào joystick (mobile) hoặc
  hiện cạnh chữ gợi ý phím di chuyển (desktop) trong vài giây đầu, biến mất khi người chơi di chuyển lần đầu.
- Đây là phần nhỏ, có thể cắt nếu kế hoạch quá dài.

### 6.11 Âm thanh: tách nhạc / tiếng và nhạc nền

**Dữ liệu**
- `ProgressData`: thêm `MusicMuted` và `SoundMuted`; giữ `Muted` cũ để đọc dữ liệu cũ. Khi nạp dữ liệu có
  `Version < 2`: `MusicMuted = SoundMuted = Muted`, rồi nâng `Version = 2`. Người chơi cũ đã tắt tiếng vẫn tắt cả hai.
- `SaveService`: cờ "đã đổi trong phiên" (hiện là `_mutedChanged`) áp dụng cho cả hai cờ mới khi gộp với cloud save.

**Hành vi**
- `AudioListener.pause` từ giờ **chỉ** dùng cho quảng cáo (AdService giữ nguyên ý: tạm dừng khi quảng cáo chạy,
  khôi phục khi xong). Tắt nhạc/tiếng của người chơi không còn đi qua `AudioListener.pause`.
- Tiếng hiệu ứng: `AudioService.Play/Voice` bỏ qua khi `SoundMuted` (thay cho `Muted`).
- Nhạc: thêm `MusicPlayer` — một `AudioSource` loop duy nhất, `DontDestroyOnLoad`, được tạo bởi `AudioInstaller`.
  Scene Menu hiện chưa có `AudioInstaller` → `FlowSceneBuilder.BuildMenu` phải thêm vào.
  - Scene Menu → `AudioEvent.MusicMenu`; scene màn chơi → `AudioEvent.MusicLevel`. Đổi bài khi đổi scene, cùng bài thì
    không phát lại từ đầu.
  - `MusicMuted` → volume 0 (không dừng hẳn, để bật lại thì nhạc tiếp tục ngay).
  - Khi tạm dừng (Time.timeScale = 0) nhạc vẫn chạy; khi quảng cáo chạy, `AudioListener.pause` tự dừng nhạc.
- `AudioService.SetMuted` được thay bằng `SetMusicMuted` / `SetSoundMuted`.

**Tệp nhạc**
- Chép `bg_ingame1.mp3` → `Assets/Audio/Music/music_level.mp3`, `fx_menu1.mp3` → `Assets/Audio/Music/music_menu.mp3`
  **[Claude — đổi tên cho rõ vai trò; nguồn: `D:\MyProject\SVN\CatRescue1\CatRescue\Assets\Export\bg\`]**.
- Import: Vorbis, chất lượng ~50%, Load Type phù hợp WebGL (Compressed In Memory), Load In Background. Tổng file gốc
  ~1.2 MB; ghi nhận dung lượng build trước/sau bằng `BuildSizeReport`.
- `AudioCatalogBuilder.Events` thêm `(MusicMenu, "music_menu")`, `(MusicLevel, "music_level")`.

### 6.12 Localization

Key mới (en + vi, trong `Resources/Localization/*.txt` và `L.cs`): tiêu đề Chọn màn, Cài đặt, nhãn Nhạc, nhãn
Âm thanh, nút Levels, "Sắp có màn mới". Bỏ hai key Sound On/Off nếu không còn chỗ dùng.

## 7. Kiểm thử

- Cập nhật test scene (`FlowScenesTests`, `ShippedScenesTests`, `MenuLanguageTests`) theo bố cục mới: menu có Play,
  Levels, Setting; popup Chọn level có 10 ô với đúng sprite theo trạng thái; popup Setting có music/sound/language.
- Test mới (EditMode): di trú `ProgressData` v1→v2 (Muted=true → cả hai true); `SoundMuted` chặn hiệu ứng nhưng
  không chặn nhạc; `MusicMuted` không chặn hiệu ứng.
- Test PlayMode: `MusicPlayer` đổi bài menu ↔ màn chơi, không phát lại khi cùng bài; quảng cáo chạy → nhạc dừng,
  xong → nhạc tiếp với trạng thái mute đúng.
- Kiểm tra bằng mắt: chụp màn Menu, popup Level, Setting, HUD, Tạm dừng, Thắng, Thắng level cuối, Thua ở 1920×1080
  (và một khung ngang 16:10 / 4:3 để chắc không vỡ), bằng cả en và vi.

## 8. Để lại cho người xây dựng

- Giá trị viền 9-slice cụ thể, kích thước/khoảng cách chính xác của từng phần tử.
- Tốc độ xoay `light`, kiểu nhấp nháy cảnh báo giờ, chuyển động bàn tay hướng dẫn.
- Có thêm âm `UiClick` khi bấm nút hay không (đã có event, chưa có file — để im nếu không có clip).
