# UI tương tác dùng chung nền tiệm

## Vấn đề đã xử lý

Các screen tham khảo chứa sẵn toàn bộ chữ, thanh trượt và nhân vật cũ. Hiển thị nguyên screen rồi chồng thêm UI thật gây hai lớp điều khiển, vị trí sai và đổi nhân vật khi vào Cài đặt. Renderer mới dùng nền tiệm đã làm sạch cùng prefab động; các bảng tính năng là UI thật, dùng lại khung gỗ/nút/icon từ bộ GCK. Screen02 và Screen20 vẫn dùng làm nền bàn vá; các bảng tính năng không hiển thị ảnh chụp nguyên màn hình nữa.

Cài đặt nằm trên trang hiện tại: không hủy trang, không tạo lại nhân vật, không đặt lại bàn vá. Lớp chặn chuột khóa thao tác bên dưới. Back, dấu X, nút Xong và Escape đóng bảng. Thanh âm lượng dùng riêng vùng fill và vùng chạy của handle; đã bỏ kích thước thừa khi Slider đổi anchor. Cài đặt được lưu khi đóng, thay đổi âm lượng/chuyển động có hiệu lực ngay.

Back của trang tính năng dùng lịch sử điều hướng. Trang kết quả không quay ngược về bàn vá đã hoàn tất. Tạm dừng giữ hình bàn vá ở dưới bảng và giữ nguyên dữ liệu đặt mảnh. Các nút điều hướng dưới cùng vẫn hoạt động trong các bảng tính năng.

## Lớp và phương thức

| Thành phần | Trách nhiệm |
| --- | --- |
| `GckGameApp.Show` | Chọn nền, giữ hệ tọa độ 1600 × 900 và điều phối trang |
| `GckGameApp.Menus` | Nội dung đơn may, cửa hàng, túi đồ, trang phục, ký ức, kết quả và Back |
| `GckGameApp.Settings` | Overlay Cài đặt, lưu tùy chọn, khóa/khôi phục tương tác trang gốc |
| `GameUi` | Khung gỗ, nút, icon, thanh âm lượng, typography và khoảng cách |
| `WorkshopComposition` | Cùng ba prefab và vị trí nhân vật trên mọi nền tiệm |
| `GckValidation.CheckSettingsAndBack` | Kiểm tra điều hướng, giữ instance nhân vật, thanh trượt và vùng chứa điều khiển trong Play Mode |

## Typography

- Bungee cho tiêu đề và nút, có bóng chữ nhẹ; Baloo 2 SemiBold cho nội dung và lời thoại. Hai font TrueType tĩnh đi cùng project, có hỗ trợ tiếng Việt và giấy phép OFL riêng.
- Baloo 2 được tạo bản tĩnh ở weight 600 từ font variable chính thức. Không phụ thuộc font cài trên Windows.
- Cỡ chữ chính 24–32 trong khung thiết kế; thẻ đơn dùng nội dung 22 với tối đa hai dòng. Đã đo độ rộng tiêu đề và kiểm tra glyph tiếng Việt bằng dữ liệu font.
- Nguồn: https://github.com/google/fonts/tree/main/ofl/bungee và https://github.com/google/fonts/tree/main/ofl/baloo2.

## Xác minh

- Toàn bộ C# runtime và Editor biên dịch bằng assembly Unity 2022.3.62f2: không lỗi/cảnh báo.
- 397 kiểm tra domain và 208 kiểm tra core loop/lưu tiến trình: đạt; đây là kiểm tra .NET, không phải Play Mode.
- 21 kiểm tra typography: đạt. Chi tiết trong `UITypographyValidation.txt`.
- Play Mode checks đã bổ sung cho ba mức âm lượng, Back từ shop về bộ chỉ/xưởng, mở/đóng Cài đặt không tạo lại nhân vật hoặc bàn vá, glyph font và điều khiển nằm trong khung.
- Trong Unity, Stop Play trước rồi chọn `Memory Shop > Check UI and Navigation` để chạy bộ kiểm tra Play Mode. Bộ kiểm tra dùng thư mục save riêng, không thay đổi tiến trình người chơi. Kết quả được ghi vào `Docs/GckUnityValidation.txt`.
- Phiên tự động này chưa xác nhận trực quan bằng Unity Play Mode. Không coi kết quả biên dịch/đo font là kiểm tra hình ảnh trong game.
