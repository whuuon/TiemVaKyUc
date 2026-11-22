# Trạng thái bàn giao — 21/11/2026

## Nguồn chính

Đây là project Unity làm việc chính; không tạo project thay thế cho các lần sửa tiếp theo. Dùng README để mở Main.unity và Docs/METHOD_SPEC.md để viết báo cáo class/phương thức.

## Đã xác minh

- Toàn bộ source Runtime + Editor biên dịch bằng Roslyn với assembly thật của Unity 2022.3.62f2 và uGUI.
- Chạy chính source Core/Data trên .NET bằng lớp mô phỏng giá trị Vector2Int/Color/ScriptableObject: 397 assertions pass; cả 15 màn có lời giải và replay thành công.
- Kiểm tra 4 lần xoay, 2 lần lật, phép hợp thành lật ngang sau xoay, placement ngoài lưới/chồng lấn, Undo/remove/reset, hint giữ mảnh cố định, vách ngăn vô nghiệm và phân biệt hết ngân sách.
- Kèm scene Main, 15 level .asset, script GUID cố định, EditorBuildSettings và font OFL.

## Chưa thể xác minh

- Unity batch khởi động nhưng LicensingClient không kết nối, timeout 60 giây, exit 199. Không có Play Mode/build thành công. Log trong UnityBuildAttempt.txt.
- Scene và YAML level được tạo trực tiếp, chưa qua Unity reserialize. Cần Unity import để xác minh serialization.
- Chưa kiểm tra bằng mắt các screen, drag pointer, âm thanh, save/load thực tế trong player và hành vi ở nhiều tỷ lệ màn hình.
- Firebase bridge là code có điều kiện, chưa nhập SDK hay kiểm tra bằng thiết bị thật.

## Còn phụ thuộc dữ liệu người dùng

- Demo cũ: đã tìm đúng `Memory-Repair-Shop-source.zip` nhưng tải thất bại vì DNS. Chưa đọc bên trong; không được ghi rằng đây là bản chuyển đổi đầy đủ từ source demo.
- Chưa nhập nhân vật/asset UI đã duyệt. Giao diện hiện tại là procedural uGUI để có một phiên bản làm việc độc lập.
- Luật Delta/Ohm chưa đủ rõ để thực hiện đúng. Không tự sáng tạo và gắn nhãn hai cơ chế đó.

## Bước nghiệm thu tiếp theo trong cùng project

1. Unity Hub đăng nhập/kích hoạt license, mở project và chờ import.
2. Memory Shop → Run Validation, rồi mở Main và Play.
3. Kiểm tra tutorial → đặt → xoay/lật → Undo → gợi ý → complete → unlock → đóng/mở lại.
4. Thử Level Workbench, tạo một level có khung khuyết/vách ngăn và chơi trong runtime.
5. Đối chiếu source demo khi có file local; nhập art/nhân vật và hoàn thiện màn hình theo thiết kế đã duyệt.
6. Build Windows, test player độc lập. Sau đó mới ghi nhận là bản build chơi được đã nghiệm thu.
