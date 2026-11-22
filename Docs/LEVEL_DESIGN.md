# Xưởng xếp level

## Quy trình khuyến nghị

1. Mở `Memory Shop → Level Workbench`. Tạo asset trong `Assets/Resources/Levels`.
2. Đặt số level liên tục 1, 2, 3… Không trùng số. Game mở level N sau khi hoàn thành N−1.
3. Chọn kích thước 2–10 mỗi chiều, nhấn **Khung chữ nhật** hoặc vẽ khung. Chuột trái thêm ô, chuột phải bỏ ô. Có thể làm khung khuyết.
4. Sang **Tô mảnh**, chọn A–I, tô các ô của cùng một mảnh. Chuột phải xóa màu. Mỗi mảnh phải liền cạnh; tối đa 9 mảnh mỗi màn. Các màu là nhận diện trực quan, không phải luật ghép màu.
5. Sang **Vách ngăn**, bấm gần cạnh chung của hai ô để thêm/xóa đường ngăn. Một mảnh không được chứa cả hai ô ở hai phía đường này.
6. Nhấn **Tạo mảnh từ bản vẽ**. Công cụ chuẩn hóa từng mảnh, không lưu vị trí đáp án vào gameplay.
7. Nhấn **Kiểm tra / tìm lời giải**, rồi **Lưu asset**. Dùng **Nạp lời giải vào bản vẽ** để sửa một asset đã có mảnh nhưng chưa có bản vẽ trong phiên editor hiện tại.
8. Mở scene Main và chơi thử bằng R/F, kiểm tra preview và lời dẫn. Bản vẽ tô màu chưa bấm tạo mảnh chỉ là trạng thái tạm của cửa sổ; luôn bake và lưu trước khi đóng editor.

## Validator kiểm tra gì

ID duy nhất; mảnh liền cạnh; ô khung không trùng/ngoài lưới; diện tích mảnh bằng diện tích khung; vách nằm giữa hai ô hợp lệ; giới hạn khay 9 mảnh. Solver kiểm tra có ít nhất một lời giải với quyền xoay/lật của màn. Solver không đếm số lời giải và không bảo đảm lời giải duy nhất.

Solver dùng exact cover và MRV: chọn ô chưa phủ có ít cách đặt hợp lệ nhất, thử từng mảnh, quay lui nếu bế tắc. Có ngân sách thời gian/số nút để editor không bị treo lâu. `BudgetExceeded` khác `Impossible`.

## Khung tiến trình

| Nhóm | Nội dung hiện tại | Mục tiêu playtest |
|---|---|---|
| 1–3 | Lưới nhỏ, ít mảnh | Hiểu chọn/đặt và nhận ra cạnh khung |
| 4–6 | Mảnh bất đối xứng | Thử R/F có chủ đích |
| 7–10 | Tăng diện tích và số mảnh | Lập kế hoạch, dùng Undo |
| 11–15 | Vách ngăn, khung khuyết | Đọc ràng buộc vùng |

Đây là thứ tự gợi ý, chưa phải đường cong khó đã đo. Theo dõi tỷ lệ hoàn thành, số lần đặt sai, hints, restarts và thời gian hoạt động. Thời gian chỉ phục vụ đo lường khi được bật; không hiển thị đếm ngược và không dùng để phạt người chơi.

Trước khi thêm Delta/Ohm cần chốt: điều kiện hợp lệ, biểu tượng, thời điểm giới thiệu, ví dụ đúng/sai và tương tác với xoay/lật/vách ngăn. Không gán tên hai cơ chế này cho luật tự suy đoán.
