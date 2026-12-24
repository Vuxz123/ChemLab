# Style giao diện: sổ tay phòng thí nghiệm

Đọc hết trang này trước khi làm bất cứ việc gì liên quan đến UI.

Giao diện là một cuốn sổ tay trong phòng thí nghiệm: nền giấy, tab như nhãn lọ hóa chất, tiêu đề viết tay.
Số liệu, tên chất và công thức luôn dùng font dễ đọc. Trang trí không được làm khó đọc hoặc che tầm nhìn khi thao tác.

![Màn Compounds](images/ui-compounds.png)

Mọi thành phần và trạng thái: `Tools/Chemlab/UI Style Gallery`, hoặc `docs/images/ui-gallery.png`.

## Công nghệ

- UI Toolkit (UXML, USS, C#). Không dùng uGUI, TextMeshPro hay sprite Honeti cho UI mới.
- Chữ trên vật thể 3D (nhãn lọ, bảng phấn, màn hình thiết bị) không phải UI, vẫn dùng TextMeshPro.
- Menu uGUI cũ trong `client/ui` (ngoài `notebook`) đang chờ thay. Không thêm tính năng vào đó.

| Ở đâu | Có gì |
|---|---|
| `Assets/com/ethnicthv/assets/ui-toolkit/Theme` | token, style thành phần, font, `PanelSettings` |
| `Assets/com/ethnicthv/assets/ui-toolkit/Screens` | mỗi màn một `.uxml` và một `.uss` cho bố cục |
| `Assets/com/ethnicthv/chemlab/client/ui/notebook` | code của các màn |
| `Assets/Scenes/NotebookPreview.unity` | xem UI mà không cần phòng lab |

## Token (`Theme/tokens.uss`)

Đây là nơi duy nhất được viết mã màu và cỡ chữ.

| Token | Dùng cho |
|---|---|
| `--paper` | nền trang, cửa sổ |
| `--paper-raised` | thẻ, ô nhập, mục đang chọn, chữ trên nền đậm |
| `--paper-shade` | hàng đang trỏ, tag |
| `--ink`, `--ink-soft` | chữ chính; chữ phụ và đơn vị |
| `--line` | dòng kẻ, viền ô nhập |
| `--accent` | nút chính, mục đang chọn, focus |
| `--danger` | lỗi, xóa |
| `--hud-ink`, `--hud-key`, `--hud-fast` | chữ HUD; phím bấm trên HUD, focus trên nền đậm; thời gian đang tua nhanh |
| `--size-small`, `--size-body`, `--size-section`, `--size-title` | 18, 22, 28, 40 px |
| `--space-1` đến `--space-6` (`--space-2`, `--space-3`, `--space-4`, `--space-5`) | 4, 8, 12, 16, 24, 32 px |
| `--radius-1`, `--radius-2` | bo góc 4 và 8 px |
| `--time` | thời gian chuyển động, 150 ms |

Số đo được tính ở màn hình 1920x1080 và tự co theo màn hình. Cần màu mới thì thêm token, kèm test tương phản.

## Thành phần

| Cần | Dùng |
|---|---|
| Trang trong menu | `lab-page` với `lab-page__binding` (gáy) và `lab-page__content` |
| Chuyển trang | `lab-tabs` chứa các `lab-tab`, trang đang mở thêm `lab-tab--on` |
| Tiêu đề trang, tiêu đề mục, chữ phụ | `lab-title`, `lab-section`, `lab-small` |
| Nút | `lab-button`; mỗi màn tối đa một `lab-button--primary`; xóa thì `lab-button--danger` |
| Ô nhập có nhãn, đơn vị, lỗi | `<lab:LabField>` (`lab-field`); đặt `Error` để báo lỗi ngay dưới ô |
| Ô tìm kiếm | `<lab:LabField class="lab-search">` |
| Hàng trong danh sách | `lab-row` với `lab-row__text` và `lab-row__detail`; danh sách dài dùng `ListView` |
| Tên, giá trị, đơn vị | `<lab:PropertyRow>` (`lab-property`) |
| Tag, công tắc, lựa chọn | `lab-tag`, `lab-toggle`, `lab-dropdown` |
| Hộp thoại, bảng nổi | `lab-window` |
| Lớp tối chặn click sau hộp thoại | `lab-shade` |
| Menu tùy chọn, thông báo ngắn | `lab-menu`, `lab-toast` |
| Phím bấm, chữ đè lên phòng lab | `lab-key`, `lab-hud-text` |
| Mô hình phân tử 3D | `<lab:MoleculeView>` (`lab-molecule`) |

## Thêm một màn

1. Tạo `Screens/TenMan.uxml` từ các thành phần trên. `TenMan.uss` chỉ chứa bố cục, đặt tên lớp theo màn (`ten-man__list`).
2. Viết lớp C# thường cài đặt `IScreen`, nhận `VisualElement` gốc qua constructor. Chỉ `UIManager` hoặc scene thử mới là MonoBehaviour.
3. Mở và đóng qua `ScreenStack`, để Esc đóng đúng thứ tự.
4. Chuỗi do code viết ra đặt trong `UiText`, bằng tiếng Anh. Số dùng `CultureInfo.InvariantCulture`.
5. Công thức dùng `CompoundDetails.WriteFormula`, tên chất dùng `MoleculeNames.Get`. Tên có thể do người chơi đặt, nên label hiện tên phải có `enableRichText = false`.
6. Thêm màn vào `NotebookPreview` và `NotebookShotTests`, rồi chụp ảnh và xem từng ảnh.

## Không được

- Viết mã màu hoặc cỡ chữ ngoài `tokens.uss`, dùng `style="..."` trong UXML, tạo `Color` trong code UI.
- Dùng màu làm dấu hiệu duy nhất. Lỗi phải có chữ.
- Chỉ ghi lỗi nhập liệu vào log mà không hiện cho người chơi.
- Hiện chữ người chơi gõ dưới dạng rich text.
- Để chữ dài đẩy vỡ bố cục. Cho xuống dòng hoặc cắt bằng dấu "…".

## Kiểm tra

Chạy với Unity không mở project này. Đổi `NAME` thành tên lớp test.

```bash
"/c/Program Files/Unity/Hub/Editor/6000.4.6f1/Editor/Unity.exe" -batchmode -projectPath "$(pwd -W)" -runTests -testPlatform EditMode -assemblyNames Chemlab.Client.Tests -testFilter NAME -testResults "$(pwd -W)/Logs/NAME.xml" -logFile "$(pwd -W)/Logs/NAME.log"
```

- `UiStyleTests`: màu, cỡ chữ, tương phản, code bị cấm, và trang này có đủ token và thành phần không.
- `NotebookPlayTests`: trạng thái thật (trỏ, nhấn, focus) phải giống trạng thái giả lập trong gallery. Theme của Unity tô xám các trạng thái này bằng selector mạnh, nên thành phần mới phải có mặt trong test này.
- `NotebookShotTests`: chụp các màn ở ba độ phân giải vào `Logs/shots` và tìm chữ tràn ra ngoài. Không thêm `-nographics`. Test qua chưa có nghĩa là đẹp, phải mở ảnh ra xem.
- Font hoặc ảnh cần tạo lại: xóa asset đó rồi chạy `Tools/Chemlab/Build Notebook Theme`.
