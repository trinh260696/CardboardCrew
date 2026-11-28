# Thiết kế: Game casual 2.5D "nhặt đồ – trốn quái" cho web (CrazyGames)

*Ngày: 2026-11-14 (cập nhật 2026-11-23) · Tên tạm: **Cardboard Crew** (sẽ đổi sau)*

Ký hiệu: **[Người dùng]** = quyết định của chủ dự án. **[Đề xuất]** = quyết định của Claude, chủ dự án có thể sửa.

---

## 1. Ý định và lý do

Làm một game casual chơi nhanh trên trình duyệt để **phát hành trực tiếp lên CrazyGames** **[Người dùng]** (trước đó nhắm Poki, đã đổi). Người chơi cùng một nhóm NPC tự hành đi nhặt vật phẩm trên bản đồ có quái tuần tra, trong thời gian giới hạn. Điểm riêng: người chơi **không thể thắng một mình**, phải nhờ các NPC cùng nhặt, trong khi NPC lại bị quái săn đuổi và phải tự trốn.

## 2. Mục tiêu / Không làm / Thất bại dù chạy được

**Mục tiêu**
- Vòng chơi ngắn (1–3 phút/màn), dễ hiểu ngay không cần hướng dẫn dài.
- Độ khó tăng dần qua nhiều màn; thêm hoặc chỉnh màn chỉ bằng cách sửa dữ liệu cấu hình, không sửa code. **[Người dùng]**
- Đạt yêu cầu kỹ thuật của CrazyGames và **tích hợp đầy đủ CrazyGames SDK** (đủ điều kiện "Full Launch") **[Người dùng]**.
- Tải ban đầu **≤ 20 MB** để đủ điều kiện lên trang chủ trên điện thoại (giới hạn cứng của CrazyGames là 50 MB) **[Đề xuất]**.
- Chơi được trên máy tính và điện thoại.

**Không làm (phiên bản đầu)**
- Không có đồ họa **bản đồ/môi trường** hoàn chỉnh: mặt đất, tường, chỗ nấp, vật phẩm… dùng ảnh 2D đơn giản do Claude tạo, người dùng thay sau. **Nhân vật, quái, bẫy, bom, rùa đã có sẵn** trong `Assets/MyAsset` (xem mục 8) **[Người dùng]**.
- Không có nhiều người chơi, bảng xếp hạng, cốt truyện.
- Chưa bật mua trong game (IAP) thật; chỉ chừa chỗ cắm (xem mục 6).

**Thất bại dù về kỹ thuật vẫn chạy**
- NPC hành động ngớ ngẩn (đứng yên, đâm đầu vào quái, kẹt tường) khiến người chơi thấy thua là do AI dở chứ không phải do mình.
- Màn khó mà không có cách thắng (thời gian/số vật phẩm không khả thi ngay cả khi chơi tốt).
- Không qua được kiểm tra chất lượng (QA) của CrazyGames.

## 3. Ràng buộc

- **Engine: Unity** **[Người dùng]**. Phiên bản: **Unity 6000.3 LTS** (6000.3.28f1 đã cài trên máy) **[Đề xuất, đã duyệt]**.
- Dự án Unity: `D:\GIT\AnimalCrazy\CardboardCrew\My project` (Unity 6000.3.28f1, git repo gốc tại `CardboardCrew`) **[Người dùng]**.
- Nền tảng: **Unity Web (WebGL)**, nén Brotli, loại bỏ code thừa mức cao. Render pipeline: **URP** (dự án đã dùng URP 17.3), cấu hình tối giản cho web **[Đề xuất]**.
- Hoạt cảnh nhân vật dùng **Spine** (runtime `spine-unity` đã có trong `Assets/Spine`) **[theo asset có sẵn]**.
- Gỡ các gói không dùng để giảm kích thước build: `com.unity.ai.inference`, `com.unity.ai.assistant`, `com.unity.visualscripting`, `com.unity.multiplayer.center`, `com.unity.collab-proxy`, và các module không cần (cloth, vehicles, terrain, vr, xr, video…) — kiểm lại trước khi gỡ **[Đề xuất]**. Không xóa thư mục `Assets/Spine Examples` khỏi dự án khi chưa hỏi người dùng; chỉ đảm bảo nó không vào bản build.
- **CrazyGames SDK cho Unity** **[Người dùng]**:
  - Báo `gameplayStart` / `gameplayStop` (bắt đầu/dừng chơi thật, kể cả khi tạm dừng, vào menu, xem quảng cáo).
  - Quảng cáo giữa màn (midgame) và quảng cáo xem để nhận thưởng (rewarded).
  - ~~`loadingStart` / `loadingStop` khi tải màn.~~ *(Cập nhật 2026-11-28: tài liệu CrazyGames ghi rõ không áp dụng cho Unity — quá trình tải do Unity loader báo.)*
  - Lưu tiến trình qua mô-đun dữ liệu của SDK (đồng bộ theo tài khoản CrazyGames), dự phòng PlayerPrefs khi chạy ngoài CrazyGames **[Đề xuất]**.
  - Tắt âm thanh và tạm dừng game khi quảng cáo chạy.
- Kích thước tải ban đầu tính từ lúc bắt đầu tải đến lúc bắt đầu chơi; tài nguyên các màn sau có thể tải dần (Addressables) mà không tính vào con số này.
- **Lưu ý iOS:** CrazyGames mặc định tắt game Unity trên iOS, chỉ xét bật khi game đã có đủ lượt chơi. Điện thoại Android và máy tính không bị ảnh hưởng.
- CrazyGames yêu cầu người chơi vào được phần chơi nhanh; tránh màn hình chờ/hướng dẫn dài trước khi chơi **[Đề xuất: kiểm lại trong tài liệu yêu cầu của CrazyGames khi lập kế hoạch]**.
- Đo kích thước build sau mỗi mốc lớn.

## 4. Các cách đã cân nhắc

**Cổng phát hành:** Poki (giới hạn ~5–8 MB, gần như loại Unity) và CrazyGames (≤ 50 MB, có SDK Unity). Ban đầu chọn Poki; **người dùng đổi sang CrazyGames**.

**Chọn engine:** Three.js/TypeScript, PlayCanvas, Phaser, Unity. **Người dùng chọn Unity** vì đã quen. Với CrazyGames, rủi ro kích thước build của Unity nhỏ hơn nhiều so với khi nhắm Poki.

**Cách dựng 2.5D trong Unity:**
| Cách | Ưu | Nhược |
|---|---|---|
| **A. Thế giới 3D + nhân vật là sprite 2D luôn quay về camera** ✅ | NavMesh có sẵn của Unity cho tuần tra/đuổi/trốn; tầm nhìn bằng raycast 3D, vật cản che tự nhiên; tự xếp lớp trước/sau; có thể có độ cao | Build nặng hơn B một chút; màn ghép bằng prefab |
| B. Thuần 2D nhìn chéo, Tilemap | Nhẹ nhất; tô màn nhanh | Cần thư viện tìm đường ngoài; xếp lớp tự xử lý; 2.5D chỉ là ảnh vẽ |
| C. Isometric 2D | Đẹp kiểu 2.5D cổ điển | Mỗi nhân vật cần nhiều hướng vẽ; xếp lớp phức tạp — loại |

**Người dùng chọn A** vì phần khó nhất là AI quái và NPC, và A dùng công cụ vững nhất của Unity cho đúng phần đó.

## 5. Lối chơi

### 5.1 Một màn chơi
- Bản đồ nhìn chéo từ trên xuống, camera đi theo người chơi.
- **Đồng hồ đếm ngược.** Thắng khi **tổng số vật phẩm nhặt được (người chơi + NPC, cộng chung)** đạt mục tiêu của màn trước khi hết giờ.
- **Thua** khi: hết giờ, **hoặc** quái chạm vào người chơi **[Người dùng]**.
- Mục tiêu vật phẩm được đặt sao cho người chơi một mình gần như không kịp — cần NPC **[Người dùng]**.
- Hết NPC (chết hết) không làm thua ngay; người chơi vẫn chơi tiếp đến khi hết giờ **[Người dùng đồng ý]**.
- **Vật phẩm được tính ngay khi chạm vào** (người chơi hoặc NPC), không cần mang về; NPC chết sau đó không làm mất vật phẩm đã nhặt. Vật phẩm không hồi lại. Số vật phẩm trên bản đồ lớn hơn mục tiêu một chút **[Người dùng]**.
- **Tầm nhìn người chơi:** chỉ thấy vùng quanh mình trong khung camera; không có bản đồ nhỏ. Booster 4 hiện mũi tên chỉ tới mọi vật phẩm còn lại **[Người dùng]**.

### 5.2 Người chơi
- Điều khiển: WASD/mũi tên trên máy tính; cần điều khiển ảo trên điện thoại.
- Không ra lệnh được cho NPC **[Người dùng]**.
- Có thể chui vào chỗ nấp.
- **Hộp giấy** **[Người dùng]**:
  - Dùng **không giới hạn**, không thời gian chờ. Một nút bật/tắt: bấm lần 1 đội hộp che kín người, bấm lần 2 bỏ hộp ra.
  - Đội hộp vẫn di chuyển được, tốc độ **còn một nửa**.
  - Hộp giấy che mắt quái **bậc 0–6**; chỉ **bậc 7** nhìn thấu hộp (xem mục 5.4).
  - Quái bị che mắt mà đi va phải người đang đội hộp: vẫn an toàn.
  - Quái đang đuổi mà mục tiêu mới đội hộp: quái bậc 0–6 mất dấu ngay; quái bậc 7 đuổi tiếp.
- Dùng booster (mục 6).

### 5.3 NPC (hoàn toàn tự hành) **[Người dùng]**
- Tự đi nhặt vật phẩm.
- Bị quái săn; quái **chạm** vào NPC → quái diễn hoạt cảnh tấn công (đấm/đánh) → NPC chết, biến mất, màn tiếp tục.
- Chỗ nấp trên bản đồ: **bụi cỏ, thùng gỗ, giếng, tủ**.
- NPC có hộp giấy với cùng luật như người chơi; tự quyết định khi nào đội.
- **Hành vi** (máy trạng thái) **[Người dùng đồng ý]**:
  - *Tìm đồ*: chọn vật phẩm gần nhất mà đường đi ít nguy hiểm nhất (tránh vùng có quái), đi tới nhặt.
  - **Nhường vật phẩm cho người chơi** **[Người dùng]**: nếu vật phẩm NPC nhìn thấy đang có người chơi đứng cạnh thì NPC không nhặt mà chuyển sang tìm vật phẩm khác. "Đứng cạnh" = người chơi ở trong bán kính nhỏ quanh vật phẩm (giá trị khởi điểm khoảng 2 m, cân chỉnh khi chơi thử) **[Đề xuất về bán kính]**. Áp dụng cả khi NPC đang trên đường tới vật phẩm đó.
  - *Phát hiện nguy hiểm*: khi một quái đang đuổi mình hoặc ở trong bán kính cảnh giác → chạy tới chỗ nấp gần nhất còn trống, hoặc đội hộp giấy nếu không kịp.
  - *Trốn*: ở trong chỗ nấp/dưới hộp đến khi quái mất dấu hoặc đi xa, rồi quay lại *Tìm đồ*.
  - "AI của NPC" (một núm vặn độ khó) quyết định: bán kính cảnh giác, độ khôn khi chọn đường, tốc độ phản ứng.

### 5.4 Quái

**Luật chung** **[Người dùng]**
- **Bất tử**, chỉ bị **choáng**.
- Chạm vào người chơi hoặc NPC → hoạt cảnh tấn công → nạn nhân chết.
- **Ưu tiên mục tiêu** **[Người dùng]**: khi cùng lúc nhìn thấy cả NPC và người chơi, quái **ưu tiên đuổi và đánh người chơi**. Nếu đang đuổi NPC mà người chơi lọt vào tầm nhìn thì quái chuyển sang đuổi người chơi **[Đề xuất]**.
- Hành vi: *Tuần tra* theo lộ trình → *Đuổi* khi thấy mục tiêu trong tầm nhìn → *Tìm kiếm* quanh vị trí cuối cùng thấy mục tiêu → quay lại *Tuần tra*. Thêm trạng thái *Choáng* và *Ăn* (booster 9) **[Đề xuất về các trạng thái]**.

**8 bậc thông minh (0–7)** **[Người dùng]** — mỗi bậc là một bộ thông số dữ liệu. Tốc độ và tầm nhìn cụ thể cân chỉnh khi chơi thử.

| Bậc | Tốc độ | Tầm nhìn | Hộp giấy che mắt | Thức ăn dụ được | Tránh bom | Bị lừa bởi bẫy & chỗ nấp |
|---|---|---|---|---|---|---|
| 0 | Chậm | Gần | Có | Có | Không | Có |
| 1 | Nhanh hơn chút | Gần | Có | Có | Không | Có |
| 2 | Nhanh hơn nữa | Xa hơn | Có | Có | Không | Có |
| 3 | Chậm (như bậc 0) | Xa hơn nữa | Có | Có | Không | Có |
| 4 | Chậm | Xa hơn nữa | Có | **Không** | Không | Có |
| 5 | **Nhanh** | Xa hơn nữa | Có | Không | **Có** | Có |
| 6 | Nhanh | Xa | Có | Không | Có | Bẫy: **Có** · Chỗ nấp: **Không** |
| 7 | Nhanh | Xa | **Không** | Không | Có | **Không** (cả bẫy lẫn chỗ nấp) |

*Cách đọc lời mô tả của người dùng* **[Đề xuất — cần người dùng xác nhận]**:
- "Bậc 0 chỉ biết đuổi": bậc 0 tuần tra và đuổi khi thấy, **bỏ qua bước tìm kiếm** khi mất dấu (quay về tuần tra ngay). Từ bậc 1 trở lên có bước tìm kiếm, thời gian tìm tăng theo bậc.
- "Bậc 6 không bị ai đánh lừa": không bị lừa bởi thức ăn và **chỗ nấp** (nhìn thấy mục tiêu chui vào thì vẫn bắt được). **Chỉ bậc 7 phát hiện bẫy**: tránh xa bẫy hoặc tìm đường khác đi vòng qua (bẫy được coi là vùng cấm khi tìm đường); bậc 6 vẫn bị bẫy lừa **[Người dùng]**.
- "Tránh bom" (bậc 5+): thấy bom đang đếm ngược thì rời khỏi vùng nổ.
- Về chỗ nấp: nếu mục tiêu chui vào chỗ nấp **khi quái không nhìn thấy** thì mọi bậc đều không tìm ra; nếu quái nhìn thấy mục tiêu chui vào thì bậc 0–5 vẫn bị lừa, bậc 6–7 bắt được.
- Tốc độ do bậc quyết định; không còn núm "tốc độ quái" riêng trong cấu hình màn.

### 5.5 Chướng ngại vật
- Chỉ gồm **quái** và **vật cản tĩnh** (tường, nhà, cây…). Không có bom/bẫy đặt sẵn trên bản đồ — bom và bẫy là booster của người chơi **[Người dùng]**.

## 6. Booster

Mọi booster **chỉ ảnh hưởng quái** (làm choáng), không ảnh hưởng NPC, NPC không kích hoạt được **[Người dùng]**.

**Nhóm A — nhận qua quảng cáo thưởng (rewarded) / mua trong game**
| # | Booster | Tác dụng |
|---|---|---|
| 1 | Chạy nhanh | Tốc độ người chơi ×2, có **hiệu ứng gió phía sau** người chơi khi chạy |
| 2 | Đóng băng thời gian | Dừng đồng hồ 15 giây |
| 3a–3e | Bẫy (**mỗi loại bẫy là một booster riêng**: 3a Bẫy kẹp, 3b Con dơi, 3c Cung, 3d Củ tỏi, 3e Bạch tuộc) | Đặt ngay dưới chân người chơi; quái kích hoạt bẫy thì bị choáng. Quái bậc 0–6 bị bẫy lừa; **quái bậc 7 tránh xa bẫy hoặc tìm đường khác đi vòng qua** (xem bảng dưới) **[Người dùng]** |
| 4 | Mở rộng bản đồ | Hiện mũi tên chỉ tới mọi vật phẩm còn lại |

**Nhóm B — nhặt được trong màn**
| # | Booster | Tác dụng |
|---|---|---|
| 5 | **Rùa** (thay cho ô tô) | Người chơi cưỡi lên rùa (ghép nhân vật người chơi đặt lên lưng rùa); tốc độ ×2; hất văng và làm choáng quái va phải |
| 6 | Bom | Đặt dưới chân người chơi; **nổ sau 5 giây**; quái trong vùng nổ **choáng 15 giây**. Quái bậc 5+ tránh vùng nổ |
| 7 | Đũa thần | Choáng mọi quái trong tầm nhìn của người chơi |
| 8 | Khói độc | Choáng tất cả quái trên bản đồ |
| 9 | Thức ăn thần kỳ | Quái bậc 0–3 bỏ mục tiêu để đi ăn; bậc 4+ vẫn đuổi |

**Các loại bẫy (asset có sẵn)** **[Người dùng]**
| Bẫy | Hoạt động |
|---|---|
| `Bay_kep` (bẫy kẹp) | Bình thường chạy hoạt cảnh mở (`anim_open`); khi bị dẫm vào thì chạy hoạt cảnh đóng (`anim_close`) |
| `Boom` (bom) | Asset cho booster 6: đặt xuống, nổ sau 5 giây (`explosion`) |
| `Con_doi` (con dơi) | Bị chạm vào thì tấn công (`attack`) |
| `Cung` (cung) | Mục tiêu trong bán kính **2 m** thì bắn mũi tên (`shoot`). **Cần vẽ thêm ảnh mũi tên** |
| `cu_toi` (củ tỏi) | Phun khói độc tấn công trong bán kính **1 m** (`attack`). **Thêm hiệu ứng khói màu xanh lá** khi tấn công |
| `Bach_tuoc` (bạch tuộc) | Bị dẫm vào thì tấn công (`attack`) |

Các bẫy này do người chơi đặt và tuân theo luật chung "booster chỉ làm quái choáng, không ảnh hưởng NPC": con dơi, cung, củ tỏi, bạch tuộc tấn công **quái**, không tấn công người chơi/NPC. Mỗi loại bẫy là **một booster riêng** trong kho nhóm A **[Người dùng]**. Bom (`Boom`) là booster 6.

**Cách giữ và dùng** **[Người dùng]**
- Nhóm A: mỗi lần xem quảng cáo được 1 booster, cất vào **kho lưu giữa các màn**. Xem quảng cáo được cả trước màn lẫn **giữa màn** (game tạm dừng, báo `gameplayStop` trước và `gameplayStart` sau quảng cáo).
- Nhóm B: **ô tô** có hiệu lực ngay khi nhặt; **bom, đũa thần, khói độc, thức ăn** vào **1 ô** để bấm dùng khi cần. Chỉ giữ 1 booster nhóm B tại một thời điểm.

**Kiếm tiền** **[Đề xuất]**
- Phiên bản đầu: quảng cáo thưởng (nhóm A) và quảng cáo giữa màn (sau khi thắng/thua, không quá dày) qua CrazyGames SDK.
- Mua trong game: code có lớp trừu tượng "cửa hàng" để bật sau. CrazyGames có hình thức mua trong game riêng nhưng thường chỉ mở cho game đã đạt điều kiện; **cần kiểm lại điều kiện trong tài liệu CrazyGames trước khi làm phần này**.
- Quảng cáo có thể bị chặn (ad blocker) hoặc không có sẵn: nút "xem quảng cáo" phải xử lý trường hợp lỗi/không có quảng cáo một cách êm (báo cho người chơi, không treo game).

## 7. Độ khó và cấu hình màn **[Người dùng]**

Mỗi màn là một **cấu hình dữ liệu** (ScriptableObject), phối các núm sau:

| Núm | Màn dễ | Màn khó |
|---|---|---|
| Số quái | Ít | Đông |
| Bậc thông minh từng quái (0–7, quyết định cả tốc độ) | Thấp | Cao |
| Số NPC | Nhiều | Ít |
| Trí thông minh NPC | (núm điều chỉnh) | (núm điều chỉnh) |
| Số vật phẩm cần nhặt | Ít | Nhiều |
| Vị trí vật phẩm | Dễ thấy, ít quái tuần quanh | Khó lấy, nhiều quái canh |
| Số chỗ ẩn nấp | Nhiều | Ít |
| Thời gian | Dài | Ngắn |
| Booster nhặt được trên bản đồ | (loại, số lượng, vị trí) | |

Các điều kiện có thể đan xen tùy màn. Cấu hình màn cũng chứa: bản đồ, vị trí xuất phát, lộ trình tuần tra, vị trí vật phẩm/chỗ nấp/booster.

**Phiên bản đầu** **[Người dùng đồng ý]**: 3 kiểu địa hình (ví dụ làng, rừng, kho bãi), **10 màn** tăng dần độ khó.

## 8. Đồ họa và âm thanh

**Nhân vật và vật thể dùng asset Spine có sẵn trong `Assets/MyAsset`** **[Người dùng]**

| Vai trò | Thư mục | Hoạt cảnh có sẵn đáng chú ý |
|---|---|---|
| Người chơi | `char_1` | idle, walk, run, run_scare, attacked, lose…, win… |
| NPC | `Char_2`, `Char_3`, `Char_4`, `Char_5` | Char_2–4: idle, walk, run, run_scare, scare, lose. **Char_5 chỉ có:** call, chi_tay, dua_tien, idle, run, walk |
| Quái bậc 0 | `Enemy_2`, `Enemy_3` | **Enemy_2 không có `attack`** (chỉ có cry, eat, happy, idle, run, scare, shock, walk); Enemy_3 đủ attack, die, shocked, eat |
| Quái bậc 1 | `Enemy_4`, `Enemy_5` | attack, shocked, eat, run, walk |
| Quái bậc 2 | `Shark` | attack, scare, run, walk |
| Quái bậc 3 | `Snake` | attack, scare, sleep, run, walk |
| Quái bậc 4 | `Ca_sau` | attack, scare, sleep, run, walk |
| Quái bậc 5 | `Dracula` | attack, scare, run, walk |
| Quái bậc 6 | `Bach_tuoc` | attack, scare, run, walk |
| Quái bậc 7 | `Mad_King` | attack, shocked, angry, run, walk |
| Rùa (booster 5) | `Rua` | idle, walk, run, attack… (đã có `turtle_Controller_ride`) |
| Bẫy / bom | `Bay_kep`, `Boom`, `Con_doi`, `Cung`, `cu_toi`, `Bach_tuoc` | xem mục 6 |

Ghi chú:
- `Bach_tuoc` vừa là quái bậc 6 vừa là một loại bẫy — dùng chung asset, hai prefab khác nhau.
- Các thư mục chưa được giao vai trò trong phiên bản đầu: `CAGE`, `Cong_chua2`, `Dog_King`, `Dragon`, `Set_xanh`, `Tele`, `Teleport`, `Telepot2`, `enemy_1`. Không đưa vào bản build.
- **Ánh xạ trạng thái → hoạt cảnh** **[Đề xuất]**: mỗi nhân vật có một bảng cấu hình ánh xạ trạng thái game (đứng, đi, chạy, sợ, choáng, tấn công, chết, thắng…) sang tên hoạt cảnh Spine của nó, có hoạt cảnh dự phòng khi thiếu. Ví dụ: NPC chết dùng `lose`; quái choáng dùng `shocked` hoặc `scare`; Enemy_2 tấn công dùng `shock` hoặc một cú lao tới bằng code; Char_5 sợ/chết dùng `idle` kèm hiệu ứng.
- **Kích thước texture:** tổng ảnh Spine khoảng 6 MB, riêng `char_1.png` 1508×1508 (2.4 MB) — cần nén/giảm độ phân giải khi build web.
- Hộp giấy: Claude vẽ ảnh tạm (không có asset sẵn).
- Hiệu ứng tạo thêm: gió sau lưng khi chạy nhanh, mũi tên của cung, khói xanh lá của củ tỏi, hiệu ứng choáng trên đầu quái.

**Bản đồ/môi trường:** ảnh 2D đơn giản do Claude tạo; mặt đất/tường/chỗ nấp là khối 3D đơn giản phủ ảnh 2D; nhân vật Spine đặt trong thế giới 3D, quay về camera.
- Cấu trúc sao cho thay đồ họa sau chỉ cần thay file ảnh/animation, không sửa logic.
### Âm thanh

Dùng trước các file có sẵn trong `Assets/Audio`; âm thanh còn thiếu bổ sung sau **[Người dùng]**. Mỗi sự kiện âm thanh được khai báo trong một bảng cấu hình (sự kiện → danh sách clip), nên khi có file mới chỉ cần thêm vào bảng, không sửa code; sự kiện chưa có clip thì im lặng **[Đề xuất]**.

**Ghép âm thanh có sẵn** (thời điểm phát là **[Đề xuất]**)
| File | Sự kiện |
|---|---|
| `Voice_Player.wav` | Người chơi lên tiếng: khi nhặt vật phẩm (giới hạn tần suất để không lặp liên tục) |
| `Voice_char2_1/2.wav` | NPC Char_2 lên tiếng: khi nhặt vật phẩm / khi hoảng sợ chạy trốn (chọn ngẫu nhiên trong các clip của nhân vật) |
| `Voice_char3.wav` | NPC Char_3, như trên |
| `Voice_char4_1…4.wav` | NPC Char_4, như trên |
| `Voice_char5_1…4.wav` | NPC Char_5, như trên |
| `Giọng Enemy_2 Enemy_4.wav` | Quái Enemy_2 và Enemy_4 lên tiếng khi phát hiện mục tiêu và bắt đầu đuổi |
| `Giọng Enemy_3_5.mp3` | Quái Enemy_3 và Enemy_5, như trên |
| `Giọng Mad King.wav` | Quái Mad_King (bậc 7), như trên |
| `fx_Quái bị choáng.mp3` | Quái bị choáng (mọi nguồn: bẫy, bom, rùa, đũa thần, khói độc) |
| `Enemy dính bẫy kẹp.wav` | Quái dẫm phải bẫy kẹp (kèm `sfx_bẫy đóng.wav`) |
| `sfx_bẫy đóng.wav` | Bẫy kẹp đóng lại (`anim_close`) |
| `sfx_bom nổ.mp3` | Bom nổ |
| `fx_thắng.mp3` | Thắng màn |
| `fx_thua.mp3` | Thua màn |

**Còn thiếu (bổ sung sau):** nhạc nền (menu, trong màn), nhặt vật phẩm, bước chân, đội/bỏ hộp giấy, quái tấn công, NPC chết, người chơi chết, giọng các quái Shark/Snake/Ca_sau/Dracula/Bach_tuoc, bắn cung, khói củ tỏi, dơi tấn công, bạch tuộc tấn công, cưỡi rùa, chạy nhanh (gió), đóng băng thời gian, đũa thần, khói độc, thức ăn, cảnh báo sắp hết giờ, nút bấm giao diện, nhận thưởng từ quảng cáo.

**Kỹ thuật** **[Đề xuất]**
- Nhập âm thanh dạng nén (Vorbis), mono, tốc độ lấy mẫu vừa phải; tổng dung lượng hiện tại khoảng 1.7 MB file gốc, sau nén nhỏ hơn nhiều.
- Tên file có dấu tiếng Việt và khoảng trắng: nên đổi sang tên không dấu (ví dụ `sfx_bom_no.mp3`) để tránh lỗi đường dẫn khi build web; **chỉ đổi khi người dùng đồng ý**.
- Tắt toàn bộ âm thanh khi quảng cáo chạy (yêu cầu của CrazyGames) và có nút bật/tắt âm thanh.

## 9. Màn hình và luồng

Tải → Menu chính (ngắn gọn, vào chơi nhanh) → Chọn màn (mở khóa tuần tự) → (Tùy chọn: xem quảng cáo nhận booster nhóm A) → Chơi (HUD: đồng hồ, số vật phẩm x/y, số NPC còn sống, nút hộp giấy bật/tắt, các nút booster nhóm A trong kho kèm nút "+ xem quảng cáo", 1 ô booster nhóm B) → Thắng/Thua → (quảng cáo giữa màn) → màn tiếp/chơi lại.

Lần chơi đầu tiên: vào thẳng màn 1 kèm gợi ý điều khiển ngay trong màn, không qua menu **[Đề xuất]**.

## 10. Cách kiểm thử

- Logic thuần (đồng hồ, đếm vật phẩm, điều kiện thắng/thua, hiệu ứng booster, quy tắc theo bậc quái, quyết định của AI) viết thành lớp C# tách khỏi MonoBehaviour và kiểm bằng **Unity Test Framework (EditMode)**.
- AI + NavMesh kiểm bằng **PlayMode test** trên bản đồ thử nghiệm nhỏ.
- Lớp SDK được bọc sau một giao diện, có bản giả lập để chạy trong Editor và trong test.
- Đo kích thước build Web sau mỗi mốc.

## 11. Để lại cho người xây dựng

- Cấu trúc thư mục, tên lớp, cách tổ chức code.
- Thông số cụ thể (tầm nhìn, tốc độ từng bậc, thời gian từng màn) — cân chỉnh khi chơi thử.
- Cách vẽ đồ họa tạm.
- Bố cục cụ thể của 10 màn đầu.
