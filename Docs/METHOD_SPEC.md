# Bảng đặc tả class và phương thức

Phân nhóm tương ứng dạng báo cáo mẫu: class điều phối/UI, data object, gameplay và dịch vụ. Chữ ký đầy đủ và thân hàm nằm trong đúng file cùng tên ở Assets/Scripts hoặc Assets/Editor.

## 1. Class thông thường — điều phối và giao diện

| Class | Phương thức | Mô tả chi tiết |
|---|---|---|
| GameBootstrap | Awake() | Tạo Canvas, scaler, EventSystem, bố cục 16:9 và dịch vụ feel; khởi tạo GameApp. |
| ReferenceSize | LateUpdate() | Scale không gian thiết kế 1600×900 theo khung thực tế; giữ vùng thao tác trong letterbox. |
| GameApp | Initialize(RectTransform, FeelService) | Nạp level từ Resources, load progress, khởi tạo analytics gateway, áp dụng tùy chỉnh rồi về Home. |
| GameApp | Home() | Tạo trang chủ và chọn màn chưa hoàn thành đầu tiên còn mở khóa. |
| GameApp | LevelSelect() | Hiển thị đơn hàng theo trang 15 màn; khóa màn chưa đủ tiến trình. |
| GameApp | Gallery() | Chỉ cho xem ký ức của các màn đã hoàn thành. |
| GameApp | Settings() | Điều chỉnh âm lượng, giảm chuyển động và analytics consent; lưu tùy chỉnh. |
| GameApp | StartLevel(LevelDefinition) | Validate dữ liệu; tạo BoardModel mới, reset thống kê phiên, dựng UI và mở hướng dẫn/nhận đơn. |
| GameApp | SelectPatch(string) | Chọn ID mảnh, reset tư thế, cập nhật khay và chỉ dẫn. Không rebuild nguồn drag đang diễn ra. |
| GameApp | SelectExisting(Placement) | Chọn lại mảnh trên khung và giữ đúng tư thế xoay/lật hiện có. |
| GameApp | Current(Vector2Int) | Dựng Placement tạm từ selection hiện tại; không thay đổi model. |
| GameApp | Place(Vector2Int) | Gọi TryPlace; thành công mới phát feedback và event. Sai thì giữ nguyên cách xếp cũ. |
| GameApp | RefreshBoard() | Vẽ lại khung, mảnh, đường ngăn; cập nhật progress và trạng thái Undo; nhận diện hoàn thành. |
| GameApp | TryCell(Vector2, out Vector2Int) | Quy đổi tọa độ màn hình sang Canvas, rồi sang tọa độ ô có gốc dưới trái. |
| GameApp | Preview(Vector2Int) | Dùng CanPlace để tô preview xanh/đỏ; không commit dữ liệu. |
| GameApp | FloatingPreview() | Vẽ mảnh đang cầm theo chuột khi ngoài lưới; không chặn raycast. |
| GameApp | Rotate() | Tăng quarter-turn theo chiều kim đồng hồ; chỉ thực hiện khi có selection và được phép. |
| GameApp | Flip() | Lật ngang hình đang thấy, đảo quarter-turn để giữ đúng phép hợp thành biến đổi. |
| GameApp | Undo() | Khôi phục snapshot của model, bỏ selection và cập nhật khay. |
| GameApp | FindHint() | Solver trên các placement đang có, tìm mảnh chưa đặt; trả preview/vị trí hoặc báo vô nghiệm/hết ngân sách riêng biệt. |
| GameApp | Complete() | Chốt cờ chống hoàn thành lặp, lưu mở khóa, phát event và âm; mở ký ức sau nhịp chờ. |
| GameApp | Modal(...) | Tạo overlay nhận raycast, panel nội dung và callback. UI gameplay kiểm tra modal trước mutation. |
| GameApp | Update() | Đọc R/F/Z/Esc và pointer hover; active seconds không tăng trong modal/mất focus/hoàn thành. |
| PointerRelay | OnPointerClick / OnBeginDrag / OnDrag / OnEndDrag | Chuyển event uGUI sang callback của view; không chứa luật puzzle. |
| UIFactory | Rect / Panel / Label / Button | Tạo thành phần uGUI cùng quy ước tọa độ, font, màu, callback. |
| UIFactory | Stitch / PatchCell | Dựng chỉ khâu, sợi vải và bóng nhẹ bằng hình học UI; không cần texture bên ngoài. |
| FeelService | Sound(string) | Chọn âm thao tác phù hợp và phát one-shot theo âm lượng. |
| FeelService | Pop(Transform, float) / Fade(CanvasGroup) | Chạy animation ngắn bằng unscaled time; bỏ qua khi reduced motion. |
| FeelService | Tone(float, float, float, bool) | Sinh waveform có envelope attack/release; hợp âm nhẹ cho hoàn thành. |
| ButtonFeel | Các callback pointer | Hover/press scale có kiểm tra interactable và reduced motion; reset khi rời nút. |

## 2. Data object

| Class / struct | Dữ liệu / phương thức | Mô tả |
|---|---|---|
| LevelDefinition : ScriptableObject | number, title, introduction, memory, width, height, target, patches, seams | Cấu hình một đơn hàng; quyền rotate/flip là dữ liệu, không hardcode trong UI. |
| LevelDefinition | ValidateData() : List<string> | Phát hiện khung rỗng/trùng/ngoài lưới, diện tích lệch, ID lỗi, mảnh không liền cạnh, vách không hợp lệ, quá 9 mảnh. |
| PatchDefinition | id, color, cells | Hình gốc và màu nhận diện của một mảnh. Vị trí solution không nằm trong definition. |
| Seam | a, b; Separates(Vector2Int, Vector2Int) | Hai ô kề ở hai phía đường ngăn. So sánh hai hướng đều hợp lệ. |
| Placement | patchId, origin, turns, flipped; Copy() | Trạng thái đã đặt; Copy tránh caller sửa trực tiếp state trong model. |
| ProgressData | version, completed, soundVolume, reducedMotion, analyticsConsent, tutorialSeen | DTO lưu JSON, có schema version. |
| SolveResult | status, solution, nodes, milliseconds | Phân biệt Solved, Impossible, BudgetExceeded, Invalid. |
| BuiltinLevels | Create() : List<LevelDefinition> | Sinh nội dung mẫu từ bố cục đã tô chữ; dùng làm seed/fallback, không thay thế asset đã author. |

## 3. Gameplay và thuật toán

| Class | Phương thức | Luồng xử lý |
|---|---|---|
| Geometry | Normalize(IEnumerable<Vector2Int>) | Dịch min x/min y về 0 rồi sort theo y/x, tạo biểu diễn hình nhất quán. |
| Geometry | Transform(IEnumerable<Vector2Int>, int, bool) | Lật hình gốc nếu cần; xoay từng bước (x,y) → (y,−x); normalize kết quả. |
| Geometry | Key(IEnumerable<Vector2Int>) | Chuỗi tọa độ đã chuẩn hóa để loại các biến thể đối xứng trùng nhau. |
| BoardModel | Cells(Placement) | Lấy hình biến đổi rồi cộng origin, trả danh sách ô tuyệt đối. |
| BoardModel | CanPlace(Placement, out string) | Kiểm tra ID/quyền biến đổi → nằm trong target → không trùng mảnh khác → không băng qua seam. Không mutation. |
| BoardModel | TryPlace(Placement, out string) | Validate hoàn toàn trước; save snapshot rồi commit bản Copy; phát Changed. |
| BoardModel | Remove(string) | Nếu mảnh tồn tại thì save snapshot, xóa và phát Changed. |
| BoardModel | Undo() | Pop snapshot, khôi phục dictionary và phát Changed. |
| BoardModel | Reset() | Save snapshot một lần rồi xóa toàn bộ; Reset cũng có thể Undo. |
| BoardModel | Snapshot() | Deep copy mỗi Placement, không sao chép level asset. |
| BoardModel | IsComplete | Chỉ true khi đặt đủ số mảnh và phủ đủ diện tích hợp lệ. |
| PuzzleSolver | Solve(LevelDefinition, IEnumerable<Placement>, int, int) | Validate; đặt các mảnh cố định; sinh orientation không trùng; lập bảng candidate theo ô; dùng DFS/MRV với budget. |
| PuzzleSolver | Search() (local function) | Chọn ô trống ít lựa chọn hợp lệ nhất; thêm candidate, đệ quy, rollback nếu bế tắc. Giữ solution path nếu thành công. |

## 4. Lưu trữ và Firebase

| Class | Phương thức | Mô tả |
|---|---|---|
| SaveService | Constructor / Read(string) | Đọc file chính; nếu lỗi thử .bak; cuối cùng dùng default. Chuẩn hóa list và âm lượng. |
| SaveService | Save() : bool | Ghi .tmp rồi File.Replace với .bak khi có file chính. Lỗi trả false, lưu LastError. |
| SaveService | Complete(int) / IsUnlocked(int) | Ghi ID hoàn thành không trùng; mở màn N nếu N=1 hoặc đã hoàn thành N−1. |
| AnalyticsService | Track(string, int, string, int) | Consent gate trước sink; lỗi analytics không làm gián đoạn gameplay. |
| AnalyticsService | SetSink(IAnalyticsSink) | Đổi local preview sang adapter thật sau khi hạ tầng sẵn sàng. |
| LocalAnalyticsSink | Track(...) | Console preview; không gửi mạng. |
| FirebaseAnalyticsBridge | Initialize(AnalyticsService) | Kiểm tra dependency bất đồng bộ, callback main thread, gắn sink nếu Available. Chỉ compile khi có define/SDK. |
| FirebaseAnalyticsBridge | SetConsent(bool) / Track(...) | Điều khiển collection và gửi event đã chuẩn hóa; xem giới hạn default-off trong FIREBASE_PLAN.md. |

## 5. Công cụ Unity Editor

| Class | Phương thức | Mô tả |
|---|---|---|
| LevelWorkbench | OnGUI() | Form metadata, canvas paint, chọn brush, vách ngăn và action toolbar. |
| LevelWorkbench | Bake() | Kiểm tra mọi ô đã tô, group theo brush, normalize thành patch rồi validate. |
| LevelWorkbench | Validate() | Data validation trước, solver sau; báo status/số nút/thời gian, không tự gán độ khó. |
| LevelWorkbench | LoadSolution() | Giải level rồi phục dựng bản vẽ để chỉnh tiếp. |
| LevelWorkbench | Import() / Export() | JSON qua file picker; import kiểm tra candidate trước khi tạo asset. |
| ProjectBuilder | Prepare() | Tạo asset mặc định còn thiếu, scene Main và build settings, cấu hình Windows. |
| ProjectBuilder | ValidateAll() | Kiểm tra level, replay solution, biến đổi, Undo, collision, seams và lưu trữ bằng Unity. |
| ProjectBuilder | BuildWindows() | Chạy validation trước build; thất bại ném exception; EXE chỉ được báo thành công khi BuildReport Succeeded. |
