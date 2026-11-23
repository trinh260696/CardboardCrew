# Cardboard Crew — Kế hoạch 1: Lõi lối chơi (bản chơi được trên bản đồ thử)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Một màn chơi được trên bản đồ thử (sandbox): người chơi di chuyển, đội hộp giấy, nấp; NPC tự nhặt đồ và trốn; quái 8 bậc tuần tra, nhìn, đuổi, tìm, tấn công; đồng hồ đếm ngược và thắng/thua — dùng asset Spine có sẵn.

**Architecture:** Luật chơi và quyết định AI là các lớp C# thuần trong assembly `CardboardCrew.Core` (kiểm bằng EditMode test, không cần scene). MonoBehaviour trong `CardboardCrew.Game` chỉ nối các lớp đó với Unity (NavMeshAgent, Input System, Spine, UI). Thế giới 3D phẳng + NavMesh; nhân vật Spine quay về camera (billboard).

**Tech Stack:** Unity 6000.3.28f1, URP 17.3 (Universal Renderer), spine-unity 3.8 (đã có trong `Assets/Spine`), Input System 1.20, AI Navigation (`com.unity.ai.navigation`), Unity Test Framework 1.6 (NUnit), TextMeshPro (đi kèm uGUI 2.0).

**Spec:** `docs/superpowers/specs/2026-11-14-casual-stealth-collector-design.md`

### Lộ trình các kế hoạch

Spec gồm nhiều hệ thống độc lập nên chia thành 4 kế hoạch, mỗi cái tạo ra bản chạy được:
1. **Kế hoạch này — Lõi lối chơi** (mục 5, 7 phần luật màn, 8 phần nhân vật của spec).
2. Booster & bẫy (mục 6): kho booster, 9 booster + 5 loại bẫy, choáng, thức ăn, tránh bom/bẫy.
3. CrazyGames SDK, quảng cáo, lưu tiến trình, menu/luồng màn hình, hệ thống âm thanh (mục 3, 6 phần kiếm tiền, 8 phần âm thanh, 9).
4. Nội dung & build web: 3 kiểu địa hình, 10 màn, ảnh môi trường tạm, gỡ gói thừa, tối ưu và đo kích thước build (mục 2, 3, 7, 8).

## Global Constraints

- Unity **6000.3.28f1**; render pipeline **URP**; nền tảng đích **Web (WebGL)**.
- Thư mục dự án: `D:\GIT\AnimalCrazy\CardboardCrew\My project`; git repo gốc là `D:\GIT\AnimalCrazy\CardboardCrew`. Mọi đường dẫn trong kế hoạch tính từ thư mục dự án.
- Code mới nằm trong `Assets/Game/`; **không sửa** `Assets/MyAsset`, `Assets/Spine`, `Assets/Spine Examples`, `Assets/Audio`.
- Namespace: `CardboardCrew.Core` (logic thuần), `CardboardCrew.Game` (MonoBehaviour), `CardboardCrew.EditorTools` (Editor).
- Input: chỉ Input System mới (`activeInputHandler: 1`); điện thoại dùng `OnScreenStick`/`OnScreenButton` của Input System.
- Luật cố định từ spec: thua khi hết giờ hoặc quái chạm người chơi; vật phẩm tính ngay khi chạm, cộng chung người chơi + NPC; hết NPC không thua ngay; hộp giấy bật/tắt không giới hạn, tốc độ còn **½**; hộp che mắt quái bậc **0–6**, bậc **7** nhìn thấu; quái bị che mắt va vào người đội hộp → an toàn; quái bậc 0–6 đang đuổi mà mục tiêu đội hộp → mất dấu; quái thấy cả NPC và người chơi → **ưu tiên người chơi**, đang đuổi NPC mà thấy người chơi → chuyển sang người chơi; NPC không nhặt vật phẩm có người chơi đứng cạnh (bán kính **2 m**); bậc 0 không có bước tìm kiếm; nấp khi không bị nhìn thấy → không quái nào tìm ra; bị nhìn thấy lúc chui vào → bậc 6–7 bắt được.
- Không xóa/đổi tên file của người dùng khi chưa hỏi.

**Lệnh chạy test** (Unity Editor phải **đóng** dự án này khi chạy batchmode):
```bash
"/c/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/editmode.xml -logFile Logs/editmode.log
```
PlayMode: thay `EditMode` bằng `PlayMode` và tên file kết quả. Thành công = mã thoát `0` và `Logs/*.xml` có `result="Passed"`; thất bại do biên dịch thì `Logs/*.log` có `error CS`. Có thể lọc bằng `-testFilter <TênLớpTest>`.

## Review Focus

1. **Người chơi và NPC chạm cùng một vật phẩm trong cùng khung hình** → chỉ tính 1 lần. Test: Task 8 `Collectible_CountsOnlyFirstCollector`.
2. **Nhặt vật phẩm cuối đúng khung hình đồng hồ về 0** → thắng (nhặt được xử lý trước khi trừ giờ; sau khi đã thắng/thua mọi sự kiện bị bỏ qua). Test: Task 2 `Tick_AfterWin_DoesNotLose`, `PlayerCaught_AfterWin_Ignored`.
3. **Mọi chỗ nấp đều đã có người** → NPC đội hộp thay vì đứng chờ. Test: Task 6 `Danger_NoFreeSpot_GoesBoxed`, `Flee_SpotTakenMeanwhile_GoesBoxed`.
4. **Vật phẩm/chỗ nấp NavMesh không tới được, hoặc NPC kẹt** → bỏ qua vật phẩm không tới được; kẹt quá **3 giây** thì chọn mục tiêu khác. Test: Task 6 `Choose_SkipsUnreachable`; Task 9 `Npc_StuckTimeout_PicksAnotherItem`.
5. **Vật phẩm NPC đang đi tới bị người khác nhặt mất** → NPC chọn lại ngay khung hình sau, không đi tới chỗ trống. Test: Task 9 `Npc_TargetItemTaken_Retargets`.

---

## Cấu trúc file

```
Assets/Game/
  Scripts/Core/            CardboardCrew.Core.asmdef (chỉ tham chiếu UnityEngine)
    MatchRules.cs          luật màn: đồng hồ, đếm vật phẩm, thắng/thua
    MonsterTierData.cs     dữ liệu 1 bậc quái + MonsterTierDefaults (8 bậc)
    Perception.cs          TargetState, Perception.CanSee/CanCatch
    TargetSelector.cs      TargetKind, SeenTarget, TargetSelector.Choose
    MonsterBrain.cs        máy trạng thái quái
    NpcSkillData.cs        thông số AI của NPC
    NpcItemPicker.cs       chọn vật phẩm cho NPC
    NpcBrain.cs            máy trạng thái NPC
    AnimationResolver.cs   AnimKey + chọn tên hoạt cảnh Spine có sẵn
  Scripts/Game/            CardboardCrew.Game.asmdef (Core, spine-unity, Unity.AI.Navigation, Unity.InputSystem, Unity.TextMeshPro, UnityEngine.UI)
    Data/LevelDefinition.cs, Data/MonsterTierProfile.cs, Data/NpcSkillProfile.cs, Data/AnimationProfile.cs
    Actors/Hideable.cs, Actors/HidingSpot.cs, Actors/Collectible.cs, Actors/PlayerController.cs,
    Actors/MonsterController.cs, Actors/NpcController.cs, Actors/PatrolRoute.cs
    Presentation/CharacterAnimator.cs, Presentation/Billboard.cs, Presentation/CameraFollow.cs, Presentation/Hud.cs
    Match/MatchController.cs, Match/ActorRegistry.cs
  Editor/                  CardboardCrew.EditorTools.asmdef (Editor only)
    DataAssetGenerator.cs  tạo 8 MonsterTierProfile, NpcSkillProfile, AnimationProfile theo spec
    SandboxSceneBuilder.cs dựng scene thử
  Data/                    asset sinh ra (Tiers/, Npc/, Animation/, Levels/)
  Prefabs/                 Player, Npc_Char2..5, Monster_<tên>, HidingSpot, Collectible
  Scenes/Sandbox.unity
  Input/GameControls.inputactions
  Art/Placeholder/         ảnh tạm: hộp giấy, vật phẩm, mặt đất, tường, chỗ nấp
  Tests/EditMode/          CardboardCrew.Tests.EditMode.asmdef
  Tests/PlayMode/          CardboardCrew.Tests.PlayMode.asmdef
```

---

### Task 1: Chuẩn bị repo và dự án

**Files:**
- Create: `.gitignore` (trong thư mục dự án — `.gitignore` ở gốc repo chỉ khớp `/Library/` tại gốc nên **không** bỏ qua `My project/Library`)
- Modify: `Packages/manifest.json` (thêm `"com.unity.ai.navigation": "2.0.9"` hoặc bản mới nhất mà Package Manager của 6000.3 đề xuất)
- Create: `Assets/Settings/UniversalRenderer.asset`; Modify: `Assets/Settings/UniversalRP.asset` (dùng Universal Renderer thay `Renderer2D`, vì thế giới là 3D)
- Create: 5 file `.asmdef` theo cấu trúc trên; `Assets/Game/Tests/EditMode/SmokeTests.cs`

**Interfaces:**
- Produces: assembly `CardboardCrew.Core`, `CardboardCrew.Game`, `CardboardCrew.EditorTools`, `CardboardCrew.Tests.EditMode`, `CardboardCrew.Tests.PlayMode`.

- [ ] **Step 1:** Tạo `.gitignore` bằng nội dung Unity.gitignore chuẩn (bản ở gốc repo, bỏ dấu `/` đầu các dòng `Library/Temp/Obj/Build/Builds/Logs/UserSettings`). Chạy `git status --short "My project" | grep -c Library` → kết quả `0`.
- [ ] **Step 2:** Thêm gói AI Navigation; đổi renderer của `UniversalRP.asset` sang Universal Renderer (Forward). Thêm asmdef. Viết `SmokeTests.TestRunnerWorks` chỉ gồm `Assert.Pass()` (Task 2 sẽ đổi thành khẳng định `typeof(MatchRules)` không null).
- [ ] **Step 3:** Chạy lệnh test EditMode. Expected: `Passed`, log không có `error CS` (xác nhận spine-unity 3.8 biên dịch trên Unity 6).
- [ ] **Step 4:** Mở `Assets/Scenes/SampleScene.unity` trong Editor (người dùng hoặc batchmode) và xác nhận không lỗi hồng (pink) với Universal Renderer. Nếu Spine hiển thị sai, ghi lại trước khi tiếp.
- [ ] **Step 5:** Commit toàn bộ dự án lần đầu (Assets, Packages, ProjectSettings, `.gitignore`, docs):
```bash
git add "My project/.gitignore" "My project/Assets" "My project/Packages" "My project/ProjectSettings" "My project/docs"
git commit -m "chore: track Unity project, add navigation package and test assemblies"
```

---

### Task 2: Luật màn — `MatchRules`

**Files:** Create `Assets/Game/Scripts/Core/MatchRules.cs`; Test `Assets/Game/Tests/EditMode/MatchRulesTests.cs`

**Interfaces:**
- Produces:
  - `enum MatchState { Playing, Won, Lost }`, `enum LoseReason { None, TimeUp, PlayerCaught }`
  - `sealed class MatchRules(int targetItems, float timeLimitSeconds)` — ném `ArgumentOutOfRangeException` nếu `targetItems <= 0` hoặc `timeLimitSeconds <= 0`.
  - Thuộc tính: `int TargetItems`, `int Collected`, `float TimeLeft`, `MatchState State`, `LoseReason LoseReason`; `event Action<MatchState> StateChanged`.
  - Phương thức: `void RegisterPickup()`, `void Tick(float deltaSeconds)`, `void PlayerCaught()`. Khi `State != Playing` mọi lời gọi không làm gì.

- [ ] **Step 1: Viết test thất bại**
```csharp
[Test] public void RegisterPickup_ReachingTarget_Wins() {
    var r = new MatchRules(2, 60f); r.RegisterPickup(); r.RegisterPickup();
    Assert.AreEqual(MatchState.Won, r.State); Assert.AreEqual(2, r.Collected); }
[Test] public void Tick_ToZero_LosesTimeUp() {
    var r = new MatchRules(5, 10f); r.Tick(10f);
    Assert.AreEqual(MatchState.Lost, r.State); Assert.AreEqual(LoseReason.TimeUp, r.LoseReason); Assert.AreEqual(0f, r.TimeLeft); }
[Test] public void PlayerCaught_Loses() {
    var r = new MatchRules(5, 10f); r.PlayerCaught();
    Assert.AreEqual(LoseReason.PlayerCaught, r.LoseReason); }
[Test] public void Tick_AfterWin_DoesNotLose() {
    var r = new MatchRules(1, 1f); r.RegisterPickup(); r.Tick(5f);
    Assert.AreEqual(MatchState.Won, r.State); }
[Test] public void PlayerCaught_AfterWin_Ignored() {
    var r = new MatchRules(1, 1f); r.RegisterPickup(); r.PlayerCaught();
    Assert.AreEqual(MatchState.Won, r.State); Assert.AreEqual(LoseReason.None, r.LoseReason); }
[Test] public void StateChanged_FiresOnce() {
    var r = new MatchRules(1, 5f); int n = 0; r.StateChanged += _ => n++;
    r.RegisterPickup(); r.RegisterPickup(); r.Tick(9f); Assert.AreEqual(1, n); }
[Test] public void Ctor_InvalidArgs_Throw() {
    Assert.Throws<ArgumentOutOfRangeException>(() => new MatchRules(0, 5f));
    Assert.Throws<ArgumentOutOfRangeException>(() => new MatchRules(3, 0f)); }
```
- [ ] **Step 2:** Chạy `-testFilter MatchRulesTests`. Expected: lỗi biên dịch `MatchRules` không tồn tại.
- [ ] **Step 3:** Cài đặt `MatchRules` theo Interfaces. `TimeLeft` kẹp về `0`. Sửa `SmokeTests` thành khẳng định `typeof(MatchRules)` không null.
- [ ] **Step 4:** Chạy lại. Expected: tất cả PASS.
- [ ] **Step 5:** `git commit -m "feat(core): match rules with timer, pickups, win/lose"`

---

### Task 3: Dữ liệu 8 bậc quái

**Files:** Create `Assets/Game/Scripts/Core/MonsterTierData.cs`, `Assets/Game/Scripts/Game/Data/MonsterTierProfile.cs`, `Assets/Game/Editor/DataAssetGenerator.cs` (phần bậc quái); Test `Assets/Game/Tests/EditMode/MonsterTierDefaultsTests.cs`

**Interfaces:**
- Produces:
  - `[Serializable] sealed class MonsterTierData { int Level; float MoveSpeed; float SightRange; float SightAngleDegrees; float SearchSeconds; bool BlindedByBox; bool LuredByFood; bool AvoidsBombs; bool FooledByTraps; bool SeesThroughHiding; }` (field public, để Kế hoạch 2 dùng các cờ booster).
  - `static class MonsterTierDefaults { MonsterTierData For(int level); const int MinLevel = 0, MaxLevel = 7; }` — ném `ArgumentOutOfRangeException` ngoài 0..7.
  - `MonsterTierProfile : ScriptableObject { MonsterTierData Data; }`
  - Menu `CardboardCrew/Generate Data Assets` tạo `Assets/Game/Data/Tiers/Tier0..Tier7.asset` từ `MonsterTierDefaults` (không ghi đè asset đã có).

Giá trị khởi điểm (cân chỉnh khi chơi thử; cột cờ lấy đúng bảng mục 5.4 của spec):

| Level | MoveSpeed | SightRange | SearchSeconds | BlindedByBox | LuredByFood | AvoidsBombs | FooledByTraps | SeesThroughHiding |
|---|---|---|---|---|---|---|---|---|
| 0 | 2.0 | 4 | 0 | T | T | F | T | F |
| 1 | 2.4 | 4 | 2 | T | T | F | T | F |
| 2 | 2.8 | 6 | 3 | T | T | F | T | F |
| 3 | 2.0 | 8 | 3 | T | T | F | T | F |
| 4 | 2.0 | 8 | 4 | T | F | F | T | F |
| 5 | 3.2 | 9 | 4 | T | F | T | T | F |
| 6 | 3.2 | 10 | 5 | T | F | T | T | T |
| 7 | 3.2 | 10 | 6 | F | F | T | F | T |

`SightAngleDegrees = 100` cho mọi bậc. Tốc độ người chơi (Task 8) là `3.5`, nên bậc 5–7 vẫn chậm hơn người chơi.

- [ ] **Step 1: Viết test thất bại**
```csharp
[TestCase(0, 0f)] [TestCase(1, 2f)] [TestCase(7, 6f)]
public void SearchSeconds_PerTier(int lvl, float s) => Assert.AreEqual(s, MonsterTierDefaults.For(lvl).SearchSeconds);
[Test] public void OnlyTier7_SeesThroughBox() {
    for (int i = 0; i <= 6; i++) Assert.IsTrue(MonsterTierDefaults.For(i).BlindedByBox, $"tier {i}");
    Assert.IsFalse(MonsterTierDefaults.For(7).BlindedByBox); }
[Test] public void OnlyTier7_DetectsTraps() {
    for (int i = 0; i <= 6; i++) Assert.IsTrue(MonsterTierDefaults.For(i).FooledByTraps);
    Assert.IsFalse(MonsterTierDefaults.For(7).FooledByTraps); }
[Test] public void FoodLures_Tiers0To3() {
    for (int i = 0; i <= 7; i++) Assert.AreEqual(i <= 3, MonsterTierDefaults.For(i).LuredByFood); }
[Test] public void AvoidBombs_Tiers5Plus_SeeHiding_Tiers6Plus() {
    for (int i = 0; i <= 7; i++) { Assert.AreEqual(i >= 5, MonsterTierDefaults.For(i).AvoidsBombs);
                                   Assert.AreEqual(i >= 6, MonsterTierDefaults.For(i).SeesThroughHiding); } }
[Test] public void Tier3_SpeedEqualsTier0() => Assert.AreEqual(MonsterTierDefaults.For(0).MoveSpeed, MonsterTierDefaults.For(3).MoveSpeed);
[Test] public void OutOfRange_Throws() { Assert.Throws<ArgumentOutOfRangeException>(() => MonsterTierDefaults.For(8)); }
```
- [ ] **Step 2:** Chạy `-testFilter MonsterTierDefaultsTests`. Expected: lỗi biên dịch.
- [ ] **Step 3:** Cài đặt `MonsterTierData`, `MonsterTierDefaults` (bảng trên), `MonsterTierProfile`, và menu generator.
- [ ] **Step 4:** Chạy test → PASS. Chạy generator bằng `-executeMethod CardboardCrew.EditorTools.DataAssetGenerator.GenerateAll -quit` (batchmode) → có 8 file `Assets/Game/Data/Tiers/Tier*.asset`.
- [ ] **Step 5:** `git commit -m "feat(core): eight monster intelligence tiers"`

---

### Task 4: Nhận biết và chọn mục tiêu

**Files:** Create `Assets/Game/Scripts/Core/Perception.cs`, `Assets/Game/Scripts/Core/TargetSelector.cs`; Test `Assets/Game/Tests/EditMode/PerceptionTests.cs`, `TargetSelectorTests.cs`

**Interfaces:**
- Consumes: `MonsterTierData` (Task 3).
- Produces:
  - `struct TargetState { Vector3 Position; bool UnderBox; bool InHiding; bool SeenEnteringHiding; }`
  - `static class Perception`:
    - `bool CanSee(MonsterTierData tier, Vector3 eye, Vector3 forward, TargetState t, bool lineOfSightClear)` — so trên mặt phẳng XZ (bỏ Y): trong `SightRange`, trong nửa góc `SightAngleDegrees/2`, `lineOfSightClear`; rồi: `UnderBox && BlindedByBox` → false; `InHiding` → chỉ true khi `SeesThroughHiding && SeenEnteringHiding`.
    - `bool CanCatch(MonsterTierData tier, TargetState t)` — `UnderBox && BlindedByBox` → false; `InHiding` → `SeesThroughHiding && SeenEnteringHiding`; còn lại true.
  - `enum TargetKind { Player, Npc }`; `readonly struct SeenTarget(int id, TargetKind kind, Vector3 position, float distance)`.
  - `static class TargetSelector { SeenTarget? Choose(IReadOnlyList<SeenTarget> seen); }` — có người chơi thì chọn người chơi; không thì NPC gần nhất; rỗng → null.

- [ ] **Step 1: Viết test thất bại** (`T(n)` = `MonsterTierDefaults.For(n)`; quái ở gốc tọa độ nhìn theo +Z)
```csharp
[Test] public void SeesTargetInFront() => Assert.IsTrue(Perception.CanSee(T(0), Vector3.zero, Vector3.forward, At(0,3), true));
[Test] public void NotBeyondRange() => Assert.IsFalse(Perception.CanSee(T(0), Vector3.zero, Vector3.forward, At(0,4.5f), true));
[Test] public void NotBehind() => Assert.IsFalse(Perception.CanSee(T(7), Vector3.zero, Vector3.forward, At(0,-2), true));
[Test] public void NotThroughWalls() => Assert.IsFalse(Perception.CanSee(T(7), Vector3.zero, Vector3.forward, At(0,2), false));
[Test] public void IgnoresHeightDifference() => Assert.IsTrue(Perception.CanSee(T(0), new Vector3(0,1.5f,0), Vector3.forward, At(0,3), true));
[Test] public void Box_BlindsTier6_NotTier7() {
    var t = At(0,2); t.UnderBox = true;
    Assert.IsFalse(Perception.CanSee(T(6), Vector3.zero, Vector3.forward, t, true));
    Assert.IsTrue(Perception.CanSee(T(7), Vector3.zero, Vector3.forward, t, true)); }
[Test] public void Hiding_Unseen_NobodyFinds() {
    var t = At(0,2); t.InHiding = true;
    Assert.IsFalse(Perception.CanSee(T(7), Vector3.zero, Vector3.forward, t, true)); Assert.IsFalse(Perception.CanCatch(T(7), t)); }
[Test] public void Hiding_SeenEntering_Tier6Catches_Tier5Fooled() {
    var t = At(0,2); t.InHiding = true; t.SeenEnteringHiding = true;
    Assert.IsTrue(Perception.CanCatch(T(6), t)); Assert.IsFalse(Perception.CanCatch(T(5), t)); }
[Test] public void BlindedMonsterBumpingBox_IsSafe() { var t = At(0,0.5f); t.UnderBox = true; Assert.IsFalse(Perception.CanCatch(T(0), t)); }
// TargetSelectorTests
[Test] public void PrefersPlayerOverCloserNpc() {
    var c = TargetSelector.Choose(new[] { new SeenTarget(2, TargetKind.Npc, Vector3.zero, 1f), new SeenTarget(1, TargetKind.Player, Vector3.zero, 6f) });
    Assert.AreEqual(1, c.Value.Id); }
[Test] public void NearestNpcWhenNoPlayer() { /* hai NPC khoảng cách 5 và 2 → chọn id của NPC 2 m */ }
[Test] public void EmptyReturnsNull() => Assert.IsNull(TargetSelector.Choose(Array.Empty<SeenTarget>()));
```
- [ ] **Step 2:** Chạy `-testFilter "PerceptionTests|TargetSelectorTests"` → lỗi biên dịch.
- [ ] **Step 3:** Cài đặt theo Interfaces.
- [ ] **Step 4:** Chạy lại → PASS.
- [ ] **Step 5:** `git commit -m "feat(core): monster perception and target priority"`

---

### Task 5: Máy trạng thái quái — `MonsterBrain`

**Files:** Create `Assets/Game/Scripts/Core/MonsterBrain.cs`; Test `Assets/Game/Tests/EditMode/MonsterBrainTests.cs`

**Interfaces:**
- Consumes: `MonsterTierData`, `SeenTarget`.
- Produces:
  - `enum MonsterState { Patrol, Chase, Search, Attack, Stunned }`
  - `sealed class MonsterBrain(MonsterTierData tier)`; `const float AttackSeconds = 0.6f`.
  - Thuộc tính: `MonsterState State`, `int? TargetId`, `Vector3 LastKnownPosition`.
  - `void Tick(float dt, SeenTarget? target)` — `target` là kết quả `TargetSelector.Choose` của khung hình này.
  - `void BeginAttack(int targetId)` (chỉ khi `Chase`), `event Action<int> AttackLanded` (bắn sau `AttackSeconds`, rồi về `Patrol`).
  - `void Stun(float seconds)` — vào `Stunned` từ mọi trạng thái, hủy đòn đang đánh; hết giờ → `Patrol` (Kế hoạch 2 dùng).

Chuyển trạng thái: Patrol/Search + có target → Chase (cập nhật `TargetId`, `LastKnownPosition` mỗi tick có target, kể cả khi đổi mục tiêu). Chase + không target → Search nếu `SearchSeconds > 0`, ngược lại Patrol. Search hết `SearchSeconds` → Patrol.

- [ ] **Step 1: Viết test thất bại**
```csharp
[Test] public void SeeingTarget_StartsChase() { var b = new MonsterBrain(T(1)); b.Tick(0.1f, Npc(5)); Assert.AreEqual(MonsterState.Chase, b.State); Assert.AreEqual(5, b.TargetId); }
[Test] public void Tier0_LosingTarget_ReturnsToPatrol() { var b = new MonsterBrain(T(0)); b.Tick(0.1f, Npc(5)); b.Tick(0.1f, null); Assert.AreEqual(MonsterState.Patrol, b.State); }
[Test] public void Tier1_LosingTarget_SearchesThenPatrols() {
    var b = new MonsterBrain(T(1)); b.Tick(0.1f, Npc(5)); b.Tick(0.1f, null);
    Assert.AreEqual(MonsterState.Search, b.State); b.Tick(2.01f, null); Assert.AreEqual(MonsterState.Patrol, b.State); }
[Test] public void ChasingNpc_SwitchesToPlayer() { var b = new MonsterBrain(T(2)); b.Tick(0.1f, Npc(5)); b.Tick(0.1f, Player(1)); Assert.AreEqual(1, b.TargetId); }
[Test] public void Attack_LandsAfterDuration() {
    var b = new MonsterBrain(T(0)); int hit = -1; b.AttackLanded += id => hit = id;
    b.Tick(0.1f, Npc(5)); b.BeginAttack(5); b.Tick(0.5f, null); Assert.AreEqual(-1, hit);
    b.Tick(0.11f, null); Assert.AreEqual(5, hit); Assert.AreEqual(MonsterState.Patrol, b.State); }
[Test] public void Stun_CancelsAttack() {
    var b = new MonsterBrain(T(0)); bool hit = false; b.AttackLanded += _ => hit = true;
    b.Tick(0.1f, Npc(5)); b.BeginAttack(5); b.Stun(2f); b.Tick(1f, null);
    Assert.IsFalse(hit); Assert.AreEqual(MonsterState.Stunned, b.State); b.Tick(1.01f, null); Assert.AreEqual(MonsterState.Patrol, b.State); }
[Test] public void Stunned_IgnoresTargets() { var b = new MonsterBrain(T(0)); b.Stun(1f); b.Tick(0.1f, Player(1)); Assert.AreEqual(MonsterState.Stunned, b.State); }
```
- [ ] **Step 2:** Chạy `-testFilter MonsterBrainTests` → lỗi biên dịch.
- [ ] **Step 3:** Cài đặt.
- [ ] **Step 4:** Chạy lại → PASS.
- [ ] **Step 5:** `git commit -m "feat(core): monster state machine"`

---

### Task 6: AI của NPC — chọn vật phẩm và máy trạng thái

**Files:** Create `Assets/Game/Scripts/Core/NpcSkillData.cs`, `NpcItemPicker.cs`, `NpcBrain.cs`, `Assets/Game/Scripts/Game/Data/NpcSkillProfile.cs`; Modify `DataAssetGenerator.cs` (tạo `Assets/Game/Data/Npc/NpcSkill_Low.asset`, `_Mid`, `_High`); Test `NpcItemPickerTests.cs`, `NpcBrainTests.cs`

**Interfaces:**
- Produces:
  - `[Serializable] sealed class NpcSkillData { float AlertRadius; float DangerRadius; float DangerWeight; float CalmDownSeconds; float YieldRadius = 2f; }` — giá trị Low/Mid/High: AlertRadius 3/5/7, DangerRadius 3/4/5, DangerWeight 1/4/8, CalmDownSeconds 3/2/1.5, YieldRadius 2 cho cả ba.
  - `readonly struct ItemCandidate(int id, Vector3 position, bool reachable, int claimedByNpcId)` — `claimedByNpcId = -1` nếu chưa ai nhận.
  - `static class NpcItemPicker { int? Choose(int npcId, Vector3 npcPos, Vector3 playerPos, IReadOnlyList<ItemCandidate> items, IReadOnlyList<Vector3> monsterPositions, NpcSkillData skill); }` — loại: không tới được; đã được NPC khác nhận; trong `YieldRadius` của người chơi (khoảng cách XZ). Điểm = khoảng cách XZ tới NPC + `DangerWeight` × số quái trong `DangerRadius` của vật phẩm; chọn điểm nhỏ nhất.
  - `enum NpcState { SeekItem, Flee, Hide, Boxed, Dead }`
  - `struct NpcSituation { bool BeingChased; float NearestMonsterDistance; bool HasFreeHidingSpot; bool ReachedHidingSpot; }`
  - `sealed class NpcBrain(NpcSkillData skill) { NpcState State; void Tick(float dt, NpcSituation s); void Kill(); }`

Luật `NpcBrain`: nguy hiểm = `BeingChased || NearestMonsterDistance <= AlertRadius`. SeekItem + nguy hiểm → Flee nếu `HasFreeHidingSpot`, ngược lại Boxed. Flee + `ReachedHidingSpot` → Hide; Flee + `!HasFreeHidingSpot` → Boxed. Hide/Boxed: cộng dồn thời gian yên ổn khi không nguy hiểm, có nguy hiểm thì đặt lại 0; đạt `CalmDownSeconds` → SeekItem. Dead không đổi nữa.

- [ ] **Step 1: Viết test thất bại**
```csharp
// NpcItemPickerTests (skill = Mid)
[Test] public void Choose_Nearest() { /* vật phẩm ở 2 m và 6 m, không quái → id của vật 2 m */ }
[Test] public void Choose_YieldsItemNextToPlayer() {
    var items = new[] { new ItemCandidate(1, new Vector3(1,0,0), true, -1), new ItemCandidate(2, new Vector3(8,0,0), true, -1) };
    Assert.AreEqual(2, NpcItemPicker.Choose(10, Vector3.zero, new Vector3(1.5f,0,0), items, Array.Empty<Vector3>(), Mid)); }
[Test] public void Choose_SkipsUnreachable() { /* vật gần reachable=false → chọn vật xa reachable */ }
[Test] public void Choose_SkipsClaimedByOtherNpc_KeepsOwnClaim() { /* claimedBy 11 bị loại, claimedBy 10 (chính nó) được giữ */ }
[Test] public void Choose_AvoidsGuardedItem() { /* vật 2 m có 1 quái cạnh bên (điểm 2+4=6) vs vật 5 m trống (5) → chọn vật 5 m */ }
[Test] public void Choose_NoneLeft_ReturnsNull() { /* danh sách rỗng → null */ }
// NpcBrainTests
[Test] public void Danger_WithFreeSpot_Flees() { var b = new NpcBrain(Mid); b.Tick(0.1f, S(chased:true, free:true)); Assert.AreEqual(NpcState.Flee, b.State); }
[Test] public void Danger_NoFreeSpot_GoesBoxed() { var b = new NpcBrain(Mid); b.Tick(0.1f, S(chased:true, free:false)); Assert.AreEqual(NpcState.Boxed, b.State); }
[Test] public void Flee_SpotTakenMeanwhile_GoesBoxed() { var b = new NpcBrain(Mid); b.Tick(0.1f, S(chased:true, free:true)); b.Tick(0.1f, S(chased:true, free:false)); Assert.AreEqual(NpcState.Boxed, b.State); }
[Test] public void Hide_CalmsDown_ThenSeeks() {
    var b = new NpcBrain(Mid); b.Tick(0.1f, S(chased:true, free:true)); b.Tick(0.1f, S(chased:true, free:true, reached:true));
    Assert.AreEqual(NpcState.Hide, b.State); b.Tick(1.9f, S()); Assert.AreEqual(NpcState.Hide, b.State);
    b.Tick(0.11f, S()); Assert.AreEqual(NpcState.SeekItem, b.State); }
[Test] public void Hide_DangerResetsCalmTimer() { /* yên 1.5s, rồi nguy hiểm 1 tick, rồi yên 1.5s → vẫn Hide */ }
[Test] public void AlertRadius_TriggersWithoutChase() { /* NearestMonsterDistance = 4.9 với Mid (5) → Flee; 5.1 → SeekItem */ }
[Test] public void Dead_IsFinal() { var b = new NpcBrain(Mid); b.Kill(); b.Tick(1f, S(chased:true, free:true)); Assert.AreEqual(NpcState.Dead, b.State); }
```
Các test có chú thích `/* … */` phải được viết đủ với đúng các giá trị ghi trong chú thích.
- [ ] **Step 2:** Chạy `-testFilter "NpcItemPickerTests|NpcBrainTests"` → lỗi biên dịch.
- [ ] **Step 3:** Cài đặt + `NpcSkillProfile : ScriptableObject { NpcSkillData Data; }` + generator.
- [ ] **Step 4:** Chạy lại → PASS; chạy generator → có 3 asset NpcSkill.
- [ ] **Step 5:** `git commit -m "feat(core): npc item picking and survival state machine"`

---

### Task 7: Hoạt cảnh Spine — ánh xạ trạng thái và billboard

**Files:** Create `Assets/Game/Scripts/Core/AnimationResolver.cs`, `Assets/Game/Scripts/Game/Data/AnimationProfile.cs`, `Assets/Game/Scripts/Game/Presentation/CharacterAnimator.cs`, `Presentation/Billboard.cs`; Modify `DataAssetGenerator.cs`; Test `AnimationResolverTests.cs`

**Interfaces:**
- Produces:
  - `enum AnimKey { Idle, Walk, Run, Scared, Stunned, Attack, Die, Win, Lose, Eat }`
  - `static class AnimationResolver { string Resolve(AnimKey key, IReadOnlyDictionary<AnimKey, string[]> map, ICollection<string> available); }` — ứng viên đầu tiên của `key` có trong `available`; không có thì ứng viên đầu tiên có của `Idle`; không có nữa thì phần tử đầu của `available`; `available` rỗng → `null`.
  - `AnimationProfile : ScriptableObject { [Serializable] Entry { AnimKey Key; string[] Candidates; } List<Entry> Entries; IReadOnlyDictionary<AnimKey,string[]> ToMap(); }`
  - `CharacterAnimator : MonoBehaviour { AnimationProfile Profile; void Play(AnimKey key, bool loop); float DurationOf(AnimKey key); void SetFacing(float velocityX); }` — đọc tên hoạt cảnh từ `SkeletonAnimation.Skeleton.Data.Animations` (spine-unity 3.8), không gọi lại `SetAnimation` nếu đang chạy đúng hoạt cảnh đó; `SetFacing` lật `Skeleton.ScaleX`.
  - `Billboard : MonoBehaviour` — `LateUpdate` đặt `transform.forward = camera.transform.forward`.

Generator tạo `Assets/Game/Data/Animation/Anim_<Thư mục>.asset` cho 15 thư mục nhân vật/quái + Rua theo bảng (ứng viên theo thứ tự ưu tiên; bất kỳ tên nào thiếu sẽ rơi về Idle qua resolver):

| Key | Ứng viên chung |
|---|---|
| Idle | idle |
| Walk | walk, walk2, run |
| Run | run, run2, run1, walk |
| Scared | run_scare, scare, scare2, shock, shocked |
| Stunned | shocked, shock, scare, burned, idle |
| Attack | attack, attack1, attack2, shock, angry |
| Die | die, lose, lose_burned, cry, scare |
| Win | win, happy, vay_tay, ok |
| Lose | lose, cry, scare |
| Eat | eat, eat_pho_mai |

Riêng `char_1` thêm `attacked` đứng đầu danh sách Die.

- [ ] **Step 1: Viết test thất bại**
```csharp
[Test] public void PicksFirstAvailableCandidate() => Assert.AreEqual("shocked", AnimationResolver.Resolve(AnimKey.Stunned, Map, new[] { "idle", "shocked", "scare" }));
[Test] public void Enemy2_AttackFallsBackToShock() => Assert.AreEqual("shock", AnimationResolver.Resolve(AnimKey.Attack, Map,
    new[] { "cry","cry2","eat","happy","happy2","idle","run","scare","shock","walk" }));
[Test] public void Char5_DieFallsBackToIdle() => Assert.AreEqual("idle", AnimationResolver.Resolve(AnimKey.Die, Map,
    new[] { "call","chi_tay","dua_tien","idle","run","walk" }));
[Test] public void NoIdle_UsesFirstAvailable() => Assert.AreEqual("animation", AnimationResolver.Resolve(AnimKey.Run, Map, new[] { "animation" }));
[Test] public void EmptyAvailable_ReturnsNull() => Assert.IsNull(AnimationResolver.Resolve(AnimKey.Idle, Map, Array.Empty<string>()));
```
(`Map` = bảng ứng viên chung ở trên.)
- [ ] **Step 2:** Chạy `-testFilter AnimationResolverTests` → lỗi biên dịch.
- [ ] **Step 3:** Cài đặt resolver, `AnimationProfile`, `CharacterAnimator`, `Billboard`, generator.
- [ ] **Step 4:** Chạy lại → PASS; chạy generator → 16 asset `Anim_*.asset`.
- [ ] **Step 5:** `git commit -m "feat: spine animation mapping with fallbacks and billboard"`

---

### Task 8: Diễn viên phía người chơi — Hideable, chỗ nấp, vật phẩm, người chơi, trận đấu

**Files:** Create `Actors/Hideable.cs`, `Actors/HidingSpot.cs`, `Actors/Collectible.cs`, `Actors/PlayerController.cs`, `Match/MatchController.cs`, `Match/ActorRegistry.cs`, `Data/LevelDefinition.cs`, `Presentation/CameraFollow.cs`, `Assets/Game/Input/GameControls.inputactions`; Test `Assets/Game/Tests/PlayMode/PlayerSideTests.cs`

**Interfaces:**
- Consumes: `MatchRules`, `TargetState`, `CharacterAnimator`.
- Produces:
  - `Hideable : MonoBehaviour { bool UnderBox; bool InHiding; bool SeenEnteringHiding; bool IsDead; TargetKind Kind; int Id; TargetState ToTargetState(); void SetBox(bool on); bool TryEnterHiding(HidingSpot spot, bool seenByAnyMonster); void ExitHiding(); event Action Died; void Die(); }` — `Die()` chạy hoạt cảnh Die rồi tắt va chạm; gọi lần hai không làm gì.
  - `HidingSpot : MonoBehaviour { bool IsFree; Vector3 EntryPoint; bool TryOccupy(Hideable h); void Release(Hideable h); }` — sức chứa 1.
  - `Collectible : MonoBehaviour { int Id; bool Taken; bool TryCollect(Hideable by); }` — lần đầu trả true, báo `MatchController.Instance.OnPickup()`, ẩn vật; các lần sau false.
  - `ActorRegistry` (singleton trong scene): danh sách `Hideable` còn sống, `Collectible` chưa nhặt, `HidingSpot`, `MonsterController`; cấp id tăng dần.
  - `LevelDefinition : ScriptableObject { float TimeLimitSeconds; int TargetItems; NpcSkillProfile NpcSkill; }`
  - `MatchController : MonoBehaviour { static MatchController Instance; LevelDefinition Level; MatchRules Rules; void OnPickup(); void OnPlayerCaught(); event Action<MatchState> Ended; }` — `Update` gọi `Rules.Tick(Time.deltaTime)`; khi kết thúc đặt `Time.timeScale = 0` và bắn `Ended`. Cảnh báo trong Console nếu số `Collectible` trong scene < `TargetItems`.
  - `PlayerController : MonoBehaviour` dùng `NavMeshAgent` (di chuyển bằng `agent.Move`), tốc độ `3.5`, dưới hộp `1.75`; action map `Gameplay`: `Move` (WASD/mũi tên/gamepad stick/OnScreenStick), `ToggleBox` (Space/nút), `Hide` (E/nút — chỉ khi đứng trong vùng của một `HidingSpot`; bấm lại để ra). Bị `Die()` → `MatchController.OnPlayerCaught()`.
  - `CameraFollow : MonoBehaviour { Transform Target; Vector3 Offset = (0, 9, -7); }` nhìn xuống ~52°, perspective FOV 40.

- [ ] **Step 1: Viết test PlayMode thất bại** (dựng đối tượng bằng code trên mặt phẳng có NavMesh build lúc chạy bằng `NavMeshSurface.BuildNavMesh()`)
```csharp
[UnityTest] public IEnumerator Collectible_CountsOnlyFirstCollector() {
    // player & npc cùng gọi TryCollect trên một vật trong cùng khung hình
    Assert.IsTrue(item.TryCollect(player)); Assert.IsFalse(item.TryCollect(npc));
    Assert.AreEqual(1, MatchController.Instance.Rules.Collected); yield return null; }
[UnityTest] public IEnumerator Box_HalvesPlayerSpeed() { /* SetBox(true) → controller.CurrentSpeed == 1.75f */ yield return null; }
[UnityTest] public IEnumerator HidingSpot_HoldsOnlyOne() { /* TryOccupy(a) true, TryOccupy(b) false, Release(a) rồi TryOccupy(b) true */ yield return null; }
[UnityTest] public IEnumerator PlayerDeath_EndsMatchLost() {
    player.Die(); yield return new WaitForSecondsRealtime(1.2f);
    Assert.AreEqual(LoseReason.PlayerCaught, MatchController.Instance.Rules.LoseReason); }
```
- [ ] **Step 2:** Chạy PlayMode `-testFilter PlayerSideTests` → lỗi biên dịch.
- [ ] **Step 3:** Cài đặt các lớp theo Interfaces; tạo `GameControls.inputactions` và sinh lớp C# của nó.
- [ ] **Step 4:** Chạy lại → PASS; chạy lại toàn bộ EditMode → PASS.
- [ ] **Step 5:** `git commit -m "feat: player, box, hiding spots, collectibles and match flow"`

---

### Task 9: Quái và NPC trong scene

**Files:** Create `Actors/MonsterController.cs`, `Actors/NpcController.cs`, `Actors/PatrolRoute.cs`; Test `Assets/Game/Tests/PlayMode/AiIntegrationTests.cs`

**Interfaces:**
- Consumes: `Perception`, `TargetSelector`, `MonsterBrain`, `NpcItemPicker`, `NpcBrain`, `Hideable`, `HidingSpot`, `Collectible`, `ActorRegistry`, `CharacterAnimator`, `MonsterTierProfile`, `NpcSkillProfile`.
- Produces:
  - `MonsterController : MonoBehaviour { MonsterTierProfile Tier; PatrolRoute Route; MonsterBrain Brain; bool IsChasing(Hideable h); }` — mỗi khung hình: với mọi `Hideable` còn sống tính `CanSee` (line of sight bằng `Physics.Linecast` lên layer `Walls` từ độ cao mắt 1 m) → `TargetSelector.Choose` → `Brain.Tick`. Chase: đích = vị trí mục tiêu; Search: đi tới `LastKnownPosition` rồi xoay quanh; Patrol: đi lần lượt các điểm `Route`. Khoảng cách XZ tới mục tiêu ≤ `0.8 m` và `CanCatch` → `BeginAttack`, phát hoạt cảnh Attack; `AttackLanded` → `victim.Die()` nếu nạn nhân chưa chết.
  - Khi một `Hideable` gọi `TryEnterHiding`, tham số `seenByAnyMonster` = có quái nào đang `CanSee` nó (lấy trước khi đặt `InHiding`).
  - `NpcController : MonoBehaviour { NpcSkillProfile Skill; NpcBrain Brain; int? TargetItemId; }` — mỗi `0.25 s` dựng `NpcSituation` (BeingChased = có quái `IsChasing(this)`, quái gần nhất, chỗ nấp trống gần nhất trong `AlertRadius × 2`) và chọn vật phẩm bằng `NpcItemPicker` khi ở SeekItem và chưa có mục tiêu hoặc mục tiêu đã bị nhặt; `reachable` = `NavMesh.CalculatePath(...).status == PathComplete`. Ở Boxed: `SetBox(true)` và đứng yên; rời Boxed/Hide thì bỏ hộp/ra khỏi chỗ nấp. Chạm vật phẩm → `TryCollect`. Không tiến được quá `0.3 m` trong `3 s` khi đang đi tới vật phẩm → đánh dấu vật đó không tới được cho NPC này và chọn lại. Hoạt cảnh: Walk/Run theo tốc độ, Scared khi Flee.
  - `PatrolRoute : MonoBehaviour { Transform[] Points; }`

- [ ] **Step 1: Viết test PlayMode thất bại** (mặt phẳng 20×20 m, NavMesh build lúc chạy, tường là cube layer `Walls`)
```csharp
[UnityTest] public IEnumerator Monster_SeesAndCatchesPlayer() { /* quái bậc 0 cách người chơi 3 m, người chơi đứng yên → trong 5 s: Rules.LoseReason == PlayerCaught */ }
[UnityTest] public IEnumerator Monster_PrefersPlayerOverNpc() { /* NPC 2 m, người chơi 3.5 m, cùng trong tầm → sau 0.2 s Brain.TargetId == id người chơi */ }
[UnityTest] public IEnumerator BoxedPlayer_IgnoredByTier0_CaughtByTier7() { /* người chơi đội hộp đứng yên; quái bậc 0: sau 5 s người chơi còn sống; quái bậc 7: bị bắt */ }
[UnityTest] public IEnumerator Npc_FleesIntoFreeHidingSpot() { /* NPC Mid, chỗ nấp cách 3 m, quái bậc 1 đuổi → trong 4 s NPC.Brain.State == Hide và Hideable.InHiding */ }
[UnityTest] public IEnumerator Npc_TargetItemTaken_Retargets() { /* NPC đang đi tới vật A; gọi A.TryCollect(player) → trong 0.5 s TargetItemId == id vật B */ }
[UnityTest] public IEnumerator Npc_StuckTimeout_PicksAnotherItem() { /* vật A sau bức tường kín nhưng NavMesh báo tới được qua một khe được chặn bằng NavMeshObstacle không carve → sau 3.5 s TargetItemId == id vật B */ }
[UnityTest] public IEnumerator Npc_YieldsItemToNearbyPlayer() { /* người chơi đứng 1 m cạnh vật A (gần NPC hơn) → TargetItemId == id vật B */ }
```
Các test có chú thích `/* … */` phải được viết đủ với đúng các giá trị ghi trong chú thích.
- [ ] **Step 2:** Chạy PlayMode `-testFilter AiIntegrationTests` → lỗi biên dịch.
- [ ] **Step 3:** Cài đặt theo Interfaces.
- [ ] **Step 4:** Chạy lại PlayMode và EditMode → PASS.
- [ ] **Step 5:** `git commit -m "feat: monster and npc controllers on navmesh"`

---

### Task 10: Scene thử, HUD, prefab và chạy thử thật

**Files:** Create `Assets/Game/Editor/SandboxSceneBuilder.cs`, `Presentation/Hud.cs`, ảnh tạm trong `Assets/Game/Art/Placeholder/` (hộp giấy, vật phẩm, mặt đất, tường, bụi cỏ, thùng gỗ, giếng, tủ — PNG đơn giản), prefab trong `Assets/Game/Prefabs/`, `Assets/Game/Data/Levels/Sandbox.asset`, `Assets/Game/Scenes/Sandbox.unity`

**Interfaces:**
- Consumes: mọi thứ ở Task 2–9.
- Produces:
  - `Hud : MonoBehaviour` (uGUI + TextMeshPro): đồng hồ `mm:ss`, `Vật phẩm x/y`, `NPC còn: n`, nút Hộp giấy (bật/tắt, đổi màu khi bật), nút Nấp (chỉ hiện khi đứng ở chỗ nấp), joystick ảo (`OnScreenStick`, chỉ hiện trên thiết bị cảm ứng), bảng Thắng/Thua với nút Chơi lại (tải lại scene, `Time.timeScale = 1`).
  - Menu `CardboardCrew/Build Sandbox Scene` (`SandboxSceneBuilder.Build()`): mặt đất 24×24 m, tường bao + 6 khối tường trong (layer `Walls`), 4 chỗ nấp (mỗi loại một cái), 14 vật phẩm, `Sandbox.asset` với `TimeLimitSeconds = 120`, `TargetItems = 12`, NpcSkill Mid; người chơi `char_1`; 4 NPC `Char_2..Char_5`; 3 quái: `Enemy_2` (bậc 0), `Enemy_4` (bậc 1), `Shark` (bậc 2), mỗi quái một lộ trình 3–4 điểm; `NavMeshSurface` đã bake; camera có `CameraFollow`; HUD.
  - Prefab nhân vật: gốc có `NavMeshAgent` + `Hideable`/`MonsterController`/`NpcController`, con có `SkeletonAnimation` (SkeletonData từ `Assets/MyAsset/<thư mục>`) + `Billboard` + `CharacterAnimator`; hộp giấy là sprite con, ẩn/hiện bằng `SetBox`.

- [ ] **Step 1:** Viết `SandboxSceneBuilder` và các prefab; chạy `-executeMethod CardboardCrew.EditorTools.SandboxSceneBuilder.Build -quit`. Expected: tạo `Assets/Game/Scenes/Sandbox.unity`, log không lỗi.
- [ ] **Step 2:** Viết EditMode test `SandboxSceneTests.Scene_HasEnoughItemsForTarget` (mở scene bằng `EditorSceneManager.OpenScene`, đếm `Collectible` ≥ `TargetItems` và đúng 4 NPC, 3 quái). Chạy → PASS.
- [ ] **Step 3:** Chạy toàn bộ EditMode + PlayMode → PASS.
- [ ] **Step 4: Chạy thử thật trong Editor** (người dùng mở `Sandbox.unity` và bấm Play, hoặc dùng skill `unity-pipeline` nếu đã cài gói): kiểm tra bằng mắt — nhân vật Spine hiện đúng và quay về camera; quái tuần tra, thấy, đuổi, đánh; NPC nhặt đồ, chạy trốn, nấp, đội hộp; HUD cập nhật; thắng khi đủ 12, thua khi hết giờ hoặc bị bắt. Ghi các lỗi tìm thấy thành việc sửa trong cùng task.
- [ ] **Step 5: Đo kích thước build Web** (Build Settings → Web, chỉ scene Sandbox, nén Brotli). Ghi kích thước thư mục `Build/` vào `docs/superpowers/plans/build-size-log.md` (ngày, kích thước, ghi chú). Chưa tối ưu ở kế hoạch này; chỉ cảnh báo nếu > 20 MB.
- [ ] **Step 6:** `git commit -m "feat: playable sandbox level with HUD"`
