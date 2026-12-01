# Sửa lỗi rửa bát sau nghiệm thu: kế hoạch thực hiện

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Mục tiêu:** Đưa phần rửa bát hai phiên (đang nằm chưa commit trên `ngdoanh`) về trạng thái nghiệm thu được và commit gọn. Cụ thể: sửa 2 lỗi logic, chốt 1 quyết định thiết kế, sửa 4 điểm nhỏ (tên field, lời nhắc dùng UI game, báo hết thể lực, sprite bát sạch), chạy đủ test và chơi thử theo bảng tiêu chí.

**Kiến trúc:** Không thêm hệ thống mới, mỗi lỗi chỉ sửa ở đúng lớp đang giữ trạng thái:
- Số liệu ca nằm ở `GameManager`.
- Trạng thái tráng nằm ở `BowlWash`.
- Thao tác Space nằm ở `DishWashingView`.

Tutorial gọi reset tại đúng một chỗ: `FinishOrientation()`.

**Công nghệ:** Unity 6000.3.13f1, C#, Unity Test Framework (EditMode, `Assets/Tests/Editor`, không có asmdef), Input System.

**Spec:** `C:\Users\mrdoanh\Downloads\TONG_QUAN_HAI_PHIEN_RUA_BAT.md`, mục 1–4. Plan trước đó: `docs/superpowers/plans/2026-12-01-hoan-thien-hai-phien-rua-bat.md`.

## Hiện trạng (đối chiếu ngày 02/12/2026)

- Code hai phiên chỉ có trong working tree của `ngdoanh` (HEAD `86c357e`). Có 4 file mới chưa track:
  - `Assets/Scripts/Washing/BowlWash.cs`
  - `Assets/Scripts/Interaction/CleanDishShelf.cs`
  - `Assets/Tests/Editor/BowlWashTests.cs`
  - `Assets/Tests/Editor/DishWashingPlayTests.cs`
- Không nhánh nào trên GitHub có phần này.
- Mọi dòng trong bảng mục 4 của spec đều đã có code tương ứng. Lỗi "chà khô bị chặn" ở mục 3 của spec không còn, vì `Dishwasher.Scrub()` vẫn chà được khi `SoapLeft == 0` và giới hạn sạch ở 39%.
- Chưa chạy lại test và chưa chơi thử trong Game View sau khi đọc code.

## Ràng buộc chung

- Ca thường: **120 giây**, giao đủ **10 bát**, tối đa **3 lỗi** (hỏng + vỡ). Lỗi thứ **4** thì thua.
- Tiền giao: **5**/bát đạt chuẩn, **7**/bát hoàn hảo. Phạt **3** tiền mỗi bát hỏng hoặc vỡ; tiền không xuống dưới **0**.
- Tráng hợp lệ từ **1,00 s**; hoàn hảo trong **1,00–1,20 s** (tính cả hai đầu). Bát hoàn hảo phải sạch 100%.
- Ngưỡng chấm: sạch **< 40%** là hỏng; **40% đến < 90%** cần rửa thêm; **≥ 90%** đạt chuẩn.
- Bồn giữ tối đa **4** bát sạch; một liều Q dùng cho **2** bát.
- Code, tên định danh và comment viết tiếng Anh. Chữ hiện trong game viết tiếng Việt.
- Commit chỉ đứng tên người dùng: không thêm `Co-Authored-By`, không nhắc tới Claude. Stage từng file theo đường dẫn. Không commit `CLAUDE.md`, `.claude/`, `docs/`, `Packages/*.json`.

## Trọng tâm review

1. **Học lại tutorial giữa ca.** Chọn "Chị dạy lại từ đầu đi ạ" khi ca đang chạy thì **không** được reset tiền và số đã giao. Reset chỉ chạy khi tutorial lần đầu giữ ca (`holdingShift`). Test nằm ở Task 1.
2. **Bát còn lại sau tutorial.** Bát tutorial còn trong bồn hoặc trên tay khi tutorial kết thúc vẫn phải nằm trong `BowlsToWash` và `PendingDelivery`; reset không được xoá chúng. Test nằm ở Task 1.
3. **Lỡ bấm chuột phải** sau khi đã tráng đúng nhịp thì bát vẫn hoàn hảo. Test nằm ở Task 2.
4. **Chà thêm sau khi tráng** vẫn phải xoá trạng thái tráng, kể cả khi đã đổi sang "giữ lần tráng tốt nhất". Test nằm ở Task 2.
5. **Nhấn Space hai lần trong cùng frame** chỉ được nộp một bát, kể cả khi có thêm bước cảnh báo chưa tráng. Test nằm ở Task 3.

---

### Task 1: Reset điểm ca khi tutorial lần đầu kết thúc

**Quyết định cần người dùng chốt trước khi làm.** Plan 01/12 ghi "giữ cách tính điểm của bát hướng dẫn như bát thường", nên hiện tại bát tutorial được tính vào chỉ tiêu 10, vào tiền và vào số lỗi của ca. Kế hoạch này đề xuất reset, để ca thật bắt đầu từ 0/10 và 0 lỗi. Nếu người dùng giữ cách cũ, bỏ Task 1.

**Files:**
- Sửa: `Assets/Scripts/Manager/GameManager.cs`
- Sửa: `Assets/Scripts/Tutorial/TutorialController.cs` (`FinishOrientation()`, khoảng dòng 341)
- Test: `Assets/Tests/Editor/GameplayEventsTests.cs`

**Interfaces:**
- Tạo ra: `public void ResetShiftScore()` trong `GameManager`.
  - Đặt `Money`, `DeliveredBowls`, `BrokenBowls`, `RejectedBowls` về 0, rồi phát `Changed`.
  - Giữ nguyên `BowlsToWash` và `PendingDelivery`, vì đó là bát thật vẫn còn trong quán.

- [ ] **Bước 1: Viết test lỗi**

```csharp
[Test]
public void ResetShiftScoreClearsScoreButKeepsBowlsInPlay()
{
    // Arrange: 2 spawned, 1 clean delivered, 1 rejected, 1 clean still pending, 1 broken dirty
    // (build with BowlsSpawned / BowlWashed / Deliver / BowlBroken as in the existing tests)
    int changed = 0; gm.Changed += () => changed++;
    gm.ResetShiftScore();
    Assert.That(gm.Money, Is.Zero);
    Assert.That(gm.DeliveredBowls, Is.Zero);
    Assert.That(gm.TotalMistakes, Is.Zero);
    Assert.That(gm.PendingDelivery, Is.EqualTo(pendingBefore));
    Assert.That(gm.BowlsToWash, Is.EqualTo(toWashBefore));
    Assert.That(changed, Is.EqualTo(1));
}
```

- [ ] **Bước 2: Chạy test, xác nhận đang fail.** Chạy trong Test Runner → EditMode, lọc theo `GameplayEventsTests`. Kết quả mong đợi: lỗi biên dịch vì chưa có `ResetShiftScore`.
- [ ] **Bước 3: Cài `ResetShiftScore()`** trong `GameManager`, rồi gọi nó trong `TutorialController.FinishOrientation()`. Vị trí: sau dòng `if (!holdingShift) return;`, trước `timer.Release()`. Đặt ở đó để lượt học lại giữa ca không bị reset (trọng tâm 1).
- [ ] **Bước 4: Chạy lại `GameplayEventsTests` và `TutorialStepsTests`.** Kết quả mong đợi: tất cả PASS.
- [ ] **Bước 5: Kiểm tra Play Mode.**
  - Xoá PlayerPrefs, chơi tutorial tới bước giao, rồi giao bát. Sau "ca bắt đầu", HUD hiện `Đã giao: 0`, `Lỗi: 0`, tiền `0`.
  - Nói chuyện với bà chủ, chọn học lại rồi giao một bát. Số đã giao phải **tăng**, không về 0.

### Task 2: Tráng lần sau ngắn không xoá lần tráng tốt

**Files:**
- Sửa: `Assets/Scripts/Washing/BowlWash.cs` (`Rinse(double)`)
- Test: `Assets/Tests/Editor/BowlWashTests.cs`

**Interfaces:**
- `Rinse(double duration)` giữ nguyên chữ ký, đổi quy tắc:
  - Lần tráng dưới `MinimumRinse` không đổi trạng thái gì.
  - Lần tráng hợp lệ đặt `IsRinsed = true`; `IsPerfectRinse` giữ `true` nếu bất kỳ lần hợp lệ nào nằm trong cửa sổ hoàn hảo.
  - `Scrub(...)` vẫn đặt cả hai về `false` khi vết bẩn thay đổi (trọng tâm 4). Không sửa `Scrub`.

- [ ] **Bước 1: Viết test lỗi**

```csharp
[TestCase(1.10, 0.20, WashOutcome.Perfect)]
[TestCase(1.21, 0.20, WashOutcome.Standard)]
[TestCase(1.21, 1.10, WashOutcome.Perfect)]
[TestCase(1.10, 1.30, WashOutcome.Perfect)]
public void LaterRinseNeverDowngradesEarlierRinse(double first, double second, WashOutcome expected)
{
    var bowl = new BowlWash(DirtMask.Generate(new System.Random(17), 4));
    bowl.Scrub(PlateCenter, 128f, 255, 3f, true, true);
    bowl.Rinse(first);
    bowl.Rinse(second);
    Assert.That(bowl.Score(0.9f), Is.EqualTo(expected));
}

[Test]
public void ScrubAfterRinseStillClearsRinse()
{
    var bowl = new BowlWash(DirtMask.Generate(new System.Random(17), 4));
    bowl.Scrub(PlateCenter, 20f, 255, 3f, true, true);
    bowl.Rinse(1.10);
    Assert.That(bowl.Scrub(PlateCenter + Vector2.right * 30f, 20f, 255, 3f, true, true), Is.True);
    Assert.That(bowl.IsRinsed, Is.False);
    Assert.That(bowl.IsPerfectRinse, Is.False);
}
```

- [ ] **Bước 2: Chạy `BowlWashTests`, xác nhận đang fail.** Mong đợi: case `(1.10, 0.20)` fail, ra `Rejected`. Nếu `ScrubAfterRinseStillClearsRinse` fail vì vị trí chà không còn bẩn, đổi `PlateCenter + …` sang một điểm vẫn còn bẩn trong mask seed 17.
- [ ] **Bước 3: Sửa `Rinse` theo quy tắc ở khối Interfaces.**
- [ ] **Bước 4: Chạy `BowlWashTests`.** Mong đợi: tất cả PASS, kể cả 5 case `FullyScrubbedBowlScoresAtRinseBoundaries` cũ.

### Task 3 (tuỳ chọn): Space đầu tiên khi chưa tráng chỉ cảnh báo

**Quyết định cần người dùng chốt.** Spec mục 4, dòng "Dùng xà phòng nhưng bỏ bước tráng", ghi rằng nhấn Space ngay là bát bị loại. Task này đổi hành vi đó, nên chỉ làm khi người dùng đồng ý, và phải sửa dòng tương ứng trong spec.

**Files:**
- Sửa: `Assets/Scripts/Washing/DishWashingView.cs` (`FinishBowl()`, `Refresh()`)
- Test: `Assets/Tests/Editor/DishWashingPlayTests.cs`

**Interfaces:**
- Thêm field `private BowlWash warnedUnrinsed;` vào `DishWashingView`.
- Trong `FinishBowl()`, khi `dishwasher.CurrentBowl.IsRinsed == false` và `warnedUnrinsed != CurrentBowl`:
  - Gán `warnedUnrinsed = CurrentBowl`.
  - Hiện `SetFeedback("Chưa tráng! Nhấn Space lần nữa để nộp", false)` rồi return.
  - Không gọi `SubmitCurrentBowl`.
- Lần Space tiếp theo trên cùng bát thì nộp như cũ.
- Chặn nhấn trùng `lastFinishFrame` vẫn đặt trước bước cảnh báo (trọng tâm 5).

- [ ] **Bước 1: Viết test lỗi.** Thêm test `FirstSpaceOnUnrinsedBowlOnlyWarns` vào `DishWashingPlayTests`, theo mẫu các test đang gọi `Submit.Invoke(view, null)`. Các assertion:
  - Sau lần gọi 1: `station.DirtyBowls` không đổi; `game.TotalMistakes` không đổi; `game.Money` không đổi.
  - `yield return null;` sang frame mới, gọi lần 2: `game.RejectedBowls` tăng đúng 1; `station.DirtyBowls` giảm đúng 1.
- [ ] **Bước 2: Chạy test, xác nhận fail.** Mong đợi: lần gọi đầu đã loại bát.
- [ ] **Bước 3: Cài đặt** theo khối Interfaces.
- [ ] **Bước 4: Chạy `DishWashingPlayTests`.** Mong đợi: tất cả PASS. Nếu có test cũ nộp bát chưa tráng và mong bị loại ngay, sửa test đó cho gọi Space hai lần.
- [ ] **Bước 5: Sửa spec mục 4,** dòng "Dùng xà phòng nhưng bỏ bước tráng", thành: lần Space đầu chỉ cảnh báo, lần thứ hai mới loại bát.

### Task 4: Đổi tên `allowedBrokenBowls` thành `allowedMistakes`

Field này giờ đếm cả bát hỏng lẫn bát vỡ (`GameManager.TotalMistakes`), nên tên cũ gây hiểu nhầm.

**Files:**
- Sửa: `Assets/Scripts/UI/GameOverUI.cs`

- [ ] **Bước 1: Đổi tên.** Đổi `allowedBrokenBowls` thành `allowedMistakes` ở khai báo và mọi chỗ dùng. Thêm `[FormerlySerializedAs("allowedBrokenBowls")]` (namespace `UnityEngine.Serialization`) để giá trị 3 trong scene không mất.
- [ ] **Bước 2: Kiểm tra.**
  - Console không có lỗi biên dịch.
  - Mở `GamePlay`: Inspector của `GameOverUI` hiện `Allowed Mistakes = 3`.
  - Lưu scene; `grep allowedMistakes Assets/Scenes/GamePlay.unity` ra đúng 1 dòng với giá trị 3.

### Task 5: Lời nhắc tương tác bằng uGUI thay `OnGUI`, có báo hết thể lực

Hiện tại field `interactPrompt` của `PlayerInteractor` để trống trong scene (`fileID: 0`), nên mọi lời nhắc đều do `OnGUI` vẽ (`GUI.Box`). Font và khung vì thế khác UI game. Khi hết thể lực, `Dishwasher.CanCollect` trả false nên lời nhắc F biến mất: nhấn F không có phản hồi gì.

**Files:**
- Tạo: `Assets/Scripts/Interaction/InteractPrompt.cs`
- Tạo: `Assets/Resources/InteractPromptUI.prefab` (dựng bằng script Editor, không sửa YAML tay)
- Sửa: `Assets/Scripts/Interaction/PlayerInteractor.cs`: bỏ `OnGUI()`, `DrawPrompt()` và field `interactPrompt` cùng mọi chỗ dùng.
- Sửa: `Assets/Scripts/Interaction/Dishwasher.cs`
- Test: `Assets/Tests/Editor/InteractPromptTests.cs`

**Interfaces:**
- `Dishwasher.HasStackFor(PlayerInteractor player)` → `bool`: trả `WaitingBowls > 0 && player != null && !player.HasDish`. `CanCollect` viết lại thành `HasStackFor(player) && player.CanCarry(WaitingBowls)`.
- `PlayerInteractor.PromptText(bool canCollect, bool collectBlocked, bool targetIsWasher, bool targetIsShelf, bool hasTarget)` → `string`: public static, thuần logic để test. Trả về theo thứ tự ưu tiên:
  1. `canCollect && targetIsWasher` → `"[F] Lấy bát sạch   [E] Rửa"`
  2. `canCollect` → `"[F] Lấy bát sạch"`
  3. `collectBlocked` → `"Hết sức rồi, nghỉ chút mới bê được"`
  4. `targetIsShelf` → `"[E] Giao bát sạch"`
  5. `hasTarget` → `"[E] Tương tác"`
  6. còn lại → `null`
- `InteractPrompt` (MonoBehaviour trên prefab):
  - `public static InteractPrompt Instance`: lần đầu cần thì tạo từ `Resources.Load<InteractPrompt>("InteractPromptUI")`, cùng cách `DialogueBox` đang làm.
  - `public void Show(Vector3 worldPosition, string text)`: đặt panel tại `Camera.main.WorldToScreenPoint(worldPosition)`, đổi sang toạ độ canvas bằng `RectTransformUtility.ScreenPointToLocalPointInRectangle`. Ẩn nếu điểm nằm sau camera (`z < 0`). Chỉ gán `text` khi nội dung thay đổi.
  - `public void Hide()`
- Prefab `InteractPromptUI`:
  - Canvas Screen Space Overlay, `sortingOrder = 5`: trên HUD (0), dưới màn rửa (10).
  - CanvasScaler 1280×720, Expand.
  - Con `Panel`: Image sliced `Assets/Textures/UI/Dialogue/dialogue_button.png`, `pixelsPerUnitMultiplier = 1.5625`, `raycastTarget = false`. Panel có `HorizontalLayoutGroup` (padding 14/14/6/8) và `ContentSizeFitter` (Preferred cả hai chiều) để khung co theo chữ.
  - `Label` trong Panel: TMP `LiberationSans SDF`, cỡ 20, đậm, màu trắng, không xuống dòng.
  - Tên các đối tượng con và màu theo các prefab UI đã có (`DialogueUI`, `TutorialUI`).

- [ ] **Bước 1: Viết test lỗi**

```csharp
public class InteractPromptTests
{
    [TestCase(true,  false, true,  false, true,  "[F] Lấy bát sạch   [E] Rửa")]
    [TestCase(true,  false, false, false, false, "[F] Lấy bát sạch")]
    [TestCase(false, true,  true,  false, true,  "Hết sức rồi, nghỉ chút mới bê được")]
    [TestCase(false, false, false, true,  true,  "[E] Giao bát sạch")]
    [TestCase(false, false, true,  false, true,  "[E] Tương tác")]
    [TestCase(false, false, false, false, false, null)]
    public void PromptTextFollowsPriority(bool canCollect, bool blocked, bool washer, bool shelf, bool target, string expected)
    {
        Assert.That(PlayerInteractor.PromptText(canCollect, blocked, washer, shelf, target), Is.EqualTo(expected));
    }
}
```

- [ ] **Bước 2: Chạy `InteractPromptTests`, xác nhận fail.** Mong đợi: lỗi biên dịch vì chưa có `PromptText`.
- [ ] **Bước 3: Cài `Dishwasher.HasStackFor` và `PlayerInteractor.PromptText`.** Trong `PlayerInteractor.Update()`:
  - Tìm `blockedTarget`: bồn gần nhất trong `interactRadius` có `HasStackFor(this)` mà `CanCollect(this)` false.
  - Gọi `PromptText(...)`. Nếu khác `null` thì `InteractPrompt.Instance.Show(target.transform.position + promptOffset, text)`, ngược lại `Hide()`. Target ưu tiên lần lượt `collectTarget`, `blockedTarget`, `currentTarget`.
  - `Hide()` khi `CanInteractNow()` false và trong `OnDisable()`.
- [ ] **Bước 4: Viết `InteractPrompt.cs`, rồi dựng prefab bằng script Editor** (chạy qua `unity command script eval`, theo cùng cách đã dựng `IntroUI`). Kiểm tra: `Assets/Resources/InteractPromptUI.prefab` và `.meta` tồn tại, Console không lỗi.
- [ ] **Bước 5: Chạy `InteractPromptTests` và `DishWashingPlayTests`.** Mong đợi: tất cả PASS. Nếu test nào gọi `OnGUI`, `DrawPrompt` hay field `interactPrompt` qua reflection, sửa test đó cho đọc `InteractPrompt.Instance`.
- [ ] **Bước 6: Kiểm tra trong Play Mode** (chụp màn hình từng trường hợp):
  - Đứng cạnh bàn có bát: khung kiểu game hiện "[E] Tương tác" trên đầu bàn.
  - Bồn có bát sạch và tay trống: hiện "[F] Lấy bát sạch   [E] Rửa".
  - Đang bê bát sạch cạnh kệ: hiện "[E] Giao bát sạch".
  - Đi tới khi cạn thể lực rồi đứng cạnh bồn có bát sạch: hiện "Hết sức rồi, nghỉ chút mới bê được"; hồi thể lực thì đổi lại thành "[F]".
  - Mở màn rửa, hội thoại hoặc menu tạm dừng: khung lời nhắc ẩn.
  - Không còn khung xám của `GUI.Box` ở bất kỳ đâu.

### Task 6: Sprite riêng cho chồng bát sạch đang bê

Hiện `UpdateCarriedVisual()` luôn lấy sprite từ `BowlSpritesList` (10 frame của `Assets/Textures/bowls.png`, mỗi frame 64×64 trên lưới 5×2, PPU 64). Vì vậy bát sạch và bát bẩn trên tay giống hệt nhau.

**Files:**
- Tạo: `Assets/Textures/bowls_clean.png` và `.meta` (vẽ bằng Python + Pillow từ `bowls.png`, script để trong scratchpad)
- Sửa: `Assets/Scripts/Interaction/PlayerInteractor.cs` (`UpdateCarriedVisual()`)
- Sửa: `Assets/Scenes/GamePlay.unity`: gán list mới bằng script Editor, không sửa YAML tay.
- Test: `Assets/Tests/Editor/DishWashingPlayTests.cs`

**Interfaces:**
- Thêm `[SerializeField] private List<Sprite> cleanBowlSpritesList;` vào `PlayerInteractor`. Phần tử thứ `i` là chồng `i + 1` bát sạch.
- `UpdateCarriedVisual()`: khi `HasCleanBowls` và `cleanBowlSpritesList` có đủ phần tử thì dùng list này; ngược lại dùng `BowlSpritesList` như cũ.

**Quy tắc vẽ `bowls_clean.png`:**
- Cùng kích thước 320×128 và cùng lưới 10 frame với `bowls.png`.
- Pixel màu kem của bát (R ≥ 240, G ≥ 225, B ≥ 195; các màu chính là `(248,233,202)` và `(252,239,211)`) đổi sang trắng lạnh `(236,246,255)`. Giữ nguyên độ sáng tương đối giữa các sắc kem để không mất khối.
- Viền tối (`(15,14,18)`, `(19,18,22)`…) giữ nguyên.
- Mỗi frame thêm một dấu lấp lánh hình chữ thập 3×3: tâm `(255,255,255)`, 4 cánh `(170,220,255)`. Đặt ở góc trên bên phải của vùng có pixel trong frame, cách mép 2 px.
- Import giống `bowls.png`: Sprite Multiple, PPU 64, Point, không nén, không mipmap. 10 rect cùng vị trí và cùng pivot, tên `bowls_clean_0` … `bowls_clean_9`. Chép rect bằng script Editor đọc từ importer của `bowls.png`.

- [ ] **Bước 1: Viết test lỗi.** Thêm `CarryingCleanStackShowsCleanSprite` vào `DishWashingPlayTests`:
  - Đưa 2 bát sạch vào tay bằng `player.TryCarryCleanBowls(new[] { BowlQuality.Standard, BowlQuality.Perfect })`.
  - `yield return null;`
  - Lấy `SpriteRenderer` của `carriedDishVisual` qua reflection; assert `sprite.name` bằng `"bowls_clean_1"`.
- [ ] **Bước 2: Chạy test, xác nhận fail.** Mong đợi: tên sprite là `bowls_1`.
- [ ] **Bước 3: Vẽ `bowls_clean.png` theo quy tắc trên.** Kiểm tra: mở ảnh phóng to 8 lần, so cạnh `bowls.png`; 10 frame thẳng hàng, viền tối không đổi, mỗi frame có đúng một dấu lấp lánh.
- [ ] **Bước 4: Import, chép rect, rồi gán `cleanBowlSpritesList`** (10 sprite theo thứ tự) cho `PlayerInteractor` trong `GamePlay`, sau đó lưu scene.
- [ ] **Bước 5: Sửa `UpdateCarriedVisual()`** theo khối Interfaces.
- [ ] **Bước 6: Chạy `DishWashingPlayTests`.** Mong đợi: tất cả PASS.
- [ ] **Bước 7: Kiểm tra trong Play Mode** (chụp màn hình): nhấn F lấy 4 bát sạch thì chồng trên tay trắng xanh và có lấp lánh; giao xong rồi nhặt bát bẩn thì sprite quay về màu kem. Bát sạch rơi vỡ khi đang bê vẫn chạy hiệu ứng vỡ như cũ.

### Task 7: Chạy toàn bộ test và chơi thử theo bảng tiêu chí

- [ ] **Bước 1: Mở Unity và kiểm tra biên dịch.** Mong đợi: Console không có lỗi `error CS`.
- [ ] **Bước 2: Chạy toàn bộ test EditMode.** Gồm `BowlWashTests`, `GameplayEventsTests`, `DishWashingPlayTests`, `InteractPromptTests`, `TutorialStepsTests`, `DialogueContentTests` và các test cũ. Mong đợi: tất cả PASS, 0 fail.
- [ ] **Bước 3: Chơi thử bằng chuột và bàn phím thật trong Game View.** Mỗi dòng ghi đạt hoặc không đạt kèm ảnh chụp nếu lệch:
  - [ ] 0 xà phòng, bỏ qua Q:
    - Kéo chuột trái thì vết bẩn đổi theo nét chà.
    - Thả chuột phải ở 1,10 s vẫn tráng được.
    - Nhấn Space thì +1 lỗi và trừ 3 tiền.
  - [ ] Xịt Q một lần rồi chà liên tiếp 3 bát: số xà phòng trên màn rửa đi 2 → 1 → 0. Bát thứ 3 chà khô vẫn được.
  - [ ] Thả vòi ở 0,99 / 1,00 / 1,20 / 1,21 s: thanh tráng, tiếng báo và chữ nhắc khớp kết quả.
  - [ ] Chà thêm sau khi tráng: hiện "Chà thêm rồi, tráng lại nhé!".
  - [ ] Đóng rồi mở lại bồn giữa chừng: vẫn đúng bát, đúng vết bẩn và xà phòng; không tăng lỗi.
  - [ ] Cất đủ 4 bát:
    - Màn rửa tự đóng, có lời nhắc F.
    - Bát thứ 5 chờ trong bồn.
    - Nhấn F lấy cả chồng, nhấn E tại kệ thì số đã giao +4 và tiền đúng (2 thường + 2 hoàn hảo = 24).
  - [ ] 2 hỏng + 1 vỡ thì ca tiếp tục; thêm 1 lỗi thì hiện bảng thua với 4 lỗi.
  - [ ] Giao bát thứ 10 trong giờ thì hiện bảng thắng 10/10. Lượt khác để hết giờ khi còn 1 bát chờ giao thì hiện bảng thua 9/10.
  - [ ] Tutorial lần đầu: mũi tên chỉ kệ khi đang bê bát sạch; sau tutorial HUD về 0 (nếu đã làm Task 1).
  - [ ] Sổ tay và lời bà chủ ở bước Q, thả vòi, F và E khớp thao tác thật.
  - [ ] Lời nhắc tương tác dùng khung và font của game; lúc hết thể lực có dòng báo (Task 5).
  - [ ] Chồng bát sạch trên tay khác hẳn bát bẩn (Task 6).
  - [ ] Bảng kết quả ca ghi số lỗi trên `allowedMistakes` (Task 4).

### Task 8: Cập nhật tài liệu và commit

**Files:**
- Sửa: `C:\Users\mrdoanh\Downloads\TONG_QUAN_HAI_PHIEN_RUA_BAT.md`. Viết lại mục 2 và câu mở đầu: phiên 1 đã có kệ, F, chồng chờ giao 4 bát và trả tiền khi giao. Xoá đoạn "chưa có trên develop" khỏi mục Bàn giao.
- Sửa: `DISH_WASHING.md`, `TUTORIAL.md`, nếu Task 1–6 đổi hành vi người chơi thấy.

- [ ] **Bước 1: Cập nhật tài liệu** như trên.
- [ ] **Bước 2: Chạy `git status` và chọn file.** **Không** stage các file sau (Unity tự sinh, không thuộc tính năng):
  - `Assets/TextMesh Pro/**/*.asset`
  - `ProjectSettings/ProjectSettings.asset` (chỉ bỏ define `SENTIS_ANALYTICS_ENABLED`)
  - `ProjectSettings/EditorBuildSettings.asset` (chỉ khác dấu xuống dòng)
  - `ProjectSettings/Packages/`
  - `docs/`
- [ ] **Bước 3: Commit, chỉ khi người dùng yêu cầu.** Stage theo đường dẫn:

```bash
git add Assets/Scripts/Washing/BowlWash.cs Assets/Scripts/Washing/BowlWash.cs.meta \
  Assets/Scripts/Interaction/CleanDishShelf.cs Assets/Scripts/Interaction/CleanDishShelf.cs.meta \
  Assets/Tests/Editor/BowlWashTests.cs Assets/Tests/Editor/BowlWashTests.cs.meta \
  Assets/Tests/Editor/DishWashingPlayTests.cs Assets/Tests/Editor/DishWashingPlayTests.cs.meta \
  Assets/Tests/Editor/InteractPromptTests.cs Assets/Tests/Editor/InteractPromptTests.cs.meta \
  Assets/Scripts/Interaction/InteractPrompt.cs Assets/Scripts/Interaction/InteractPrompt.cs.meta \
  Assets/Resources/InteractPromptUI.prefab Assets/Resources/InteractPromptUI.prefab.meta \
  Assets/Textures/bowls_clean.png Assets/Textures/bowls_clean.png.meta \
  Assets/Data/OwnerDialogue.asset Assets/Dish_Rushing.inputactions \
  Assets/Resources/DishWashingUI.prefab Assets/Resources/TutorialBook.prefab Assets/Scenes/GamePlay.unity \
  Assets/Scripts/CountDownTime.cs Assets/Scripts/DishWashingMode.cs Assets/Scripts/HudStats.cs Assets/Scripts/Player.cs \
  Assets/Scripts/Interaction/DishPickup.cs Assets/Scripts/Interaction/Dishwasher.cs Assets/Scripts/Interaction/PlayerInteractor.cs \
  Assets/Scripts/Manager/GameManager.cs Assets/Scripts/Owner/OwnerDialogueSO.cs \
  Assets/Scripts/Tutorial/TutorialController.cs Assets/Scripts/Tutorial/TutorialSteps.cs \
  Assets/Scripts/UI/GameOverUI.cs Assets/Scripts/Washing/DirtMask.cs Assets/Scripts/Washing/DishWashingView.cs \
  Assets/Tests/Editor/DialogueContentTests.cs Assets/Tests/Editor/GameplayEventsTests.cs Assets/Tests/Editor/TutorialStepsTests.cs \
  DISH_WASHING.md TUTORIAL.md
git commit -m "Complete dish washing: soap, rinse timing, clean stack pickup and shelf delivery"
```

- [ ] **Bước 4: Kiểm tra sau commit.** `git status` chỉ còn lại các file đã loại ở Bước 2. `git log -1` không có dòng `Co-Authored-By`.
