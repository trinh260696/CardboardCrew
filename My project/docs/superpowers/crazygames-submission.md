# Danh sách nộp game lên CrazyGames

Game: Cardboard Crew (Unity 6, WebGL). Tài liệu này là các bước build, kiểm thử và nộp cho người phát hành.

## 1. Build bằng cửa sổ CrazySDK

1. **Khuyến nghị:** dùng menu `CardboardCrew > Build CrazyGames Release` (luôn BẬT "Runs on mobile web"). Hoặc mở `CrazySDK > Go to Build` và tick tuỳ chọn mobile trước khi build. Lưu ý: menu nhanh `CrazySDK > Release Build` dùng tuỳ chọn "Runs on mobile web" đã lưu trong cửa sổ Build, và tuỳ chọn này **TẮT** nếu chưa từng tick một lần trong cửa sổ Build, nên bản build có thể thiếu hỗ trợ mobile.
2. Chọn biến thể **Release** (nén Brotli, đã tối ưu sẵn bởi SDK). BẬT tuỳ chọn "supports mobile" (game phải chạy trên điện thoại).
3. Thứ tự scene trong Build Settings phải là: Boot (0), Menu (1), Sandbox (2).
4. Kết quả nằm ở thư mục `Builds/CrazyGamesRelease`. Khi tải lên CrazyGames phải tải **toàn bộ thư mục** (không chỉ riêng `Build/`), kèm `index.html` và các file còn lại.
5. Cách thay thế (dòng lệnh, đã có sẵn trong dự án): menu `CardboardCrew > Build CrazyGames Release`, hoặc batch:
   `Unity.exe -batchmode -nographics -projectPath <dự án> -buildTarget WebGL -executeMethod CardboardCrew.EditorTools.WebBuild.BuildCrazyGamesRelease -quit -logFile Logs/cg.log`
6. Bản build kiểm tra kích thước (không phải bản nộp): menu `CardboardCrew > Build Web (all scenes)` ra `Builds/Web`. Kích thước ghi ở `docs/superpowers/plans/build-size-log.md`.

## 2. Thử ở localhost trước khi nộp

- Phục vụ thư mục `Builds/CrazyGamesRelease` bằng một web server tĩnh (ví dụ `npx http-server -c-1 Builds/CrazyGamesRelease`) rồi mở `http://localhost:<cổng>`.
- Ở localhost SDK chạy chế độ local: quảng cáo hiện chữ giả thay vì quảng cáo thật. Kiểm tra: quảng cáo giữa ván hiện sau khi kết thúc màn, quảng cáo thưởng (booster) cấp phần thưởng, âm thanh tắt trong lúc quảng cáo và bật lại sau đó.
- Kiểm tra luồng đầy đủ: Boot, màn 1 (lần đầu vào thẳng màn), thắng/thua, bảng kết quả, về Menu, tiếp tục màn sau.
- Không có lỗi đỏ trong console trình duyệt.

## 3. Cài đặt trên trang nhà phát triển CrazyGames

- Tích **Progress Save** (module Data): game lưu tiến độ và booster qua SDK Data, có đồng bộ lưu đám mây.
- Chọn **Full Launch** khi nộp bản đầy đủ (không phải Basic Launch).
- Trình duyệt hỗ trợ: Chrome và Edge. Kiểm tra bằng chuột, bàn phím và cảm ứng.
- Nền tảng iOS bị tắt mặc định cho game Unity: giữ nguyên, không cần bật.

## 4. Quy định cần tuân thủ

- Không dùng quảng cáo ngoài SDK CrazyGames (không nhúng mạng quảng cáo khác, không liên kết ngoài quảng bá).
- Không cần điều khoản dịch vụ hay chính sách quyền riêng tư riêng: game không thu thập dữ liệu cá nhân ngoài những gì SDK CrazyGames tự xử lý.
- Quảng cáo chỉ chạy ở cuối màn (midgame) hoặc khi người chơi chủ động xem để nhận thưởng; không bao giờ chạy hai quảng cáo liên tiếp, không chạy ở Menu.

## 5. Lưu ý về SDK

- **Reimport hoặc cập nhật CrazySDK sẽ làm mất danh sách whitelist sitelock** (tên miền được phép chạy game). Sau mỗi lần reimport phải kiểm tra lại và cấu hình lại whitelist trước khi build.
- Không sửa file trong `Assets/CrazySDK`; mọi tuỳ chỉnh nằm ở `Assets/Game`.

## 6. Kết quả build CrazyGames Release

Ngày 2026-11-28, build Release chạy thành công ở chế độ batch (23,4 phút) bằng `CardboardCrew.EditorTools.WebBuild.BuildCrazyGamesRelease` (gọi `CrazyGames.Builder.DoReleaseBuild` với tuỳ chọn hỗ trợ mobile BẬT, nên SDK tạo thêm các bản wasm giới hạn bộ nhớ và dữ liệu ASTC). Lệnh xoá thư mục cũ trước khi build và báo lỗi (thoát mã 1 ở chế độ batch) nếu không có `index.html`, `.wasm.br`, `.data.br` mới.

- Thư mục: `Builds/CrazyGamesRelease`, tổng 37,9 MB trên đĩa (chứa nhiều biến thể cho thiết bị khác nhau).
- Mỗi người chơi chỉ tải một bộ: máy tính dùng dữ liệu DXT (9,5 MB) + wasm (6,3 MB) + framework; điện thoại dùng dữ liệu ASTC (9,5 MB) + wasm phù hợp bộ nhớ máy (6,3 MB). Mức tải thực tế khoảng 15,8 MB, dưới mục tiêu 20 MB.
- Chỉ ba scene được phát hành: Boot, Menu, Sandbox (SampleScene đã tắt trong Build Settings).
- Chưa mở thử ở localhost trên trình duyệt: người dùng cần làm bước mục 2 trước khi nộp.
