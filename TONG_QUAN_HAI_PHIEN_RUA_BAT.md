# Dish Rushing — Tổng quan và nghiệm thu tính năng rửa bát

**Trạng thái ngày 01/12/2026.** Phiên 1 đã hoàn tất luồng giao bát từ bồn đến kệ. **Lỗi còn mở của phiên 2:** khi bọt biển hết xà phòng, màn rửa chặn thao tác chà. Người chơi đã gặp lỗi trong game và việc đối chiếu mã đã xác nhận nguyên nhân. Xem việc cần sửa ở mục 3 và cách nghiệm thu ở mục 4.

## 1. Tổng thể hai phiên

Theo thiết kế, người chơi mang bát bẩn đến bồn, giữ **chuột trái** và di chuột để chà, rồi giữ và thả **chuột phải** để tráng. Nhấn **Q** xịt một liều xà phòng đủ cho hai bát. Khi bọt biển hết xà phòng, người chơi vẫn có thể chà và tráng, nhưng bát còn bẩn trên 60%. **Space** là quyết định nộp chiếc đang rửa. Ngay cả khi bát sạch hoàn toàn, người chơi vẫn có thể dừng tay mà chiếc tiếp theo chưa xuất hiện.

| Giai đoạn | Quyết định của người chơi | Kết quả trong ca |
|---|---|---|
| Rửa và nộp tại bồn · Phiên 2 | Tiếp tục chà, canh lúc thả vòi hoặc nhấn Space | Bát quá bẩn bị loại và cộng lỗi. Bát cần chà thêm vẫn ở trước mặt. Bát đạt chuẩn hoặc hoàn hảo vào chồng chờ giao, mang theo kết quả chất lượng. |
| Lấy và giao · Phiên 1 | Nhấn F để lấy sớm hoặc chờ bồn đủ 4 chiếc, sau đó mang đến kệ và nhấn E | Kệ nhận cả chồng, cộng chỉ tiêu và trả công cho từng chiếc còn nguyên. |

Ca **Regular** kéo dài **120 giây**. Giao đủ **10 bát** khi tổng số bát hỏng do nộp quá bẩn và bát vỡ còn **tối đa 3** thì thắng. Lỗi thứ **4** làm thua ngay. Nếu hết giờ ở **9/10**, chiếc cuối còn ở bồn hay trên tay vẫn được tính là chờ giao.

## 2. Phiên 1 — Công việc đã hoàn thành

| Hạng mục | Kết quả đã triển khai và kiểm tra |
|---|---|
| Bồn chờ giao | Bồn giữ tối đa 4 bát đã rửa và lưu chất lượng từng chiếc. Trong lượt nạp 5 bát, sau khi cất 4 chiếc thì chiếc bẩn thứ 5 vẫn chờ. Tiền và chỉ tiêu đứng yên. |
| Lấy bát, vận chuyển và giao | F lấy được cả chuyến 1 chiếc lẫn chuyến 4 chiếc. Chồng bát ảnh hưởng tải trọng và thể lực. Nếu một chiếc vỡ trên đường, số chờ giao giảm một, lỗi vỡ tăng một và chiếc đó mất tiền công. |
| Tương tác tại kệ | Đã sửa phép đo khoảng cách dùng tâm collider bàn chân. E ở 1,26 đơn vị Unity giữ nguyên chồng bát, E ở 1,19 đơn vị giao đủ. Nhấn E lần nữa khi tay trống giữ nguyên tiền và chỉ tiêu. |
| Tiền công, HUD và hướng dẫn | Mỗi bát thường được 5 tiền, bát hoàn hảo được 7. Một chuyến 2 thường + 2 hoàn hảo trả đúng 24. HUD hiển thị số cần rửa, chờ giao, đã giao và lỗi. Sổ tay và hướng dẫn trực tiếp đã có bước mang bát ra kệ. |
| Kết thúc ca | Giao chiếc thứ 10 làm hiện bảng thắng với **10/10, 0 lỗi, 56 tiền**. Trong ca đối chứng, hết giờ khi chiếc thứ 10 còn trên tay làm hiện bảng thua với **9/10, 0 lỗi, 45 tiền**, HUD còn 1 bát chờ giao. |

**Bằng chứng đã có:** 4/4 bài trong nhóm `GameplayEventsTests` đạt sau bản sửa khoảng cách. Hai bảng kết quả đã được quan sát trong Game View. Các chuyến F/E dùng sự kiện phím mô phỏng. Ca đối chứng chuẩn bị hai chiếc cuối bằng thao tác của game, sau đó cho đồng hồ chạy từ 0,25 giây về 0. [Biên bản chi tiết phiên 1](TONG_KET_PHIEN_1.md)

## 3. Phiên 2 — Công việc cần làm

- [ ] **Sửa lỗi chặn chà khi hết xà phòng.** Với bát chưa có xà phòng và `SoapLeft == 0`, `Dishwasher.StartScrubbing()` trả về `false`, khiến `DishWashingView.Scrub()` thoát trước khi cập nhật vết bẩn. Cho phép người chơi chà bằng chuột và tráng ngay cả khi bỏ qua Q. Giữ giới hạn sạch tối đa 39% khi thiếu xà phòng. Chỉ ghi lỗi hỏng khi người chơi nộp bằng Space.

1. **Kiểm tra một liều cho hai bát qua màn hình rửa.** Theo mã hiện tại, Q nạp 2 lượt khi bọt biển hết dầu. Lượt dầu được trừ khi bắt đầu chà một chiếc mới. Thử chà nhiều nét, đóng rồi mở bồn giữa chừng và chuyển sang chiếc kế tiếp. Đối chiếu số giọt trên màn hình với số lượt thực tế.
2. **Kiểm tra thao tác tráng và tín hiệu thả vòi.** Đối chiếu thanh tráng, tiếng báo và lời nhắc với khoảng **1,00 đến 1,20 giây**, tính cả hai đầu. Thử thả sớm, đúng nhịp, thả muộn và chà thêm vết bẩn sau khi tráng. Khi người chơi chà thêm, giao diện phải nhắc tráng lại.
3. **Kiểm tra quyết định nộp bằng Space.** Đối chiếu phản hồi cho bốn kết quả **hỏng**, **cần rửa thêm**, **đạt chuẩn** và **hoàn hảo**. Xác nhận bát chỉ chuyển sau khi nhấn Space và kết quả cho phép. Kiểm tra HUD, bồn chờ và tiền ngay tại thời điểm nộp.
4. **Nghiệm thu trọn ca và khớp nội dung hướng dẫn.** Chơi từ Q đến E bằng bàn phím và chuột trong Game View. Đọc lại sổ tay và tutorial tại các bước tương ứng, đặc biệt là lúc tiêu dầu, thả vòi và nhận thưởng tại kệ. Sửa các chỗ giao diện hoặc lời hướng dẫn lệch với kết quả thực tế.

Mã và bài test hiện có để tiếp tục: [quy tắc chấm bát](Assets/Scripts/Washing/BowlWash.cs), [liều dầu và bồn chờ](Assets/Scripts/Interaction/Dishwasher.cs), [điều khiển màn rửa](Assets/Scripts/Washing/DishWashingView.cs), [BowlWashTests](Assets/Tests/Editor/BowlWashTests.cs).

## 4. Kết quả test cần đạt để chốt phiên 2

Các kết quả bên dưới là **tiêu chí nghiệm thu**. Nhóm `BowlWashTests` hiện có trường hợp tráng sớm, đúng nhịp, muộn, thiếu dầu và chà lại. Kết quả **4/4** ở phiên 1 thuộc nhóm `GameplayEventsTests`. Lượt lập tài liệu này chưa chạy lại các bài test.

| Tình huống thử | Kết quả cần quan sát |
|---|---|
| Bắt đầu với 0 lượt xà phòng trong Game View, bỏ qua Q | Giữ chuột trái và kéo qua vết bẩn phải thấy vết bẩn thay đổi theo nét chà. Giữ chuột phải và thả ở 1,10 giây vẫn tráng được. Dù tráng đúng nhịp, bát còn bẩn trên 60%. Trước khi nộp, số lỗi giữ nguyên. Nhấn Space một lần phải loại đúng một bát, cộng 1 lỗi hỏng vào tổng hỏng + vỡ, không thêm bát chờ giao, chỉ tiêu hay tiền thưởng. Áp dụng mức phạt hiện có là 3 tiền, số dư thấp nhất là 0. |
| Xịt một lần, chà liên tiếp ba chiếc | Lượt dầu lần lượt là **2 → 1 → 0** khi bắt đầu chà hai chiếc đầu. Chà thêm cùng chiếc giữ nguyên lượng dầu. Ở chiếc thứ ba, bỏ qua Q vẫn chà và tráng được như trường hợp trên. Nếu xịt lại trước khi nộp, người chơi có thể chà với xà phòng và tráng lại để đạt chuẩn. |
| Dùng xà phòng nhưng bỏ bước tráng | Độ bẩn khi chấm vẫn trên 60%. Có thể tráng trước khi nộp. Nếu nhấn Space ngay thì bát bị loại, tăng đúng 1 lỗi hỏng, trừ 3 tiền với số dư thấp nhất là 0. Bồn chờ và chỉ tiêu giao giữ nguyên. |
| Nộp ở biên độ bẩn sau khi đã dùng dầu và tráng đủ | **Trên 60% bẩn:** hỏng. **Đúng 60% đến trên 10% bẩn:** cần rửa thêm, giữ chiếc hiện tại và giữ nguyên số lỗi. **Đúng 10% bẩn:** đạt chuẩn theo ngưỡng sạch 90% của bồn. |
| Chà hết vết bẩn, thay thời điểm thả vòi | **0,99 giây:** tráng chưa đủ, nộp sẽ hỏng. **1,00 / 1,10 / 1,20 giây:** hoàn hảo. **1,21 giây:** đạt chuẩn, nhận 5 tiền khi giao. Bát đạt 90% sạch nhưng còn vết bẩn cũng chỉ nhận 5 tiền dù tráng đúng nhịp. |
| Chà lại hoặc rời bồn khi đang làm dở | Chà sạch thêm vết bẩn sau khi tráng làm mất trạng thái đã tráng. Đóng rồi mở lại màn rửa giữ đúng chiếc, vết bẩn và lượng dầu. Việc rời bồn không nộp bát hay tăng lỗi. |
| Dừng sau khi đã rửa hoàn hảo, rồi nhấn Space một lần | Trong lúc chờ, cùng một chiếc vẫn hiển thị. Một lần nhấn chỉ cất một bát vào bồn. Tới E ở kệ mới tăng 1 bát đã giao và trả 7 tiền. |
| Giao cả chồng và thử giao lặp | Cất 4 bát làm bồn đầy, chiếc thứ 5 chờ. F lấy chồng 2 thường + 2 hoàn hảo. E giao đúng 4 bát và 24 tiền. E lần nữa khi tay trống giữ nguyên kết quả. |
| Cộng dồn lỗi hỏng và vỡ | Khi chưa đủ chỉ tiêu và còn giờ, **2 hỏng + 1 vỡ** vẫn tiếp tục ca. Thêm 1 lỗi hỏng hoặc vỡ làm hiện bảng thua với tổng 4 lỗi. Nếu một bát sạch vỡ khi đang bê, số chờ giao giảm đúng một. |
| Đối chứng ở chiếc thứ 10 | Giao chiếc cuối trong giờ với tối đa 3 lỗi phải hiện bảng thắng 10/10. Hết giờ khi chiếc cuối vẫn chờ giao phải hiện bảng thua 9/10. HUD, tiền và bảng kết quả phải khớp ở cả hai lượt. |

Bài test thiếu xà phòng trong `BowlWashTests` hiện gọi trực tiếp `Mask.BeginStroke()`, bỏ qua đoạn nhận chuột đã chặn nét chà. Chỉ đánh dấu lỗi chà khô đã sửa sau khi kiểm tra bằng chuột trong Game View ở cả bát đầu chưa xịt và bát thứ ba vừa hết liều.

Phiên 2 hoàn thành khi các trường hợp trên đạt, hai nhóm `BowlWashTests` và `GameplayEventsTests` đều chạy thành công, và lượt chơi trong Game View xác nhận người chơi có thể làm đúng trình tự theo hướng dẫn trên màn hình.
