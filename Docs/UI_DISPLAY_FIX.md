# Sửa hiển thị Game View

Lỗi ảnh chụp: Unity hiện `Display 1 — No cameras rendering` trên Canvas; nút động Trang bị nhỏ và lệch khỏi nút trong Screen05.

Nguyên nhân: Main chỉ có Game Bootstrap, Canvas Screen Space Overlay vẫn hiển thị được nhưng scene không có camera xuất ra Display 1. Vùng Trang bị trước đây đặt ở (1210,725,275,80), khác khung gốc.

Sửa: thêm Main Camera vào scene, kèm `GameDisplay.EnsureCamera()` khi khởi động để scene cũ cũng có camera. Camera chỉ xóa nền, UI vẫn vẽ bằng Canvas hiện tại. Không đổi scene gameplay. Letterbox neo kín Canvas; áp dụng kích thước thiết kế ngay trước khi tạo trang đầu.

Screen05: căn lại nút theo ảnh gốc, dùng nút vàng, chữ 28; trạng thái sở hữu và hành động hiển thị theo save thực tế. Quay lại và nút X dẫn về xưởng. Tăng cỡ chữ mặc định của nút động từ 18 lên 22.

Sau khi Unity nhập mã mới: Stop Play rồi Play lại. Game View chọn 16:9, Scale Fit nếu muốn xem khung đầy đủ. Scale lớn chỉ phóng bản xem trong Editor, không sửa được nguyên nhân thiếu camera.

Kiểm tra: biên dịch toàn bộ C# bằng assembly Unity 2022.3.62f2; bổ sung Play Mode assertions về camera Display 1, không sinh camera trùng, hệ tọa độ UI, kích thước/chữ nút Trang bị và đường dẫn từ nút mua sang cửa hàng. Chưa xác nhận trực quan trong Play Mode ở phiên tự động này.
