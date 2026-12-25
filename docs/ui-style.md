# Style giao diện: sổ tay phòng thí nghiệm

Đọc hết trang này trước khi làm bất cứ việc gì liên quan đến UI.

Giao diện là một cuốn sổ tay trong phòng thí nghiệm: nền giấy, tab như nhãn lọ hóa chất, tiêu đề viết tay.
Số liệu, tên chất và công thức luôn dùng font dễ đọc. Trang trí không được làm khó đọc hoặc che tầm nhìn khi thao tác.

![Màn Compounds](images/ui-compounds.png)

Mọi thành phần và trạng thái: `Tools/Chemlab/UI Style Gallery`, hoặc `docs/images/ui-gallery.png`.

## Công nghệ

- UI Toolkit (UXML, USS, C#). Không dùng uGUI, TextMeshPro hay sprite Honeti cho UI mới.
- Chữ trên vật thể 3D (nhãn lọ, bảng phấn, màn hình thiết bị) không phải UI, vẫn dùng TextMeshPro.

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
| `--selection` | vệt chọn chữ, phải trong suốt vì nó nằm đè lên chữ |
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
| Tag, công tắc, lựa chọn, thanh kéo | `lab-tag`, `lab-toggle`, `lab-dropdown`, `lab-slider` |
| Hộp thoại, bảng nổi | `lab-window` |
| Lớp tối chặn click sau hộp thoại | `lab-shade` |
| Lớp tối dần khi người chơi sắp ngất, không chặn click | `lab-faint` |
| Menu tùy chọn, thông báo ngắn | `lab-menu`, `lab-toast` |
| Phím bấm, chữ đè lên phòng lab | `lab-key`, `lab-hud-text` |
| Hàng bấm được | `LabRow.MakeChoice`, nhận cả chuột và Enter |
| Các lớp electron của nguyên tử | `<lab:ElectronShells>` |
| Mô hình phân tử 3D | `<lab:MoleculeView>` (`lab-molecule`) |

## Thêm một màn

1. Tạo `Screens/TenMan.uxml` từ các thành phần trên. `TenMan.uss` chỉ chứa bố cục, đặt tên lớp theo màn (`ten-man__list`).
2. Viết lớp C# thường cài đặt `IScreen`, nhận `VisualElement` gốc qua constructor. Chỉ `UIManager` hoặc scene thử mới là MonoBehaviour.
3. Mở và đóng qua `ScreenStack`, để Esc đóng đúng thứ tự.
4. Chuỗi do code viết ra đặt trong `UiText`, bằng tiếng Anh. Số dùng `CultureInfo.InvariantCulture`.
5. Công thức dùng `CompoundDetails.WriteFormula`, tên chất dùng `MoleculeNames.Get`. Tên có thể do người chơi đặt, nên label hiện tên phải có `enableRichText = false`.
6. Thêm màn vào `NotebookPreview` và `NotebookShotTests`, rồi chụp ảnh và xem từng ảnh.

## Hộp thoại và HUD

- Hộp thoại kế thừa `Dialog`: tự đặt focus vào `First`, giữ phím Tab và phím mũi tên bên trong, có nút `cancel-button` và `lab-shade`. Hộp thoại có tìm kiếm kế thừa `SearchDialog<T>`.
- Người chơi ngất: `UIManager.Instance.Faint.SetBlur(0..1)` làm mờ và tối dần, `WakeUp(title, reason, onClosed)` làm rõ lại, đóng mọi màn hình và nói lý do. Không nhấp nháy; khi tắt "Head motion" thì chỉ tối, không mờ.
- Dữ liệu và việc cần làm truyền vào bằng delegate hoặc interface của game, để test không cần scene.
- Đọc số bằng `FormReader` (nhận cả `1.5` và `1,5`). Game tính bằng lít, người chơi đọc mL: dùng `Amount.WriteVolume`.
- Nhập sai thì đặt `Error` của ô, nói rõ giới hạn, giữ hộp thoại mở. Vật có thể đã bị xóa trong lúc hộp thoại mở: kiểm tra bằng `IsGone`.
- Enter trong ô nhập chỉ làm việc mà nút chính ghi rõ. Nếu còn phải chọn thêm trong một danh sách, Enter đưa focus tới danh sách.
- Menu nổi không tự đóng khi bấm ra ngoài: cùng cú bấm đó sẽ tác động vào phòng thí nghiệm. Code đọc chuột của game hỏi `Contains` rồi mới đóng.
- Nút trên HUD đặt `focusable="false"`, vì phím đi lại cũng di chuyển focus.
- Chữ trên HUD luôn có nền `--ink`, không che giữa màn hình, và không nhận click (`picking-mode="Ignore"`).

## Cửa sổ thông tin

- Cần người chơi trả lời hoặc chọn thì dùng `Dialog` (có `lab-shade`). Chỉ để xem, để cạnh nhau được thì dùng `Window`.
- `Window` cần `window`, `header`, `title`, `close-button` trong UXML và `Windows.uss`. Kéo, đưa lên trước khi bấm và giữ trong màn hình đã có sẵn.
- Mọi cửa sổ phải nằm trong cùng một phần tử cha, để cửa sổ nào cũng lên trước được.
- Nội dung thay đổi theo thời gian thì đọc lại bằng `schedule` khi đang mở, dừng trong `OnHidden`. Cập nhật hàng có sẵn thay vì tạo lại, để không mất focus và chỗ đang cuộn.
- Hỗn hợp tính bằng mol trên lít. Nhân với thể tích một lần rồi viết bằng `Amount.WriteMoles`.

## Trang của cuốn sổ

- Mỗi tab là một `IScreen` thêm vào `NotebookMenu.AddPage`; bố cục chung ở `Screens/Pages.uss` (`page`, `page__list`, `page__view`, `page__details`).
- Trang có danh sách và ô tìm: kế thừa `ListPage<T>`. Trang nhập liệu: kế thừa `FormPage`, đọc số bằng `FormReader`, lỗi trả về theo tên từng ô và hiện ngay dưới ô đó.
- Tên ô trong UXML là tên trường viết kiểu kebab (`BoilingPoint` là `boiling-point`).

## Nối vào game

- `NotebookInterface` tạo toàn bộ màn hình và nối chúng với nhau; dùng chung cho game và scene thử. Thứ gì cần từ phòng thí nghiệm thì đi qua `NotebookPorts`.
- `UIManager` là nơi duy nhất biết scene. Code gameplay gọi `UIManager.Instance` (`Utility`, `ContentPanelController`, `Hud`, `Marker`…) và hỏi `IsViewOpen`; không giữ tham chiếu tới màn hình.
- Màn mới: thêm tên file UXML vào `NotebookPreviewBuilder.NamedScreens`, vào mảng `screens` của `UIManager` trong `MainScene 1`, rồi tạo nó trong `NotebookInterface`. `MainSceneUiTests` báo nếu thiếu.
- Loại dụng cụ mới cho trang Tools: thêm vào `ToolSupply` trong scene.

## Menu của game

- `GameShell` giữ màn mở đầu, menu tạm dừng, cài đặt, bảng phím và hộp xác nhận. Phím Esc luôn đi qua `GameShell.GoBack`.
- Cài đặt mới: thêm vào `GameSettings`, đọc giá trị đã lưu có kiểm tra giới hạn, rồi thêm một hàng trong `SettingsDialog`. Có tác dụng ngay, không cần nút lưu.
- Phím mới trong `GameInteract` phải có một dòng trong `ControlsDialog.Keys`, có test kiểm tra.
- Việc không hoàn tác được thì hỏi bằng `ConfirmDialog.Ask`. Màn mà Esc không được đóng thì trả về `CanBeLeft => false`.
- Khi tạm dừng `Time.timeScale` bằng 0, nên chuyển động của UI không được dùng `Time.deltaTime`.

## Chất trong bình là điều phải đo

- Giao diện không tự nói trong bình có chất gì, bao nhiêu hay nóng bao nhiêu độ: không ở tooltip, menu tùy chọn hay thông báo. Áp suất cũng vậy. Tooltip chỉ có tên, nhãn người chơi dán và trạng thái của máy.
- Muốn biết phải dùng dụng cụ: cân, nhiệt kế, máy đo pH, giấy quỳ, que thử lửa, kính hiển vi, vạch chia trên bình (giữ C để hạ mắt ngang mặt chất lỏng), máy đo quang. Không báo số mL hay số gam khi rót, múc hoặc nhỏ giọt.
- Giao diện cũng không tự đổ chất vào bình. Chất chỉ lấy từ lọ trong kho bằng tay hoặc dụng cụ.
- Bảng phấn viết `?` cho chất lấy từ lọ giấu tên (`Substance.Secret`) và mọi chất làm lộ nó, cho đến khi người chơi khai đúng. Chuyển chất lỏng qua `TryPourInto` để ghi nhớ này đi theo.
- `ContentWindow` cho biết hết thành phần, nên chỉ máy đo quang (`OpticalAnalyzer`) mới được mở nó, sau khi đã đo một ống mẫu.
- Máy tính bảng (`TabletWindow`) chỉ tính toán. Ảnh chụp của nó đọc chữ trên nhãn, không đọc chất trong bình: nhãn sai thì kết quả sai.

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
- `LaboratoryPlayTests`: chơi thật `MainScene 1` với giao diện này, từ màn mở đầu tới "Start over", chụp ảnh `game-*`.
- `NotebookShotTests`: chụp các màn ở ba độ phân giải vào `Logs/shots` và tìm chữ tràn ra ngoài. Không thêm `-nographics`. Test qua chưa có nghĩa là đẹp, phải mở ảnh ra xem.
- Font hoặc ảnh cần tạo lại: xóa asset đó rồi chạy `Tools/Chemlab/Build Notebook Theme`.
