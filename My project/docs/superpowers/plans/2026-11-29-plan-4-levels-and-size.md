# Cardboard Crew — Kế hoạch 4: 3 kiểu địa hình, 10 màn, giảm kích thước build

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Game có 10 màn thật trên 3 kiểu địa hình (làng, rừng, kho bãi), khó dần theo các núm vặn của spec mục 7, chơi được trọn từ Boot → Menu → màn 1…10; bản build CrazyGames nhỏ hơn hiện tại (≈15,8 MB/người chơi) và có báo cáo thành phần dung lượng.

**Architecture:** Mỗi màn được mô tả bằng một **bản thiết kế dữ liệu** (`LevelBlueprint`, C# thuần trong `CardboardCrew.Core` để kiểm bằng EditMode) và được dựng thành scene bằng một builder chung (`LevelSceneBuilder`) tái dùng các khối dựng của `SandboxSceneBuilder` (tách ra `LevelSceneKit`). Ba chủ đề địa hình là dữ liệu (`TerrainTheme`) + ảnh tạm do Claude vẽ. Giảm dung lượng: đo trước bằng BuildReport, gỡ gói không dùng, nén texture cho web, đo lại.

**Tech Stack:** như Kế hoạch 1–3 (Unity 6000.3.28f1, URP, spine-unity 3.8, AI Navigation, Input System, CrazyGames SDK).

**Spec:** `docs/superpowers/specs/2026-11-14-casual-stealth-collector-design.md` (mục 2 mục tiêu dung lượng, 3 ràng buộc, 5.4 bậc quái, 7 độ khó & cấu hình màn, 8 đồ họa). Nền: Kế hoạch 1–3 trong `docs/superpowers/plans/`.

## Global Constraints

- Ràng buộc chung Kế hoạch 1–3 vẫn giữ: Unity `D:/Unity3D/6000.3.28f1/Editor/Unity.exe`; không sửa *nội dung* file trong `Assets/MyAsset`, `Assets/Spine*`, `Assets/Audio`, `Assets/CrazySDK`; không commit `ProjectSettings/ProjectSettings.asset` (Unity tự thêm define SENTIS); test PlayMode chờ theo thời gian thật có giới hạn; test chạy Boot phải đặt `Platform.Installer = null`.
- **Ánh xạ quái theo bậc (người dùng chốt):** bậc 0 `Enemy_2`, `Enemy_3`; bậc 1 `Enemy_4`, `Enemy_5`; bậc 2 `Shark`; bậc 3 `Snake`; bậc 4 `Ca_sau`; bậc 5 `Dracula`; bậc 6 `Bach_tuoc`; bậc 7 `Mad_King`. NPC: `Char_2`…`Char_5` (tối đa 4 NPC/màn). Người chơi: `char_1`.
- **Chỗ nấp:** bụi cỏ, thùng gỗ, giếng, tủ (mỗi chủ đề vẽ lại màu sắc/kiểu dáng, giữ 4 loại).
- **Núm vặn mỗi màn (spec 7):** số quái, bậc từng quái, số NPC, kỹ năng NPC, số vật phẩm cần nhặt, vị trí vật phẩm (dễ thấy ↔ bị canh), số chỗ nấp, thời gian, booster nhặt được.
- **Bảng 10 màn (Claude đề xuất, cân chỉnh khi chơi thử):**

  | Màn | Địa hình | Bản đồ (m) | Quái (bậc) | NPC | Kỹ năng NPC | Cần nhặt / đặt | Thời gian (s) | Chỗ nấp | Booster nhặt được |
  |---|---|---|---|---|---|---|---|---|---|
  | 1 | Làng | 24 | 0, 0 | 4 | High | 8 / 11 | 150 | 8 | Food |
  | 2 | Làng | 24 | 0, 0, 1 | 4 | High | 9 / 12 | 140 | 8 | Bomb |
  | 3 | Làng | 26 | 0, 1, 1 | 4 | Mid | 10 / 13 | 140 | 7 | Turtle, Food |
  | 4 | Rừng | 28 | 1, 1, 2 | 4 | Mid | 11 / 14 | 130 | 7 | Wand |
  | 5 | Rừng | 28 | 1, 2, 3 | 3 | Mid | 12 / 15 | 130 | 6 | Bomb, Food |
  | 6 | Rừng | 30 | 2, 3, 4 | 3 | Mid | 12 / 15 | 120 | 6 | Turtle |
  | 7 | Rừng | 30 | 3, 4, 4, 5 | 3 | Low | 13 / 16 | 120 | 5 | PoisonSmoke |
  | 8 | Kho bãi | 32 | 4, 5, 5, 6 | 2 | Low | 14 / 17 | 110 | 5 | Wand, Bomb |
  | 9 | Kho bãi | 32 | 5, 6, 6, 7 | 2 | Low | 14 / 17 | 100 | 4 | Turtle, PoisonSmoke |
  | 10 | Kho bãi | 32 | 6, 6, 7, 7 | 2 | Low | 15 / 18 | 90 | 4 | Wand, Bomb |

  Quy tắc vị trí vật phẩm: màn 1–3 đặt chỗ thoáng, xa lộ trình tuần tra (≥ 4 m); màn 8–10 có ít nhất 1/3 vật phẩm nằm trong vòng 3 m quanh lộ trình tuần tra.
- **Dung lượng:** mục tiêu tải ban đầu **≤ 20 MB** (bắt buộc), **mục tiêu phụ của kế hoạch này: ≤ 12 MB/người chơi** cho bản CrazyGames Release; ghi số đo vào `docs/superpowers/plans/build-size-log.md` theo cùng cách đo các dòng trước.
- **Cần người dùng đồng ý trước khi làm (Task 6):** đặt *override import* cho web (giảm kích thước tối đa/nén) trên ảnh Spine trong `Assets/MyAsset` — chỉ đổi file `.meta`, không đổi ảnh gốc. Không có đồng ý thì bỏ qua bước đó và ghi lại.

## Review Focus

1. **Màn có vật phẩm/chỗ nấp/điểm tuần tra nằm ngoài NavMesh hoặc bị tường chắn kín** → không bao giờ thắng được. Test: Task 4 `EveryLevel_AllPointsReachableFromSpawn`.
2. **Bảng độ khó bị đặt sai** (màn sau dễ hơn màn trước, quái dùng sai thư mục so với bậc, số NPC > 4) → test kiểm tính đơn điệu và ánh xạ. Test: Task 3 `Blueprints_DifficultyNonDecreasing`, `Blueprints_MonsterFolderMatchesTier`.
3. **Thắng màn 10 (màn cuối)** → không có nút "Tiếp", về menu, không lỗi; mở khóa không vượt quá 10. Test: Task 5 `WinLastLevel_NoNext_UnlockClamped`.
4. **Menu với 10 màn khi mới mở khóa đến màn k** → các màn > k bị khóa, bấm không vào được. Test: Task 5 `MenuGrid_LocksBeyondHighestUnlocked`.
5. **Gỡ gói làm hỏng biên dịch/scene** (thiếu tham chiếu, component mất) → bộ test xanh và mọi scene mở không có "Missing script". Test: Task 6 `AllShippedScenes_HaveNoMissingScripts`.

---

## Cấu trúc file

```
Assets/Game/Scripts/Core/
  LevelBlueprint.cs        dữ liệu thuần một màn + LevelBlueprintRules (kiểm tra)
Assets/Game/Editor/
  LevelSceneKit.cs         khối dựng chung tách từ SandboxSceneBuilder (tường, chỗ nấp, vật phẩm, nhân vật, quái, HUD, pause/result, audio, camera, NavMesh)
  SandboxSceneBuilder.cs   chỉ còn bố cục Sandbox, gọi LevelSceneKit
  TerrainThemes.cs         3 chủ đề: màu đất, vật liệu tường, ảnh chỗ nấp, đồ trang trí
  LevelBlueprints.cs       10 bản thiết kế (bảng ở Global Constraints)
  LevelSceneBuilder.cs     dựng Level01..Level10.unity + LevelDefinition + LevelCatalog + Build Settings
  BuildSizeReport.cs       đọc BuildReport → docs/superpowers/plans/build-size-breakdown.md
  PlaceholderArt.cs        + ảnh đất/tường/chỗ nấp theo 3 chủ đề
Assets/Game/Scenes/Levels/Level01..Level10.unity
Assets/Game/Data/Levels/Level01..Level10.asset
```

---

### Task 1: Tách khối dựng scene chung (`LevelSceneKit`)

**Files:** Create `Editor/LevelSceneKit.cs`; Modify `Editor/SandboxSceneBuilder.cs`; Test: bộ `SandboxSceneTests` + `SandboxSmokeTests` + `FullLoopSmokeTests` hiện có (không đổi kỳ vọng)

**Interfaces:**
- Produces: `static class LevelSceneKit` với các hàm public tách nguyên từ `SandboxSceneBuilder` (giữ hành vi): `Wall(...)`, `Spot(...)`, `Item(...)`, `PlayerPrefab(...)`, `NpcPrefab(folder, ...)`, `Monster(folder, tier, routesParent, stars, waypoints)`, `BuildHud(...)` (gồm booster bar, pause/result), `AudioInstaller(...)`, `Camera(...)`, `BakeNavMesh(ground)`, `EnsureWallsLayer()`; `SandboxSceneBuilder.Build()` gọi các hàm này và cho ra scene tương đương.

- [ ] **Step 1:** Chạy `all.sh` lấy mốc xanh (ghi số test).
- [ ] **Step 2:** Tách code; chạy `SandboxSceneBuilder.Build` (batch) rồi `FlowSceneBuilder.Build`.
- [ ] **Step 3:** `all.sh` → cùng số test, PASS. Không có thay đổi hành vi (đây là refactor; test hiện có là lưới an toàn).
- [ ] **Step 4:** `git commit -m "refactor: extract shared level scene kit from sandbox builder"`

---

### Task 2: Ba chủ đề địa hình và ảnh tạm

**Files:** Create `Editor/TerrainThemes.cs`; Modify `Editor/PlaceholderArt.cs`; Test `EditMode/TerrainThemeTests.cs`

**Interfaces:**
- Produces: `enum TerrainKind { Village, Forest, Warehouse }` (Core, dùng chung với blueprint); `sealed class TerrainTheme { TerrainKind Kind; Color Ground; Color Wall; float WallHeight; string BushSprite, CrateSprite, WellSprite, WardrobeSprite; string[] DecorSprites; }`; `static class TerrainThemes { TerrainTheme For(TerrainKind k); }`.
  - Village: đất cỏ xanh, tường hàng rào gỗ nâu nhạt (cao 1.2), trang trí: hoa, đá nhỏ.
  - Forest: đất rêu xanh đậm, "tường" là hàng cây/gốc cây (cao 1.8, màu nâu thẫm), trang trí: nấm, lá.
  - Warehouse: nền bê tông xám, tường container/kệ (cao 2.0, xanh dương/cam), trang trí: pallet, thùng dầu.
  - Ảnh chỗ nấp theo chủ đề: `bush_<theme>`, `crate_<theme>`, `well_<theme>`, `wardrobe_<theme>` (4 loại × 3 chủ đề = 12 sprite) + 2 ảnh trang trí mỗi chủ đề; vẽ bằng `PlaceholderArt` (giữ quy ước không ghi đè file đã có).
- [ ] **Step 1: Test thất bại** — `Themes_AllKindsDefined` (3 chủ đề, mỗi chủ đề đủ 4 tên sprite chỗ nấp và ≥ 2 trang trí, các tên khác nhau giữa chủ đề), `Themes_SpritesExistAfterGenerate` (sau `PlaceholderArt.EnsureAll()` mọi tên tham chiếu đều có file PNG import dạng Sprite).
- [ ] **Step 2:** Chạy → FAIL.
- [ ] **Step 3:** Cài đặt; chạy `PlaceholderArt.EnsureAll` qua một hàm editor batch.
- [ ] **Step 4:** Chạy → PASS; `all.sh` → PASS.
- [ ] **Step 5:** `git commit -m "feat: three terrain themes with placeholder art"`

---

### Task 3: Bản thiết kế màn và quy tắc kiểm tra

**Files:** Create `Core/LevelBlueprint.cs`, `Editor/LevelBlueprints.cs`; Test `EditMode/LevelBlueprintTests.cs`

**Interfaces:**
- Produces:
  - `sealed class LevelBlueprint { int Number; TerrainKind Terrain; float MapSize; float TimeLimitSeconds; int TargetItems; List<Vector3> Items; List<SpotDef> Spots; List<Rect> Walls /*XZ*/; Vector3 PlayerSpawn; List<NpcDef> Npcs; string NpcSkill /*"Low"|"Mid"|"High"*/; List<MonsterDef> Monsters; List<PickupDef> Pickups; }`; `struct SpotDef { HidingKind Kind; Vector3 Position; }` (`enum HidingKind { Bush, Crate, Well, Wardrobe }`); `struct NpcDef { string Folder; Vector3 Spawn; }`; `struct MonsterDef { string Folder; int Tier; Vector3[] Route; }`; `struct PickupDef { BoosterKind Kind; Vector3 Position; }`.
  - `static class LevelBlueprintRules { IReadOnlyDictionary<int,string[]> TierFolders; IEnumerable<string> Validate(LevelBlueprint b); }` — lỗi khi: vật phẩm đặt < `TargetItems + 2`; NPC > 4 hoặc thư mục NPC ngoài `Char_2..5`; quái có thư mục không thuộc bậc của nó; điểm nằm ngoài bản đồ (±MapSize/2 − 1); lộ trình < 2 điểm; hai vật phẩm/chỗ nấp trùng trong 1 m; spawn người chơi trong tường.
  - `static class LevelBlueprints { IReadOnlyList<LevelBlueprint> All; }` — 10 bản theo bảng ở Global Constraints; bố cục tường/điểm do người thực hiện thiết kế (mỗi chủ đề có phong cách riêng: làng = khu nhà + hàng rào; rừng = cụm cây, lối mòn; kho = dãy container song song), tuân quy tắc vị trí vật phẩm của bảng.
- [ ] **Step 1: Test thất bại**
```csharp
[Test] public void Blueprints_Exactly10_Numbered1To10() { /* All.Count == 10, Number == i+1 */ }
[Test] public void Blueprints_AllValid() { foreach (var b in LevelBlueprints.All) CollectionAssert.IsEmpty(LevelBlueprintRules.Validate(b), $"Level {b.Number}"); }
[Test] public void Blueprints_MatchDifficultyTable() { /* với từng màn: Terrain, MapSize, số quái + bậc (đã sắp xếp), số NPC, NpcSkill, TargetItems, số vật phẩm đặt, TimeLimitSeconds, số chỗ nấp, loại pickup — đúng bảng */ }
[Test] public void Blueprints_DifficultyNonDecreasing() { /* qua các màn: tổng bậc quái không giảm, TargetItems không giảm, TimeLimit không tăng, số NPC không tăng, số chỗ nấp không tăng */ }
[Test] public void Blueprints_MonsterFolderMatchesTier() { /* mọi MonsterDef.Folder ∈ TierFolders[Tier] */ }
[Test] public void Blueprints_ItemPlacementRule() { /* màn 1–3: mọi vật phẩm cách mọi điểm lộ trình ≥ 4 m; màn 8–10: ≥ 1/3 vật phẩm trong 3 m của một đoạn lộ trình */ }
[Test] public void Rules_RejectWrongFolderAndTooFewItems() { /* blueprint hỏng có chủ đích → Validate trả ≥ 2 lỗi */ }
```
- [ ] **Step 2:** Chạy `ut.sh EditMode LevelBlueprintTests` → lỗi biên dịch.
- [ ] **Step 3:** Cài đặt (đặt `LevelBlueprints` trong asmdef Editor; `LevelBlueprint`/`Rules` trong Core).
- [ ] **Step 4:** Chạy → PASS; `all.sh` → PASS.
- [ ] **Step 5:** `git commit -m "feat: level blueprints and validation rules for 10 levels"`

---

### Task 4: Dựng 10 scene màn chơi

**Files:** Create `Editor/LevelSceneBuilder.cs`; Modify `Editor/FlowSceneBuilder.cs` (Build Settings: Boot, Menu, Level01..Level10; Sandbox không còn trong build nhưng vẫn giữ cho test), `Data/Levels/LevelCatalog.asset` (10 mục); Test `EditMode/LevelScenesTests.cs`, `PlayMode/LevelReachabilityTests.cs`, cập nhật `FlowScenesTests`

**Interfaces:**
- Consumes: `LevelSceneKit` (Task 1), `TerrainThemes` (Task 2), `LevelBlueprints` (Task 3).
- Produces: `LevelSceneBuilder.BuildAll()` → `Assets/Game/Scenes/Levels/LevelNN.unity` + `Assets/Game/Data/Levels/LevelNN.asset` (`LevelDefinition`: TimeLimit, TargetItems, NpcSkill) cho NN = 01..10; mỗi scene có: mặt đất theo chủ đề, tường, NavMesh bake, chỗ nấp theo loại/chủ đề, vật phẩm, người chơi, NPC, quái + lộ trình, pickup, trang trí (không collider, không ảnh hưởng NavMesh), HUD + booster bar + pause/result, `AudioInstaller` (mang theo từ Kế hoạch 3), camera; cập nhật `LevelCatalog` (thứ tự 1..10) và Build Settings.
- [ ] **Step 1: Test thất bại**
```csharp
// EditMode
[Test] public void Catalog_Has10LevelsInOrder() { /* LevelCatalog.Levels.Count == 10, SceneName "Level01".."Level10", Level.TargetItems đúng bảng */ }
[Test] public void EachLevelScene_MatchesBlueprint() { /* mở từng scene: số Collectible, NpcController, MonsterController (+Tier), HidingSpot, BoosterPickup khớp blueprint; có Hud, ResultPanel, PauseMenu, AudioInstaller, NavMeshSurface đã bake */ }
[Test] public void BuildSettings_BootMenuLevels() { /* enabled scenes đúng thứ tự Boot, Menu, Level01..Level10; không scene nào khác enabled */ }
// PlayMode
[UnityTest] public IEnumerator EveryLevel_AllPointsReachableFromSpawn() { /* tải từng màn; từ vị trí người chơi NavMesh.CalculatePath tới mọi vật phẩm, chỗ nấp, điểm lộ trình, pickup → PathComplete */ }
[UnityTest] public IEnumerator EveryLevel_Runs5SecondsWithoutErrors() { /* tải từng màn qua GameFlow.StartLevel(i), chạy 5 s thời gian thật, Rules.State vẫn Playing hoặc kết thúc hợp lệ, không log lỗi */ }
```
- [ ] **Step 2:** Chạy → FAIL.
- [ ] **Step 3:** Cài đặt; chạy `LevelSceneBuilder.BuildAll` rồi `FlowSceneBuilder.Build` (batch).
- [ ] **Step 4:** Chạy lại → PASS; `all.sh` → PASS. Chạy `SandboxCapture`-tương tự cho màn 1, 5, 9 (thêm tham số scene) và xem ảnh: đúng chủ đề, nhân vật hiển thị.
- [ ] **Step 5:** `git commit -m "feat: build 10 themed level scenes from blueprints"`

---

### Task 5: Tiến trình 10 màn trong Menu và luồng

**Files:** Modify `Flow/MenuController.cs`, `Flow/GameFlow.cs` (nếu cần), `Editor/FlowSceneBuilder.cs` (lưới 10 nút 5×2); Test `PlayMode/LevelProgressionTests.cs`

**Interfaces:**
- Consumes: `GameFlow`, `SaveService.Progress.HighestUnlockedLevel`, `LevelCatalog`.
- Produces: lưới chọn màn 10 nút (số 1–10, màn khóa hiện ổ khóa và không bấm được); nút Chơi vào màn mở khóa cao nhất (kẹp ≤ 9 chỉ số); "Tiếp" ở màn 1–9 tải màn kế, ở màn 10 không hiện (chỉ Chơi lại / Menu).
- [ ] **Step 1: Test thất bại**
```csharp
[UnityTest] public IEnumerator MenuGrid_LocksBeyondHighestUnlocked() { /* Highest=3 → nút 1..4 interactable, 5..10 không */ }
[UnityTest] public IEnumerator Win_Level3_UnlocksLevel4_NextLoadsLevel04() { /* thắng màn chỉ số 2 → Highest=3; bấm Tiếp → scene hoạt động "Level04" */ }
[UnityTest] public IEnumerator WinLastLevel_NoNext_UnlockClamped() { /* thắng màn 10 → Highest ≤ 10 (kẹp theo số màn), nút Tiếp ẩn */ }
[UnityTest] public IEnumerator Play_GoesToHighestUnlocked() { /* Highest=6 → Chơi tải "Level07" */ }
```
- [ ] **Step 2:** Chạy → FAIL.
- [ ] **Step 3:** Cài đặt; dựng lại Menu.
- [ ] **Step 4:** Chạy → PASS; `all.sh` → PASS.
- [ ] **Step 5:** `git commit -m "feat: ten-level progression in menu and flow"`

---

### Task 6: Giảm kích thước build

**Files:** Create `Editor/BuildSizeReport.cs`, `docs/superpowers/plans/build-size-breakdown.md`; Modify `Packages/manifest.json`, `docs/superpowers/plans/build-size-log.md`; Test `EditMode/ShippedScenesTests.cs`

**Interfaces:**
- Produces: `BuildSizeReport.WriteLatest()` — đọc BuildReport mới nhất (`Library/LastBuild.buildreport` hoặc report trả về từ `WebBuild`) và ghi top 30 asset theo dung lượng + tổng theo loại (Texture, Mesh, Audio, Shader, Script/wasm) vào `build-size-breakdown.md`.
- Các bước giảm (đo sau mỗi bước, ghi vào log):
  1. Gỡ gói không dùng: `com.unity.ai.inference`, `com.unity.ai.assistant`, `com.unity.visualscripting`, `com.unity.multiplayer.center`, `com.unity.collab-proxy`, `com.unity.timeline`, `com.unity.2d.aseprite`, `com.unity.2d.psdimporter`, `com.unity.2d.spriteshape`, `com.unity.2d.tilemap.extras`, `com.unity.2d.tooling` — mỗi gói chỉ gỡ khi `grep` không thấy code/asset của dự án tham chiếu (ghi kết quả); không gỡ `2d.animation`/`2d.sprite`/`2d.tilemap` nếu Spine hoặc dự án dùng.
  2. Tắt module engine không dùng trong `manifest.json` (`cloth`, `vehicles`, `terrain`, `terrainphysics`, `vr`, `xr`, `video`, `wind`, `umbra`) nếu dự án không tham chiếu.
  3. (Cần người dùng đồng ý) Override import cho WebGL trên ảnh Spine `Assets/MyAsset/*/*.png`: max size 1024 (riêng `char_1.png` 1024), nén ASTC/DXT mặc định — chỉ `.meta`.
  4. Nhạc/âm thanh đã nén ở Kế hoạch 3 — chỉ đo.
- [ ] **Step 1: Test thất bại** — `AllShippedScenes_HaveNoMissingScripts` (mở Boot, Menu, Level01..10: không GameObject nào có component null). (Sẽ xanh ngay nếu chưa gỡ gì — chạy lại sau mỗi bước gỡ là lưới an toàn; ghi rõ là test hồi quy.)
- [ ] **Step 2:** Build CrazyGames Release (mốc), chạy `BuildSizeReport.WriteLatest`, ghi số vào log.
- [ ] **Step 3:** Thực hiện bước giảm 1, 2 (và 3 nếu được đồng ý); sau mỗi bước: biên dịch sạch, `all.sh` xanh, build lại, ghi số.
- [ ] **Step 4:** So với mục tiêu phụ ≤ 12 MB/người chơi; nếu chưa đạt, ghi 3 thành phần lớn nhất còn lại và đề xuất cho người dùng (không tự sửa asset của người dùng).
- [ ] **Step 5:** `git commit -m "perf: trim packages and textures; build size report"`

---

### Task 7: Smoke toàn game và bản build cuối

**Files:** Modify `PlayMode/FullLoopSmokeTests.cs` (thêm vòng Menu → màn 10), `docs/superpowers/crazygames-submission.md` (số màn, kích thước mới), `docs/superpowers/plans/build-size-log.md`

- [ ] **Step 1:** Thêm `Menu_SelectLevel10_PlayCaught_ResultMenu` (Highest = 9, chọn màn 10, bị bắt → midgame → kết quả → Menu, không lỗi).
- [ ] **Step 2:** `all.sh` → PASS.
- [ ] **Step 3:** Build CrazyGames Release cuối (nền), ghi kích thước; cập nhật tài liệu nộp game.
- [ ] **Step 4:** `git commit -m "test: full-game smoke over 10 levels; final build size"`
