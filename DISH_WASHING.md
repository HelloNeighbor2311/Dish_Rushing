# Chế độ rửa và giao bát

Trong ca Regular, có **120 giây** để giao **10 bát** với tối đa **3 lỗi**. Lỗi tính theo số bát hỏng khi nộp cộng số bát vỡ khi bê. Lỗi thứ tư kết thúc ca.

1. Nhặt bát bẩn bằng **E**. Đứng cạnh bồn và nhấn **E** để nạp bát rồi mở màn rửa.
2. Nhấn **Q** khi hết xà phòng. Một liều đủ cho hai bát. Bắt đầu chà một bát mới sẽ dùng một lượt nếu nét chà thực sự làm sạch vết bẩn. Có thể chà khi hết xà phòng, nhưng độ sạch chỉ lên tới 39%.
3. Giữ chuột trái và kéo qua vết bẩn. Giữ chuột phải để tráng. Thả ở **1,00–1,20 giây** khi thấy và nghe tín hiệu để có cơ hội đạt hoàn hảo. Bát giữ lần tráng tốt nhất cho đến khi bạn chà sạch thêm vết bẩn.
4. Nhấn **Space** để chấm đúng một chiếc. Thiếu xà phòng hoặc tráng dưới 1 giây khiến bát hỏng khi nộp. Bát còn hơn 60% bẩn cũng hỏng và bị trừ 3 tiền, số dư thấp nhất là 0. Từ 60% đến hơn 10% bẩn thì tiếp tục rửa. Từ 10% bẩn trở xuống là đạt chuẩn. Bát hết vết bẩn và được tráng đúng nhịp là hoàn hảo.
5. Thoát màn rửa bằng **Esc** hoặc **Về quán**. Bồn tự trở về quán khi cất đủ 4 bát sạch. Đứng cạnh bồn với tay trống và nhấn **F** để lấy từ 1 đến 4 bát đang chờ. Nếu thể lực từng cạn hẳn, nghỉ đến khi hồi trên 20% rồi bê tiếp. Bát sạch có ánh xanh và dấu lấp lánh trên tay.
6. Mang chồng sạch đến kệ và nhấn **E**. Mỗi chiếc còn nguyên tăng một lượt giao. Bát đạt chuẩn trả **5 tiền**, bát hoàn hảo trả **7 tiền**. Đi chậm hoặc đứng lại nghỉ nếu thể lực thấp.

Khi mở lại bồn, bát đang rửa giữ vết bẩn, xà phòng đã dùng và kết quả tráng trước đó. Chà sạch thêm làm mất trạng thái đã tráng. Đồng hồ ca vẫn chạy trong màn rửa. Chỉ tiêu và tiền thưởng chỉ tăng lúc giao. HUD đếm cả bát sạch tại bồn và trên tay vào số chờ giao.

Ca chính thức bắt đầu với 0 tiền, 0 bát đã giao và 0 lỗi sau hướng dẫn lần đầu. Bát còn trong quán tiếp tục được tính vào số cần rửa hoặc chờ giao. Học lại giữa ca giữ nguyên điểm.

## Mã và cấu hình

- `Dishwasher` giữ hàng bát bẩn, chồng sạch, xà phòng và trạng thái bát hiện tại. `BowlWash` chấm chất lượng. `DirtMask` giữ dữ liệu vết bẩn.
- `DishWashingView` nhận Q, chuột và Space, đồng thời cập nhật thanh tráng, mức xà phòng và phản hồi. UI nằm ở `Assets/Resources/DishWashingUI.prefab`.
- `PlayerInteractor` xử lý F gần bồn và E ở kệ qua map Player. `CleanDishShelf` nhận chồng bát sạch. Cả hai điểm tương tác dùng collider chân và bán kính mặc định 1,2.
- `GameManager` quản lý bộ đếm và tiền. `HudStats` và `GameOverUI` đọc cùng dữ liệu. Kệ, HUD và chỉ tiêu được gắn trong `Assets/Scenes/GamePlay.unity`.

## Kiểm tra trong Unity

Chạy `BowlWashTests`, `GameplayEventsTests`, `DishWashingPlayTests` và `TutorialStepsTests` trong Test Runner. Mở Game View để thử thời điểm thả vòi, chuyển chồng bằng F/E và đối chiếu bảng kết quả. Xem các tình huống chi tiết trong [kế hoạch hai phiên](docs/superpowers/plans/2026-12-01-hoan-thien-hai-phien-rua-bat.md).
