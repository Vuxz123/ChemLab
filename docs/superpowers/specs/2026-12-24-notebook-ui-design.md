# Giao diện "sổ tay phòng thí nghiệm" bằng UI Toolkit

Trạng thái: đã duyệt 2026-12-24. Nhánh `feature/notebook-ui`, worktree `C:\Users\DPC00176\Chemlab-ui`.

Quy ước: **[Bạn chọn]** là quyết định của chủ dự án. **[Đề xuất]** là phần người viết tự chọn, có thể sửa.

## 1. Mục đích

Menu hiện tại xấu và không hợp với game. Nó dùng bộ pixel-art Honeti trong khi game là phòng thí nghiệm 3D có bảng phấn và chữ viết tay. Scene có 19 cỡ chữ, hàng chục màu đặt tay, không có theme.

Cần hai kết quả:
1. Giao diện mới, đẹp và cùng thế giới với phòng thí nghiệm.
2. Một style chuẩn mà các agent sau dùng lại được, không phải tự đoán.

## 2. Mục tiêu, ngoài phạm vi, điều cần tránh

**Mục tiêu**
- Mọi phần UI đang hoạt động chạy bằng UI Toolkit, không mất chức năng (danh sách ở mục 6).
- Màu, font, cỡ chữ, khoảng cách chỉ khai báo ở một nơi.
- Tài liệu style ngắn, có trang mẫu và test bắt lỗi lệch chuẩn.

**Ngoài phạm vi**
- Không thêm tính năng hóa học hay gameplay, không sửa `chemlab/engine`.
- Tab Storage: đang tắt và controller rỗng. Không chuyển, không xóa code `ui/storage`.
- Không làm đa ngôn ngữ, gamepad hay mobile.
- Không xóa gói Honeti khỏi project.
- Chữ trên vật thể 3D (nhãn lọ, bảng phấn, màn hình thiết bị) giữ nguyên TextMeshPro.

**Điều cần tránh**
- Trang trí làm khó đọc số liệu.
- UI đẹp nhưng HUD che mất tầm nhìn khi đang thao tác.
- Agent sau vẫn phải gõ mã màu hoặc cỡ chữ vào từng màn.

## 3. Cách dựng

- **A. Theme và công cụ Editor trên uGUI:** ít viết lại, nhưng vẫn phụ thuộc scene lớn.
- **B. Sửa tay từng màn:** nhanh lúc đầu, dễ lệch style và xung đột scene.
- **C. Viết lại bằng UI Toolkit: [Bạn chọn].** Style nằm trong USS, layout trong UXML, đều là file text dễ review và merge. Đổi lại phải viết lại phần hiển thị của gần như mọi controller.

## 4. Phong cách

**[Bạn chọn]** Sổ tay phòng thí nghiệm: nền giấy, tab như nhãn lọ hóa chất, tiêu đề viết tay, số liệu dùng font dễ đọc.

Phần dưới đây là **[Đề xuất]**.

### Token (`Theme/tokens.uss`)

| Token | Giá trị | Dùng cho |
|---|---|---|
| `--paper` | `#F4EEDC` | nền trang |
| `--paper-raised` | `#FBF7EA` | thẻ, ô nhập |
| `--paper-shade` | `#E4DAC0` | hàng đang trỏ, rãnh cuộn |
| `--ink` | `#26324A` | chữ chính |
| `--ink-soft` | `#525B70` | chữ phụ, đơn vị |
| `--line` | `#B9C3CF` | dòng kẻ, viền |
| `--accent` | `#1B636B` | nút chính, mục đang chọn |
| `--danger` | `#A8322D` | lỗi, xóa |
| `--hud-ink` | `#F5F7ED` | chữ HUD (có viền tối) |
| `--hud-key` | `#FFD45E` | phím bấm trên HUD |

- Khoảng cách: 4, 8, 12, 16, 24, 32 px. Bo góc: 4 và 8 px.
- Cỡ chữ ở 1920x1080: 18 (phụ), 22 (thường), 28 (mục), 40 (tiêu đề). Không dùng cỡ khác.
- Tương phản chữ/nền tối thiểu 4,5:1, có test tính từ token.
- Chuyển động 120-200 ms bằng USS transition. Không rung, không nảy.

### Font
- Tiêu đề, tab: Patrick Hand, đã có trong project và đủ dấu tiếng Việt.
- Nội dung, số, công thức: Inter. File hiện nằm trong `Assets/Samples`; chép vào `assets/font` kèm giấy phép OFL.
- Cả hai cần tạo FontAsset của TextCore (không dùng lại asset của TMP). Inter thiếu `⇌`, nên cần font dự phòng cho ký hiệu này.

### Thành phần dùng chung
Trang giấy, tab nhãn lọ, nút (chính, phụ, nguy hiểm), ô nhập có nhãn/đơn vị/lỗi, ô tìm kiếm, hàng danh sách, bảng thuộc tính, thẻ tag, công tắc, dropdown, thanh cuộn, cửa sổ kéo được, menu tùy chọn, thông báo ngắn. Mỗi thành phần có đủ trạng thái thường, trỏ, nhấn, focus, tắt; ô nhập có thêm trạng thái lỗi.

Texture giấy và viền nhãn được tạo mới, tông nhẹ, dạng 9-slice. Không dùng sprite Honeti.

### Ngôn ngữ
**[Đề xuất]** Toàn bộ chữ UI dùng tiếng Anh, vì tên chất, HUD và gợi ý phím đều đang là tiếng Anh. Vài chỗ tiếng Việt trong bảng thành phần và bảng nguyên tố được đổi theo. Mọi chuỗi nằm trong một lớp `UiText` để sau này dịch.

## 5. Kiến trúc

**File**
```
Assets/com/ethnicthv/assets/ui-toolkit/
  Theme/        tokens.uss, components.uss, LabTheme.tss, LabPanelSettings.asset
  Screens/      một .uxml (và .uss riêng nếu thật cần) cho mỗi màn
  Images/       texture giấy, nhãn, icon
  LabUI.prefab  UIDocument + UIManager
Assets/com/ethnicthv/chemlab/client/ui/   controller C#
docs/ui-style.md                          tài liệu style
```

**Quy tắc**
- Một `UIDocument` duy nhất, `PanelSettings` co theo màn hình với mốc 1920x1080, match 0,5. Thứ tự lớp từ dưới lên: HUD, bảng thông tin, menu, hộp thoại, menu tùy chọn.
- Controller là lớp C# thường, nhận `VisualElement` gốc của mình. Chỉ `UIManager` là MonoBehaviour và giữ tham chiếu scene (camera phân tử, hộp camera, nơi đặt dụng cụ, `Shelf`, nơi chứa bình).
- Danh sách chất và phản ứng dùng `ListView` ảo hóa.
- `UIManager` giữ một ngăn xếp màn đang mở. Esc đóng màn trên cùng, hết màn thì về phòng lab, đúng thứ tự `TryCloseView` hiện nay.
- **[Đề xuất]** `IsViewOpen` đúng khi ngăn xếp còn bất kỳ màn nào, kể cả cửa sổ nguyên tố. Hiện nay đóng bảng phân tử khi còn cửa sổ nguyên tố thì chuột bị khóa lại dù cửa sổ vẫn trên màn hình.
- **[Đề xuất]** Tab vẫn là phím về phòng lab như hiện nay. Riêng khi focus đang ở trong một form hoặc hộp thoại, Tab chuyển ô và không đóng màn; Esc luôn đóng.
- Giữ tên và chữ ký các hàm trong `api/ui` mà gameplay đang gọi. Bỏ các hàm hover panel vì gameplay không gọi.

**Điểm nối với gameplay (sửa nhỏ ngoài `client/ui`)**
- `PlayerController`: `IsTyping` và `blockingViews` đang dựa vào TMP và GameObject. Thay bằng `UIManager.Instance.IsTyping` và `IsViewOpen`.
- `HandController`, `LabFinder`: đang tham chiếu `HandHud` và `FindMarker` qua Inspector. Chuyển sang lấy từ `UIManager`.
- `OptionsPanelController.Contains` nhận tọa độ màn hình (gốc dưới trái), phải đổi sang tọa độ panel.
- Click trên UI không được lọt xuống phòng lab.

Các sửa đổi này làm mất tham chiếu trong scene cũ, nên chỉ thực hiện cùng bước 5 (mục 8).

**Mô hình phân tử 3D**
- Giữ `RenderProgram`, `MoleculeCamera` và `CompoundView.renderTexture`; hiện texture làm nền của một `VisualElement`. Kéo để xoay, lăn để phóng như cũ.
- `RenderProgram` dùng chung cho nhiều màn. Màn nào mở sau thì giành khung hình; khi đóng, màn bên dưới đăng ký lại phân tử của nó.

## 6. Các màn phải chuyển

| Nhóm | Màn | Chức năng phải giữ |
|---|---|---|
| HUD | Tâm ngắm, tên vật, gợi ý phím, thông báo | tâm ngắm đổi màu và to ra khi có vật dùng được |
| HUD | Mũi tên tìm đồ | bám vật, bám mép màn hình, hiện khoảng cách; giữ `MarkerPlace` |
| HUD | Thanh công cụ | Lab, Menu, bật/tắt Head motion |
| HUD | Đồng hồ (`TimeHud`) | luôn hiện ở góc trên phải, "Day 1, 08:05  [T] Normal time", màu cam khi tua nhanh; phím T chỉ nhận khi `IsCaptured` |
| HUD | Tooltip cạnh tâm ngắm | dòng đầu là tên vật, các dòng sau là nhãn màu vàng; ẩn khi cả hai rỗng; dòng hai là trạng thái của máy (bật hay tắt), không bao giờ nêu tên chất, thể tích hay nhiệt độ bên trong; nhãn do người chơi gõ nên không được hiểu là rich text |
| Nổi | Menu tùy chọn | mở giữa màn hình, đóng khi chọn, bấm ngoài, F, chuột phải, Esc |
| Hộp thoại | Pour, Name | (Add to bottle đã bỏ ngày 2026-12-25 theo yêu cầu người dùng) kiểm tra số liệu như cũ; Name cho để trống để gỡ nhãn, cắt khoảng trắng, dùng chung với cuộn nhãn (`LabelRoll`) |
| Hộp thoại | Find, Substances, Reactions | lọc khi gõ, Enter chọn kết quả đầu; Reactions làm mới mỗi 0,5 giây |
| Bảng | Thành phần bình | nhiệt độ, thể tích, danh sách chất cập nhật theo tick; bấm chất để xem phân tử; từ 2026-12-25 bình không mở bảng này nữa, vì thành phần phải được đo |
| Bảng | Phân tử | mô hình 3D, danh sách nguyên tố có màu |
| Bảng | Nguyên tố | mở được nhiều cái, sơ đồ electron, kéo được |
| Menu | All compounds, All reactions, All tools | danh sách và chi tiết; tạo dụng cụ lên bàn; thêm chất vào bình |
| Menu | New compound, New reaction | mọi trường hiện có, chọn tag, sửa chất tham gia/sản phẩm/xúc tác |

**Cải thiện đi kèm**
- Lỗi nhập liệu hiện ngay dưới ô, thay vì chỉ ghi log như hiện nay. **[Đề xuất]** Ô không bắt buộc mà gõ sai (nhiệt độ sôi, màu, enthalpy...) sẽ báo lỗi và chưa cho tạo; hiện nay giá trị sai bị bỏ qua âm thầm. Để trống vẫn hợp lệ.
- Ba danh sách trong menu có ô tìm kiếm.
- Sửa lỗi chính tả và bỏ chữ mẫu ("Labotory", "fomular", "New Text").

**Lỗi có sẵn, sửa khi viết lại**
- `ContentListController`: số mol hiển thị bị nhân thể tích hai lần, và danh sách bị sửa trong lúc đang duyệt khi có chất biến mất.
- `AddMoleculeItemController`: gõ sai số thì ném exception, còn số âm hoặc vượt dung tích vẫn được nhận. **[Đề xuất]** Chỉ nhận số lớn hơn 0; với chất lỏng thì không vượt `GetMaxVolume()`. Khi có lỗi, hộp thoại vẫn mở.

`MarkerPlace`, `NameSearch` và `ElementUtil` giữ nguyên. `CompoundForm` và `ReactionForm` giữ cách tạo builder, nhưng trả về danh sách lỗi theo từng ô thay cho một chuỗi; test hiện có của chúng được sửa theo.

## 7. Style chuẩn cho agent sau

- `docs/ui-style.md`: token, khi nào dùng thành phần nào, mẫu thêm một màn mới, điều cấm, cách kiểm tra. Mục tiêu là đọc hết trong vài phút.
- `CLAUDE.md` ở gốc repo (hiện chưa có): vài dòng dẫn tới tài liệu trên.
- Trang mẫu mở từ `Tools/Chemlab/UI Style Gallery`, hiện mọi thành phần ở mọi trạng thái.
- Test EditMode báo lỗi khi: USS ngoài `tokens.uss` có mã màu hoặc cỡ chữ viết thẳng; UXML có `style` nội tuyến; code trong `client/ui` tạo `Color` hoặc dùng `UnityEngine.UI`/TMPro; cặp chữ/nền không đủ tương phản. `ui/storage` được miễn. Màu lấy từ dữ liệu hóa học (màu nguyên tố) được phép.

## 8. Thứ tự làm và phối hợp

1. **Nền:** token, font, thành phần, trang mẫu, test style. Dừng để chủ dự án xem ảnh trang mẫu và một màn thật (All compounds) trước khi làm tiếp.
2. HUD, menu tùy chọn, sáu hộp thoại.
3. Ba bảng thông tin.
4. Năm màn menu.
5. **Đổi scene một lần:** đặt `LabUI.prefab` vào `MainScene 1.unity`, gỡ Canvas cũ, xóa controller và prefab uGUI không còn dùng.

Trước bước 5, các màn chạy trong một scene thử riêng. Nhờ vậy `MainScene 1.unity` chỉ bị sửa đúng một lần. Bước này chỉ làm khi phiên đang làm Gameplay xác nhận không sửa scene đó.

Phiên Gameplay ("Chất lượng code dự án hiện tại") đã commit phần Canvas của họ ở `6a14889`. Trước bước 5 vẫn hỏi lại họ một lần.

Agent làm UI là bên hỏi xác nhận. Nhánh chỉ gộp khi đã xong cả năm bước, nên UI cũ và mới không phải chạy song song trong scene chính. Nếu bên Gameplay chưa xong khi bước 4 kết thúc, dừng ở đó và báo chủ dự án.

Phiên Engine không đụng phạm vi này nhưng thường xuyên cập nhật `refactor/cleanup`, nên nhánh UI cần rebase trước khi gộp.

## 9. Kiểm tra

- Test hiện có vẫn qua. Test gắn với uGUI (`CloseViewTests`, `ReactionItemTests`, phần `FindPanelController` trong `LabRoomTests`, `NewCompoundControllerTests`) được viết lại cho UI mới với cùng ý nghĩa.
- Test mới: thứ tự đóng màn, `IsTyping`, tọa độ của menu tùy chọn, tìm kiếm, lỗi nhập liệu, số mol trong bình, test style ở mục 7.
- Chạy game thật và chụp từng màn ở 1920x1080, 1280x720 và 2560x1080; soi chữ tràn, bị cắt, chồng nhau và chỉnh đến khi đạt.
- Đi một vòng bằng tay trong Play mode: lấy chất, rót, đặt tên, tìm đồ, xem thành phần, viết phản ứng lên bảng, tạo chất mới, tạo phản ứng mới.

## 10. Để người làm tự quyết

Tên lớp USS, cách chia file nhỏ hơn, cách tạo texture, bố cục chi tiết trong từng màn, vị trí HUD miễn không che giữa màn hình.
