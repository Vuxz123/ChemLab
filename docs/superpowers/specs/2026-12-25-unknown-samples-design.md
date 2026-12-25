# Lọ giấu tên: mỗi ván một chất khác

Trạng thái: **chờ duyệt**. Chưa viết code.

## Vì sao
Kho chỉ có một lọ giấu tên, "Unknown Acid", và đáp án luôn là HCl. Chơi một ván là biết, nên bảng phấn có `?` cũng không còn gì để tìm.

## Đề xuất
1. **Unknown Acid** đổi chất mỗi ván: axit clohydric, axit sunfuric loãng hoặc axit axetic. Nồng độ vẫn ngẫu nhiên như hiện nay.
   Phân biệt: Ba²⁺ cho kết tủa với sunfat, Ag⁺ cho kết tủa với clorua, axit axetic có đường chuẩn độ khác axit mạnh.
2. **Unknown Salt** (lọ mới, chất rắn): mỗi ván một muối trong nhóm clorua, bromua, iotua, sunfat, cacbonat của natri hoặc kali, và amoni clorua.
   Phân biệt: Ag⁺, Ba²⁺, axit ra CO₂, NaOH nóng ra NH₃, thử màu ngọn lửa cho Na⁺ và K⁺.
3. Khai trên bảng phấn như hiện nay. "Start over" chọn lại chất cho cả hai lọ.

Đáp án chỉ lấy từ những chất phiên Engine cho là có số đo đáng tin. Tránh chất hữu cơ khác, FeCl₃ và các phép thử dựa vào tốc độ hay sắc độ.

## Các cách đã cân nhắc
1. Chỉ đổi axit mỗi ván: ít việc nhất, không cần thêm chỗ trong kho, nhưng chỉ có 3 đáp án.
2. **Đổi axit và thêm một lọ muối (đề xuất):** dùng được gần hết phép thử đã có (kết tủa, khí, ngọn lửa).
3. Thêm cả bazơ và dung dịch trộn nhiều ion: hay hơn cho người chơi giỏi, nhưng bảng phấn phải cho khai từng ion. Để sau.

## Phần phải sửa
- Che chất theo nguyên tố không đủ cho muối: giấu natri clorua sẽ che cả NaOH. Phiên Engine sẽ đưa danh sách phân tử của từng số hạng vào `ReactionEquation`, rồi `EquationMask` che theo ion của chất giấu tên.
- Tên "Unknown Acid" nói sẵn nó là axit nên H⁺ vẫn được viết ra, như hiện nay.
- Lọ chất rắn giấu tên phải chuyển `SecretContents` khi múc và trong menu "Add ... of ...".
- Kho cần thêm một chỗ. Người dùng đã quyết: hết chỗ thì mở rộng kho, không bớt chất.
- Engine viết test nhận biết cho đúng các cặp chất đã chốt.

## Cần người dùng quyết
Máy đo quang gọi thẳng tên và nồng độ mọi chất trong ống mẫu, nên đo một lần là ra đáp án của lọ giấu tên. Đề xuất: giữ nguyên máy, nhưng với chất chưa khai thì máy ghi `?` kèm nồng độ, để người chơi vẫn phải làm phép thử.
