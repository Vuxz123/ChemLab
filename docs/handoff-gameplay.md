# Hand-off: gameplay

Viết ngày 2026-12-25, tại commit `a8a53e1` của `master`. Nếu code mới hơn nói khác thì tin code.
Đọc cùng: `docs/ENGINE_HANDOFF.md` (mô phỏng), `docs/handoff-notebook-ui.md` và `docs/ui-style.md` (giao diện).

## Người dùng đã quyết

- Gameplay bám sát thực tế. Muốn biết trong bình có gì, bao nhiêu, nóng bao nhiêu hay áp suất bao nhiêu thì phải đo. Tooltip chỉ có tên dụng cụ, nhãn người chơi dán và trạng thái máy.
- Phạt nhẹ: ngất thì tỉnh dậy ở cửa phòng, kèm lời giải thích lỗi. Chỉ mất đồ đã vỡ hoặc cháy, không đặt lại phòng.
- Nổ không gây hại cho người chơi và đồ xung quanh, chỉ là hiệu ứng.
- Phản ứng chạy với tốc độ thật. Muốn nhanh thì tua đồng hồ (E vào đồng hồ tường, hoặc T).
- Nhãn do người chơi gán. Máy tính bảng đọc chữ trên nhãn nên nhãn sai thì kết quả sai; máy đo quang đọc chất thật, có nhãn hay không cũng được.
- Khi đọc vạch, bình tự xoay mặt có vạch về phía người chơi.
- Không bớt chất để vừa kho. Kho có 90 chỗ, hết chỗ thì mở rộng kho.

## Đã xong

- Phòng 3D và kho: cầm, đặt, rót bằng tay, tủ và cửa mở được, tìm đồ, dán nhãn, đồng hồ, bảng phấn.
- Hiệu ứng và âm thanh, chuẩn độ, lọc, chiết, chưng cất, ly tâm, nung, khí thổi qua chất rắn nóng, chọn dạng chất rắn.
- Áp suất, nút đậy, ống dẫn khí, bình nổ khi quá áp.
- Đo đạc:
  - Vạch chia và số trên bình, giữ C để hạ mắt ngang mặt chất lỏng.
  - Không báo sẵn mL hay gam. Lọ chất rắn cho lượng ước chừng (lệch tới 25%) nên phải cân; lọ chất lỏng chỉ có "Fill up".
  - Máy tính bảng: Moles, Solution, Dilution, chụp nhãn.
  - Máy đo quang cùng ống mẫu.
  - Nhiệt kế ở bộ chưng cất chỉ nhiệt độ hơi ngưng tụ.

## Việc còn lại, theo thứ tự đã thống nhất

Chưa việc nào dưới đây được bắt đầu.

1. **Bình rơi thì vỡ, dọn mảnh vỡ.** `GlassBurst` đã có hiệu ứng mảnh kính của bình nổ.
2. **Đũa khuấy, lắc, nghiêng bình.** `BottleBehaviour` đã đưa mức khuấy vào `Mixture.Stirring`; còn thiếu dụng cụ và động tác.
3. **Khí độc và tủ hút.** Ho, mờ mắt rồi ngất.
   - `GasDanger.GetHarm` cho mức hại của không khí; game phải cộng dồn liều theo thời gian.
   - Lấy lượng khí thoát ra bằng tham số `taken` của `Mixture.LoseGas`. Bình được tính ở luồng phụ, nên gom theo từng bình rồi mới cộng vào phòng.
   - Game tự tính khí lan trong phòng, kể cả khí sinh ra từ phản ứng và khi axit mạnh sôi.
4. **Hơi dễ cháy và bình chữa cháy.** Cũng dùng `GasDanger`. Gồm cả khí cháy trộn với không khí.
5. **Axit bắn, kính và găng tay.** `Spatter.FindSteam`, gọi cho mỗi bước rót.

Làm kèm khi chạm tới:

- Truyền `depth` (chiều cao từ mặt chất lỏng tới miệng bình) vào `LoseGas`, và có nắp đậy cho cốc.
- Dùng `UnmixedPart` cho giọt nhỏ vào bình, để thấy màu tại chỗ giọt rơi khi chuẩn độ. Không dùng cùng lúc với `Underlayer`.
- Biết bình có sôi không thì dùng `IsBoiling()`. Có hơi nước trong khí không có nghĩa là đang sôi.

Ý tưởng, chưa xếp lịch: thí nghiệm có hướng dẫn, lọ bí ẩn, cột chưng cất phân đoạn (Engine chưa có), pin, điện phân và mạ (`ElectricCell` đã có trong Engine, game chưa có nguồn điện và điện cực).

## Code ở đâu

Trong `Assets/com/ethnicthv/chemlab/client`:

| Chỗ | Việc |
|---|---|
| `core/game/hand/HandController.cs` | tay người chơi, phím, gợi ý phím |
| `core/game/hand/LevelView.cs`, `MarkTurn.cs` | hạ mắt đọc vạch, xoay bình |
| `game/BottleBehaviour.cs` | bình: mô phỏng, áp suất, rót, hiển thị |
| `game/tool`, `game/device` | đồ cầm tay, máy và giá đỡ |
| `game/room` | lọ, tủ, kho, danh sách chất |
| `ui/notebook/LabelReader.cs`, `TabletWindow.cs` | đọc nhãn, ứng dụng của máy tính bảng |
| `Editor/Tools/LabToolBuilder.cs`, `LabRoomBuilder*.cs` | dựng prefab dụng cụ và phòng |

- Sửa dụng cụ hoặc phòng thì sửa builder rồi dựng lại, đừng sửa tay prefab: lần dựng sau sẽ mất. Vạch của từng bình nằm trong `LabToolBuilder.Scales`.
- Dụng cụ mới: thêm vào `ToolSupply` của `MainScene 1`, và cập nhật `LabToolTests`, `MainSceneUiTests`.
- Vật chứa mới: nhận chất qua `TryPourInto` và có `SecretContents`.
- Tỉ lệ: 15 đơn vị bằng 1 m, mặt bàn ở y = 0.

## Hạn chế đã biết

- Nước không màu khó thấy mặt nước khi đọc vạch. Chấm giữa màn hình nằm đúng mức nước.
- Bình là hình 8 cạnh, nên vạch gãy khúc theo cạnh.
- Máy đo quang không đo được mẫu đục, và không phân biệt mẫu có hai lớp chất lỏng.
- Máy đo quang không tự khai chất cho bảng phấn: dấu `?` vẫn còn tới khi người chơi khai.
- Sức chịu áp của bình, nút và ống là ước lượng.

## Kiểm tra

- Trước khi gộp phần đo đạc: test client 975/975, test engine 1170/1170, build thành công. Đọc vạch, chụp nhãn và máy đo quang đã chạy trong scene thật bằng phím chuột giả lập; người dùng chưa phản hồi sau khi chơi thử.
- Các test chụp màn hình cần đồ họa. Chạy với `-nographics` thì `Laboratory_CanBePlayed`, `Notebook_WorksOnAScreen` và `Screens_Fit` sẽ báo đỏ.
- Lưu `MainScene 1` bằng script có thể sinh thêm các mục `addedObject: {fileID: 0}`. Xem diff và bỏ các mục mới trước khi commit.
