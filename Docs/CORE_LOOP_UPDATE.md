# Core loop — 22/11/2026

Làm việc trực tiếp trong cùng project TiemVaKyUc. Các ghi chú bàn giao cũ mô tả trạng thái ở các lần trước; tài liệu này cập nhật entry point và core loop hiện tại.

## Chơi

Mở Main, Play. Ở xưởng có ba nhân vật từ package mới. Nhấn **NHẬN ĐƠN TIẾP THEO**, đọc yêu cầu rồi **BẮT ĐẦU VÁ**. Chọn/kéo mảnh từ khay, R xoay, F lật, Z hoàn tác. Chuột phải đưa mảnh về khay. Đặt đủ mảnh, phủ kín khung, không chồng lấn và không qua vách ngăn để hoàn tất.

Màn kết quả cho xem ký ức, về xưởng hoặc nhận đơn tiếp. Lần hoàn thành đầu cộng 50 xu và mở đơn kế; chơi lại không nhận thêm 50 xu. Hoàn thành đơn cuối quay về sổ đơn. Ký ức chỉ mở cho các đơn đã hoàn thành; mỗi mục trỏ về đúng nội dung level tương ứng. Không giới hạn thời gian hay mạng.

## Đã sửa

- Xưởng dùng ba prefab mới trong package, với UI frame che nhân vật cũ dính trong ảnh nền, tránh chồng hai bộ nhân vật. Phản ứng theo chính script và timing của package, không ép về timing của bản dựng tạm trước đó.
- CharacterCatalog tham chiếu trực tiếp prefab/package GUID. Bộ nhân vật trước được đưa ra ngoài Assets để không trùng class/GUID hoặc nạp nhầm prefab.
- Thêm bước nhận đơn tiếp, khóa level, danh sách đơn có phân trang, ký ức theo đúng level và kết quả hành trình.
- Lưu hoàn thành/mở khóa/xu trong một giao dịch local; ghi thất bại khôi phục trạng thái cũ. Màn kết quả có nút thử lưu lại trước khi sang đơn tiếp.
- Chơi lại không nhân đôi xu; cửa hàng kiểm tra thiếu xu và mua trùng, lưu ví cùng quyền sở hữu. Trang bị bộ chỉ có trạng thái lưu và đổi bảng màu mảnh vải. Thành tựu mũi vá đầu nhận 25 xu một lần.
- Pause/resume giữ cùng BoardModel, Undo hoạt động sau resume. Restart/rời màn có xác nhận. Settings trở lại đúng màn gọi.
- Gợi ý giữ một marker riêng, không mất ngay khi con trỏ di chuyển. Mảnh được chọn đi theo con trỏ bên ngoài lưới; xoay/lật cập nhật preview. Không rebuild đối tượng nguồn ngay khi bắt đầu drag.
- Thanh tiến trình cập nhật Text sẵn có thay vì chồng thêm UI mỗi lượt. Toast chuyển xuống dưới để không che nút gameplay.
- Coroutine hoàn tất kiểm tra phiên trang trước khi chuyển màn, tránh tự kéo người chơi về kết quả khi họ đã chuyển chỗ khác.
- Giữ company/product identity của project khi Prepare/Build để tránh vô tình đổi đường dẫn save.
- Bản xem trước Edit Mode của xưởng/hồ sơ cũng lấy nhân vật mới. UI gameplay vẫn được tạo khi Play, không mô tả ảnh preview là bộ Canvas/nút được serialize đầy đủ.

## Package nhân vật

Nguồn chính xác: **Tiem_Va_Characters_Full_Ready (1).unitypackage**, bản mới được gửi ngày 22/11. Được nhập theo `pathname` và `asset.meta` gốc vào `Assets/TiemVaCharacters`. Chi tiết SHA256 từng asset nằm trong CharacterPackageImport.json. Không sửa source CharacterPuppet trong package để giả vờ có một rig mới; game dùng prefab/material/shader thật của gói.

Ba vai giữ script mesh deformation/eye shader của package: cô thợ vá, bà thợ may, ông chủ tiệm. Đây không phải rig xương hoặc art nhiều lớp. Nhân vật minh họa trong các trang ký ức/trang phục vẫn thuộc ảnh thiết kế gốc; không tuyên bố đã thay được mọi pixel nhân vật trong từng hình minh họa.

## Kiểm chứng

- Source Runtime và Editor biên dịch với assembly thật của Unity 2022.3.62f2, không lỗi C#.
- **397 kiểm tra domain** + **208 kiểm tra core loop/save** đạt trên .NET với Unity value-type/JsonUtility stubs. Các bài kiểm tra chạy chính source Core/Data/SaveService, hoàn thành 15 đơn, reload, thưởng một lần, mua hàng, rollback lỗi ghi, collision và Undo.
- Những kiểm tra trên không phải Unity Play Mode. Unity batch lần này vẫn timeout LicensingClient và exit 199; log kèm CoreLoopUnityAttempt.txt. Không có EXE mới hoặc kết quả nghiệm thu hình ảnh/âm thanh.
- Trong Unity có menu **Memory Shop → Test Playable Core Loop**. Lưu scene, dừng Play trước khi chạy. Bài kiểm tra đi qua solve → kết quả → next order → replay, pause/resume, Undo, hint, mua/trang bị và prefab. Nó dùng save riêng, không thay save người chơi; khi chạy từ Editor sẽ Stop Play, không thoát Editor. Chỉ khi GckUnityValidation.txt ghi PASS mới coi bài kiểm tra Unity đó là đã chạy thành công.

Trang phục vẫn chưa có sprite thay outfit; Firebase vẫn là phần dự trù qua interface. Các tính năng này không phải điều kiện để chạy core loop puzzle ở trên.
