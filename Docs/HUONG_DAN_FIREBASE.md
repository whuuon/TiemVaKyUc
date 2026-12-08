# Gắn Firebase Analytics cho Dear Threads

Mục tiêu: build game ra điện thoại Android, chơi vài màn, rồi thấy sự kiện hiện trong Firebase Console (DebugView). Firebase Analytics **không gửi dữ liệu từ Unity Editor hay bản Windows**, nên phải thử trên điện thoại thật.

## Claude đã làm sẵn trong project của bạn

- Code tracking đã chép vào `TiemVaKyUc` (bản cũ được backup ở `Backups/firebase_2026-12-03/`).
- `Assets/google-services.json` đã đặt đúng chỗ (project Firebase **dear-thread**, package **com.huong.dearthreads**).
- Player Settings > Android > Package Name **đã là `com.huong.dearthreads`**. Bạn chỉ cần kiểm tra lại, không phải sửa.
- Khi chưa cài Firebase SDK, game vẫn chạy bình thường. Sự kiện chỉ in ra Console với dòng `[Analytics] ...`.

## Bước 1. Cài Unity có Android

1. Unity Hub > Installs > 2022.3.62f2 > bánh răng > **Add modules**.
2. Tick **Android Build Support**, cùng hai mục con **OpenJDK** và **Android SDK & NDK Tools**.
3. Mở project. Vào **File > Build Settings**, chọn **Android**, bấm **Switch Platform**. Lần đầu có thể mất 5–15 phút.

## Bước 2. Tải và import Firebase SDK

1. Tải **Firebase Unity SDK** tại https://firebase.google.com/download/unity (file zip khá nặng). Bản mới nhất lúc viết là 14.2.0, hỗ trợ Unity 2022.3.
2. Giải nén, mở thư mục **`dotnet4`**.
3. Trong Unity: **Assets > Import Package > Custom Package…** > chọn **`FirebaseAnalytics.unitypackage`** > **Import** (giữ tick tất cả).
4. Chỉ import **Analytics**. Không cần các gói khác.
5. Nếu Unity hỏi về **External Dependency Manager** / Android auto-resolution, chọn **Enable**. Nếu hỏi "Enable Jetifier?", cũng chọn **Yes**.

Sau khi import xong, script `GckFirebaseSetup` sẽ tự:
- bật define `MEMORYSHOP_FIREBASE` cho Android (để code gửi Firebase được biên dịch),
- nâng **Minimum API Level lên 24** (Firebase bản 14 bắt buộc; điện thoại phải là Android 7.0 trở lên).

## Bước 3. Gradle và resolve thư viện

1. **Edit > Project Settings > Player > Android > Publishing Settings**, tick:
   - **Custom Main Gradle Template**
   - **Custom Gradle Properties Template**
2. **Assets > External Dependency Manager > Android Resolver > Force Resolve**. Đợi đến khi báo thành công (lần đầu cần mạng, có thể mất vài phút).
3. Chạy menu **Memory Shop > Firebase > Check Setup**. Tất cả dòng phải là **OK**. Dòng nào là **TODO** thì làm theo nội dung dòng đó.

## Bước 4. Build ra điện thoại

1. Trên điện thoại: **Cài đặt > Thông tin điện thoại > bấm 7 lần vào "Số hiệu bản tạo"** để mở Tùy chọn nhà phát triển. Vào Tùy chọn nhà phát triển, bật **Gỡ lỗi USB**.
2. Cắm cáp USB, trên điện thoại bấm **Cho phép** gỡ lỗi.
3. **File > Build Settings**: tick **Development Build** (để thấy log), chọn điện thoại ở **Run Device**, bấm **Build And Run**. Lưu file APK vào thư mục `Builds/Android/`.

## Bước 5. Xem sự kiện trong Firebase DebugView

1. Bật chế độ debug cho game. Mở **Command Prompt** và chạy (đổi đường dẫn nếu Unity cài chỗ khác):

```
"C:\Program Files\Unity\Hub\Editor\2022.3.62f2\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" shell setprop debug.firebase.analytics.app com.huong.dearthreads
```

2. Tắt hẳn game trên điện thoại rồi mở lại. Chơi 1–2 màn: bắt đầu, Undo, Hint, thoát ra menu, hoàn thành.
3. Mở https://console.firebase.google.com > project **dear-thread** > **Analytics > DebugView** (một số giao diện mới đặt nó ở **Run > DebugView** hoặc trong Google Analytics). Sau khoảng 10–60 giây sẽ thấy điện thoại và các sự kiện chạy theo thời gian.
4. Muốn tắt debug: chạy lệnh trên với `.none.` thay cho `com.huong.dearthreads`.

Ghi chú:
- Báo cáo thường (**Dashboard, Events**) cập nhật chậm, có thể **mất tới 24 giờ**. DebugView và **Realtime** thì thấy gần như ngay.
- Nếu DebugView trống: kiểm tra project Firebase đã bật **Google Analytics** chưa (Project settings > Integrations > Google Analytics > Enable).
- Xem log trên máy tính: `adb logcat -s Unity` sẽ có dòng `[Analytics] Firebase ready (project dear-thread)` và từng sự kiện.

## Danh sách sự kiện game gửi lên

| Sự kiện | Khi nào | Tham số chính |
|---|---|---|
| `game_open` | Mở game | levels_done, coins, login_streak, returning_player |
| `level_start` | Bắt đầu một đơn | level_number, level_name, chapter, difficulty, bonus, replay |
| `level_complete` | Hoàn thành đơn | seconds, strokes, undos, hints, checks, perfect, first_clear, new_record |
| `level_quit` | Bỏ dở đơn (về menu / làm lại / đổi đơn). Game không có "thua", nên đây là sự kiện "fail" | reason (menu / restart / switch_order), seconds, strokes, progress_pct |
| `hint_use` | Dùng Hint | hint_number, paid |
| `undo_use`, `redo_use` | Undo / Redo | undo_number |
| `show_granny` | Bấm Show Granny (kiểm tra) | check_number |
| `fill_use` | Dùng Fill | |
| `tutorial_step` | Mỗi bước hướng dẫn ở màn 1–3 | lesson, step, step_title |
| `tutorial_complete`, `tutorial_skip` | Xong / bỏ qua hướng dẫn | lesson, step |
| `chapter_unlock` | Mở chương mới | chapter, chapter_name, after_level |
| `feature_unlock` | Mở tính năng mới (Shop, Bonus…) | feature, after_level |
| `earn_virtual_currency` | Nhận xu (qua màn, phần thưởng) | source, value |
| `spend_virtual_currency` | Tiêu xu (mua đồ, Hint trả phí) | item_name, value |

Mọi sự kiện màn chơi đều có thêm level_number, level_name, chapter, difficulty, bonus. Firebase còn tự ghi `first_open`, `session_start`, `user_engagement`. User property `levels_done` = số màn đã qua.

**Mẹo cho báo cáo:** muốn lọc theo tham số (ví dụ thời gian trung bình theo level), vào **Analytics > Custom definitions > Create custom dimension/metric** và thêm `level_number`, `seconds`, `hints`, `undos`. Chỉ dữ liệu gửi **sau** khi tạo mới hiện trong báo cáo.

## Nếu gặp lỗi

- **Lỗi biên dịch "Firebase could not be found"** sau khi xóa Firebase: vào Player Settings > Other Settings > Scripting Define Symbols (Android), xóa `MEMORYSHOP_FIREBASE`.
- **Build lỗi Gradle / "duplicate class"**: chạy lại **Force Resolve**, rồi build lại.
- **Build lỗi minSdk**: Player Settings > Android > Minimum API Level = **API level 24**.
- **Không muốn gửi dữ liệu nữa**: trong save, `analyticsOptOut = true` thì game không gửi gì.
- Muốn quay về code cũ: chép lại các file trong `Backups/firebase_2026-12-03/`.
