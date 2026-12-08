# Tích hợp thiết kế GCK

**Trạng thái cập nhật:** tài liệu này mô tả lần tích hợp đầu. Core loop và nhân vật đã được thay đổi ngày 22/11; dùng `CORE_LOOP_UPDATE.md` và `CharacterPackageImport.json` làm thông tin hiện hành. Đặc biệt: package mới được nhập nguyên vẹn vào Assets/TiemVaCharacters và nhân vật xuất hiện cả ở xưởng.

Nguồn: `C:\Users\Thu Huong\Pictures\gck`. Project chính vẫn là TiemVaKyUc, scene Main, Unity 2022.3.62f2. GameBootstrap khởi tạo GckGameApp thay cho giao diện procedural cũ. Core, dữ liệu level, SaveService và công cụ xếp level được giữ lại.

## Màn hình

Ảnh nguyên gốc được giữ làm nền; nút có vùng tương tác uGUI riêng. Các vùng dữ liệu cần cập nhật (tên đơn, diện tích, số xu, danh sách level) được dựng đè bằng UI thật. Không tách được toàn bộ chữ/nhân vật ra khỏi ảnh phẳng, vì vậy các chi tiết mẫu khác trong ảnh vẫn là minh họa. Đây chưa phải bộ 21 prefab UI được dựng lại theo từng lớp.

| File Resources/Gck/Screens | Thiết kế | Nối luồng |
|---|---|---|
| Screen00 | Nhiệm vụ | Chọn đơn → chi tiết |
| Screen01 | Chi tiết đơn | Bắt đầu vá → board thật |
| Screen02 | Bàn ghép | Đặt, xoay/lật, Undo, Hint, pause |
| Screen03 | Hoàn thành | Sổ ký ức / về xưởng |
| Screen04 | Menu nhân vật ở xưởng | Hồ sơ ba nhân vật, bộ chỉ, trang phục, thành tựu; menu dưới |
| Screen05 | Bộ chỉ và dụng cụ | Xem bộ chỉ, túi đồ |
| Screen06 | Trang phục | Xem thiết kế trang phục; chưa có sprite thay trang phục |
| Screen07 | Thành tựu | Số đơn đã hoàn thành; chưa có hệ thống huy hiệu đầy đủ |
| Screen08 | Cửa hàng | Mở xác nhận mua bộ chỉ |
| Screen09 | Xác nhận mua | Kiểm tra 80 xu, không mua trùng, lưu local |
| Screen10 | Đã thêm vào túi | Đến bộ chỉ hoặc túi đồ |
| Screen11 | Túi đồ | Các icon vật phẩm gốc có thể chọn xem |
| Screen12 | Sổ đơn | Danh sách 15 level thật, kiểm tra khóa/mở |
| Screen13 | Tấm chăn ký ức | Mở ký ức khi đã hoàn thành đơn |
| Screen14 | Trang ký ức | Nội dung level, may lại, về sổ |
| Screen15 | Cách chơi | Thử may / về xưởng |
| Screen16 | Hồ sơ thợ vá | Ba prefab animation, đổi vai, bấm phản ứng |
| Screen17 | Tạm dừng | Tiếp tục giữ board, làm lại, về xưởng |
| Screen18 | Cài đặt | Volume, reduced motion, consent analytics, lưu |
| Screen19 | Âm thanh | Volume và mute |
| Screen20 | Bàn vá phong cách vải | Board cùng dữ liệu, xoay/lật/Undo/Hint; không phải tool vẽ level |

Screen04 trong nguồn bị xoay dọc; bản runtime xoay lại đúng 90° theo chiều kim đồng hồ, không vẽ lại. Công cụ xếp level vẫn ở menu Memory Shop / Level Workbench.

## Asset

Toàn bộ 19 UI PNG và 20 item PNG từ gói asset trong gck được sao chép vào `Assets/Resources/Gck/UI` và `Items`. Gameplay dùng fabric_red/blue/green/cream, inventory_slot, button_olive; túi đồ dùng icon vật phẩm gốc. Importer đặt Sprite, Single, alpha, không mipmap, giới hạn 2048 và không nén để giữ nét chữ.

Nguồn nhân vật: prefab/sprite/material/CharacterPuppet của project Unity_Character_Preview đã làm trước. SHA256 ảnh ApprovedSheet ở project đó và ảnh ba thợ may trong gck đều là `1FEA73009E4479CA6CA7C8C5C86C6083EC1E3AF70AA1F0ADC2B9E20CB60B4839`, xác nhận đúng ảnh được duyệt.

## Animation

Đây là mesh UI có trọng số theo vùng trên một PNG trong suốt, không phải bộ PSD tách lớp hay rig xương. Giữ chân gần cố định; thở ở thân; đầu/tóc và tay/đạo cụ có nhịp và độ trễ riêng; shader mô phỏng chớp mắt. Cô thợ vá nghiêng đầu/nháy mắt/nâng khung; bà ôm sổ/gật hai nhịp, giữ nụ cười híp mắt sẵn trong ảnh; ông chào/đưa hộp chỉ. Phản ứng được nén về 1.35 / 1.50 / 1.40 giây, bỏ bấm lặp khi đang diễn. Reduced motion ngừng chuyển động.

Animation độc lập nằm ở Screen16, mở bằng nhân vật tương ứng trên Screen04. Những nhân vật đã dính vào screenshot nền xưởng vẫn tĩnh; không ghép thêm bản sao chồng lên gây bóng ma. Nhướng mày thật, đổi nét mặt nhiều lớp hoặc animation ngay trên nhân vật nền cần asset tách lớp/clean plate; chưa coi biến dạng mesh là đã làm được các phần đó.

## Kiểm chứng

Source Runtime + Editor đã compile với assembly Unity 2022.3. Lần batch kiểm tra mới vẫn bị LicensingClient từ chối kết nối; xem log của phiên. Chưa nghiệm thu hình ảnh/animation thực tế trong Play Mode. GckValidation.Run chuẩn bị sẵn kiểm tra import 21 screen và prefab/lifecycle để chạy khi Unity mở được.

Các cửa hàng ở đây dùng xu local, không có thanh toán thật. Firebase vẫn qua AnalyticsService; GCK đang dùng local preview sau consent, chưa gắn Firebase SDK thật. Tiến trình/vật phẩm lưu cùng SaveService. Chi tiết trang phục và huy hiệu còn ở mức màn hình tham chiếu như bảng trên, không mô tả là tính năng đã hoàn thiện.
