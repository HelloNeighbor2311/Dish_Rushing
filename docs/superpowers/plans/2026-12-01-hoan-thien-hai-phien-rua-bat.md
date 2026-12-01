# Kế hoạch hoàn thiện hai phiên rửa bát

**Mốc đối chiếu** `ngdoanh` và `origin/develop` tại `86c357e`. Scene nghiệm thu là `GamePlay` trên Unity `6000.3.13f1`. Các ô bên dưới là công việc và tiêu chí cần đạt.

Tại mốc đối chiếu, game chấm và trả tiền ngay tại bồn qua `Dishwasher.FinishCurrentBowl()` và `GameManager.BowlWashed()`. `GameOverUI` đếm bát rửa sạch từ sự kiện chấm. `DishWashingView` tự nộp khi sạch 100%. Phiên 1 chuyển phần giao và trả công sang kệ. Phiên 2 thay quy tắc chấm tại bồn rồi gửi kết quả qua cùng luồng giao bát.

Nguồn nghiệp vụ là mục 1–4 của [Tổng quan hai phiên rửa bát](../../../../../TONG_QUAN_HAI_PHIEN_RUA_BAT.md). Các con số trong ghi chép cũ dùng để dựng tình huống thử khi có dữ liệu tương ứng. `BowlWash.cs`, `BowlWashTests.cs`, `SoapLeft` và `StartScrubbing()` chưa có tại commit đối chiếu.

## Phiên 1 — Hoàn thiện lấy, vận chuyển và giao bát

### 1. Tách chấm bát khỏi giao bát

- [x] Trong `Dishwasher`, giữ hàng đợi bát bẩn và `CurrentMask`. Thêm chồng chờ giao tối đa **4 bát sạch**, lưu **đạt chuẩn** hoặc **hoàn hảo** cho từng chiếc. Khi nộp thành công, trừ một khỏi số cần rửa và đưa đúng một bát vào chồng. Tiền và số đã giao giữ nguyên tại thời điểm này.
- [x] Trong `GameManager`, tách các thao tác chấp nhận bát sạch, loại bát bẩn, ghi bát vỡ và giao chồng. Giữ `BowlWashedEvent` cho `OwnerNpc` và các bước hướng dẫn gắn với chấm bát. Phát sự kiện giao riêng sau khi toàn bộ số liệu của chuyến đã cập nhật để HUD và kết quả ca đọc cùng một trạng thái.
- [x] Trong phiên 1, nối cơ chế chấm hiện tại với luồng mới. Bát sạch từ **90%** vào chồng loại đạt chuẩn, hành vi tự nộp ở **100%** được thay ở phiên 2. Có thể cấp bát hoàn hảo trực tiếp trong dữ liệu kiểm thử để xác nhận trả công trước khi có quy tắc tráng. Bát bị loại tăng một lỗi hỏng và trừ 3 tiền, số dư tối thiểu 0. Phiên 2 thay ngưỡng phân loại.
- [x] Khi nhận bát thứ tư, hiển thị lời nhắc lấy bát và trở về màn quán. Chiếc bẩn thứ năm giữ nguyên trạng thái trong bồn. Nếu mở lại bồn mà chồng vẫn đầy, nhắc lấy bát để tiếp tục. Nếu người chơi rời màn rửa thủ công để lấy sớm, giữ chiếc đang chà và vết bẩn.

### 2. Nối F, tải trọng và kệ giao bằng E

- [x] Thêm hành động lấy chồng bằng **F** vào map `Player` của Input System và nối vào `PlayerInteractor`. Chỉ nhận gần bồn trong màn quán khi tay trống và đủ khả năng bê. Người chơi có thể rời màn rửa và lấy sớm từ **1 đến 4 chiếc**. Chuyển cả chồng trong một lần và giữ chất lượng từng chiếc. Nếu thao tác thất bại thì chồng vẫn ở bồn.
- [x] Mặc định mỗi chuyến cầm một loại bát, sạch hoặc bẩn. Giữ tổng số đang bê làm đầu vào cho tốc độ, thể lực và hình chồng bát hiện tại. Nạp bồn chỉ lấy bát bẩn. Khi bát vỡ, lấy đúng số và chất lượng khỏi chồng đang bê. Bát bẩn vỡ giảm số cần rửa. Bát sạch vỡ giảm số chờ giao và mất tiền công tương ứng. Giữ mức phạt vỡ 3 tiền mỗi bát theo scene hiện tại.
- [x] Đặt kệ giao trong `GamePlay` và gắn tương tác qua `IInteractable`. Nhấn **E** trong phạm vi với chồng sạch thì giao toàn bộ bát còn nguyên. Dùng tâm collider bàn chân và điểm gần nhất trên collider kệ. Kiểm tra đúng layer và prompt theo hành động. E khi tay trống hoặc cầm bát bẩn giữ nguyên kết quả giao. Bảo vệ một lần bấm khỏi xử lý hai lần qua các đường nhận input.

### 3. Cập nhật HUD, hướng dẫn và điều kiện kết thúc

- [x] `HudStats` hiển thị tiền, **cần rửa**, **chờ giao** = bát sạch ở bồn + bát sạch đang bê, **đã giao** và lỗi **hỏng + vỡ**. Giữ thể lực và tải đang bê. Nộp tại bồn chỉ đổi số cần rửa và chờ giao hoặc lỗi. F chỉ chuyển vị trí của bát. E tại kệ giảm chờ giao, tăng đã giao và trả **5 tiền/bát đạt chuẩn**, **7 tiền/bát hoàn hảo**.
- [x] Dùng số đã giao và tổng lỗi để kết thúc ca Regular. Trong **120 giây**, thắng khi giao đủ **10 bát** và có tối đa **3 lỗi**. Thua ngay khi tổng lỗi đạt **4**. Khi thời gian về 0, khóa giao dù bảng kết quả chưa hiển thị. Bát ở bồn hoặc trên tay khi hết giờ vẫn thuộc số chờ giao. `GameOverUI` lấy số liệu từ `GameManager` và chỉ hiện kết quả một lần.
- [x] Cập nhật `TutorialSteps`, `TutorialController`, `OwnerDialogue.asset` và `TutorialBook.prefab`. Sau khi cất được bát sạch, hướng dẫn rời màn rửa, lấy bằng F và giao bằng E. Chuyển bước khi giao thành công. Nếu bát thực hành bị hỏng hoặc vỡ, chỉ cách thử lại. Kiểm tra bỏ qua hướng dẫn và học lại khi ca đang chạy. Giữ cách tính điểm của bát hướng dẫn như bát thường, chuyển thời điểm ghi điểm từ chấm sang giao.

### Nghiệm thu phiên 1

- [ ] **Bồn và chuyển chồng.** Nạp 5 bát. Cất đủ 4, bát thứ 5 vẫn chờ. Tại bồn, tiền và số đã giao giữ nguyên. Thử F với 1 và 4 bát, tay trống và tay đang cầm bát bẩn. Thử F ngoài tầm và trong màn rửa. Kiểm tra tải trọng và HUD sau mỗi lần.
- [ ] **Kệ và bát vỡ.** Từ tâm bàn chân đến điểm gần nhất trên kệ, **1,26 đơn vị** ngoài tầm và **1,19 đơn vị** trong tầm với bán kính 1,2. Giao chồng 2 thường + 2 hoàn hảo trả **24**. E lặp giữ nguyên số liệu. Ép vỡ đúng một bát bằng thiết lập kiểm thử xác định, giao phần còn lại và kiểm tra tiền ứng với chất lượng thực tế còn trên tay.
- [ ] **Kết thúc ca.** Giao chiếc thứ 10 trước khi hết giờ với 0 hoặc 3 lỗi phải thắng. Hết giờ ở **9/10** với chiếc cuối còn ở bồn, rồi lặp lại với chiếc cuối trên tay, đều phải thua. Thử **2 hỏng + 1 vỡ** vẫn chơi tiếp, lỗi thứ tư làm thua. Kiểm tra bảng chỉ xuất hiện một lần và không nhận giao sau khi hết giờ.
- [ ] Chạy `GameplayEventsTests` và `TutorialStepsTests`. Bổ sung các bài kiểm tra hồi quy cần thiết cho giao lặp, nhận đủ bốn bát và sổ bát sau khi vỡ. Xác nhận lại F/E bằng bàn phím trong Game View và ghi số bài chạy thực tế cùng commit thử.

## Phiên 2 — Thêm xà phòng, tráng và nộp có chủ đích

### 4. Quản lý trạng thái của bát và bọt biển

- [x] Kiểm tra nhánh đã triển khai xà phòng hoặc tráng nếu nhóm có bản chưa tích hợp. Nếu chưa có, thêm quy tắc chấm trong `Assets/Scripts/Washing/BowlWash.cs`, dùng `DirtMask` hiện có cho nét chà và để `Dishwasher` giữ trạng thái từng bát qua đóng/mở màn. `DishWashingView` đọc chuột/phím và hiển thị trạng thái.
- [x] Q khi bọt biển hết xà phòng cấp **2 lượt**. Lượt dầu chỉ trừ ở nét chà hợp lệ đầu tiên trên từng bát khi có dầu. Chà nhiều lần, rê ngoài đĩa, mở lại bồn hoặc tráng giữ nguyên lượt. Sau hai bát, HUD phải thể hiện lần lượt **2 → 1 → 0**.
- [x] Cho phép giữ chuột trái và chà khi hết xà phòng. Vết bẩn vẫn thay đổi, độ sạch tối đa **39%**. Giữ lại vết bẩn để người chơi có thể xịt Q, chà tiếp rồi tráng lại trên cùng chiếc. Thiếu xà phòng vẫn giữ được thao tác tráng và chỉ tạo lỗi nếu người chơi nộp bát hỏng bằng Space.

### 5. Tráng, phân loại và phản hồi nộp bát

- [x] Đo từ lúc nhấn đến lúc thả **chuột phải** trên chiếc hiện tại. Hiển thị thanh tráng và báo khi vào vùng thả vòi. **Dưới 1,00 giây** là chưa đủ. **1,00–1,20 giây** tính cả hai đầu là đúng nhịp. **Trên 1,20 giây** vẫn là đã tráng đủ. Sau khi chà sạch thêm, xóa trạng thái đã tráng và nhắc tráng lại. Khi đóng màn hoặc đổi bát, bỏ thao tác giữ chuột đang dang dở. Giữ kết quả đã tráng của chiếc đang làm dở nếu chưa chà thêm.
- [x] Bỏ tự nộp khi sạch 100%. **Space** nộp tối đa một chiếc mỗi lần nhấn. Bỏ nút XONG hoặc hiển thị lời nhắc phím Space để giao diện và hướng dẫn cùng dùng một thao tác nộp. Đổi bát sau khi xử lý xong, không dùng lần bấm đó cho chiếc tiếp theo.
- [x] Chấm theo thứ tự. Thiếu xà phòng hoặc chưa tráng đủ thì độ sạch hiệu dụng tối đa **39%**. **Trên 60% bẩn** là hỏng, loại đúng một bát, cộng một lỗi và trừ 3 tiền tối thiểu 0. Từ **đúng 60% đến trên 10% bẩn** thì cần rửa thêm, giữ nguyên bát và số liệu. Từ **đúng 10% bẩn trở xuống** thì đạt chuẩn. **Hết vết bẩn và tráng đúng nhịp** thì hoàn hảo. Dùng cùng một ngưỡng sạch 90% cho cả chấm và hiển thị.
- [x] Chuyển bát đạt chuẩn hoặc hoàn hảo sang chồng phiên 1. Nếu không còn chỗ, giữ chiếc hiện tại và toàn bộ tiến độ, nhắc lấy chồng rồi nhấn Space lại. Người chơi chỉ nhận mức 5 hoặc 7 tại kệ. Cập nhật `DishWashingUI.prefab`, sổ tay và tutorial theo luồng **Q → chà → giữ/thả chuột phải → Space → F → E**. Hướng dẫn có phản hồi cho cả bốn kết quả chấm.

### Nghiệm thu phiên 2 và trọn ca

- [ ] **Thiếu dầu bằng chuột thật.** Bỏ Q ở bát đầu, rồi lặp trên bát thứ ba sau khi dùng một liều. Kéo chuột trái phải làm vết bẩn thay đổi. Tráng được ở khoảng 1,10 giây. Bát vẫn bẩn trên 60%. Chỉ Space làm tăng một lỗi và áp dụng tiền phạt. Thử cứu bát thứ ba bằng Q, chà tiếp và tráng lại trước khi nộp.
- [x] **Thử biên với dữ liệu kiểm thử.** Kiểm tra đúng 60% bẩn và đúng 10% bẩn. Với bát đã chà hết vết, thử **0,99 / 1,00 / 1,10 / 1,20 / 1,21 giây** và đối chiếu lần lượt hỏng, hoàn hảo, hoàn hảo, hoàn hảo, đạt chuẩn. Bát còn vết nhưng đã sạch 90% được chấm đạt chuẩn dù tráng đúng nhịp, tương ứng 5 tiền khi giao.
- [ ] **Giữ trạng thái và chống nộp lặp.** Đóng rồi mở khi chà dở hoặc đang giữ vòi. Kiểm tra vết bẩn, lượt dầu và trạng thái vòi. Thử mở lại ở bát đã tráng, chà thêm để hủy trạng thái. Khi sạch 100%, đứng chờ và giữ Space để xác nhận một lần nhấn chỉ cất một bát. Thử lại lúc chồng đầy.
- [ ] **Chơi trọn ca Regular.** Dùng bàn phím và chuột ở Game View từ nạp bát đến giao. Đối chiếu số chờ giao, lỗi, tiền và bảng kết quả với các ca 10/10, 9/10 và lỗi thứ tư của phiên 1. Chạy `BowlWashTests`, `GameplayEventsTests` và `TutorialStepsTests`. Ghi commit, kết quả test thật và ảnh Game View trong biên bản nghiệm thu.

Phiên 1 có thể bàn giao cho người làm phiên 2 khi bồn xếp bát, người chơi lấy/giao bằng F/E và kết quả ca tính theo số giao. Sau khi tích hợp phiên 2, chốt bàn giao khi người chơi hoàn thành được một ca đầy đủ bằng bàn phím và chuột, với bảng kết quả khớp HUD.

### Kết quả kiểm thử tự động ngày 02/12/2026

Unity `6000.3.13f1` chạy đạt **44/44 bài EditMode**, gồm 4 bài mở scene `GamePlay` và vào Play Mode. Bản thử là thay đổi cục bộ trên nhánh `ngdoanh`, tại mốc `86c357e`.

- Phiên 1 đã kiểm tra chồng đủ 4 bát, giữ chiếc thứ 5, mở lại bồn đầy, lấy chồng và trả 24 tiền cho 2 bát đạt chuẩn cộng 2 bát hoàn hảo. Kệ nhận ở 1,19 đơn vị và ưu tiên hơn đầu bếp khi cả hai cùng trong tầm. Ở 1,26 đơn vị, thao tác E giữ nguyên số bát đang bê.
- Ca Regular đã kiểm tra thắng 10/10 với 3 lỗi, thua 9/10 khi chiếc cuối còn trên tay lúc hết giờ và kết thúc ở lỗi thứ tư. Phiên 2 đã kiểm tra các ngưỡng chấm, dùng hai lượt xà phòng, cứu bát sau khi chà khô, giữ kết quả tráng qua đóng mở và chờ nộp khi sạch 100%.
- Các bài tích hợp gọi luồng tương tác trong code. Mục nghiệm thu thao tác bằng chuột và bàn phím trong Game View cùng ảnh xác nhận vẫn đang mở.
