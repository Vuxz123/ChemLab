# Bảng phấn chỉ viết những chất đã xác định được

Trạng thái: đã duyệt ngày 2026-12-25, với thay đổi: bảng viết ngay, chỗ chưa biết để `?`.

## Vì sao
Thành phần trong bình phải do người chơi đo ra. Bảng phấn đang tự viết phương trình của mọi bình, nên chỉ cần cầm phấn là biết chất.

## Cách làm
- Chất từ lọ có nhãn được coi là đã biết. Chỉ chất từ lọ giấu tên (`Substance.Secret`, hiện là "Unknown Acid") là chưa biết.
- Mỗi bình nhớ mình đã nhận những chất giấu tên nào (`SecretContents`). `TryPourInto` và ống dẫn khí giữa hai bình chuyển ghi nhớ này đi theo. Bình rỗng thì quên.
- Chọn bình trên bảng: bảng viết ngay. Chất chưa biết, và mọi chất làm lộ nó, được viết là `?`, không kèm hệ số: `NaOH + ? → ? + H2O`. Mũi tên kết tủa và khí vẫn giữ vì nhìn thấy được.
- "Làm lộ" nghĩa là chứa nguyên tố của chất giấu tên, trừ H và O (`EquationMask`). Chất chỉ có H và O thì so đúng các nguyên tố.
- Khi trên bảng có `?`, chạm phấn vào bảng sẽ hỏi chất đó là gì (`GuessDialog`); nhập tên hoặc công thức.
- Đúng: chất đó được coi là đã biết ở mọi bình cho đến khi "Start over", và các dấu `?` được điền ngay. Sai: chỉ báo chưa đúng.
- Bấm "Show the answer" ở lọ cũng tính là đã biết.

## Các cách đã cân nhắc
1. Chỉ người chơi tự khai: đơn giản, nhưng phải khai cả chất vừa lấy từ lọ có nhãn.
2. Chỉ game tự ghi nhận: ít thao tác, nhưng không có cách nào khai "Unknown Acid".
3. Kết hợp cả hai: **người dùng đã chọn**.

## Giới hạn
- Không chặn đoán mò.
- Chất rắn lấy ra và chất ngưng tụ từ bình có chất chưa biết không mang theo ghi nhớ.
- Muối của cùng nguyên tố từ lọ có nhãn cũng thành `?` khi trong bình có chất chưa biết.
- Muốn viết phản ứng khác lên bảng khi còn `?` thì phải xóa bảng trước.
- Không đổi nồng độ hay công thức của "Unknown Acid"; nồng độ vẫn phải chuẩn độ.
