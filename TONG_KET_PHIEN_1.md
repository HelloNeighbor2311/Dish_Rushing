# Dish Rushing — Tổng kết phiên 1: từ bồn rửa đến kệ bát sạch

Cập nhật ngày 01/12/2026. **Đã hoàn tất bốn mục kiểm tra còn mở của phiên 1.** Game chỉ cộng tiền và chỉ tiêu khi bát đến kệ. Hai lượt chạy trong scene `GamePlay` đã xác nhận điều kiện này ngay ở chiếc bát quyết định thắng hoặc thua. Phiên 1 tập trung vào vận chuyển và giao bát. Xà phòng, thao tác tráng và cách chấm chất lượng thuộc phạm vi phiên 2.

## Người chơi làm gì sau khi rửa

1. **Cất bát tại bồn bằng Space.** Bát đạt chuẩn chuyển sang chồng chờ giao. Bồn giữ tối đa **4 bát đã rửa**. Khi đủ bốn chiếc, chiếc bẩn tiếp theo vẫn chờ. Ở thời điểm này, tiền công và chỉ tiêu đã giao chưa tăng.
2. **Nhấn F trong màn rửa để lấy bát.** Có thể lấy ngay từ chiếc đầu tiên hoặc chờ đủ chuyến. Khi quay lại tương tác với bồn bằng E, người chơi cũng có thể nhận chồng bát nếu bồn chờ đã đầy hoặc đã hết bát bẩn. Bát sạch trên tay chịu cùng cơ chế tải trọng, tiêu hao thể lực và rơi vỡ khi kiệt sức.
3. **Mang bát đến kệ phía dưới bếp và nhấn E.** Kệ nhận cả chồng trong một lần. Mỗi bát thường được **5** tiền công. Một bát hoàn hảo được thêm **2**, tổng cộng **7**. Nếu một chiếc rơi vỡ trên đường, chiếc đó mất quyền nhận tiền và chỉ tiêu, đồng thời tính một lỗi vỡ.
4. **Hoàn thành ca bằng số bát đã giao.** Ca Regular được cấu hình **120 giây, 10 bát đã giao, tối đa 3 lỗi hỏng + vỡ**. Chín bát trên kệ và một bát còn ở bồn hoặc trên tay vẫn chỉ là chín bát hoàn thành.

## Những thay đổi đã thực hiện

| Phần việc | Kết quả trong dự án |
|---|---|
| Bồn rửa và kệ giao | Tách hàng bát bẩn khỏi chồng bát chờ giao. Mỗi bát chờ giữ lại chất lượng của nó. Thêm kệ có biển “Kệ bát sạch [E]” và vùng tương tác trong bếp. |
| Vận chuyển | Giữ số lượng và chất lượng từng chiếc khi chuyển từ bồn sang tay người chơi. Việc rơi bát được ghi nhận ngay khi chiếc bát bị loại khỏi chồng đang bê, để một lần rơi chỉ tính một lần. |
| Tiền và tiến độ | Tách “đã rửa” khỏi “đã giao”. Chỉ kệ trả công và cộng chỉ tiêu. Tương tác lại với kệ khi tay trống không trả tiền lần hai. Bát sạch vỡ làm giảm số chờ giao và giữ nguyên số bát bẩn còn cần rửa. |
| HUD và hướng dẫn | HUD hiển thị số cần rửa, chờ giao, đã giao và tổng lỗi hỏng + vỡ. “Chờ giao” gồm cả bát còn ở bồn lẫn bát sạch đang trên tay. Khi bê bát sạch, thanh thể lực có lời nhắc mang ra kệ. Sổ tay và tutorial của bà chủ đã bổ sung bước lấy bát, tìm kệ và giao bằng E. |
| Tương tác cạnh kệ | Khi kiểm tra, có lúc vị trí hiển thị của nhân vật và vị trí vật lý của bàn chân lệch nhau. Đã sửa phép tìm vật tương tác để dùng tâm collider bàn chân, cùng hệ tọa độ với phép đo khoảng cách đến kệ. |

## Bằng chứng kiểm thử

| Kiểm tra | Kết quả quan sát được |
|---|---|
| Bồn đầy trong Play Mode | Nạp 5 bát, rửa 4 chiếc. Bồn giữ 4 bát sạch, chiếc bẩn thứ 5 vẫn còn. Tiền và số đã giao chưa tăng. Gọi thao tác lấy rồi giao cả chồng ở kệ cho kết quả **4 bát, 20 tiền**. |
| Trả thưởng theo chất lượng | Kiểm thử Edit Mode với **2 bát thường + 2 bát hoàn hảo** cho kết quả **24 tiền**, ghi nhận một chuyến giao. Thử giao lại cùng số bát không phát thêm tiền hoặc sự kiện giao. |
| Bát sạch vỡ khi vận chuyển | Kiểm thử Edit Mode xác nhận số chờ giao giảm một, số lỗi tăng một và số bát bẩn không đổi. Chiếc còn nguyên vẫn được trả công khi giao. |
| Kết quả bộ test | **4/4 bài trong nhóm `GameplayEventsTests` đạt** khi chạy lại sau bản sửa dùng tâm collider bàn chân, gồm cả hai bài cho giao cả chồng và vỡ bát sạch. |
| Lối đi | Kiểm tra bằng bán kính collider thật tìm được đường từ bồn đến một điểm đứng trong tầm tương tác kệ, dài khoảng **8,64 đơn vị Unity**. Đây là phép kiểm tra đường đi bằng vật lý. |
| Chuyến nhỏ và nhấn E lần hai | F lấy 1 bát thường. HUD vẫn ghi 0/10, chờ giao 1. E tại kệ tăng lên 1/10, chờ giao 0 và trả 5 tiền. Nhấn E lần nữa khi tay trống giữ nguyên các số này. |
| Chuyến đầy và mép kệ | F lấy đủ 4 bát. Ở khoảng cách 1,26 đơn vị Unity từ tâm collider bàn chân đến kệ, E giữ nguyên chồng bát trên tay. Ở 1,19 đơn vị, E giao đủ 4 chiếc. Hai bát thường và hai bát hoàn hảo mang về 24 tiền, nâng tổng lên 5/10 và 29 tiền. |
| Giao chiếc thứ 10 | Khi còn cầm chiếc cuối, HUD ghi 9/10 và 49 tiền. Giao chiếc bát hoàn hảo bằng E làm hiện bảng **SHIFT COMPLETED!**, ghi 10/10, 0 hỏng, 0 vỡ và 56 tiền. |
| Hết giờ khi cầm chiếc thứ 10 | Với 9 bát thường đã giao và 1 bát sạch trên tay, đồng hồ về 00:00. Bảng **SHIFT FAILED** hiện lý do hết giờ, ghi 9/10, 0 hỏng, 0 vỡ và 45 tiền. HUD vẫn ghi chờ giao 1. |

## Cách kiểm tra và trạng thái bàn giao

- **Input System.** Lượt trước dừng do hết hạn mức sau khi cấu hình input tạm mất tham chiếu và bảng kết quả vẫn ẩn. Khi tiếp tục, Editor đã nạp được cấu hình mặc định. Các chuyến thử F/E dùng sự kiện phím mô phỏng trên bàn phím hiện hành của Input System trong Game View. Nhân vật được đặt tại hai khoảng cách đo sẵn để kiểm tra mép kệ.
- **Đồng hồ.** Trong ca đối chứng, một số lần gửi F từ công cụ khi Game View mất tiêu điểm không được nhận. Để kiểm tra riêng điều kiện hết giờ, lượt này dùng thao tác lấy và giao của game để chuẩn bị hai chiếc cuối. Sau đó đồng hồ được đặt còn 0,25 giây rồi chạy tự nhiên đến 0. Cả hai bảng kết quả đều đã được đối chiếu trực tiếp trong Game View.
- **Editor khi bàn giao.** Unity đã thoát Play Mode, scene đang mở là `GamePlay`. Bàn phím được bật, các phím đã nhả và cấu hình `PointersAndKeyboardsRespectGameViewFocus` đang hoạt động. Editor đánh dấu scene có thay đổi trong bộ nhớ sau lượt thử. Scene chưa được lưu trong lượt kiểm tra này.

## Mã nguồn để tiếp tục

- Bồn, lấy bát và kệ: [Dishwasher.cs](Assets/Scripts/Interaction/Dishwasher.cs), [DishWashingMode.cs](Assets/Scripts/DishWashingMode.cs), [DishShelf.cs](Assets/Scripts/Interaction/DishShelf.cs), [prefab chứa bồn và kệ](Assets/Prefabs/Dishwasher.prefab).
- Bê bát, rơi vỡ và tìm vật tương tác: [PlayerInteractor.cs](Assets/Scripts/Interaction/PlayerInteractor.cs), [Player.cs](Assets/Scripts/Player.cs).
- Tiền công, bộ đếm và kết thúc ca: [GameManager.cs](Assets/Scripts/Manager/GameManager.cs), [HudStats.cs](Assets/Scripts/HudStats.cs), [GameOverUI.cs](Assets/Scripts/UI/GameOverUI.cs).
- Kiểm thử hồi quy: [GameplayEventsTests.cs](Assets/Tests/Editor/GameplayEventsTests.cs).
