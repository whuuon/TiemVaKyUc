# Âm thanh Dear Threads, bản 4 (01/12/2026)

## Nhạc nền
- Một bản nhạc cho cả game: **"Adventures in Adventureland" của Kevin MacLeod** (file Hương gửi), đặt ở `Assets/Resources/Audio/music_main.ogg`.
- Đã xử lý cho dịu hơn: chậm lại từ 135 xuống khoảng 113 BPM (giữ nguyên cao độ), giảm tiếng chói (cắt bớt dải cao), nén nhẹ cho bớt dồn dập,
  hạ độ to từ -13 xuống khoảng -18 LUFS. Lặp liền mạch: đoạn ngân cuối bài được chồng lên phần mở đầu nên không bị khựng.
- Trong game: nhạc chạy liên tục qua các màn, nhỏ đi khoảng 25% khi đang giải puzzle, và tự nhỏ lại khi có âm hoàn thành đơn / nhận quà.
- Thanh **Music volume** trong Settings điều khiển nhạc, kéo về 0% là tắt.

### Bản quyền nhạc (BẮT BUỘC ghi credit)
Nhạc của Kevin MacLeod trên incompetech.com dùng giấy phép **Creative Commons Attribution 4.0 (CC BY 4.0)**: được dùng miễn phí, kể cả chỉnh sửa,
**với điều kiện ghi nguồn**. Dòng credit chuẩn (ghi trong báo cáo và màn Credits/About của game nếu có):

    "Adventures in Adventureland" Kevin MacLeod (incompetech.com)
    Licensed under Creative Commons: By Attribution 4.0 License
    http://creativecommons.org/licenses/by/4.0/
    Changes: tempo slowed, equalised, compressed and looped for the game.

Hương nên mở trang bài nhạc trên incompetech.com để xác nhận lại đúng bài này dùng CC BY 4.0 (file có tag Kevin MacLeod, năm 2021).

## SFX (bản dễ thương, vui)
Toàn bộ SFX được **tổng hợp bằng code** trong `SoundBank.cs` (không có file ngoài, không cần giấy phép). Mỗi thao tác một "nhạc cụ đồ chơi" riêng để không bị một màu:

| Thao tác | Tên | Âm |
|---|---|---|
| Bấm nút | click | tiếng "píp" bong bóng nảy lên |
| Đổi tab, chọn thẻ | tick | gõ xylophone, ngẫu nhiên 1 trong 4 nốt đô-rê-mi-son |
| Nút chính hiện ra, ghim Mai, xu bay vào ví | pop | giọt nước "bloop" (xu bay lên cao dần) |
| Nhặt miếng vá / bắt đầu nét | pick | hộp nhạc "bi-ding" |
| Đặt miếng vá | place | marimba "bùm" + lấp lánh nhỏ |
| Con dấu đơn hàng | stamp | lò xo "boing" |
| Mảnh khớp hình | flip | còi trượt "vút" lên |
| Khâu (mỗi ô khi tô) | stitch | chuông đồ chơi "tinh", leo dần theo thang âm khi tô dài |
| Đặt sai | oops | "uh-oh" hai nốt trượt xuống, nhẹ nhàng |
| Quay lại / đóng | back | còi trượt xuống |
| Gỡ chỉ (Unpick) | snip | "tách tách" kéo nhỏ |
| Chuyển màn, lật trang | page | giấy sột + một tiếng lấp lánh |
| Nhận xu | coin | "ting-ting" chuông |
| Thành tựu, mở khóa | sparkle | đàn hạc lướt lên + bụi tiên |
| Nhận quà kỷ niệm | keepsake | hộp nhạc "ta-da" |
| Hoàn thành đơn | complete | đoạn kèn đồ chơi vui: piano đồ chơi + pizzicato + chuông (to nhất) |
| Vào cửa hàng | bell | chuông cửa "ding-dong" |
Âm của truyện mở đầu (story_arrive, story_sigh, story_yes) giữ nguyên.

## Thay bằng file khác
Thả file vào `Assets/Resources/Audio/` với tên `sfx_<tên ở bảng trên>` hoặc `music_main` để thay. Editor/GckAudioImporter.cs tự để nhạc ở chế độ Streaming.

## File
- Nghe thử: `Docs/audio_preview_v4/` (có `music_loop_seam_check.mp3` = 15 giây cuối nối 15 giây đầu để nghe chỗ lặp).
- Bản trước: `Backups/audio_v4_2026-12-01/`.
