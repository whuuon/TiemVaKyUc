# Dự trù Firebase

## Đã chuẩn bị

`AnalyticsService` nhận mọi sự kiện, kiểm tra đồng ý thống kê và chuyển qua `IAnalyticsSink`. `LocalAnalyticsSink` là Console preview trên PC. `FirebaseAnalyticsBridge` nằm sau define `MEMORYSHOP_FIREBASE` nên không làm project phụ thuộc SDK khi chưa nhập.

| Event | Khi phát | Thông số |
|---|---|---|
| level_start | Nhận màn | level_number |
| patch_place | Commit đặt hợp lệ | level_number, action_type = patch ID, action_value = lượt |
| placement_invalid | Đặt bị từ chối | level_number, action_type, action_value = số lần |
| patch_remove | Đưa mảnh về khay | level_number, action_type = patch ID |
| undo | Hoàn tác thành công | level_number |
| hint_used | Tìm được gợi ý | level_number, action_type = patch ID, action_value = hints |
| level_restart | Bấm xác nhận làm lại | level_number |
| level_complete | Phủ kín bằng toàn bộ mảnh | level_number, action_value = active seconds |
| level_exit | Về sổ đơn từ pause | level_number, action_value = active seconds |

`level_exit` không bảo đảm được gửi khi hệ điều hành kill ứng dụng. Session analytics chưa được persist/retry offline; không dùng nó làm nguồn dữ liệu giao dịch. Các event hiện không bao gồm attempt ID hoặc tổng hợp undo count; bổ sung trước khi dùng phân tích cohort chính thức.

## Tích hợp thật cho Android/iOS

1. Tạo Firebase project và đăng ký app với application identifier chính xác.
2. Nhập **Firebase Analytics Unity SDK** chính thức, giữ các gói cùng phiên bản; thêm file `google-services.json` hoặc `GoogleService-Info.plist` đúng platform. Không commit service-account key.
3. Tắt collection mặc định bằng cấu hình native của Firebase trên mỗi platform **trước lần chạy đầu**, rồi chỉ bật khi người chơi đồng ý. Bridge đặt collection false sau init; riêng điều đó không bảo đảm ngăn auto-event trước init nếu thiếu native default-off.
4. Thêm `MEMORYSHOP_FIREBASE` vào Scripting Define Symbols cho target có SDK. Code kiểm tra dependency bất đồng bộ bằng ContinueWithOnMainThread, rồi mới gắn sink. Thiếu dependency → tiếp tục offline.
5. Test opt-in, opt-out, offline, init failure và DebugView trên thiết bị Android/iOS thật. PC không được coi là môi trường chứng minh Firebase Analytics production.

Firebase Analytics chưa kết nối tài khoản trong bản này và chưa được compile với SDK. Remote Config, Authentication, Firestore và Crashlytics chỉ là hướng mở rộng, chưa có code chức năng. Cloud save cần thiết kế version/conflict riêng; không ghi đè JSON local bằng dữ liệu mây không kiểm tra.

## Tài liệu chính thức

- https://firebase.google.com/docs/unity/setup
- https://firebase.google.com/docs/analytics/unity/get-started
- https://firebase.google.com/docs/analytics/unity/events

Đã đối chiếu API nền tảng ngày 21/11/2026. Luôn kiểm tra hướng dẫn SDK tại thời điểm tích hợp thật.
