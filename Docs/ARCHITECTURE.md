# Phân tích thiết kế Tiệm Vá Ký Ức

Tài liệu Flower Escape được dùng làm mẫu cách nhóm module/class/phương thức; không sao chép luật chiến đấu, bánh răng hay monetization vào game ghép vải.

## Use cases

| Phân hệ | Chức năng | Class điều phối |
|---|---|---|
| Outgame | Trang chủ, nhận đơn, chọn màn, sổ ký ức | GameApp |
| Settings | Âm lượng, giảm chuyển động, đồng ý thống kê | SaveService, FeelService, AnalyticsService |
| Ingame | Chọn/kéo/đặt, xoay, lật, xem preview | GameApp, PointerRelay |
| Rules | Chặn ra ngoài khung, chồng lấn, vách ngăn; thắng | BoardModel |
| Recovery | Undo, remove, restart | BoardModel |
| Assistance | Gợi ý theo cách xếp hiện tại | PuzzleSolver |
| Progress | Mở màn kế tiếp, lưu hoàn thành, mở ký ức | SaveService |
| Authoring | Vẽ và kiểm tra level, JSON | LevelWorkbench |
| Infrastructure | Tạo scene, validate, build | ProjectBuilder |

## Quan hệ chính

GameApp giữ tham chiếu BoardModel, SaveService, AnalyticsService và FeelService; không sử dụng Singleton toàn cục. BoardModel đọc LevelDefinition và phát sự kiện Changed sau mutation hợp lệ. UI gọi CanPlace để preview, TryPlace để commit. Cả hint và editor dùng cùng PuzzleSolver và luật BoardModel; không có bộ luật riêng dễ lệch giữa editor/runtime.

Placement lưu ID, origin, quarter-turn và trạng thái lật. Ô tọa độ dùng Vector2Int; x tăng sang phải, y tăng lên trên. Đổi sang tọa độ Canvas chỉ thực hiện trong Presentation. Input và animation không được thay đổi dữ liệu hình học đã kiểm tra.

## Trạng thái phiên chơi

Home → LevelSelect → Introduction/Tutorial → Playing → MemoryReveal → NextLevel hoặc LevelSelect. Modal chặn raycast; không cho đặt/xoay/lật khi modal mở. Active seconds dừng khi modal mở, game mất focus hoặc đã hoàn tất. Đây không phải timer gameplay.

Một lượt đặt sai không đẩy Undo. Chuyển chỗ thử nghiệm không xóa mảnh cũ trước: chỉ thay vị trí sau khi toàn bộ validation thành công. Undo dùng snapshot nhỏ của placements; không chụp GameObject. Save file chỉ lưu màn hoàn thành và cài đặt, không lưu cách xếp dở; UI thông báo khi rời màn.

## Game feel và giới hạn

| Tương tác | Phản hồi | Lý do |
|---|---|---|
| Hover/press nút | Scale 1.025 / 0.975 | Cảm giác bấm, biên độ nhỏ |
| Cầm mảnh | Hình theo chuột; preview xanh/đỏ trên ô | Biết trước kết quả trước khi thả |
| Đặt đúng | Âm ngắn và khung nhún 1.8% | Xác nhận commit |
| Đặt sai | Âm thấp nhẹ, lý do bằng chữ, preview đỏ | Dễ sửa sai, không phạt |
| Chuyển trang | Fade 0.18 giây | Giữ nhịp nhẹ nhàng |
| Hoàn thành | Âm hợp âm 0.45 giây, mở ký ức sau 0.55 giây | Cho một nhịp nhận biết hoàn tất |
| Reduced motion | Tắt scale/fade, giảm chờ | Giảm chuyển động không cần thiết |

Không dùng camera shake, hit stop hay flash mạnh cho puzzle thư giãn. Âm tạo bằng sine/envelope attack ngắn để hạn chế click. Chưa có nhạc nền hoặc foley thu âm. Cần xem trực tiếp để tinh chỉnh cảm giác; chưa thể xác nhận chất lượng bằng các test logic.

## Phạm vi Firebase

Adapter được đặt sau interface IAnalyticsSink. Không nhúng SDK vào Core. Không có API key/service-account secret trong source. Consent mặc định false; local preview chỉ ghi Console khi được bật. Xem FIREBASE_PLAN.md về bước tích hợp thật và ranh giới chưa triển khai.
