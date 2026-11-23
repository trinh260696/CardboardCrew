# Cardboard Crew — Kế hoạch 2: Booster & bẫy

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Đủ 13 booster của spec mục 6 chạy được trong màn Sandbox — kho booster nhóm A (nhận bằng quảng cáo giả lập), 1 ô booster nhóm B nhặt trên bản đồ — cùng phản ứng của quái theo bậc (choáng, bị thức ăn dụ, né bom bậc 5+, né bẫy bậc 7).

**Architecture:** Như Kế hoạch 1: quy tắc thuần trong `CardboardCrew.Core` (kho booster, đóng băng đồng hồ, trạng thái Ăn của quái, hình học né bẫy/bom) kiểm bằng EditMode; MonoBehaviour trong `CardboardCrew.Game` áp hiệu ứng lên quái qua `ActorRegistry`. Quảng cáo và lưu trữ đi qua hai interface (`IRewardedAds`, `IBoosterStore`) với bản giả lập/PlayerPrefs — Kế hoạch 3 thay bằng CrazyGames SDK.

**Tech Stack:** giống Kế hoạch 1 (Unity 6000.3.28f1, URP, spine-unity 3.8, AI Navigation 2.0.16, Input System, Unity Test Framework).

**Spec:** `docs/superpowers/specs/2026-11-14-casual-stealth-collector-design.md` (mục 6; mục 5.4 cho các cờ theo bậc). Code nền: Kế hoạch 1 `docs/superpowers/plans/2026-11-23-plan-1-core-gameplay.md`.

## Global Constraints

- Mọi ràng buộc chung của Kế hoạch 1 vẫn giữ (đường dẫn Unity `D:/Unity3D/6000.3.28f1/Editor/Unity.exe`, namespace, không sửa `Assets/MyAsset`, `Assets/Spine*`, `Assets/Audio`).
- **Booster chỉ ảnh hưởng quái** (làm choáng); không ảnh hưởng người chơi/NPC; NPC không kích hoạt được bẫy/bom. **Quái bất tử.**
- Nhóm A (quảng cáo/IAP): 1 Chạy nhanh ×2 (+ hiệu ứng gió sau lưng), 2 Đóng băng đồng hồ **15 s**, 3a Bẫy kẹp, 3b Con dơi, 3c Cung (bán kính **2 m**, bắn mũi tên), 3d Củ tỏi (bán kính **1 m**, khói xanh lá), 3e Bạch tuộc, 4 Mở rộng bản đồ (mũi tên chỉ tới mọi vật phẩm còn lại). Mỗi lần xem quảng cáo +1; kho **lưu giữa các màn**; xem được trước màn và **giữa màn** (game tạm dừng).
- Nhóm B (nhặt trên bản đồ): 5 Rùa (hiệu lực ngay khi nhặt, cưỡi rùa, ×2, hất văng + choáng quái va phải), 6 Bom (đặt dưới chân, **nổ sau 5 s**, **choáng 15 s**), 7 Đũa thần (choáng quái trong tầm nhìn người chơi), 8 Khói độc (choáng **tất cả** quái), 9 Thức ăn (bậc 0–3 bỏ mục tiêu đi ăn; bậc 4+ vẫn đuổi). Bom/đũa/khói/thức ăn vào **1 ô**, chỉ giữ 1 tại một thời điểm.
- Theo bậc (bảng spec 5.4): `FooledByTraps` bậc 0–6, **bậc 7 tránh xa bẫy hoặc đi vòng**; `AvoidsBombs` bậc 5+ rời vùng nổ; `LuredByFood` bậc 0–3.
- Asset Spine dùng đúng tên hoạt cảnh có sẵn: `Bay_kep` (`anim_open` khi chờ, `anim_close` khi sập), `Boom/Mine` (`anim_1` chờ, `explosion`), `Con_doi` (`idle`, `attack`), `Cung` (`idle`, `shoot`), `cu_toi` (`idle`, `attack`), `Bach_tuoc` (`idle`, `attack`), `Rua` (`idle`, `walk`, `run`).
- **Thông số do Claude chọn (cân chỉnh khi chơi thử)**, khai báo một chỗ trong `BoosterTuning`: chạy nhanh 8 s; mở rộng bản đồ 10 s; rùa 10 s; choáng do bẫy 5 s; choáng do rùa 3 s; choáng do đũa thần 5 s (tầm 10 m, trong khung camera); choáng do khói độc 6 s; bán kính nổ bom 3 m; thức ăn dụ trong 10 m, tồn tại 8 s; bán kính kích hoạt bẫy kẹp/dơi/bạch tuộc 0.7 m; mỗi bẫy dùng **1 lần**.
- Lệnh test: dùng lại `ut.sh`/`all.sh` của Kế hoạch 1 (EditMode / PlayMode, Unity Editor phải đóng).

## Review Focus

1. **Dùng booster khi hết số lượng / ô trống / người chơi đã chết / màn đã kết thúc** → không có gì xảy ra, số lượng không âm. Test: Task 1 `TryUse_Zero_ReturnsFalse_NoNegative`; Task 3 `UseBooster_AfterMatchEnded_DoesNothing`.
2. **Đóng băng đồng hồ khi đang đóng băng** → cộng dồn thời gian đóng băng, không reset; đồng hồ không trừ trong lúc đóng băng nhưng thắng/thua do bắt vẫn diễn ra. Test: Task 2 `Freeze_Stacks`, `Freeze_StillAllowsCaught`.
3. **Choáng chồng choáng / choáng khi đang ăn / đang tấn công** → lấy thời gian choáng còn lại dài hơn; choáng thắng mọi trạng thái; thức ăn không dụ được quái đang choáng. Test: Task 2 `Stun_KeepsLongerRemaining`, `Lure_IgnoredWhileStunned`, `Stun_InterruptsEating`.
4. **Bom nổ khi người chơi/NPC đứng trong vùng nổ, hoặc màn đã kết thúc trước khi nổ** → người chơi/NPC không bị gì; không lỗi khi `timeScale = 0`. Test: Task 6 `Bomb_DoesNotHurtPlayerOrNpc`, `Bomb_AfterMatchEnd_NoErrors`.
5. **Nhặt booster nhóm B khi ô đã đầy / nhặt rùa khi đang cưỡi rùa** → vật vẫn nằm trên bản đồ; rùa thứ hai cộng thêm thời gian cưỡi. Test: Task 1 `PickUp_SlotFull_Refused`; Task 7 `Pickup_SlotFull_StaysOnMap`, `Turtle_SecondPickup_ExtendsRide`.

---

## Cấu trúc file

```
Assets/Game/Scripts/Core/
  BoosterKind.cs        enum BoosterKind, BoosterGroup, BoosterCatalog (nhóm, có vào ô hay không)
  BoosterTuning.cs      mọi hằng số thời gian/bán kính ở trên
  BoosterInventory.cs   kho nhóm A + ô nhóm B, (de)serialize
  MatchRules.cs         + FreezeTimer
  MonsterBrain.cs       + MonsterState.Eat, Lure, Stun lấy max
  Avoidance.cs          TrapAvoidance.Detour, BombAvoidance.EscapePoint
Assets/Game/Scripts/Game/
  Boosters/IRewardedAds.cs, FakeRewardedAds.cs, IBoosterStore.cs, PlayerPrefsBoosterStore.cs
  Boosters/BoosterController.cs   (trên người chơi) dùng/nhận booster, áp hiệu ứng
  Boosters/BoosterPrefabs.cs      ScriptableObject tham chiếu prefab bẫy/bom/thức ăn/rùa/hiệu ứng
  Boosters/SpeedBoost.cs, Boosters/ItemPointers.cs, Boosters/TurtleRide.cs
  Boosters/Trap.cs, Boosters/TrapDefinition.cs, Boosters/ArrowProjectile.cs
  Boosters/Bomb.cs, Boosters/Food.cs, Boosters/BoosterPickup.cs
  Boosters/StunVisual.cs          sao xoay trên đầu quái bị choáng
  Presentation/BoosterBar.cs      HUD: nút nhóm A (+ số lượng, nút "+" quảng cáo), ô nhóm B
  Actors/MonsterController.cs     + Stun, Knockback, ăn, né bẫy (bậc 7), né bom (bậc 5+)
  Match/ActorRegistry.cs          + Traps, Bombs, Foods
Assets/Game/Editor/
  PlaceholderArt.cs     + arrow, wind, smoke, stars, food, pickup ring
  BoosterAssetBuilder.cs  tạo TrapDefinition, prefab bẫy/bom/thức ăn/rùa, BoosterPrefabs.asset
  SandboxSceneBuilder.cs  + BoosterController trên người chơi, 5 BoosterPickup, BoosterBar
Assets/Game/Tests/EditMode/  BoosterInventoryTests, FreezeTimerTests, MonsterBrainBoosterTests, AvoidanceTests
Assets/Game/Tests/PlayMode/  BoosterEffectTests, TrapTests, SlotBoosterTests, PickupTests, (cập nhật) SandboxSmokeTests
```

---

### Task 1: Danh mục và kho booster

**Files:** Create `Core/BoosterKind.cs`, `Core/BoosterTuning.cs`, `Core/BoosterInventory.cs`; Test `EditMode/BoosterInventoryTests.cs`

**Interfaces:**
- Produces:
  - `enum BoosterKind { SpeedBoost, TimeFreeze, TrapClamp, TrapBat, TrapBow, TrapGarlic, TrapOctopus, MapReveal, Turtle, Bomb, Wand, PoisonSmoke, Food }`
  - `enum BoosterGroup { Rewarded, Pickup }`
  - `static class BoosterCatalog { BoosterGroup GroupOf(BoosterKind k); bool GoesInSlot(BoosterKind k); IReadOnlyList<BoosterKind> RewardedKinds; bool IsTrap(BoosterKind k); }` — Rewarded: SpeedBoost, TimeFreeze, 5 bẫy, MapReveal; Pickup: Turtle, Bomb, Wand, PoisonSmoke, Food; `GoesInSlot` = Pickup trừ Turtle.
  - `static class BoosterTuning` — hằng số `const float` đúng tên/giá trị: `SpeedBoostSeconds = 8`, `SpeedMultiplier = 2`, `TimeFreezeSeconds = 15`, `MapRevealSeconds = 10`, `TurtleSeconds = 10`, `TurtleStunSeconds = 3`, `TrapStunSeconds = 5`, `TrapTriggerRadius = 0.7f`, `BowRadius = 2`, `GarlicRadius = 1`, `BombFuseSeconds = 5`, `BombStunSeconds = 15`, `BombRadius = 3`, `WandStunSeconds = 5`, `WandRange = 10`, `SmokeStunSeconds = 6`, `FoodLureRadius = 10`, `FoodSeconds = 8`.
  - `sealed class BoosterInventory { int Count(BoosterKind k); void Add(BoosterKind k, int n = 1); bool TryUse(BoosterKind k); BoosterKind? Slot; bool TryPickUp(BoosterKind k); bool TryUseSlot(out BoosterKind used); string Serialize(); static BoosterInventory Deserialize(string s); event Action Changed; }` — `Add`/`TryUse` chỉ cho nhóm A (nhóm B → `ArgumentException`); `TryPickUp` chỉ cho booster vào ô (Turtle → `ArgumentException`, controller xử lý rùa riêng); ô không lưu khi serialize (chỉ tồn tại trong màn). `Deserialize(null/"")` → kho rỗng; chuỗi hỏng → kho rỗng, không ném.

- [ ] **Step 1: Viết test thất bại**
```csharp
[Test] public void Catalog_Groups() {
    Assert.AreEqual(BoosterGroup.Rewarded, BoosterCatalog.GroupOf(BoosterKind.TrapBow));
    Assert.AreEqual(BoosterGroup.Pickup, BoosterCatalog.GroupOf(BoosterKind.Turtle));
    Assert.IsFalse(BoosterCatalog.GoesInSlot(BoosterKind.Turtle)); Assert.IsTrue(BoosterCatalog.GoesInSlot(BoosterKind.Food));
    Assert.AreEqual(8, BoosterCatalog.RewardedKinds.Count); }
[Test] public void Add_ThenUse_Decrements() { var i = new BoosterInventory(); i.Add(BoosterKind.TimeFreeze, 2); Assert.IsTrue(i.TryUse(BoosterKind.TimeFreeze)); Assert.AreEqual(1, i.Count(BoosterKind.TimeFreeze)); }
[Test] public void TryUse_Zero_ReturnsFalse_NoNegative() { var i = new BoosterInventory(); Assert.IsFalse(i.TryUse(BoosterKind.SpeedBoost)); Assert.AreEqual(0, i.Count(BoosterKind.SpeedBoost)); }
[Test] public void Add_PickupKind_Throws() => Assert.Throws<ArgumentException>(() => new BoosterInventory().Add(BoosterKind.Bomb));
[Test] public void PickUp_SlotFull_Refused() { var i = new BoosterInventory(); Assert.IsTrue(i.TryPickUp(BoosterKind.Bomb)); Assert.IsFalse(i.TryPickUp(BoosterKind.Wand)); Assert.AreEqual(BoosterKind.Bomb, i.Slot); }
[Test] public void UseSlot_EmptiesIt() { var i = new BoosterInventory(); i.TryPickUp(BoosterKind.Food); Assert.IsTrue(i.TryUseSlot(out var k)); Assert.AreEqual(BoosterKind.Food, k); Assert.IsNull(i.Slot); Assert.IsFalse(i.TryUseSlot(out _)); }
[Test] public void Serialize_RoundTrips_CountsOnly() {
    var i = new BoosterInventory(); i.Add(BoosterKind.TrapBat, 3); i.Add(BoosterKind.MapReveal); i.TryPickUp(BoosterKind.Bomb);
    var j = BoosterInventory.Deserialize(i.Serialize());
    Assert.AreEqual(3, j.Count(BoosterKind.TrapBat)); Assert.AreEqual(1, j.Count(BoosterKind.MapReveal)); Assert.IsNull(j.Slot); }
[Test] public void Deserialize_Garbage_IsEmpty() { Assert.AreEqual(0, BoosterInventory.Deserialize("%%nope").Count(BoosterKind.TrapBat)); Assert.AreEqual(0, BoosterInventory.Deserialize(null).Count(BoosterKind.TrapBat)); }
[Test] public void Changed_FiresOnAddUsePickUp() { /* Add, TryUse thành công, TryPickUp thành công, TryUseSlot thành công → đúng 4 lần; các lần thất bại không bắn */ }
```
- [ ] **Step 2:** Chạy `ut.sh EditMode BoosterInventoryTests` → lỗi biên dịch.
- [ ] **Step 3:** Cài đặt. Định dạng serialize: `"<TênEnum>=<số>;..."` chỉ các mục > 0.
- [ ] **Step 4:** Chạy lại → PASS.
- [ ] **Step 5:** `git commit -m "feat(core): booster catalog, tuning and inventory"`

---

### Task 2: Quy tắc lõi — đóng băng đồng hồ, choáng, thức ăn, né bẫy/bom

**Files:** Modify `Core/MatchRules.cs`, `Core/MonsterBrain.cs`; Create `Core/Avoidance.cs`; Test `EditMode/FreezeTimerTests.cs`, `MonsterBrainBoosterTests.cs`, `AvoidanceTests.cs`

**Interfaces:**
- Produces:
  - `MatchRules.FreezeTimer(float seconds)`; `float FrozenSecondsLeft`. Trong lúc đóng băng `Tick` chỉ trừ thời gian đóng băng (phần dt dư mới trừ vào `TimeLeft`). Cộng dồn. Bỏ qua khi `State != Playing`.
  - `MonsterState.Eat` (thêm vào cuối enum). `MonsterBrain.Lure(Vector3 food, float seconds)` — chỉ khi `tier.LuredByFood` và `State != Stunned && State != Attack`; vào `Eat`, `LastKnownPosition = food`, bỏ `TargetId`; trong `Eat` bỏ qua mục tiêu; hết giờ → `Patrol`. `bool IsEating`.
  - `MonsterBrain.Stun(seconds)`: nếu đang `Stunned` giữ `max(còn lại, seconds)`.
  - `static class TrapAvoidance { Vector3? Detour(Vector3 from, Vector3 to, IReadOnlyList<Vector3> traps, float radius); }` — trả `null` nếu đoạn `from→to` (XZ) không đi qua vòng tròn bán kính `radius` của bẫy nào; ngược lại trả điểm vòng tránh: tâm bẫy gần `from` nhất bị cắt + vector vuông góc với hướng đi, độ dài `radius + 1`, phía cùng bên với `from` lệch khỏi đường (nếu đúng tâm thì chọn bên phải).
  - `static class BombAvoidance { Vector3? EscapePoint(Vector3 monster, Vector3 bomb, float radius); }` — `null` nếu ngoài `radius + 0.5`; ngược lại điểm trên đường thẳng bom→quái cách bom `radius + 1.5` (quái đứng đúng tâm → hướng +X).

- [ ] **Step 1: Viết test thất bại**
```csharp
// FreezeTimerTests
[Test] public void Freeze_StopsCountdown() { var r = new MatchRules(5, 30f); r.FreezeTimer(15f); r.Tick(10f); Assert.AreEqual(30f, r.TimeLeft, 1e-4); r.Tick(10f); Assert.AreEqual(25f, r.TimeLeft, 1e-4); }
[Test] public void Freeze_Stacks() { var r = new MatchRules(5, 30f); r.FreezeTimer(15f); r.Tick(5f); r.FreezeTimer(15f); Assert.AreEqual(25f, r.FrozenSecondsLeft, 1e-4); }
[Test] public void Freeze_StillAllowsCaught() { var r = new MatchRules(5, 30f); r.FreezeTimer(15f); r.PlayerCaught(); Assert.AreEqual(MatchState.Lost, r.State); }
[Test] public void Freeze_AfterEnd_Ignored() { var r = new MatchRules(1, 30f); r.RegisterPickup(); r.FreezeTimer(15f); Assert.AreEqual(0f, r.FrozenSecondsLeft); }
// MonsterBrainBoosterTests (T(n) = MonsterTierDefaults.For(n))
[Test] public void Lure_Tier3_Eats_Tier4_Ignores() {
    var a = new MonsterBrain(T(3)); a.Lure(Vector3.one, 8f); Assert.AreEqual(MonsterState.Eat, a.State);
    var b = new MonsterBrain(T(4)); b.Lure(Vector3.one, 8f); Assert.AreEqual(MonsterState.Patrol, b.State); }
[Test] public void Eating_IgnoresTargets_ThenPatrols() { var b = new MonsterBrain(T(0)); b.Lure(Vector3.one, 8f); b.Tick(1f, Player(1)); Assert.AreEqual(MonsterState.Eat, b.State); b.Tick(7.01f, null); Assert.AreEqual(MonsterState.Patrol, b.State); }
[Test] public void Lure_IgnoredWhileStunned() { var b = new MonsterBrain(T(0)); b.Stun(3f); b.Lure(Vector3.one, 8f); Assert.AreEqual(MonsterState.Stunned, b.State); }
[Test] public void Stun_InterruptsEating() { var b = new MonsterBrain(T(0)); b.Lure(Vector3.one, 8f); b.Stun(2f); Assert.AreEqual(MonsterState.Stunned, b.State); }
[Test] public void Stun_KeepsLongerRemaining() { var b = new MonsterBrain(T(0)); b.Stun(15f); b.Stun(5f); b.Tick(10f, null); Assert.AreEqual(MonsterState.Stunned, b.State); b.Tick(5.01f, null); Assert.AreEqual(MonsterState.Patrol, b.State); }
// AvoidanceTests
[Test] public void Detour_NoTrapOnPath_Null() => Assert.IsNull(TrapAvoidance.Detour(Vector3.zero, new Vector3(10,0,0), new[]{ new Vector3(5,0,3) }, 0.7f));
[Test] public void Detour_TrapOnPath_PointBesideIt() {
    var d = TrapAvoidance.Detour(Vector3.zero, new Vector3(10,0,0), new[]{ new Vector3(5,0,0.2f) }, 0.7f).Value;
    Assert.AreEqual(5f, d.x, 0.01f); Assert.AreEqual(1.7f, Mathf.Abs(d.z - 0.2f), 0.01f); }
[Test] public void Escape_OutsideRadius_Null() => Assert.IsNull(BombAvoidance.EscapePoint(new Vector3(5,0,0), Vector3.zero, 3f));
[Test] public void Escape_Inside_PointsAway() { var e = BombAvoidance.EscapePoint(new Vector3(1,0,0), Vector3.zero, 3f).Value; Assert.AreEqual(4.5f, e.x, 0.01f); Assert.AreEqual(0f, e.z, 0.01f); }
```
(`Player(id)` như trong `MonsterBrainTests` của Kế hoạch 1.)
- [ ] **Step 2:** Chạy `ut.sh EditMode "FreezeTimerTests|MonsterBrainBoosterTests|AvoidanceTests"` → lỗi biên dịch.
- [ ] **Step 3:** Cài đặt theo Interfaces.
- [ ] **Step 4:** Chạy toàn bộ EditMode → PASS (test cũ của `MonsterBrain`, `MatchRules` không đổi kết quả).
- [ ] **Step 5:** `git commit -m "feat(core): time freeze, monster eating, stun stacking, trap/bomb avoidance"`

---

### Task 3: Bộ điều khiển booster, quảng cáo giả lập, lưu kho; chạy nhanh, đóng băng, mở rộng bản đồ

**Files:** Create `Boosters/IRewardedAds.cs`, `FakeRewardedAds.cs`, `IBoosterStore.cs`, `PlayerPrefsBoosterStore.cs`, `BoosterController.cs`, `BoosterPrefabs.cs`, `SpeedBoost.cs`, `ItemPointers.cs`; Modify `Actors/PlayerController.cs` (hệ số tốc độ); Test `PlayMode/BoosterEffectTests.cs`

**Interfaces:**
- Consumes: `BoosterInventory`, `BoosterTuning`, `MatchRules.FreezeTimer`, `PlayerController`, `Hideable`, `MatchController`.
- Produces:
  - `interface IRewardedAds { bool IsAvailable { get; } void Show(Action<bool> onDone); }` — `onDone(true)` = được thưởng. `FakeRewardedAds : IRewardedAds` — luôn có, gọi `onDone(true)` sau 0 khung hình; thuộc tính `bool NextResult = true` để test giả lập thất bại.
  - `interface IBoosterStore { string Load(); void Save(string data); }`; `PlayerPrefsBoosterStore` với key `"cc.boosters"`.
  - `BoosterController : MonoBehaviour` (trên người chơi): `BoosterPrefabs Prefabs`; `BoosterInventory Inventory`; `static IRewardedAds Ads` (mặc định `FakeRewardedAds`), `static IBoosterStore Store` (mặc định `PlayerPrefsBoosterStore`); `bool Use(BoosterKind k)` (nhóm A, trừ kho rồi áp hiệu ứng, lưu kho); `bool UseSlot()`; `bool PickUp(BoosterKind k)`; `void WatchAdFor(BoosterKind k, Action<bool> done)` — đặt `Time.timeScale = 0` trong lúc quảng cáo, khôi phục giá trị cũ sau; thưởng → `Inventory.Add(k)` + lưu. Mọi lệnh dùng/nhặt trả `false` khi người chơi chết hoặc `Rules.State != Playing`.
  - `PlayerController.SpeedMultiplier` (chỉ đọc) = tích các nguồn đang bật: `SpeedBoost.Active ? 2 : 1` × `TurtleRide.Riding ? 2 : 1` (lấy component nếu có; `TurtleRide` thêm ở Task 7). `CurrentSpeed = BaseSpeed × SpeedMultiplier × (hộp ? 0.5 : 1)`.
  - `SpeedBoost : MonoBehaviour { void Activate(float seconds); bool Active; }` — `Active` trong thời gian hiệu lực, bật hiệu ứng gió (con `WindTrail`, sprite `wind` phía sau theo hướng chạy), dùng lại khi đang chạy nhanh thì cộng thời gian.
  - `ItemPointers : MonoBehaviour { void Show(float seconds); int ActivePointers; }` — một mũi tên sprite `arrow` quanh người chơi (bán kính 1.5 m) chỉ tới mỗi vật phẩm chưa nhặt; vật bị nhặt thì mũi tên của nó tắt.
  - Ánh xạ hiệu ứng nhóm A trong `BoosterController`: SpeedBoost → `SpeedBoost.Activate(8)`; TimeFreeze → `Rules.FreezeTimer(15)`; MapReveal → `ItemPointers.Show(10)`; bẫy → `Instantiate(Prefabs.TrapFor(k))` tại chân (Task 5).

- [ ] **Step 1: Viết test PlayMode thất bại** (người chơi trong `TestWorld`, thêm `BoosterController`; `Store` thay bằng store trong bộ nhớ)
```csharp
[UnityTest] public IEnumerator SpeedBoost_DoublesSpeed_ThenEnds() { /* Add(SpeedBoost); Use → CurrentSpeed == 7; chờ 8.2s → 3.5 */ }
[UnityTest] public IEnumerator SpeedBoost_UnderBox_IsStillHalved() { /* Use; ToggleBox → CurrentSpeed == 3.5 */ }
[UnityTest] public IEnumerator TimeFreeze_StopsClock() { /* match 60s; Use(TimeFreeze); chờ 1s → TimeLeft trong [59.95, 60] */ }
[UnityTest] public IEnumerator MapReveal_PointsAtRemainingItems() { /* 3 vật phẩm; Use(MapReveal) → ActivePointers == 3; nhặt 1 → 2; sau 10.2s → 0 */ }
[UnityTest] public IEnumerator UseBooster_AfterMatchEnded_DoesNothing() { /* Add(TimeFreeze); match.Rules.PlayerCaught(); Use → false, Count vẫn 1 */ }
[UnityTest] public IEnumerator UseBooster_WithNone_ReturnsFalse() { /* Use(SpeedBoost) khi Count 0 → false, CurrentSpeed 3.5 */ }
[UnityTest] public IEnumerator WatchAd_GrantsAndSaves_AndRestoresTimeScale() { /* WatchAdFor(TrapBat) → Count 1; store.Load() chứa "TrapBat=1"; Time.timeScale == 1 */ }
[UnityTest] public IEnumerator WatchAd_Failed_GrantsNothing() { /* FakeRewardedAds.NextResult=false → Count 0, timeScale 1 */ }
[UnityTest] public IEnumerator Inventory_LoadsFromStore() { /* store chứa "MapReveal=2" trước khi AddComponent → Inventory.Count(MapReveal) == 2 */ }
```
Các test có chú thích `/* … */` phải viết đủ với đúng các giá trị trong chú thích.
- [ ] **Step 2:** Chạy `ut.sh PlayMode BoosterEffectTests` → lỗi biên dịch.
- [ ] **Step 3:** Cài đặt theo Interfaces; thêm sprite `wind`, `arrow` vào `PlaceholderArt`.
- [ ] **Step 4:** Chạy lại → PASS; toàn bộ EditMode + PlayMode → PASS.
- [ ] **Step 5:** `git commit -m "feat: booster controller, fake ads, saved inventory, speed/freeze/map reveal"`

---

### Task 4: Phản ứng của quái — choáng, ăn, né bẫy, né bom, bị hất

**Files:** Modify `Actors/MonsterController.cs`, `Match/ActorRegistry.cs`; Create `Boosters/StunVisual.cs`; Test `PlayMode/MonsterReactionTests.cs`

**Interfaces:**
- Consumes: `MonsterBrain.Stun/Lure/IsEating`, `TrapAvoidance`, `BombAvoidance`, `BoosterTuning`.
- Produces:
  - `ActorRegistry`: `List<ITrapMarker> Traps`, `List<IBombMarker> Bombs`, `List<IFoodMarker> Foods`; interface `ITrapMarker { Vector3 Position { get; } bool Armed { get; } }`, `IBombMarker { Vector3 Position { get; } bool Armed { get; } float Radius { get; } }`, `IFoodMarker { Vector3 Position { get; } bool Available { get; } }` (Task 5/6 cài đặt).
  - `MonsterController.Stun(float seconds)` (gọi `Brain.Stun`, dừng agent, bật `StunVisual`, phát hoạt cảnh Stunned); `void Knockback(Vector3 from, float seconds)` = đẩy agent 1.5 m ra xa `from` (`NavMeshAgent.Warp` tới điểm gần nhất trên NavMesh) rồi `Stun(seconds)`; `bool IsStunned`.
  - Mỗi khung hình (khi không choáng/tấn công): nếu `TierData.LuredByFood` và có `Food` còn `Available` trong `FoodLureRadius` → `Brain.Lure(food, FoodSeconds)`; ở `Eat` đi tới thức ăn, tới nơi phát hoạt cảnh Eat. Nếu `TierData.AvoidsBombs` và `BombAvoidance.EscapePoint` có giá trị cho một bom `Armed` → ưu tiên đi tới điểm thoát (đè lên đích của brain). Nếu `!TierData.FooledByTraps` → trước `SetDestination(dest)`, `TrapAvoidance.Detour(pos, dest, bẫy Armed, TrapTriggerRadius + 0.3f)` có giá trị thì đi tới điểm vòng trước.
  - `StunVisual : MonoBehaviour` — sprite `stars` xoay trên đầu, bật/tắt theo `IsStunned`.

- [ ] **Step 1: Viết test PlayMode thất bại** (dùng marker giả trong test: lớp nhỏ cài đặt `ITrapMarker`/`IBombMarker`/`IFoodMarker`)
```csharp
[UnityTest] public IEnumerator Stun_StopsMonster_AndShowsStars() { /* quái bậc 1 tuần tra; Stun(2) → sau 1s không di chuyển (>0.05 m), StunVisual bật; sau 2.2s lại di chuyển */ }
[UnityTest] public IEnumerator StunnedMonster_CannotCatch() { /* quái bậc 0 sát người chơi (0.5 m) bị Stun(3) trước khung đầu → sau 2s người chơi còn sống */ }
[UnityTest] public IEnumerator Food_LuresTier0_IgnoresPlayer() { /* thức ăn cách 6 m, người chơi trong tầm nhìn 3 m → Brain.State == Eat trong 0.5s, người chơi sống sau 3s */ }
[UnityTest] public IEnumerator Food_DoesNotLureTier4() { /* như trên với bậc 4 → State Chase */ }
[UnityTest] public IEnumerator Tier5_LeavesBombRadius() { /* bom Armed cách 1 m → sau 2s khoảng cách > 3 m */ }
[UnityTest] public IEnumerator Tier4_DoesNotFleeBomb() { /* bậc 4 đứng yên (không lộ trình) cạnh bom → sau 2s vẫn trong 1.5 m */ }
[UnityTest] public IEnumerator Tier7_WalksAroundTrap() { /* lộ trình 2 điểm (-5,0,0)→(5,0,0), bẫy tại (0,0,0): ghi khoảng cách nhỏ nhất của quái tới bẫy trong 6s → > 0.7 m */ }
[UnityTest] public IEnumerator Tier6_WalksOverTrap() { /* như trên bậc 6 → khoảng cách nhỏ nhất < 0.7 m */ }
[UnityTest] public IEnumerator Knockback_PushesAndStuns() { /* Knockback(từ phía -Z, 3) → quái dời ≥ 1 m về +Z, IsStunned */ }
```
- [ ] **Step 2:** Chạy `ut.sh PlayMode MonsterReactionTests` → lỗi biên dịch.
- [ ] **Step 3:** Cài đặt; thêm sprite `stars` vào `PlaceholderArt`.
- [ ] **Step 4:** Chạy lại → PASS; toàn bộ → PASS.
- [ ] **Step 5:** `git commit -m "feat: monster stun, food lure, tier-based trap and bomb avoidance, knockback"`

---

### Task 5: Năm loại bẫy

**Files:** Create `Boosters/TrapDefinition.cs`, `Boosters/Trap.cs`, `Boosters/ArrowProjectile.cs`, `Assets/Game/Editor/BoosterAssetBuilder.cs` (phần bẫy); Modify `BoosterPrefabs.cs`; Test `PlayMode/TrapTests.cs`

**Interfaces:**
- Consumes: `ITrapMarker`, `MonsterController.Stun/IsStunned`, `TierData.FooledByTraps`, `BoosterTuning`, `CharacterAnimator`-style chơi hoạt cảnh Spine trực tiếp bằng tên.
- Produces:
  - `enum TrapTrigger { Step, Ranged, Area }`
  - `TrapDefinition : ScriptableObject { BoosterKind Kind; TrapTrigger Trigger; float Radius; float StunSeconds; string IdleAnim; string FireAnim; bool SpawnsArrow; bool SmokeEffect; }`. Giá trị (generator tạo `Assets/Game/Data/Traps/*.asset`):
    | Kind | Trigger | Radius | IdleAnim | FireAnim | Khác |
    |---|---|---|---|---|---|
    | TrapClamp (Bay_kep) | Step | 0.7 | anim_open | anim_close | |
    | TrapBat (Con_doi) | Step | 0.7 | idle | attack | |
    | TrapBow (Cung) | Ranged | 2 | idle | shoot | `SpawnsArrow` |
    | TrapGarlic (cu_toi) | Area | 1 | idle | attack | `SmokeEffect`, choáng mọi quái trong 1 m |
    | TrapOctopus (Bach_tuoc) | Step | 0.7 | idle | attack | |
    StunSeconds = `TrapStunSeconds` (5) cho cả năm.
  - `Trap : MonoBehaviour, ITrapMarker { TrapDefinition Definition; bool Armed; event Action Fired; }` — mỗi khung: tìm quái (từ `ActorRegistry.Monsters` dưới dạng `MonsterController`) chưa choáng, `TierData.FooledByTraps == true`, trong `Radius` (XZ); có → `Armed = false`, phát `FireAnim`, áp hiệu ứng: Step → choáng quái đó; Ranged → bắn `ArrowProjectile` bay 8 m/s tới quái, trúng thì choáng; Area → bật khói xanh (sprite `smoke` màu xanh lá phóng to 0.6 s) và choáng mọi quái hợp lệ trong `Radius`. Sau hoạt cảnh (tối thiểu 0.8 s) tự hủy. Người chơi/NPC không bao giờ kích hoạt.
  - `BoosterPrefabs.TrapFor(BoosterKind k) : GameObject`; prefab `Assets/Game/Prefabs/Boosters/Trap_<Thư mục>.prefab` gồm `Trap` + con `SkeletonAnimation` (asset trong `Assets/MyAsset/<Thư mục>`) + `Billboard`.
  - Sprite tạm mới: `arrow_shot` (mũi tên của cung), `smoke`.

- [ ] **Step 1: Viết test PlayMode thất bại** (bẫy tạo từ `TrapDefinition` dựng trong test, không cần prefab Spine)
```csharp
[UnityTest] public IEnumerator StepTrap_StunsFooledMonsterOnce() { /* bẫy Step tại (2,0,0), quái bậc 0 lộ trình đi qua → trong 4s IsStunned; Armed == false; quái thứ hai đi qua sau không bị choáng */ }
[UnityTest] public IEnumerator StepTrap_IgnoredByTier7() { /* quái bậc 7 Warp lên đúng vị trí bẫy → sau 0.5s không choáng, bẫy vẫn Armed */ }
[UnityTest] public IEnumerator StepTrap_NotTriggeredByPlayerOrNpc() { /* người chơi và NPC đứng lên bẫy 1s → Armed */ }
[UnityTest] public IEnumerator Bow_ShootsMonsterWithin2m() { /* quái bậc 2 dừng ở 1.8 m → trong 1s IsStunned; quái ở 2.5 m → không */ }
[UnityTest] public IEnumerator Garlic_StunsAllMonstersWithin1m() { /* 2 quái ở 0.8 m và 0.9 m, 1 quái ở 1.6 m → 2 choáng, 1 không */ }
[UnityTest] public IEnumerator Trap_StunLasts5Seconds() { /* sau kích hoạt: 4.8s vẫn choáng, 5.3s hết */ }
```
- [ ] **Step 2:** Chạy `ut.sh PlayMode TrapTests` → lỗi biên dịch.
- [ ] **Step 3:** Cài đặt; `BoosterAssetBuilder.BuildTraps()` tạo 5 `TrapDefinition` + 5 prefab + gán vào `Assets/Game/Data/BoosterPrefabs.asset`; chạy bằng `-executeMethod CardboardCrew.EditorTools.BoosterAssetBuilder.BuildAll -quit`.
- [ ] **Step 4:** Chạy lại → PASS; thêm vào `BoosterEffectTests`: `TrapBooster_PlacesTrapAtFeet` (Add(TrapClamp); Use → có `Trap` mới trong 0.6 m quanh người chơi, Count 0). Toàn bộ → PASS.
- [ ] **Step 5:** `git commit -m "feat: five spine traps (clamp, bat, bow, garlic, octopus)"`

---

### Task 6: Booster trong ô — bom, đũa thần, khói độc, thức ăn

**Files:** Create `Boosters/Bomb.cs`, `Boosters/Food.cs`; Modify `BoosterController.cs`, `BoosterAssetBuilder.cs`, `BoosterPrefabs.cs`; Test `PlayMode/SlotBoosterTests.cs`

**Interfaces:**
- Consumes: `IBombMarker`, `IFoodMarker`, `MonsterController.Stun`, `BoosterTuning`.
- Produces:
  - `Bomb : MonoBehaviour, IBombMarker` — `Armed` từ lúc đặt tới khi nổ; sau `BombFuseSeconds` (5) phát `explosion`, choáng mọi quái trong `BombRadius` (3 m) **15 s**, rồi tự hủy sau hoạt cảnh. Không đụng tới `Hideable`. Chạy bằng thời gian có scale (đứng yên khi game đóng băng).
  - `Food : MonoBehaviour, IFoodMarker` — `Available` trong `FoodSeconds` (8) rồi tự hủy; sprite `food`.
  - `BoosterController.UseSlot()` ánh xạ: Bomb → đặt prefab bom tại chân; Wand → `Stun(WandStunSeconds)` mọi quái trong `WandRange` (10 m) **và** nằm trong khung camera (`Camera.main.WorldToViewportPoint` trong [0,1]×[0,1], z > 0); PoisonSmoke → `Stun(SmokeStunSeconds)` mọi quái + hiệu ứng khói xanh phủ màn hình 0.8 s; Food → đặt `Food` tại chân.
  - Phím `Q` (và `<Gamepad>/buttonNorth`) = dùng ô — thêm action `UseSlot` vào `GameControls`.
  - Prefab `Assets/Game/Prefabs/Boosters/Bomb.prefab` (Spine `Boom`, hoạt cảnh chờ `anim_1`).

- [ ] **Step 1: Viết test PlayMode thất bại**
```csharp
[UnityTest] public IEnumerator Bomb_ExplodesAfter5s_Stuns15s() { /* quái bậc 0 đứng yên 2 m; đặt bom → 4.8s chưa choáng; 5.3s choáng; 19.8s vẫn choáng (đặt lại thời gian test bằng Time.timeScale = 4 cho nhanh, đo theo Time.time) */ }
[UnityTest] public IEnumerator Bomb_OutsideRadius_NoEffect() { /* quái 4 m → không choáng sau nổ */ }
[UnityTest] public IEnumerator Bomb_DoesNotHurtPlayerOrNpc() { /* người chơi và NPC đứng trên bom khi nổ → còn sống, match vẫn Playing */ }
[UnityTest] public IEnumerator Bomb_AfterMatchEnd_NoErrors() { /* đặt bom; match.Rules.PlayerCaught() → chờ 6s realtime; không có log lỗi (test tự fail nếu có) */ }
[UnityTest] public IEnumerator Wand_StunsOnlyMonstersInViewAndRange() { /* camera nhìn người chơi; quái A 5 m trong khung, quái B 15 m, quái C sau lưng camera → chỉ A choáng */ }
[UnityTest] public IEnumerator Smoke_StunsEveryMonster() { /* 3 quái rải khắp bản đồ → cả 3 choáng 6s */ }
[UnityTest] public IEnumerator Food_DroppedAtFeet_LuresLowTier() { /* PickUp(Food); UseSlot → có Food trong 0.6 m; quái bậc 2 cách 6 m vào Eat */ }
[UnityTest] public IEnumerator UseSlot_Empty_ReturnsFalse() { /* UseSlot khi trống → false */ }
```
- [ ] **Step 2:** Chạy `ut.sh PlayMode SlotBoosterTests` → lỗi biên dịch.
- [ ] **Step 3:** Cài đặt; thêm sprite `food` vào `PlaceholderArt`; `BoosterAssetBuilder.BuildAll` tạo prefab bom/thức ăn.
- [ ] **Step 4:** Chạy lại → PASS; toàn bộ → PASS.
- [ ] **Step 5:** `git commit -m "feat: slot boosters bomb, wand, poison smoke, food"`

---

### Task 7: Booster nhặt trên bản đồ và cưỡi rùa

**Files:** Create `Boosters/BoosterPickup.cs`, `Boosters/TurtleRide.cs`; Modify `BoosterController.cs`, `Actors/MonsterController.cs` (va chạm với rùa), `BoosterAssetBuilder.cs`; Test `PlayMode/PickupTests.cs`

**Interfaces:**
- Consumes: `BoosterController.PickUp`, `MonsterController.Knockback`, `SpeedMultiplier`.
- Produces:
  - `BoosterPickup : MonoBehaviour { BoosterKind Kind; }` — người chơi (chỉ người chơi, không phải NPC) trong 0.7 m → `BoosterController.PickUp(Kind)`; thành công → ẩn; thất bại (ô đầy) → giữ nguyên trên bản đồ. Hình: sprite vòng sáng `pickup_ring` + biểu tượng nhỏ theo loại (sprite `bomb_icon`, `wand_icon`, `smoke_icon`, `food`, rùa dùng Spine `Rua` thu nhỏ).
  - `BoosterController.PickUp(Turtle)` → `TurtleRide.Ride(TurtleSeconds)`; nhóm ô → `Inventory.TryPickUp`.
  - `TurtleRide : MonoBehaviour { bool Riding; float SecondsLeft; void Ride(float seconds); }` — `Riding` làm `SpeedMultiplier` ×2 (nhân với chạy nhanh nếu có, xem Task 3), tắt hộp giấy và nút nấp trong lúc cưỡi, hiện con Spine `Rua` dưới chân và nâng `BodyVisual` lên lưng rùa (+0.5 m); cưỡi tiếp khi đang cưỡi → cộng thời gian.
  - `MonsterController`: khi chạm người chơi đang `Riding` → không tấn công mà `Knockback(player.position, TurtleStunSeconds)` (3 s).

- [ ] **Step 1: Viết test PlayMode thất bại**
```csharp
[UnityTest] public IEnumerator Pickup_ByPlayer_FillsSlot() { /* pickup Bomb tại 0.3 m → Slot == Bomb, pickup ẩn */ }
[UnityTest] public IEnumerator Pickup_SlotFull_StaysOnMap() { /* Slot = Wand sẵn; pickup Food tại 0.3 m → Slot vẫn Wand, pickup vẫn hiện */ }
[UnityTest] public IEnumerator Pickup_IgnoredByNpc() { /* NPC đứng lên pickup → pickup vẫn hiện */ }
[UnityTest] public IEnumerator Turtle_DoublesSpeed_ForTenSeconds() { /* pickup Turtle → CurrentSpeed 7, Riding; sau 10.2s → 3.5 */ }
[UnityTest] public IEnumerator Turtle_SecondPickup_ExtendsRide() { /* Ride; sau 5s nhặt rùa thứ hai → SecondsLeft trong [14.8, 15.1] */ }
[UnityTest] public IEnumerator Turtle_KnocksMonsterInsteadOfDying() { /* đang cưỡi, quái bậc 0 lao tới → người chơi sống sau 3s, quái IsStunned ít nhất 1 lần */ }
[UnityTest] public IEnumerator Turtle_DisablesBox() { /* đang cưỡi, ToggleBox → UnderBox false */ }
```
- [ ] **Step 2:** Chạy `ut.sh PlayMode PickupTests` → lỗi biên dịch.
- [ ] **Step 3:** Cài đặt; thêm các sprite biểu tượng vào `PlaceholderArt`; `BoosterAssetBuilder` tạo prefab `Pickup_<Kind>.prefab`.
- [ ] **Step 4:** Chạy lại → PASS; toàn bộ → PASS.
- [ ] **Step 5:** `git commit -m "feat: map pickups and turtle ride"`

---

### Task 8: HUD booster và tích hợp vào Sandbox

**Files:** Create `Presentation/BoosterBar.cs`; Modify `Editor/SandboxSceneBuilder.cs`, `Tests/EditMode/SandboxSceneTests.cs`, `Tests/PlayMode/SandboxSmokeTests.cs`, `docs/superpowers/plans/build-size-log.md`

**Interfaces:**
- Consumes: `BoosterController`, `BoosterCatalog.RewardedKinds`, `BoosterInventory.Changed`.
- Produces:
  - `BoosterBar : MonoBehaviour` — một hàng 8 nút nhóm A (nhãn ngắn: "Nhanh", "Băng", "Kẹp", "Dơi", "Cung", "Tỏi", "Bạch tuộc", "Bản đồ"), mỗi nút hiện số lượng; số lượng 0 → bấm sẽ gọi `WatchAdFor` (nhãn "+ QC"), > 0 → `Use`. Một ô nhóm B hiện tên booster đang giữ (rỗng thì mờ), bấm = `UseSlot`. Cập nhật qua `Inventory.Changed`, không dùng `Update`.
  - `SandboxSceneBuilder`: thêm `BoosterController` (gán `BoosterPrefabs.asset`) + `SpeedBoost` + `ItemPointers` + `TurtleRide` vào prefab người chơi; đặt 5 `BoosterPickup` (Turtle (-6,0,-9), Bomb (6,0,6), Wand (-6,0,8), PoisonSmoke (8,0,-6), Food (0,0,8)); thêm `BoosterBar` vào HUD (cạnh dưới giữa); quái thêm `StunVisual`.

- [ ] **Step 1: Viết test thất bại** — thêm vào `SandboxSceneTests`:
```csharp
[Test] public void Scene_HasBoosterSetup() {
    var player = Object.FindAnyObjectByType<PlayerController>();
    Assert.IsNotNull(player.GetComponent<BoosterController>().Prefabs);
    Assert.IsNotNull(player.GetComponent<TurtleRide>());
    CollectionAssert.AreEquivalent(new[] { BoosterKind.Turtle, BoosterKind.Bomb, BoosterKind.Wand, BoosterKind.PoisonSmoke, BoosterKind.Food },
        Object.FindObjectsByType<BoosterPickup>(FindObjectsSortMode.None).Select(p => p.Kind).ToArray());
    Assert.IsNotNull(Object.FindAnyObjectByType<BoosterBar>()); }
```
và vào `SandboxSmokeTests`: sau khi tải scene, cấp mỗi booster nhóm A một lần rồi dùng hết, nhặt rồi dùng bom (đặt `Time.timeScale = 3` trong 3 s), không được có log lỗi.
- [ ] **Step 2:** Chạy `ut.sh EditMode SandboxSceneTests` → FAIL (`BoosterController` thiếu).
- [ ] **Step 3:** Cài đặt `BoosterBar`, sửa builder; chạy `-executeMethod CardboardCrew.EditorTools.SandboxSceneBuilder.Build -quit`.
- [ ] **Step 4:** Chạy toàn bộ EditMode + PlayMode → PASS. Chạy `SandboxCapture.Capture` (không `-nographics`) và xem `Logs/sandbox.png`: pickup, bẫy và rùa hiển thị đúng.
- [ ] **Step 5:** Build Web (`WebBuild.BuildSandbox`), ghi dòng mới vào `build-size-log.md`; cảnh báo nếu > 20 MB.
- [ ] **Step 6:** `git commit -m "feat: booster HUD and sandbox integration"`
