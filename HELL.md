# Màn Hell

Làm trên develop `1a91b66` (02/12/2026), nhánh `feat/dinh-dish-washing`. Giữ nguyên bố trí quán và hệ thống Rush Hour của nhóm.

## Thiết kế theo tài liệu Word nhóm 3

- Ca 150 giây; thắng ngay khi **giao đủ 18 bát sạch trước khi hết giờ**.
- Được vỡ tối đa 1 bát. Vỡ bát thứ 2: thua ngay, kể cả nếu vừa đủ chỉ tiêu.
- Bát đang cầm, đang rửa hoặc chờ giao không tính hoàn thành. Bát nộp bẩn không tăng chỉ tiêu; giới hạn Hell tính bát vỡ, không cộng bát bẩn vào giới hạn vỡ.
- Xác định ngẫu nhiên 18–20 bát đầu ca. Không sinh bát vô hạn; khi bàn đầy, số bát chưa đặt được được giữ trong hàng đợi, không nhân đôi hoặc làm mất.
- Bổ sung đúng một đợt 2–4 bát, ở mốc ngẫu nhiên từ giây 90 đến 120, có thông báo và tiếng báo trước 5 giây.
- Hao thể lực khi mang bát ×1,2. Cơ chế mới vẫn có hao khi đi tay không: 1 điểm/giây + 2 × số bát × hệ số ca. Đứng nghỉ hồi 18/giây; kiệt sức dừng di chuyển đến khi hồi trên 20%.
- Đầu bếp không cho nước; HUD vật phẩm trợ giúp ẩn trong Hell. Bà chủ vẫn nói để tạo không khí, không trực tiếp làm mất thể lực hoặc tiền.
- Trước khi vào ca có hộp giới thiệu luật, chỉ bắt đầu đồng hồ/sinh khách sau khi chọn bắt đầu. Pause dừng thời gian, nói chuyện và rửa bát vẫn chạy đồng hồ.
- Thắng Rush Hour mở Hell. Người đã có thành tích Rush Hour từ bản trước vẫn được mở Hell. Thắng Hell hiển thị tổng kết và kết thúc chuỗi ca chính.

## Âm thanh

Âm thanh mới tự tạo, không lấy nhạc của bên thứ ba:

- `Assets/Sounds/Music/bgm_hell_kitchen.wav`: nhạc gảy ngũ cung, bass và gõ gỗ, 144 BPM, 16 ô nhịp (~26,67 giây), lặp.
- `Assets/Sounds/Ambient/amb_hell_kitchen.wav`: nền bếp nhẹ, nước và tiếng chạm bát, 8 giây, lặp; dùng lớp âm nền và giảm âm khi rửa/nói chuyện sẵn có.
- `Assets/Sounds/SFX/sfx_hell_warning.wav`: hai tiếng báo (~0,46 giây) trước đợt bát và mỗi 5 giây trong 20 giây cuối.
- Giữ âm thanh rửa bát, bước chân, thắng/thua chung của dự án.

Có thể chỉnh âm lượng qua Settings, dữ liệu nhạc tại `Track_Hell.asset`, dữ liệu màn tại `Level_Hell.asset`.

## Chạy thử

Cách chơi bình thường: MainMenu → thắng Regular → thắng Rush Hour → nút Hell hoặc nút ca tiếp theo. Hell khóa nếu chưa thắng Rush Hour.

Để thử nhanh trong Unity mà không đổi dữ liệu mở khóa: bấm **Play**, sau đó chọn **Tools → Dish Rushing → Chay thu Hell (khi dang Play)**, rồi bấm **Bắt đầu ca Hell**. Sau ca có Chơi lại và Về menu. Không có ca tiếp theo sau Hell.

## Kiểm tra đã thực hiện

- Biên dịch toàn bộ script runtime và script Editor/Test thành công bằng compiler Unity.
- Chạy độc lập 7 trường hợp biên cho luật thắng/thua: 17/18, 18/18, vỡ 1/vỡ 2, hạn giờ và ưu tiên thua khi vượt giới hạn.
- Thêm `HellShiftTests`: dữ liệu catalog/âm thanh, ngân sách bát chính xác khi hết chỗ, và luật thắng/thua.
- Kiểm tra cấu trúc liên kết nút Hell, catalog, metadata và định dạng/biên độ audio.
- Chạy Unity batch không tạo log/kết quả test; **chưa xác nhận PlayMode, hình ảnh và cân bằng qua một ca chơi thực tế**. Các thông số Word là cấu hình prototype, cần chơi thử để cân chỉnh.
