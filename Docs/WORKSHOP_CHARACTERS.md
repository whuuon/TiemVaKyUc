# Nhân vật trong tiệm — bố cục đã duyệt

Project làm việc: `TiemVaKyUc`, Unity 2022.3.62f2, scene `Assets/Scenes/Main.unity`.

## Cấu trúc

- `WorkshopComposition`: dùng chung cho màn chơi và bản xem trước trong Editor; vị trí và kích thước thiết kế 1600 × 900. Bà ở sau bàn may bên trái, ông chủ sau quầy bên phải, cô thợ vá đứng giữa tiệm.
- `Gck/Workshop/HomeClean.png`: nền phục hồi từ screen gốc, đã bỏ ba người cũ để không còn ảnh nhân vật bị in sẵn bên dưới. Giữ `Screen04.png` gốc để đối chiếu.
- `WorkshopOcclusion`: stencil theo mép bàn, đồng thời lọc vùng bấm. Phần cơ thể phía sau bàn không hiển thị và không nhận chuột.
- `WorkshopShadow`: bóng tiếp xúc mềm dưới chân cô thợ vá, độc lập với chuyển động thân.
- `CharacterPuppet`: prefab từ package người dùng; giữ GUID, ảnh và rig, bổ sung hướng chú ý theo con trỏ, chuyển động đầu có độ trễ, hit test theo alpha và chế độ giảm chuyển động vẫn tương tác được.
- `PortraitBlink.shader`: giữ UI stencil; thêm dịch mắt rất nhỏ và ánh sáng ấm nhẹ. Cập nhật cả material stencil khi chớp mắt sau bàn.
- `TalkToCharacter`: phản hồi lời chào riêng cho từng nhân vật và nút đi thẳng tới nhận đơn, cửa hàng hoặc tiếp tục đơn đang vá.

## Game feel

Nhịp thở lệch nhau; chân và bàn đứng yên. Chuyển động mắt/đầu bám con trỏ trong phạm vi gần, quay về trung tính khi con trỏ đi xa. Bấm khi đang diễn không khởi động lại hoạt ảnh. Bà ôm sổ/gật đầu, cô thợ vá nhấc khung thêu/nháy mắt, ông chủ giới thiệu hộp chỉ. Không thêm rung camera hay nhảy toàn thân trong màn tiệm. Bật Giảm chuyển động để dừng hoạt ảnh nhưng vẫn nhận được lời thoại và thao tác.

Đây là diễn hoạt 2.5D trên sprite có sẵn, không phải mô hình 3D; không có xoay người tự do, khẩu hình hay thu âm. Giới hạn chuyển động nhỏ để tránh méo tranh.

## Kiểm tra trong Unity

Mở Main, bản xem trước phải có ba prefab đúng vị trí, không có bảng lớn che tiệm. Play: rê chuột lên phần có hình và khoảng trong suốt, bấm từng người, dùng nút lời thoại để tới màn tương ứng. Thử bật Giảm chuyển động trong cài đặt rồi quay về; lời thoại vẫn phải hoạt động. Kiểm tra chớp mắt của ông chủ sau quầy và chân cô thợ vá không trượt khi thở.

`Memory Shop > Test Playable Core Loop` có thêm kiểm tra thành phần của bố cục, mask và tương tác giảm chuyển động. Kết quả Play Mode chỉ có giá trị khi chạy trong Unity; biên dịch C# ngoài Unity không thay cho kiểm tra hình ảnh và shader.
