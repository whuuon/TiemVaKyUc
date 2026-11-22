# Tiệm Vá Ký Ức — Unity project

**Cập nhật GCK:** Main hiện chạy `GckGameApp` với 21 screen và asset gốc trong `Pictures/gck`, cùng ba prefab nhân vật đã duyệt. Xem `Docs/GCK_INTEGRATION.md` để biết mapping, animation và ranh giới tính năng đã thực hiện. Các mô tả giao diện procedural phía dưới là nền tảng của bản trước, hiện không phải entry point.

Project gốc duy nhất: thư mục `TiemVaKyUc`. Mọi lần chỉnh sửa tiếp theo thực hiện tại đây. Bản ZIP chỉ là bản sao bàn giao.

## Mở và chạy

1. Unity Hub → Add project from disk → chọn thư mục này. Dùng **Unity 2022.3.62f2**.
2. Mở `Assets/Scenes/Main.unity`, nhấn Play.
3. Nếu cần tạo lại scene/dữ liệu mặc định: menu **Memory Shop → Prepare Project**. Lệnh chỉ tạo asset mặc định còn thiếu, không ghi đè level đã sửa.
4. Menu **Memory Shop → Run Validation** để chạy kiểm tra bằng Unity.
5. Menu **Memory Shop → Build Windows** để kiểm tra rồi build vào `Builds/Windows`.

Nếu Unity yêu cầu license, đăng nhập/kích hoạt Unity Personal bằng Unity Hub trước. Bản bàn giao chưa có EXE vì tiến trình Unity trên máy không kết nối được LicensingClient (exit 199).

## Có trong bản này

- Home, sổ đơn, khóa/mở level tuần tự, sổ ký ức, tùy chỉnh, hướng dẫn, nhận đơn, màn chơi, nghỉ, hoàn thành và mở ký ức.
- 15 level có lời giải, trong đó level 11–15 có vách ngăn. Có khung khuyết, mảnh bất đối xứng, xoay, lật. Một số màn sau tái sử dụng bố cục để tập trung vào vách ngăn; đây là nội dung mẫu cần playtest độ khó.
- Kéo thả hoặc chọn mảnh rồi bấm lưới. Preview hợp lệ/không hợp lệ, chuyển chỗ mảnh, đưa mảnh về khay, Undo, Restart, Zoom và Hint bằng solver.
- Màu gỗ nâu / rêu / vàng đồng, họa tiết chỉ khâu và vải dựng bằng uGUI; chữ tiếng Việt bằng Liberation Sans (kèm giấy phép OFL).
- Âm thao tác tổng hợp ngắn, âm báo hoàn tất, phản hồi nút và chuyển cảnh nhẹ; tùy chọn giảm chuyển động, âm lượng.
- Lưu tiến trình và tùy chỉnh JSON có bản dự phòng. Không giới hạn thời gian, không lives, không phạt đặt sai.
- Level Workbench: vẽ khung, tô bố cục lời giải, thêm vách ngăn, tạo mảnh, kiểm tra dữ liệu/lời giải, nhập/xuất JSON.
- Analytics gateway và cầu nối Firebase có điều kiện biên dịch; mặc định tắt thống kê, không cần mạng để chơi.

## Điều khiển

| Thao tác | Cách dùng |
|---|---|
| Chọn mảnh | Bấm mảnh trong khay |
| Đặt | Bấm ô đích hoặc kéo thả vào lưới |
| Điểm đặt | Ô dưới con trỏ là góc dưới trái của bounding box sau xoay/lật |
| Xoay | R: 90° theo chiều kim đồng hồ |
| Lật | F: lật ngang hình đang thấy |
| Chuyển chỗ | Bấm/kéo mảnh đã đặt rồi đặt sang vị trí khác |
| Đưa về khay | Chuột phải lên mảnh trên lưới |
| Hoàn tác | Z hoặc nút Hoàn tác |
| Bỏ chọn / nghỉ | Esc |
| Phóng/thu | Nút + / − cạnh khung |

Gợi ý chỉ hiển thị một vị trí hợp lệ, không tự giải thay người chơi. Nếu bố cục hiện tại vô nghiệm, game đề nghị hoàn tác. Hết ngân sách solver được báo riêng, không kết luận vô nghiệm.

## Tự xếp level

Mở **Memory Shop → Level Workbench**. Xem `Docs/LEVEL_DESIGN.md`. Asset trong `Assets/Resources/Levels` là dữ liệu thật mà game nạp. Không sửa `BuiltinLevels.cs` khi xếp level thường ngày.

## Cấu trúc phục vụ báo cáo

`Data` chứa định nghĩa ScriptableObject. `Core` chứa luật lưới và solver. `Presentation` chứa điều khiển phiên chơi, uGUI và game feel. `Services` chứa lưu trữ và analytics. `Editor` chứa công cụ authoring/build/validation. Xem `Docs/ARCHITECTURE.md` và `Docs/METHOD_SPEC.md` để có danh sách class/phương thức.

## Phạm vi cần hoàn thiện tiếp

Đã tìm thấy demo cũ `Memory-Repair-Shop-source.zip` nhưng không tải được vì DNS; chưa đối chiếu hay chuyển mã nguồn/art từ demo. Ba nhân vật đã làm ở lần trước cũng chưa nhập vào project này. UI hiện là giao diện procedural, chưa phải toàn bộ 21 screen/art đã duyệt. Delta/Ohm chưa triển khai vì chưa có luật rõ ràng. Cốt truyện trong các level là nội dung mẫu. Chưa có store, IAP, ads, cloud save hay Remote Config. Firebase chưa được kết nối tài khoản thật.

Kiểm tra đã thực hiện: biên dịch C# với assembly thật của Unity 2022.3; 397 kiểm tra domain trên .NET bằng value-type stubs. **Chưa chạy Unity Play Mode, chưa kiểm tra giao diện thực tế, chưa build Windows/mobile** vì LicensingClient không kết nối. Không coi các kiểm tra này là bằng chứng game đã hoàn thiện phát hành.
