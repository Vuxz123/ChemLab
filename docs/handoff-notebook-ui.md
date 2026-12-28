# Hand-off: giao diện sổ tay phòng thí nghiệm

Viết ngày 2026-12-25, tại commit `f699136` của nhánh `feature/notebook-ui`. Nếu code mới hơn nói khác thì tin code.

## Đọc trước
1. `docs/ui-style.md`: luật bắt buộc của giao diện, kèm lệnh chạy test và chụp ảnh.
2. `docs/superpowers/specs/2026-12-24-notebook-ui-design.md`: thiết kế toàn bộ giao diện.
3. `docs/superpowers/specs/2026-12-25-chalkboard-known-substances-design.md`: bảng phấn và chất chưa biết.

## Đã xong
- Toàn bộ giao diện chuyển từ uGUI sang UI Toolkit: màn hình chính, tạm dừng, cài đặt, HUD, menu tùy chọn, hộp thoại, các trang và cửa sổ thông tin. Scene chơi là `Assets/Scenes/MainScene 1.unity`, scene xem thử là `NotebookPreview.unity`.
- Giao diện không nói trong bình có gì, bao nhiêu hay nóng bao nhiêu.
- Bỏ "Add to Bottle" ở trang Compounds và hộp thoại Pour (gõ số mL). Còn "Pour All" và "Fill up"; các mức mL có sẵn đã bỏ ở phần đo đạc (`7fd0a8e`).
- Bảng phấn viết ngay khi chọn bình, phần chưa biết là `?`. Chạm phấn vào bảng để khai chất đó.

Test client: 912/912 qua tại `f699136`, 975/975 qua tại `a8a53e1` (`master` sau khi gộp giao diện, engine và phần đo đạc).

## Yêu cầu người dùng đã nói rõ
- Thành phần trong bình chỉ biết được qua dụng cụ đo.
- Bảng phấn viết những gì đã biết, còn lại để `?`. Chất từ lọ có nhãn tính là đã biết, người chơi chỉ khai phần còn lại.
- Không có "Add to Bottle", không có hộp thoại Pour.

## Bảng phấn: code ở đâu
Trong `Assets/com/ethnicthv/chemlab/client`:

| File | Việc |
|---|---|
| `game/room/Substance.cs` | `Secret`, `IsUnknown`, `FindOut`, `TryFindOut` (so tên hoặc công thức) |
| `game/room/SecretContents.cs` | các chất giấu tên mà một bình đã nhận |
| `api/core/game/IMixtureContainer.cs` | `Secrets`, được `TryPourInto` chuyển đi theo chất lỏng |
| `game/reaction/EquationMask.cs` | đổi các chất làm lộ đáp án thành `?`; máy đo quang và kính hiển vi cũng hỏi ở đây |
| `game/room/SubstanceCatalog.cs` | danh sách axit và muối giấu tên, `RenewUnknown` chọn lại |
| `game/reaction/BoardPage.cs`, `Chalkboard.cs` | các dòng trên bảng, viết lại mỗi khung hình |
| `game/tool/Chalk.cs`, `ui/notebook/GuessDialog.cs` | chạm phấn vào bảng để khai |

Vật chứa mới cần có một `SecretContents`, xóa nó khi rỗng, và nhận chất lỏng qua `TryPourInto`. Thứ cho hoặc nhận chất rắn, khí thì khai `Secrets` của `ISolidSource`, `ISolidReceiver`, `ISolidPile`, `IGasReceiver` (test: `SecretContentsTests`).

## Agent tự quyết, người dùng chưa xác nhận
- Mọi chất chứa nguyên tố của bất kỳ đáp án nào có thể có (trừ H và O) đều thành `?`. Ngoại lệ: chất tham gia lấy từ lọ có nhãn.
- Phương trình còn `?` thì không có hệ số và dòng ion rút gọn, nhưng giữ mũi tên kết tủa và khí.
- Kính hiển vi không mở trang chất khi chất đó chưa khai.
- "Start over" chọn lại chất của Unknown Acid và Unknown Salt, và coi chúng là chưa biết trở lại.

## Hạn chế đã biết
- Không chặn đoán mò.
- Khi bảng còn `?`, muốn viết phản ứng khác thì phải xóa bảng trước.
- Lỗi nhỏ để lại: phản ứng thuận nghịch mất lý do lỗi khi tạo; hộp thoại tìm chất viết "H8C3O"; đóng cửa sổ thì focus nhảy sang nút Close của cửa sổ kế; bấm Esc trong lúc đang kéo; vài ảnh trong `images/ui` không còn dùng.

## Phần của các phiên khác, đã có trong `master`
- Đo đạc (phiên Gameplay): vạch chia trên bình, máy đo quang, máy tính bảng. `ContentWindow` chỉ hiện kết quả của máy đo quang, `NotebookPorts.GetVesselName` đã bỏ.
- Engine: xem `docs/ENGINE_HANDOFF.md`.

Việc mới lấy `master` làm gốc.

## Lưu ý khi làm việc
- Mỗi thư mục dự án chỉ mở được một Unity. Editor đang mở thì chạy test ở worktree khác, và đừng gộp hay đổi nhánh ngay dưới nó.
- Unity tự sửa vài file mỗi lần mở (`UniversalRP.asset`, font dự phòng LiberationSans, `ProjectSettings/*`, ba file `.meta` của thư mục rỗng). Đừng commit chúng.
- Cả bộ test client mất khoảng 4 đến 5 phút. Lọc theo lớp trong lúc làm, chạy hết trước khi commit.
- `Assets/_VuTH` chưa nằm trong git ở các worktree đã xem. Hỏi người dùng trước khi đụng vào.

## Việc tiếp theo
- Người dùng đang chơi thử bản `f699136`, chưa có phản hồi.
- Lọ giấu tên đổi chất mỗi ván đã làm, xem `docs/superpowers/specs/2026-12-25-unknown-samples-design.md`. Phiên Engine viết test nhận biết cho các cặp chất. Muốn thêm muối thì thêm vào `SubstanceCatalog.SaltNames`.
- `UIManager.Instance.Faint` (mờ mắt, tỉnh dậy) đã sẵn sàng, chờ phiên Gameplay gọi khi làm khí độc.
