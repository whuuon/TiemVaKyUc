# Dear Threads

Game giải đố vá vải trên điện thoại, làm bằng Unity. Đây là đồ án cuối kỳ của Hương.

Người chơi vào vai **Mai**, cô thợ học việc trong tiệm may của **bà Lành**. Khách mang đến những món đồ vải cũ có kỷ niệm: tấm chăn picnic của bà cụ, chú gấu bông của bé Bin, tấm rèm của chú Tùng. Mai vá lại chúng bằng những miếng vá đúng hình, rồi mở ra câu chuyện phía sau mỗi món đồ.

> Ngôn ngữ trong game: tiếng Anh.

## Cách chơi

- Mỗi đơn hàng có một thẻ yêu cầu, ghi những **hình miếng vá** được phép dùng (không ghi số lượng).
- Người chơi tô các ô trên khung thêu bằng chỉ màu. Cả 10 cuộn chỉ luôn dùng được.
- Các ô liền nhau cùng màu tạo thành một miếng vá. Mọi miếng vá phải khớp một hình trên thẻ thì đơn mới hoàn thành.
- Sau mỗi nét tô, chỉ tự đổi sang màu khác để các miếng vá dễ tách nhau.
- Công cụ hỗ trợ: **Fill** (tô cả vùng), **Unpick** (gỡ chỉ), **Show Granny** (gợi ý), hoàn tác. Khi một miếng vá không thể thành hình hợp lệ, game nhắc nhẹ nhàng.

Ngoài màn chơi còn có: bản đồ chăn ghép theo chương, đơn hằng ngày, xưởng của Mai, cửa hàng vải của ông Bảo, bộ chỉ màu, tủ đồ, thành tựu, túi đồ, album kỷ niệm, thư từ khách hàng, hồ sơ và cài đặt (âm lượng, rung, giảm chuyển động).

## Ảnh chụp

| | |
|---|---|
| ![Xưởng của Mai](Docs/screenshots/04_workshop.png) | ![Bản đồ chăn ghép](Docs/screenshots/12_quilt_map.png) |
| ![Thẻ đơn hàng](Docs/screenshots/01_order.png) | ![Màn vá trên khung thêu](Docs/screenshots/02_puzzle.png) |

## Công nghệ

- **Unity 2022.3.62f2**, giao diện uGUI dựng hoàn toàn bằng code (không dùng prefab), khung thiết kế 1600×900, tỉ lệ 16:9.
- Phong cách hình ảnh "Candy Quilt": sprite 9-slice, font Baloo 2 và Nunito (giấy phép OFL).
- Hiệu ứng "game feel": nút nảy kiểu thạch, đồng xu bay về ví, tia sáng khi hoàn thành miếng vá, âm thanh theo thang ngũ cung. Tất cả tắt được bằng chế độ Gentle motion.
- Âm thanh: gói Cozy SFX (miễn phí); nếu thiếu file, game tự tổng hợp âm thanh dự phòng.
- Rung trên Android/iOS; lưu tiến trình bằng JSON trên máy.
- Firebase Analytics (Android) để ghi lại hành vi chơi.

## Mở dự án

1. Cài [Git LFS](https://git-lfs.com) rồi clone repo (ảnh, âm thanh và plugin lớn nằm trên LFS):
   ```
   git lfs install
   git clone https://github.com/whuuon/TiemVaKyUc.git
   ```
2. Unity Hub → **Add project from disk** → chọn thư mục vừa clone. Dùng Unity **2022.3.62f2**.
3. Mở `Assets/Scenes/Main.unity` và bấm **Play**.

### Firebase

Các file cấu hình Firebase (`google-services.json` và các file sinh ra từ nó) **không có trong repo** vì chứa khóa API. Game vẫn chạy bình thường khi thiếu chúng, sự kiện analytics chỉ in ra Console. Muốn build Android có Firebase, đặt file `google-services.json` của bạn vào `Assets/` và làm theo [Docs/HUONG_DAN_FIREBASE.md](Docs/HUONG_DAN_FIREBASE.md).

## Cấu trúc mã nguồn

```
Assets/Scripts/
├── Core/          Luật lưới và mô hình tô màu (DemoSession, BoardModel, PuzzleSolver)
├── Data/          Dữ liệu màn chơi và cốt truyện (DemoLevels, StoryBook)
├── Presentation/  Toàn bộ giao diện và cảm giác chơi
│   ├── GckGameApp.*.cs   Điều hướng và các màn hình (hub, đơn hàng, cửa hàng, album...)
│   ├── PuzzleView*.cs    Màn vá trên khung thêu
│   ├── Juice.cs, Tween.cs, FeelService.cs   Hiệu ứng, chuyển động, âm thanh, rung
│   └── CandyDraw.cs, SkewEffect.cs ...      Công cụ vẽ giao diện
└── Services/      Lưu trữ (SaveService), cửa hàng/nhiệm vụ/thành tựu (Meta), Analytics
Assets/Resources/
├── Gck/Candy/     Toàn bộ art: UI kit, icon, họa tiết vải, nhân vật, nền, album
├── Audio/         Nhạc nền và hiệu ứng âm thanh
└── LevelData/     levels.json: dữ liệu các đơn hàng
Assets/Editor/     Công cụ trong Editor: kiểm tra, chụp màn hình, build, Level Workbench
Docs/              Tài liệu thiết kế, kiến trúc, âm thanh, Firebase
Tools/             Script Python tạo art và trình sửa level (HTML)
ArtPack/           Art gốc trước khi đưa vào Unity
```

## Kiểm tra và công cụ

Trong Unity có menu **Memory Shop**:

| Lệnh | Tác dụng |
|---|---|
| Run Validation | Kiểm tra dữ liệu và giao diện, phải in `MEMORYSHOP_VALIDATION_PASS` |
| Test Playable Core Loop | Chơi thử tự động cả vòng: nhận đơn → vá → kết quả → đơn kế |
| Capture All Screens (Play Mode) | Chụp mọi màn hình vào `Captures/` |
| Level Workbench / Level Editor (HTML) | Thiết kế và thử màn chơi |
| Build Windows | Build bản Windows vào `Builds/Windows` |
| Reset Save | Xóa dữ liệu lưu để chơi lại từ đầu |

Chạy không cần mở giao diện Unity:

```
Unity.exe -batchmode -projectPath . -executeMethod MemoryShop.EditorTools.ProjectBuilder.ValidateAll -quit
Unity.exe -batchmode -projectPath . -executeMethod MemoryShop.EditorTools.GckBatchCapture.Run
```

## Tác giả

Hương. Đồ án cuối kỳ, 2026.
