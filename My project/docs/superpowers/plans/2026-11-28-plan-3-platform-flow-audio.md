# Cardboard Crew — Kế hoạch 3: CrazyGames SDK, quảng cáo thật, lưu tiến trình, menu, âm thanh

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Game chạy trọn một vòng như trên CrazyGames: màn hình tải → khởi tạo SDK → menu → chọn màn → chơi → thắng/thua (+ quảng cáo giữa màn) → màn tiếp; quảng cáo thưởng thật cho booster nhóm A; kho booster và tiến trình lưu qua SDK; âm thanh từ `Assets/Audio`.

**Architecture:** Mọi lời gọi nền tảng đi qua một lớp trừu tượng `IGamePlatform` trong `CardboardCrew.Game`. Bản `LocalPlatform` (PlayerPrefs + quảng cáo giả) dùng cho Editor, test và khi SDK không khả dụng; bản `CrazyGamesPlatform` nằm ngoài asmdef (biên dịch vào Assembly-CSharp, nơi tham chiếu được SDK dạng `.unitypackage`) và được chọn lúc khởi động. Quy tắc thuần (dữ liệu tiến trình, theo dõi gameplay start/stop, giới hạn tần suất giọng nói) nằm trong `CardboardCrew.Core` và kiểm bằng EditMode.

**Tech Stack:** như Kế hoạch 1–2 + CrazyGames Unity SDK (`UnityCrazySDK.unitypackage`, namespace `CrazyGames`).

**Spec:** `docs/superpowers/specs/2026-11-14-casual-stealth-collector-design.md` (mục 3, 6 phần kiếm tiền, 8 phần âm thanh, 9). Nền: Kế hoạch 1 và 2 (`docs/superpowers/plans/2026-11-23-plan-*.md`).

## Global Constraints

- Ràng buộc chung của Kế hoạch 1–2 vẫn giữ (Unity `D:/Unity3D/6000.3.28f1/Editor/Unity.exe`, không sửa nội dung file trong `Assets/MyAsset`, `Assets/Spine*`; không đổi tên/di chuyển file trong `Assets/Audio`). **Ngoại lệ đã được duyệt trong spec:** được đổi *cài đặt import* âm thanh (file `.meta` trong `Assets/Audio`): nén Vorbis, mono.
- **CrazyGames SDK (theo tài liệu chính thức, đọc 2026-11-28):**
  - Cài bằng `UnityCrazySDK.unitypackage` (https://sdk.crazygames.com/UnityCrazySDK.unitypackage); `using CrazyGames;`.
  - `CrazySDK.Init(Action)` gọi trong **scene tải riêng**, **không** trong `[RuntimeInitializeOnLoadMethod]`; không gọi API nào trước callback; kiểm `CrazySDK.IsAvailable` trước mọi lời gọi.
  - `CrazySDK.Game.GameplayStart()` khi bắt đầu/tiếp tục/chơi lại/sang màn; `GameplayStop()` khi vào menu, kết thúc màn, tạm dừng. Không gọi khi mất focus. **LoadingStart/Stop không dùng cho Unity.**
  - `CrazySDK.Ad.RequestAd(CrazyAdType.Midgame | CrazyAdType.Rewarded, onStarted, onError, onFinished)`. Thưởng **chỉ** ở `onFinished`; `onError` (mã `adsDisabled`, `unfilled`, `adblock`, `adCooldown`, `other`) → không thưởng, chơi tiếp.
  - Từ lúc **yêu cầu** quảng cáo tới `onFinished`/`onError`: tạm dừng game và **chặn UI**. **Tắt tiếng chỉ khi `onStarted`**, bật lại khi kết thúc.
  - Midgame chỉ ở chuyển màn / khi thua, **không** trong lúc chơi và **không** trên nút điều hướng (menu, cài đặt). SDK tự giới hạn 1 midgame / 3 phút.
  - Rewarded: đánh dấu rõ là tùy chọn, có cách khác không cần quảng cáo, không xích quảng cáo liên tiếp. Có adblock (`CrazySDK.Ad.AdblockStatus` / `HasAdblock`) → **không** để nút quảng cáo bấm được mà không có tác dụng; hiện thông báo nhẹ (không popup).
  - Lưu: `CrazySDK.Data.SetString/GetString/HasKey/DeleteKey` (giống PlayerPrefs, tự lưu sau ~1 s, giới hạn 1 MB). **Đọc trước rồi mới ghi** để không mất tiến trình. Khi nộp game phải bật "Progress Save".
  - Bản build tải lên: cửa sổ build riêng của SDK (menu `CrazySDK`), chế độ Release, nén Brotli, thư mục `Builds/CrazyGamesRelease`. Tải ban đầu mục tiêu **≤ 20 MB**.
- **Không làm trong kế hoạch này:** IAP/Xsolla (chỉ mời), banner, User module/đăng nhập, multiplayer, 10 màn chơi thật (Kế hoạch 4 — ở đây chỉ cần danh sách màn để thử luồng).
- Quyết định của Claude (cân chỉnh sau): giới hạn giọng nói mỗi nhân vật 1 lần / 2.5 s; âm lượng mặc định 1; khóa lưu `"cc.progress"` (JSON) và `"cc.boosters"` (định dạng hiện có).

## Review Focus

1. **Quảng cáo lỗi / không có hàng / bị adblock / bị cooldown** → không thưởng, game chạy tiếp, UI hết bị chặn, âm thanh trở lại đúng trạng thái trước đó. Test: Task 3 `Rewarded_Error_NoReward_UnblocksAndResumes`, `Midgame_Error_ContinuesFlow`.
2. **Gameplay start/stop bị gọi lặp hoặc lệch cặp** (tạm dừng trong lúc quảng cáo, thua ngay khi đang tạm dừng, chuyển màn liên tiếp) → mỗi lần chuyển trạng thái chỉ gửi đúng một sự kiện. Test: Task 1 `Tracker_IgnoresDuplicateStarts`, `Tracker_StopWhilePausedIsNoop`.
3. **Dữ liệu lưu hỏng / trống / phiên bản cũ** → dùng mặc định cho phần hỏng, không bao giờ làm giảm màn đã mở khóa. Test: Task 2 `Progress_CorruptJson_Defaults`, `Progress_UnlockNeverDecreases`.
4. **Người chơi tắt âm thanh rồi có quảng cáo** → sau quảng cáo vẫn tắt (không tự bật lại). Test: Task 3 `AdEnd_RestoresUserMute`.
5. **Thoát màn giữa chừng (về menu) sau khi đã dùng booster** → booster đã dùng vẫn bị trừ trong bản lưu; màn không được tính là thắng. Test: Task 5 `QuitToMenu_KeepsSpentBoosters_NoUnlock`.

---

## Cấu trúc file

```
Assets/Game/Scripts/Core/
  ProgressData.cs        tiến trình: màn mở khóa cao nhất, đã xem hướng dẫn, tắt tiếng; (de)serialize JSON
  GameplayTracker.cs     trạng thái Playing/NotPlaying, chỉ phát sự kiện khi đổi trạng thái
  VoiceLimiter.cs        giới hạn tần suất giọng nói theo nhân vật
Assets/Game/Scripts/Game/
  Platform/IGamePlatform.cs, IKeyValueStore.cs, LocalPlatform.cs, PlayerPrefsStore.cs, Platform.cs (Current + Use)
  Platform/AdService.cs        bọc rewarded/midgame: chặn UI, tạm dừng, tắt tiếng đúng lúc
  Platform/SaveService.cs      đọc/ghi ProgressData + kho booster qua IKeyValueStore
  Flow/LevelCatalog.cs         ScriptableObject: danh sách { SceneName, LevelDefinition }
  Flow/GameFlow.cs             tải menu/màn, xử lý kết thúc màn, midgame, mở khóa
  Flow/BootController.cs, Flow/MenuController.cs, Flow/PauseMenu.cs, Flow/ResultPanel.cs, Flow/UiBlocker.cs
  Audio/AudioEvent.cs, Audio/AudioCatalog.cs, Audio/AudioService.cs, Audio/CharacterVoice.cs
Assets/Game/Platform/CrazyGames/      (KHÔNG asmdef → Assembly-CSharp, tham chiếu được SDK)
  CrazyGamesPlatform.cs, CrazyGamesStore.cs, CrazyPlatformInstaller.cs
Assets/Game/Editor/
  FlowSceneBuilder.cs     dựng Boot.unity, Menu.unity; cập nhật Build Settings
  AudioImportSetup.cs     cài đặt import Vorbis/mono cho Assets/Audio
  AudioCatalogBuilder.cs  tạo AudioCatalog.asset theo bảng ánh xạ spec mục 8
docs/superpowers/crazygames-submission.md   danh sách việc khi nộp game
```

---

### Task 1: Lớp nền tảng, theo dõi gameplay, bản Local

**Files:** Create `Core/GameplayTracker.cs`, `Game/Platform/IGamePlatform.cs`, `IKeyValueStore.cs`, `PlayerPrefsStore.cs`, `LocalPlatform.cs`, `Platform.cs`; Modify `Boosters/IRewardedAds.cs` (giữ nguyên), `Match/MatchController.cs`; Test `EditMode/GameplayTrackerTests.cs`, `PlayMode/PlatformLocalTests.cs`

**Interfaces:**
- Produces:
  - `sealed class GameplayTracker { bool Playing; event Action Started; event Action Stopped; void Start(); void Stop(); }` — chỉ bắn sự kiện khi trạng thái thật sự đổi.
  - `interface IKeyValueStore { bool HasKey(string k); string GetString(string k, string fallback); void SetString(string k, string v); void DeleteKey(string k); }`; `PlayerPrefsStore` (gọi `PlayerPrefs.Save()` sau mỗi Set).
  - `interface IGamePlatform { string Name; bool IsReady; void Init(Action done); void GameplayStart(); void GameplayStop(); void HappyTime(); IKeyValueStore Store; bool AdblockDetected; void RequestRewarded(Action onStarted, Action<string> onError, Action onFinished); void RequestMidgame(Action onStarted, Action<string> onError, Action onFinished); }`
  - `LocalPlatform : IGamePlatform` — Store = `PlayerPrefsStore`; quảng cáo giả gọi onStarted rồi onFinished sau `AdSeconds` (mặc định 0.5 s, thời gian thật); thuộc tính `string NextAdError` (null = thành công) để test; `GameplayStartCount`/`GameplayStopCount`.
  - `static class Platform { IGamePlatform Current; GameplayTracker Gameplay; void Use(IGamePlatform p); static Func<bool> Installer; }` (`Installer` do Task 4 gán; null = dùng Local) — `Gameplay.Started += () => Current.GameplayStart()`, tương tự Stop; reset khi `SubsystemRegistration`; mặc định `LocalPlatform`.
  - `MatchController`: khi màn bắt đầu chơi → `Platform.Gameplay.Start()`; khi kết thúc (`StateChanged`) → `Platform.Gameplay.Stop()`.

- [ ] **Step 1: Viết test thất bại**
```csharp
[Test] public void Tracker_FiresOnTransitionsOnly() { var t = new GameplayTracker(); int s = 0, p = 0; t.Started += () => s++; t.Stopped += () => p++; t.Start(); t.Start(); t.Stop(); t.Stop(); t.Start(); Assert.AreEqual(2, s); Assert.AreEqual(1, p); }
[Test] public void Tracker_IgnoresDuplicateStarts() { /* Start x3 → Started bắn 1 lần, Playing true */ }
[Test] public void Tracker_StopWhilePausedIsNoop() { /* Stop khi chưa Start → Stopped không bắn */ }
// PlayMode
[UnityTest] public IEnumerator Match_StartAndEnd_SendOneStartOneStop() { /* Platform.Use(local); match Begin + 1 frame → GameplayStartCount 1; PlayerCaught → GameplayStopCount 1 */ }
[UnityTest] public IEnumerator LocalPlatform_RewardedFinishes_AfterRealDelay() { /* RequestRewarded → started ngay, finished sau ≥0.5 s realtime, kể cả khi timeScale = 0 */ }
[UnityTest] public IEnumerator LocalPlatform_ErrorPath() { /* NextAdError="unfilled" → onError("unfilled"), không gọi onFinished */ }
```
- [ ] **Step 2:** Chạy `ut.sh EditMode GameplayTrackerTests` và `ut.sh PlayMode PlatformLocalTests` → lỗi biên dịch.
- [ ] **Step 3:** Cài đặt.
- [ ] **Step 4:** Chạy lại → PASS; `all.sh` → PASS.
- [ ] **Step 5:** `git commit -m "feat: platform abstraction, gameplay tracker, local platform"`

---

### Task 2: Lưu tiến trình và kho booster qua nền tảng

**Files:** Create `Core/ProgressData.cs`, `Game/Platform/SaveService.cs`; Modify `Boosters/BoosterController.cs` (lấy kho qua `SaveService`, giữ `IBoosterStore` làm lớp chuyển tiếp), `Boosters/PlayerPrefsBoosterStore.cs` (đổi thành bọc `IKeyValueStore`); Test `EditMode/ProgressDataTests.cs`, `PlayMode/SaveServiceTests.cs`

**Interfaces:**
- Produces:
  - `[Serializable] sealed class ProgressData { int Version = 1; int HighestUnlockedLevel = 0; bool TutorialSeen; bool Muted; string ToJson(); static ProgressData FromJson(string json); void Unlock(int levelIndex); }` — `Unlock` chỉ tăng; `FromJson(null/""/hỏng)` → mặc định; thiếu trường → mặc định trường đó; số âm → 0.
  - `static class SaveService { const string ProgressKey = "cc.progress"; const string BoostersKey = "cc.boosters"; ProgressData Progress; void Load(); void SaveProgress(); string LoadBoosters(); void SaveBoosters(string data); }` — đọc từ `Platform.Current.Store`; `Load()` gọi một lần sau khi nền tảng sẵn sàng (đọc trước khi ghi); `SaveProgress` hợp nhất với giá trị đang có trong store bằng `max(HighestUnlockedLevel)`.
  - `BoosterController.Store` mặc định = bộ chuyển tiếp gọi `SaveService.LoadBoosters/SaveBoosters` (các test cũ vẫn gán store bộ nhớ như trước).

- [ ] **Step 1: Viết test thất bại**
```csharp
[Test] public void Progress_RoundTrip() { var p = new ProgressData(); p.Unlock(3); p.Muted = true; var q = ProgressData.FromJson(p.ToJson()); Assert.AreEqual(3, q.HighestUnlockedLevel); Assert.IsTrue(q.Muted); }
[Test] public void Progress_CorruptJson_Defaults() { Assert.AreEqual(0, ProgressData.FromJson("{bad").HighestUnlockedLevel); Assert.AreEqual(0, ProgressData.FromJson(null).HighestUnlockedLevel); }
[Test] public void Progress_UnlockNeverDecreases() { var p = new ProgressData(); p.Unlock(5); p.Unlock(2); Assert.AreEqual(5, p.HighestUnlockedLevel); }
[Test] public void Progress_NegativeClampedToZero() { Assert.AreEqual(0, ProgressData.FromJson("{\"HighestUnlockedLevel\":-4}").HighestUnlockedLevel); }
// PlayMode (store bộ nhớ gán vào LocalPlatform)
[UnityTest] public IEnumerator Save_MergesWithStoredHigherUnlock() { /* store chứa unlock 6; Progress.Unlock(2); SaveProgress → store vẫn 6 */ }
[UnityTest] public IEnumerator Boosters_PersistThroughPlatformStore() { /* WatchAdFor(TrapBat) với quảng cáo local → store["cc.boosters"] chứa "TrapBat=1" */ }
```
- [ ] **Step 2:** Chạy `ut.sh EditMode ProgressDataTests`, `ut.sh PlayMode SaveServiceTests` → lỗi biên dịch.
- [ ] **Step 3:** Cài đặt (JSON bằng `JsonUtility`).
- [ ] **Step 4:** Chạy lại → PASS; `all.sh` → PASS.
- [ ] **Step 5:** `git commit -m "feat: progress data and save service over platform store"`

---

### Task 3: Dịch vụ quảng cáo — chặn UI, tạm dừng, tắt tiếng, adblock

**Files:** Create `Game/Platform/AdService.cs`, `Game/Flow/UiBlocker.cs`; Modify `Boosters/BoosterController.cs` (`WatchAdFor` dùng `AdService.ShowRewarded`), `Presentation/BoosterBar.cs` (ẩn "+ QC" khi `AdblockDetected`, hiện dòng "Quảng cáo không khả dụng"); Test `PlayMode/AdServiceTests.cs`

**Interfaces:**
- Consumes: `IGamePlatform.RequestRewarded/RequestMidgame/AdblockDetected`, `Platform.Gameplay`, `ProgressData.Muted`.
- Produces:
  - `static class AdService { bool Busy; void ShowRewarded(Action<bool> done); void ShowMidgame(Action done); }` — khi yêu cầu: `Busy = true`, `UiBlocker.Show()`, lưu `Time.timeScale` rồi đặt 0, `Platform.Gameplay.Stop()`; `onStarted` → `AudioListener.pause = true`; `onFinished`/`onError` → `AudioListener.pause = false` **chỉ nếu** người chơi không tắt tiếng, khôi phục timeScale (trừ khi màn đã kết thúc — giữ quy tắc của Kế hoạch 2), ẩn blocker, `Busy = false`; rewarded gọi `done(true)` chỉ ở `onFinished`. Đang `Busy` → yêu cầu mới bị từ chối ngay (`done(false)`).
  - `UiBlocker` — Canvas phủ toàn màn hình (sort order cao nhất, `raycastTarget` = true, trong suốt) do `AdService` bật/tắt; tự tạo nếu chưa có trong scene.
  - `BoosterController.WatchAdFor` chuyển sang `AdService.ShowRewarded` (các guard cũ: màn chưa kết thúc, không có quảng cáo đang chạy, vẫn giữ).

- [ ] **Step 1: Viết test thất bại**
```csharp
[UnityTest] public IEnumerator Rewarded_Success_BlocksUiPausesThenRewards() { /* trong lúc chờ: UiBlocker active, timeScale 0, Busy; sau finished: reward true, blocker tắt, timeScale 1 */ }
[UnityTest] public IEnumerator Rewarded_Error_NoReward_UnblocksAndResumes() { /* NextAdError="unfilled" → done(false), blocker tắt, timeScale 1 */ }
[UnityTest] public IEnumerator Rewarded_WhileBusy_Rejected() { /* yêu cầu thứ hai trong lúc chạy → done(false) ngay */ }
[UnityTest] public IEnumerator AdStart_MutesOnlyWhenStarted() { /* AudioListener.pause false lúc yêu cầu, true sau onStarted */ }
[UnityTest] public IEnumerator AdEnd_RestoresUserMute() { /* Progress.Muted = true → sau quảng cáo AudioListener.pause vẫn true */ }
[UnityTest] public IEnumerator Midgame_Error_ContinuesFlow() { /* NextAdError="adCooldown" → done gọi, không treo */ }
[UnityTest] public IEnumerator Adblock_HidesRewardButtons_ShowsNotice() { /* AdblockDetected = true → các nút "+ QC" không tương tác được, dòng thông báo hiện */ }
```
- [ ] **Step 2:** Chạy `ut.sh PlayMode AdServiceTests` → lỗi biên dịch.
- [ ] **Step 3:** Cài đặt.
- [ ] **Step 4:** Chạy lại → PASS; `all.sh` → PASS (test cũ của `BoosterEffectTests` về quảng cáo phải xanh, có thể phải đổi sang `LocalPlatform`).
- [ ] **Step 5:** `git commit -m "feat: ad service with ui blocking, pause, mute and adblock notice"`

---

### Task 4: Bộ chuyển CrazyGames SDK

**Bước của người dùng (dừng ở đây nếu chưa làm):** tải `UnityCrazySDK.unitypackage` từ https://sdk.crazygames.com/UnityCrazySDK.unitypackage và import vào dự án (xóa thư mục `CrazySDK`/`CrazyOptimizer` cũ nếu có). Người thực hiện chỉ được tự tải file này khi người dùng đồng ý rõ trong chat.

**Files:** Create `Assets/Game/Platform/CrazyGames/CrazyGamesPlatform.cs`, `CrazyGamesStore.cs`, `CrazyPlatformInstaller.cs` (không asmdef); Test `EditMode/CrazyAdapterCompileTests.cs` (trong asmdef test, chỉ kiểm qua reflection rằng kiểu `CrazyGamesPlatform` tồn tại trong Assembly-CSharp và cài đặt `IGamePlatform`)

**Interfaces:**
- Consumes: `IGamePlatform`, `IKeyValueStore`, `Platform.Use`; API SDK ở Global Constraints.
- Produces:
  - `CrazyGamesPlatform : IGamePlatform` — `Init` gọi `CrazySDK.Init` rồi bắt đầu dò adblock (`CrazySDK.Ad.HasAdblock`); `GameplayStart/Stop` → `CrazySDK.Game.*`; `RequestRewarded/Midgame` → `CrazySDK.Ad.RequestAd(CrazyAdType.Rewarded/Midgame, …)` với lỗi chuyển thành chuỗi mã; `Store = new CrazyGamesStore()` (bọc `CrazySDK.Data`).
  - `CrazyPlatformInstaller` — `public static bool TryInstall()` : nếu `CrazySDK.IsAvailable` (hoặc URL chứa `isCrazyGames=true`) → `Platform.Use(new CrazyGamesPlatform())` và trả true. `BootController` (Task 5) gọi nó qua một delegate tĩnh `Platform.Installer` mà installer tự đăng ký bằng `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` — **chỉ gán delegate, không gọi SDK** trong hàm đó.
  - Cập nhật whitelist sitelock nếu người dùng có domain riêng: không làm (ghi trong tài liệu nộp game).

- [ ] **Step 1:** Viết `CrazyAdapterCompileTests.CrazyPlatform_ExistsAndImplementsInterface` (tìm kiểu theo tên trong `AppDomain`), chạy → FAIL.
- [ ] **Step 2:** Cài đặt ba file; chạy test → PASS; kiểm log biên dịch không có `error CS`.
- [ ] **Step 3:** `all.sh` → PASS (Editor chạy `LocalPlatform` vì Boot chưa có — đúng).
- [ ] **Step 4:** `git commit -m "feat: crazygames sdk adapter"` (gồm thư mục SDK người dùng đã import; **không** commit `ProjectSettings` trừ define mà SDK cố ý thêm — ghi rõ trong commit).

---

### Task 5: Luồng game — Boot, Menu, chọn màn, tạm dừng, kết quả

**Files:** Create `Flow/LevelCatalog.cs`, `GameFlow.cs`, `BootController.cs`, `MenuController.cs`, `PauseMenu.cs`, `ResultPanel.cs`, `Editor/FlowSceneBuilder.cs`; Modify `Presentation/Hud.cs` (bảng kết thúc giao cho `ResultPanel`), `Editor/SandboxSceneBuilder.cs` (thêm `PauseMenu`, `ResultPanel`); Test `PlayMode/GameFlowTests.cs`, `EditMode/FlowScenesTests.cs`

**Interfaces:**
- Consumes: `Platform`, `SaveService`, `AdService`, `MatchController.Ended`, `LevelDefinition`.
- Produces:
  - `LevelCatalog : ScriptableObject { [Serializable] Entry { string SceneName; LevelDefinition Level; } List<Entry> Levels; }` — asset `Assets/Game/Data/Levels/LevelCatalog.asset`, tạm chứa 1 mục Sandbox (Kế hoạch 4 thêm 10 màn).
  - `static class GameFlow { LevelCatalog Catalog; int CurrentLevel; void GoToMenu(); void StartLevel(int index); void OnLevelEnded(bool won); void Retry(); void Next(); }` — `OnLevelEnded(true)` → `Progress.Unlock(index + 1)` (kẹp vào số màn) + `SaveProgress`; sau đó `AdService.ShowMidgame` rồi mới hiện `ResultPanel` (thắng: Tiếp/Chơi lại/Menu; thua: Chơi lại/Menu). Thoát về menu giữa màn: `Gameplay.Stop()`, không mở khóa, không midgame.
  - `BootController` (scene `Boot`): hiện "Đang tải…", gọi `Platform.Installer?.Invoke()`, `Platform.Current.Init(...)`, `SaveService.Load()`, rồi: lần đầu (`!TutorialSeen`) → `StartLevel(0)` thẳng vào chơi (spec mục 9), ngược lại → `GoToMenu()`.
  - `MenuController` (scene `Menu`): nút Chơi (vào màn mở khóa cao nhất), lưới chọn màn (khóa các màn > `HighestUnlockedLevel`), nút âm thanh bật/tắt (lưu `Progress.Muted`). Không midgame ở menu.
  - `PauseMenu` (trong màn): nút ⏸ và phím Esc → `timeScale 0`, `Gameplay.Stop()`; Tiếp tục → `timeScale 1`, `Gameplay.Start()`; Về menu → `GameFlow.GoToMenu()`. Không mở được khi `AdService.Busy` hoặc màn đã kết thúc.
  - `FlowSceneBuilder.Build()` dựng `Assets/Game/Scenes/Boot.unity` (index 0) và `Menu.unity` (index 1), giữ `Sandbox` (index 2) trong Build Settings.

- [ ] **Step 1: Viết test thất bại**
```csharp
[UnityTest] public IEnumerator FirstRun_GoesStraightToLevel1() { /* progress mặc định → Boot → scene hoạt động là Sandbox, GameplayStartCount ≥ 1 */ }
[UnityTest] public IEnumerator ReturningPlayer_GoesToMenu() { /* TutorialSeen = true → Menu */ }
[UnityTest] public IEnumerator Win_UnlocksNext_ShowsMidgameThenResult() { /* OnLevelEnded(true) ở màn 0 → HighestUnlockedLevel 1 (kẹp theo Catalog), midgame được yêu cầu 1 lần, ResultPanel hiện sau khi quảng cáo xong */ }
[UnityTest] public IEnumerator Lose_NoUnlock_ShowsRetry() { /* OnLevelEnded(false) → unlock không đổi, nút Chơi lại có */ }
[UnityTest] public IEnumerator Pause_StopsGameplay_ResumeStarts() { /* Pause → timeScale 0, StopCount +1; Resume → StartCount +1 */ }
[UnityTest] public IEnumerator Pause_DisabledDuringAd() { /* AdService.Busy → Pause không mở */ }
[UnityTest] public IEnumerator QuitToMenu_KeepsSpentBoosters_NoUnlock() { /* dùng 1 booster rồi GoToMenu → store booster đã trừ, HighestUnlockedLevel không đổi, không có midgame */ }
// EditMode
[Test] public void BuildSettings_BootMenuSandboxInOrder() { /* EditorBuildSettings.scenes[0..2] = Boot, Menu, Sandbox */ }
```
- [ ] **Step 2:** Chạy `ut.sh PlayMode GameFlowTests`, `ut.sh EditMode FlowScenesTests` → FAIL.
- [ ] **Step 3:** Cài đặt; chạy `FlowSceneBuilder.Build` và `SandboxSceneBuilder.Build` bằng `-executeMethod`.
- [ ] **Step 4:** Chạy lại → PASS; `all.sh` → PASS.
- [ ] **Step 5:** `git commit -m "feat: boot, menu, level select, pause and result flow"`

---

### Task 6: Âm thanh

**Files:** Create `Audio/AudioEvent.cs`, `Audio/AudioCatalog.cs`, `Audio/AudioService.cs`, `Audio/CharacterVoice.cs`, `Core/VoiceLimiter.cs`, `Editor/AudioImportSetup.cs`, `Editor/AudioCatalogBuilder.cs`; Modify các điểm phát (`Collectible`, `NpcController`, `MonsterController`, `Trap`, `Bomb`, `GameFlow`/`ResultPanel`), `SandboxSceneBuilder` (gắn `CharacterVoice` theo thư mục nhân vật); Test `EditMode/VoiceLimiterTests.cs`, `EditMode/AudioCatalogTests.cs`, `PlayMode/AudioServiceTests.cs`

**Interfaces:**
- Produces:
  - `enum AudioEvent { PlayerVoice, NpcVoice, MonsterAlert, MonsterStunned, TrapClampHit, TrapClampClose, BombExplode, Win, Lose, ItemPickup, BoxToggle, MonsterAttack, NpcDie, PlayerDie, BowShoot, GarlicSmoke, BatAttack, OctopusAttack, TurtleRide, SpeedBoost, TimeFreeze, WandCast, PoisonSmoke, FoodDrop, TimeWarning, UiClick, AdReward, MusicMenu, MusicLevel }` (các sự kiện chưa có file thì để trống — im lặng).
  - `AudioCatalog : ScriptableObject { List<EventEntry> Events; List<VoiceEntry> Voices; AudioClip[] ClipsFor(AudioEvent e); AudioClip[] VoicesFor(string characterFolder); }`; `AudioCatalogBuilder` tạo `Assets/Game/Data/Audio/AudioCatalog.asset` đúng bảng spec mục 8:
    | Sự kiện / nhân vật | File |
    |---|---|
    | Voice `char_1` | `Voice_Player.wav` |
    | Voice `Char_2` | `Voice_char2_1.wav`, `Voice_char2_2.wav` |
    | Voice `Char_3` | `Voice_char3.wav` |
    | Voice `Char_4` | `Voice_char4_1…4.wav` |
    | Voice `Char_5` | `Voice_char5_1…4.wav` |
    | Voice `Enemy_2`, `Enemy_4` | `Giọng Enemy_2 Enemy_4.wav` |
    | Voice `Enemy_3`, `Enemy_5` | `Giọng Enemy_3_5.mp3` |
    | Voice `Mad_King` | `Giọng Mad King.wav` |
    | MonsterStunned | `fx_Quái bị choáng.mp3` |
    | TrapClampHit | `Enemy dính bẫy kẹp.wav` |
    | TrapClampClose | `sfx_bẫy đóng.wav` |
    | BombExplode | `sfx_bom nổ.mp3` |
    | Win / Lose | `fx_thắng.mp3` / `fx_thua.mp3` |
  - `static class AudioService { AudioCatalog Catalog; void Play(AudioEvent e, Vector3? at = null); void Voice(string characterFolder, int actorId); void SetMuted(bool m); }` — nguồn 2D dùng chung (pool 8), chọn ngẫu nhiên trong danh sách clip; `Voice` đi qua `VoiceLimiter`.
  - `sealed class VoiceLimiter { VoiceLimiter(float cooldown); bool TryUse(int actorId, float now); }` — cooldown 2.5 s mỗi actor.
  - `CharacterVoice : MonoBehaviour { string Folder; }` gắn trên prefab nhân vật/quái.
  - Điểm phát: người chơi/NPC nhặt vật phẩm → `Voice(folder)` (+ `ItemPickup` nếu có); NPC chuyển sang Flee → `Voice`; quái từ không đuổi sang Chase → `Voice(folder)`; quái bắt đầu choáng → `MonsterStunned`; bẫy kẹp sập → `TrapClampClose` + `TrapClampHit`; bom nổ → `BombExplode`; thắng/thua → `Win`/`Lose`.
  - `AudioImportSetup.Apply()` — mọi clip trong `Assets/Audio`: `forceToMono = true`, `loadType = CompressedInMemory`, `compressionFormat = Vorbis`, `quality = 0.5`; chỉ sửa cài đặt import.
  - Tắt tiếng: `SetMuted` ↔ `ProgressData.Muted` ↔ `AudioListener.pause` (phối hợp với `AdService`).

- [ ] **Step 1: Viết test thất bại**
```csharp
[Test] public void VoiceLimiter_RateLimitsPerActor() { var l = new VoiceLimiter(2.5f); Assert.IsTrue(l.TryUse(1, 0f)); Assert.IsFalse(l.TryUse(1, 2f)); Assert.IsTrue(l.TryUse(2, 2f)); Assert.IsTrue(l.TryUse(1, 2.6f)); }
[Test] public void Catalog_MapsSpecFiles() { /* mở AudioCatalog.asset: VoicesFor("Char_4").Length == 4, VoicesFor("Enemy_5")[0].name == "Giọng Enemy_3_5", ClipsFor(BombExplode)[0].name == "sfx_bom nổ" */ }
[Test] public void AudioImport_IsVorbisMono() { /* mọi AudioImporter trong Assets/Audio: forceToMono, Vorbis */ }
[UnityTest] public IEnumerator Monster_StartChase_PlaysItsVoiceOnce() { /* AudioService ghi lại lần phát (hook test); quái Enemy_4 thấy người chơi → đúng 1 lần voice Enemy_4 trong 2 s */ }
[UnityTest] public IEnumerator Mute_SilencesAndPersists() { /* SetMuted(true) → AudioListener.pause true, Progress.Muted true */ }
[UnityTest] public IEnumerator MissingClip_IsSilent_NoError() { /* Play(TimeWarning) khi không có clip → không log lỗi */ }
```
- [ ] **Step 2:** Chạy các filter tương ứng → FAIL.
- [ ] **Step 3:** Cài đặt; chạy `AudioImportSetup.Apply`, `AudioCatalogBuilder.Build`, rồi `SandboxSceneBuilder.Build`.
- [ ] **Step 4:** Chạy lại → PASS; `all.sh` → PASS.
- [ ] **Step 5:** `git commit -m "feat: audio catalog, service, voices and import settings"`

---

### Task 7: Bản build CrazyGames và tài liệu nộp game

**Files:** Create `docs/superpowers/crazygames-submission.md`; Modify `Editor/WebBuild.cs` (build cả 3 scene theo Build Settings; không đổi PlayerSettings vĩnh viễn — đặt và khôi phục), `docs/superpowers/plans/build-size-log.md`; Test: cập nhật `PlayMode/SandboxSmokeTests.cs` → `FullLoopSmokeTests` (Boot → màn 1 → thắng giả lập → midgame local → kết quả → Menu, không lỗi log, chặn thời gian bằng realtime).

**Interfaces:**
- Produces:
  - `crazygames-submission.md`: các bước build bằng cửa sổ `CrazySDK` (Release, Brotli, `Builds/CrazyGamesRelease`, tải lên toàn bộ thư mục); tích "Progress Save" (Data module) và Full Launch; kiểm thử ở localhost (SDK chế độ local hiện chữ giả cho quảng cáo); Chrome/Edge, chuột + bàn phím + cảm ứng; iOS bị tắt mặc định cho Unity; không quảng cáo ngoài SDK; điều khoản/quyền riêng tư không cần vì không thu dữ liệu cá nhân ngoài SDK; lưu ý reimport SDK làm mất whitelist sitelock.

- [ ] **Step 1:** Viết `FullLoopSmokeTests.Boot_Play_Win_Midgame_Result_Menu` → FAIL (chưa có luồng nếu chạy trước Task 5 — nếu đã có, ghi nhận là test hồi quy).
- [ ] **Step 2:** Cập nhật `WebBuild`, chạy build Web (nền, 10–20 phút), ghi kích thước vào `build-size-log.md` (cùng cách đo Brotli như dòng đầu: tổng file `.br` + file khác).
- [ ] **Step 3:** Người dùng (hoặc người thực hiện nếu Editor cho phép batch) build bằng cửa sổ `CrazySDK` Release và mở thử ở localhost; ghi kết quả vào tài liệu nộp game.
- [ ] **Step 4:** `all.sh` → PASS.
- [ ] **Step 5:** `git commit -m "docs: crazygames submission checklist; full-loop smoke test and build size"`
