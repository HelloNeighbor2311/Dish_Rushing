# NPC bà chủ quán + Tutorial ca đầu — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Đặt bà chủ quán đứng ở quầy thu ngân, nói chuyện được bằng E, phản ứng bằng bong bóng thoại theo tình huống, và dẫn một tutorial 7 bước ở lần chơi đầu; đồng hồ ca, sinh bát và sinh khách chỉ chạy sau khi tutorial xong hoặc bị bỏ qua.

**Architecture:** Logic thuần C# (con trỏ hội thoại, bộ hẹn giờ câu thoại, máy trạng thái tutorial, toán mũi tên mép màn hình) tách khỏi MonoBehaviour để test EditMode. Giao diện thoại và tutorial là prefab uGUI trong `Assets/Resources/`, nạp bằng `Resources.Load` giống `DishWashingUI`, để scene `GamePlay` chỉ thêm 2 prefab instance. Tutorial nghe event gameplay mới thêm vào `GameManager`, `PlayerInteractor`, `Dishwasher`, và giữ/thả đồng hồ cùng các spawner qua cặp `Hold()` / `Release()`.

**Tech Stack:** Unity 6000.3.13f1, URP 2D, C#, Input System 1.19 (`GameInput`, `InputModeManager`), uGUI + TextMesh Pro, Unity Test Framework 1.6.0 (EditMode), Unity CLI (`unity command script eval`, `capture screenshot`) để kiểm tra Play Mode.

**Spec:** `../Nhom3_Tai_lieu_thiet_ke.docx` (Phần 3 Nhân vật, Phần 4 Interaction mechanic, Phần 5 màn Hell, Phần 8.3 Phạm vi tối thiểu, sơ đồ Game Flow) cùng các quyết định mặc định đã chốt trong phiên làm việc ngày 2026-11-24.

## Global Constraints

- Unity **6000.3.13f1**; không thêm package mới.
- Không sửa tay YAML `.unity` / `.prefab` / `.asset` / `.anim` / `.controller`; mọi thay đổi scene/prefab làm trong Editor hoặc qua `unity command script eval`.
- Không xoá hay tạo lại file `.meta`; mỗi MonoBehaviour một file, tên file = tên class.
- Chữ hiển thị tiếng Việt, code/identifier/comment tiếng Anh. Font: `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset` (font HUD đang dùng).
- Art pixel: Filter Mode **Point**, Compression **None**, Mip Maps **Off**. Sprite bà chủ: Sprite Mode Multiple, **PPU 16** (giống Vanh), lưới **32×32**, pivot **(0.5, 0.125)**; Idle **5 FPS**, loop.
- Tutorial chỉ hiện khi `PlayerPrefs` key **`DishRushing.TutorialDone`** chưa bằng 1.
- Thanh nộ **không** làm trong plan này. Bà chủ **không** phát phần thưởng (đó là chú bếp trưởng).
- Git: chỉ commit khi người dùng bảo; stage từng file theo đường dẫn; **không** dòng `Co-Authored-By`; không commit `CLAUDE.md`, `.claude/`, `Packages/*.json`, `LiberationSans SDF - Fallback.asset`, `ProjectSettings/Packages/com.unity.pipeline/`.

## Review Focus

1. **Một lần nhấn E bị tính hai lần**: E mở hộp thoại (map Player → `Interact`) rồi ngay frame đó map chuyển sang UI, nơi E là `Submit` → câu đầu bị bỏ qua. Mong đợi: câu đầu luôn hiện. Test: `DialogueCursor_IgnoresPressOnOpeningFrame` (Task 3).
2. **Bát tutorial biến mất** (rơi vỡ vì hết thể lực, hoặc người chơi đổ nó đi) trước khi bước "Nhặt bát" xong. Mong đợi: tutorial sinh chồng mới, không kẹt. Kiểm tra Play Mode ở Task 6, bước 6.
3. **Bỏ qua tutorial khi đang ở màn rửa hoặc đang mở hộp thoại.** Mong đợi: hộp thoại đóng, điều khiển trả về đúng chế độ trước đó, ca bắt đầu đúng một lần. Test: `TutorialSteps_SkipFromAnyStepFinishesOnce` (Task 5) + Play Mode Task 6.
4. **Tạm dừng (Esc) giữa lúc chữ đang chạy hoặc giữa bước có hẹn giờ.** Mong đợi: chữ và hẹn giờ đứng yên, Tiếp tục thì chạy tiếp. Kiểm tra Play Mode ở Task 3 và Task 6.
5. **Bà chủ nói dồn dập** khi nhiều event xảy ra cùng lúc (vỡ 3 bát một lúc, bát bẩn liên tiếp). Mong đợi: tối đa 1 câu mỗi 6 giây, ưu tiên câu quan trọng. Test: `BarkScheduler_RespectsGlobalCooldown`, `BarkScheduler_PicksHighestPriority` (Task 4).

---

## File Structure

| File | Trách nhiệm |
|---|---|
| `Assets/Scripts/Manager/GameManager.cs` (sửa) | Thêm event `BowlWashedEvent(bool clean)`, `BowlBrokenEvent(int count)`. |
| `Assets/Scripts/Interaction/PlayerInteractor.cs` (sửa) | Thêm event `DishPicked(DishPickup)`. |
| `Assets/Scripts/CountDownTime.cs` (sửa) | `Hold()`, `Release()`, `TimeRemaining`. |
| `Assets/Scripts/BowlSpawn.cs` (sửa) | `Hold()`, `Release()`, `SpawnNow() : DishPickup`. |
| `Assets/Scripts/CustomerSpawner.cs` (sửa) | `Hold()`, `Release()`. |
| `Assets/Scripts/Dialogue/DialogueLine.cs` (mới) | Struct dữ liệu một câu thoại. |
| `Assets/Scripts/Dialogue/DialogueCursor.cs` (mới) | Logic thuần: hiện chữ dần, xử lý lần bấm. |
| `Assets/Scripts/Dialogue/DialogueBox.cs` (mới) | MonoBehaviour hộp thoại + lựa chọn, khoá điều khiển. |
| `Assets/Resources/DialogueUI.prefab` (mới) | Giao diện hộp thoại. |
| `Assets/Scripts/Owner/OwnerDialogueSO.cs` (mới) | ScriptableObject chứa toàn bộ lời thoại bà chủ. |
| `Assets/Data/OwnerDialogue.asset` (mới) | Dữ liệu lời thoại (nhóm sửa câu chữ ở đây). |
| `Assets/Scripts/Owner/BarkScheduler.cs` (mới) | Logic thuần: thời gian chờ + ưu tiên câu phản ứng. |
| `Assets/Scripts/Owner/SpeechBubble.cs` (mới) | Bong bóng thoại trên đầu. |
| `Assets/Scripts/Owner/OwnerNpc.cs` (mới) | IInteractable; nói chuyện, nghe event, gọi bong bóng. |
| `Assets/Prefabs/Owner.prefab`, `Assets/Animation/Owner/*` (mới) | Bà chủ: sprite, Animator Idle, collider, sắp lớp. |
| `Assets/Textures/Owner/*.png` (mới) | 3 dải Idle Front/Back/Side của bà chủ. |
| `Assets/Textures/UI/Dialogue/*.png` (mới) | Khung thoại, bong bóng, mũi tên, nút (pixel art sinh bằng script). |
| `Assets/Scripts/Tutorial/TutorialSteps.cs` (mới) | Logic thuần: máy trạng thái 7 bước. |
| `Assets/Scripts/Tutorial/TutorialProgress.cs` (mới) | Đọc/ghi `PlayerPrefs`. |
| `Assets/Scripts/Tutorial/EdgePointerMath.cs` (mới) | Logic thuần: vị trí/góc mũi tên mép màn hình. |
| `Assets/Scripts/Tutorial/TutorialPointer.cs` (mới) | Mũi tên trên vật + mép màn hình. |
| `Assets/Scripts/Tutorial/TutorialController.cs` (mới) | Điều phối tutorial trong scene. |
| `Assets/Resources/TutorialUI.prefab`, `Assets/Prefabs/Tutorial.prefab` (mới) | Khung mục tiêu + nút Bỏ qua; instance điều phối trong scene. |
| `Assets/Tests/Editor/*.cs` (mới) | Test EditMode (thư mục `Editor`, không asmdef → vào `Assembly-CSharp-Editor`, thấy được code game). |
| `TUTORIAL.md` (mới) | Tài liệu cho nhóm: luật, chỉnh lời thoại, chỉnh thông số. |

**Cách chạy test EditMode:** Unity → Window → General → Test Runner → EditMode → Run All. Khi Unity đóng: `unity test "<project>" --mode EditMode`. Mọi bước "Run test" bên dưới dùng cách này; "PASS" = tất cả test nêu tên chuyển xanh, Console 0 lỗi.

**Cách kiểm tra Play Mode bằng CLI** (khi Unity mở): trước mỗi lần Play chạy `unity command editor set_auto_tick` và `unity command editor.playmode set_run_in_background`; đọc trạng thái bằng `unity command script eval`; chụp bằng `UnityEngine.ScreenCapture.CaptureScreenshot(path)` (chụp được cả UI overlay). Sau khi xong: `editor.playmode stop`, tắt lại hai thiết lập trên.

---

### Task 0: Nền — biên dịch bản mới pull

**Files:** không sửa.

- [ ] **Step 1:** Mở project bằng Unity 6000.3.13f1 (`unity open <project>`), chờ `unity status --until-ready`.
- [ ] **Step 2:** `unity command console status` → Expected: `compilationFailed: false`, `consoleErrors: 0`.
- [ ] **Step 3:** Play Mode qua CLI: chờ ≥3 chồng bát sinh ra, gọi `DishPickup.Interact` rồi `Dishwasher.Interact` → Expected: `DishWashingMode.IsOpen == true`, Console 0 lỗi. Dừng Play.

---

### Task 1: Event gameplay + giữ/thả đồng hồ và spawner

**Files:**
- Modify: `Assets/Scripts/Manager/GameManager.cs` (`BowlWashed`, `BowlBroken`)
- Modify: `Assets/Scripts/Interaction/PlayerInteractor.cs` (`AddDish`)
- Modify: `Assets/Scripts/CountDownTime.cs`
- Modify: `Assets/Scripts/BowlSpawn.cs`
- Modify: `Assets/Scripts/CustomerSpawner.cs`
- Test: `Assets/Tests/Editor/GameplayEventsTests.cs`

**Interfaces:**
- Produces:
  - `GameManager.event Action<bool> BowlWashedEvent` — phát trong `BowlWashed(bool clean)` sau khi cập nhật tiền, tham số = `clean`.
  - `GameManager.event Action<int> BowlBrokenEvent` — phát trong `BowlBroken(int count)` khi `count > 0`, tham số = `count`.
  - `PlayerInteractor.event Action<DishPickup> DishPicked` — phát trong `AddDish` khi bát thực sự được thêm.
  - `CountDownTime.Hold()`, `CountDownTime.Release()`, `float CountDownTime.TimeRemaining { get; }`.
  - `BowlSpawn.Hold()`, `BowlSpawn.Release()`, `DishPickup BowlSpawn.SpawnNow()` (trả `null` khi hết vị trí).
  - `CustomerSpawner.Hold()`, `CustomerSpawner.Release()`.
- Quy ước Hold/Release: mặc định **không giữ**; `Hold()` phải gọi trước `Start()` của component (tutorial gọi trong `Awake`). Khi đang giữ, đồng hồ không trừ giờ; spawner không vào vòng sinh. `Release()` gọi nhiều lần chỉ có tác dụng lần đầu.

- [ ] **Step 1: Write the failing tests** trong `GameplayEventsTests.cs`:

```csharp
[Test] public void BowlWashed_RaisesEventWithCleanFlag()
{
    var gm = new GameObject().AddComponent<GameManager>();
    bool? got = null; gm.BowlWashedEvent += c => got = c;
    gm.BowlWashed(true);
    Assert.AreEqual(true, got);
    gm.BowlWashed(false);
    Assert.AreEqual(false, got);
}

[Test] public void BowlBroken_RaisesEventWithCount_AndSkipsZero()
{
    var gm = new GameObject().AddComponent<GameManager>();
    int calls = 0, last = 0; gm.BowlBrokenEvent += n => { calls++; last = n; };
    gm.BowlBroken(0);
    gm.BowlBroken(3);
    Assert.AreEqual(1, calls);
    Assert.AreEqual(3, last);
}
```

- [ ] **Step 2: Run tests** → Expected: FAIL (biên dịch lỗi: `BowlWashedEvent` không tồn tại).
- [ ] **Step 3: Implement** hai event trong `GameManager` và `DishPicked` trong `PlayerInteractor.AddDish` (phát sau `UpdateCarriedVisual()`, chỉ khi không `return` sớm).
- [ ] **Step 4: Implement** `Hold/Release/TimeRemaining` trong `CountDownTime` (cờ `held`; `Update` thoát sớm khi `held`); `Hold/Release/SpawnNow` trong `BowlSpawn` (`Start` chỉ chạy coroutine khi không giữ, `Release` mới chạy; `SpawnNow` dùng lại `SpawnBowlAtPos` và trả `DishPickup` vừa tạo); `Hold/Release` trong `CustomerSpawner` (vòng `while(true)` chờ `!held` trước lần sinh đầu).
- [ ] **Step 5: Run tests** → Expected: PASS, Console 0 lỗi.
- [ ] **Step 6: Play Mode CLI** → không gọi Hold: đồng hồ trừ giờ và bát sinh như cũ (`TimeRemaining` giảm, số `DishPickup` tăng sau 6 giây). Dừng Play.
- [ ] **Step 7: Commit** (khi người dùng bảo): `git add` 5 file script + test + `.meta`; message `Add gameplay events and hold/release for shift timer and spawners`.

---

### Task 2: Art + prefab bà chủ đứng ở quầy

**Files:**
- Create: `Assets/Textures/Owner/BaChuQuan_Idle_Front.png`, `_Idle_Back.png`, `_Idle_Side.png` (chép từ `../DishRushing_Characters/Sprites/BaChuQuan/`)
- Create: `Assets/Animation/Owner/Idle_Front.anim`, `Assets/Animation/Owner/Owner.controller`
- Create: `Assets/Prefabs/Owner.prefab`
- Modify (scene): `Assets/Scenes/GamePlay.unity` — thêm 1 instance `Owner`

**Interfaces:**
- Produces: prefab `Owner` có cấu trúc: root `Owner` (layer **Interactable**; `Rigidbody2D` Kinematic; `CircleCollider2D` chân, radius **0.22**, offset **(0, −0.77)**, không trigger; `BoxCollider2D` **trigger** phủ phía trước quầy để người chơi với tới; `SortingGroup` + `CharacterDepthSort`); con `Sprite` (`SpriteRenderer` sorting layer **Player**, `Animator` dùng `Owner.controller`); con `Bubble` (chỗ gắn `SpeechBubble` ở Task 4).

- [ ] **Step 1:** Chép 3 PNG Idle; import theo Global Constraints (Multiple, PPU 16, Point, None, lưới 32×32, pivot 0.5/0.125). Kiểm tra: mỗi file có đúng **5** sprite `_0`…`_4`.
- [ ] **Step 2:** Tạo `Idle_Front.anim` (5 sprite, 5 FPS, loop) và `Owner.controller` với một state mặc định `Idle_Front`.
- [ ] **Step 3:** Tạo prefab `Owner` theo Interfaces. Kích thước trigger `BoxCollider2D` chọn sao cho từ ô sàn trống trước quầy, khoảng cách `ClosestPoint` tới chân người chơi ≤ **1.2**.
- [ ] **Step 4:** Đặt instance phía sau quầy thu ngân. Quầy nằm ở tile Walk_Behind (−7,3) và (−6,3), tức tâm thế giới ≈ (−8.45, 4.55) và (−7.15, 4.55); điểm khởi đầu đề xuất **(−7.8, 5.7)**, chỉnh theo hình chụp. Lưu scene.
- [ ] **Step 5: Kiểm tra Play Mode:** chụp màn hình khu quầy → bà chủ đứng thở (frame đổi giữa 2 lần chụp cách 0.5 s), vẽ đúng lớp (mặt quầy không che mặt bà, Vanh đi phía trước thì che bà). Dò khoảng cách như các bài test nhặt bát trước: tìm điểm đứng gần nhất không bị chặn trước quầy → Expected: trigger của `Owner` nằm trong `FindNearest` (sau Task 4, khi đã có `OwnerNpc`, kiểm lại bằng `FindNearest` trả về `OwnerNpc`). Vanh không đi xuyên qua bà.
- [ ] **Step 6: Commit** (khi người dùng bảo): textures + `.meta`, animation, prefab, scene; message `Add shop owner NPC standing at the cashier`.

---

### Task 3: Hộp thoại (DialogueBox) + dữ liệu lời thoại

**Files:**
- Create: `Assets/Scripts/Dialogue/DialogueLine.cs`, `DialogueCursor.cs`, `DialogueBox.cs`
- Create: `Assets/Scripts/Owner/OwnerDialogueSO.cs`, `Assets/Data/OwnerDialogue.asset`
- Create: `Assets/Textures/UI/Dialogue/dialogue_frame.png`, `dialogue_button.png` (+ script sinh art trong scratchpad, như `make_wash_art.py`)
- Create: `Assets/Resources/DialogueUI.prefab`
- Test: `Assets/Tests/Editor/DialogueCursorTests.cs`

**Interfaces:**
- Produces:
  - `[Serializable] public struct DialogueLine { public string speaker; public Sprite portrait; [TextArea] public string text; }`
  - `public sealed class DialogueCursor` (thuần C#): `DialogueCursor(int lineCount, float charsPerSecond)`, `int Index`, `int VisibleChars(int lineLength)`, `void Tick(float seconds)`, `PressResult Press(int lineLength, int frame)`, `void Open(int frame)`; `enum PressResult { Ignored, RevealedAll, Next, Finished }`.
  - `public sealed class DialogueBox : MonoBehaviour`: `static bool IsOpen`, `static void Show(DialogueLine[] lines, Action onFinished = null)`, `static void ShowChoice(DialogueLine prompt, string[] options, Action<int> onChosen)`, `static void Close()`.
  - `[CreateAssetMenu] public sealed class OwnerDialogueSO : ScriptableObject` với các mảng `DialogueLine[] welcome, startShift`; `string[] tips, barkBroken, barkDirty, barkPileUp, barkTimeLow, barkCleanStreak`; `string[] stepObjectives` (7 phần tử, khớp thứ tự `TutorialStep` ở Task 5); `string talkPrompt = "Cần gì nói chị nghe."`; `string[] talkOptions = { "Cho em xin mẹo", "Nghe lại hướng dẫn" }`.
- Hành vi `DialogueCursor`: lần `Press` ở cùng `frame` với `Open` → `Ignored`; chữ chưa hiện hết → `RevealedAll`; đã hết, còn câu → `Next` (sang câu mới, reset đếm chữ); câu cuối → `Finished`. `charsPerSecond` mặc định **40**.
- Hành vi `DialogueBox`: nạp `Resources.Load<DialogueBox>("DialogueUI")` lần đầu; khi mở gọi `InputModeManager.instance.EnterUIMode()` và nhớ chế độ trước, khi đóng trả lại đúng chế độ đó; nhận bấm từ **E, Space, Enter, chuột trái**; dùng `Time.deltaTime` (đứng yên khi tạm dừng); canvas `sortingOrder` **20** (trên màn rửa = 10); nút lựa chọn có `Navigation.Mode.None`; khung thoại chiếm dải dưới màn hình 1280×720 (cao ~200), ảnh chân dung bên trái (frame `Idle_Front_0` của bà chủ, `preserveAspect`).

- [ ] **Step 1: Write the failing tests:**

```csharp
[Test] public void DialogueCursor_IgnoresPressOnOpeningFrame()
{ var c = new DialogueCursor(2, 40); c.Open(frame: 10);
  Assert.AreEqual(PressResult.Ignored, c.Press(lineLength: 20, frame: 10)); }

[Test] public void DialogueCursor_FirstPressRevealsSecondAdvances()
{ var c = new DialogueCursor(2, 40); c.Open(0); c.Tick(0.1f);           // 4 ký tự
  Assert.AreEqual(4, c.VisibleChars(20));
  Assert.AreEqual(PressResult.RevealedAll, c.Press(20, 1));
  Assert.AreEqual(20, c.VisibleChars(20));
  Assert.AreEqual(PressResult.Next, c.Press(20, 2));
  Assert.AreEqual(1, c.Index); Assert.AreEqual(0, c.VisibleChars(20)); }

[Test] public void DialogueCursor_LastLineFinishes()
{ var c = new DialogueCursor(1, 40); c.Open(0); c.Tick(5f);
  Assert.AreEqual(PressResult.Finished, c.Press(20, 1)); }

[Test] public void DialogueCursor_ZeroTickRevealsNothing()
{ var c = new DialogueCursor(1, 40); c.Open(0); c.Tick(0f);
  Assert.AreEqual(0, c.VisibleChars(20)); }
```

- [ ] **Step 2: Run tests** → Expected: FAIL (thiếu `DialogueCursor`).
- [ ] **Step 3: Implement** `DialogueLine`, `DialogueCursor`.
- [ ] **Step 4: Run tests** → Expected: PASS.
- [ ] **Step 5:** Sinh art `dialogue_frame.png` (9-slice, viền gỗ/kem cùng tông màn rửa) và `dialogue_button.png`, import Point/None/9-slice.
- [ ] **Step 6: Implement** `DialogueBox`, dựng `DialogueUI.prefab` (Screen Space Overlay, CanvasScaler 1280×720 Expand, chân dung, tên, chữ, gợi ý "E / Space ▶", vùng 2 nút lựa chọn ẩn mặc định).
- [ ] **Step 7: Implement** `OwnerDialogueSO`, tạo `Assets/Data/OwnerDialogue.asset` với lời thoại nháp (danh sách ở cuối plan).
- [ ] **Step 8: Kiểm tra Play Mode:** gọi `DialogueBox.Show(welcome)` → chụp hình (chữ hiện dần, tiếng Việt đủ dấu); giả lập `Press` liên tục qua eval → câu đầu không bị bỏ; trong lúc mở `Player` đứng yên dù `GameInput.moveInput` khác 0; gọi `GameManager.PauseGame()` giữa câu → `VisibleChars` không đổi sau 1 s; `UnPauseGame()` → chạy tiếp; đóng → `InputModeManager.IsUIMode` trở về giá trị trước khi mở. `ShowChoice` → bấm nút 2 → callback nhận `1`.
- [ ] **Step 9: Commit** (khi người dùng bảo): message `Add dialogue box and owner dialogue data`.

---

### Task 4: OwnerNpc — nói chuyện bằng E + bong bóng phản ứng

**Files:**
- Create: `Assets/Scripts/Owner/BarkScheduler.cs`, `SpeechBubble.cs`, `OwnerNpc.cs`
- Create: `Assets/Textures/UI/Dialogue/speech_bubble.png` (9-slice, có đuôi)
- Modify: `Assets/Prefabs/Owner.prefab` (gắn `OwnerNpc`, `SpeechBubble` ở con `Bubble`)
- Test: `Assets/Tests/Editor/BarkSchedulerTests.cs`

**Interfaces:**
- Consumes: `DialogueBox.Show/ShowChoice/IsOpen` (Task 3), `OwnerDialogueSO` (Task 3), `GameManager.BowlWashedEvent/BowlBrokenEvent/Changed/BowlsToWash` (Task 1), `CountDownTime.TimeRemaining` (Task 1).
- Produces:
  - `public enum BarkKind { Broken = 0, Dirty = 1, PileUp = 2, TimeLow = 3, CleanStreak = 4 }` (số nhỏ = ưu tiên cao).
  - `public sealed class BarkScheduler` (thuần C#): `BarkScheduler(float globalCooldown, float perKindCooldown)`, `void Request(BarkKind kind)`, `bool TryTake(float now, out BarkKind kind)`. Mặc định **6 s** chung, **15 s** mỗi loại. Các yêu cầu đến khi đang chờ được giữ lại; khi hết chờ lấy loại ưu tiên cao nhất rồi xoá hàng đợi.
  - `public sealed class SpeechBubble : MonoBehaviour`: `void Say(string text, float seconds = 3f)`; world-space TextMeshPro + bong bóng, sorting layer **Walk_Behind** order **20** (không bị mặt bàn che).
  - `public sealed class OwnerNpc : MonoBehaviour, IInteractable`: `bool Silenced { get; set; }` (tutorial bật khi đang chạy), `event Action ReplayTutorialRequested`.
- Luật kích hoạt câu phản ứng: `BowlBrokenEvent` → Broken; `BowlWashedEvent(false)` → Dirty; `BowlWashedEvent(true)` 3 lần liên tiếp → CleanStreak (đếm reset khi có bát bẩn hoặc vỡ); `Changed` với `BowlsToWash ≥ 12` → PileUp; `TimeRemaining ≤ 20` lần đầu → TimeLow. Khi `Silenced`, `DialogueBox.IsOpen` hoặc `DishWashingMode.IsOpen` thì **không gọi `TryTake`** (bong bóng nằm trong thế giới, màn rửa sẽ che mất); yêu cầu vẫn nằm trong hàng đợi và được nói khi các điều kiện này hết.
- Nói chuyện E: `CanInteract` = `!DialogueBox.IsOpen && !Silenced`; `Interact` → `ShowChoice(talkPrompt, talkOptions)`; lựa chọn 0 → `Show` một câu từ `tips` (xoay vòng theo thứ tự); lựa chọn 1 → phát `ReplayTutorialRequested`.

- [ ] **Step 1: Write the failing tests:**

```csharp
[Test] public void BarkScheduler_RespectsGlobalCooldown()
{ var s = new BarkScheduler(6, 15);
  s.Request(BarkKind.Dirty); Assert.IsTrue(s.TryTake(0, out _));
  s.Request(BarkKind.Broken); Assert.IsFalse(s.TryTake(5.9f, out _));
  Assert.IsTrue(s.TryTake(6f, out var k)); Assert.AreEqual(BarkKind.Broken, k); }

[Test] public void BarkScheduler_PicksHighestPriority()
{ var s = new BarkScheduler(6, 15);
  s.Request(BarkKind.CleanStreak); s.Request(BarkKind.Broken); s.Request(BarkKind.Dirty);
  Assert.IsTrue(s.TryTake(0, out var k)); Assert.AreEqual(BarkKind.Broken, k);
  Assert.IsFalse(s.TryTake(100, out _)); }        // hàng đợi đã xoá

[Test] public void BarkScheduler_RespectsPerKindCooldown()
{ var s = new BarkScheduler(6, 15);
  s.Request(BarkKind.Dirty); s.TryTake(0, out _);
  s.Request(BarkKind.Dirty); Assert.IsFalse(s.TryTake(10, out _));
  Assert.IsTrue(s.TryTake(15, out _)); }

[Test] public void BarkScheduler_NothingRequestedNothingTaken()
{ Assert.IsFalse(new BarkScheduler(6, 15).TryTake(0, out _)); }
```

- [ ] **Step 2: Run tests** → Expected: FAIL.
- [ ] **Step 3: Implement** `BarkScheduler`. **Step 4: Run tests** → PASS.
- [ ] **Step 5:** Sinh `speech_bubble.png`; **implement** `SpeechBubble`, `OwnerNpc`; gắn vào prefab `Owner` (tham chiếu `OwnerDialogue.asset`, `CountDownTime` tìm bằng `FindFirstObjectByType` trong `Start`).
- [ ] **Step 6: Kiểm tra Play Mode:** đứng trước quầy, `FindNearest` trả về `OwnerNpc`; `Interact` → hộp thoại có 2 lựa chọn; chọn "Cho em xin mẹo" 3 lần → 3 mẹo khác nhau theo thứ tự. Gọi `GameManager.BowlBroken(3)` → bong bóng "vỡ" hiện, chụp hình; ngay sau đó `BowlWashed(false)` → không có câu mới trong 6 s, sau 6 s câu "bẩn" xuất hiện. `BowlWashed(true)` ×3 → câu khen. Console 0 lỗi.
- [ ] **Step 7: Commit** (khi người dùng bảo): message `Owner NPC talks with E and reacts with speech bubbles`.

---

### Task 5: Logic tutorial thuần (TutorialSteps, TutorialProgress, EdgePointerMath)

**Files:**
- Create: `Assets/Scripts/Tutorial/TutorialSteps.cs`, `TutorialProgress.cs`, `EdgePointerMath.cs`
- Test: `Assets/Tests/Editor/TutorialStepsTests.cs`, `EdgePointerMathTests.cs`

**Interfaces:**
- Produces:
  - `public enum TutorialStep { Welcome, Move, PickUp, Stamina, LoadWasher, Scrub, StartShift, Done }`
  - `public enum TutorialSignal { DialogueFinished, Moved, DishPicked, TimerElapsed, DishLoaded, BowlWashed }`
  - `public sealed class TutorialSteps`: `TutorialStep Current`, `bool Signal(TutorialSignal s)` (trả `true` khi chuyển bước), `void Skip()`, `event Action<TutorialStep> StepChanged`, `event Action Finished` (phát **đúng một lần**, cả khi Skip).
  - Bảng chuyển: Welcome←DialogueFinished; Move←Moved; PickUp←DishPicked; Stamina←TimerElapsed; LoadWasher←DishLoaded; Scrub←BowlWashed; StartShift←DialogueFinished → Done (phát `Finished`). Tín hiệu sai bước bị bỏ qua.
  - `public static class TutorialProgress`: `const string Key = "DishRushing.TutorialDone"`, `bool IsDone`, `void MarkDone()`, `void Reset()`.
  - `public static class EdgePointerMath`: `bool Place(Vector2 viewport, float margin, out Vector2 clampedViewport, out float angleDeg)` — trả `true` khi mục tiêu trong màn hình (viewport trong [0,1]); ngược lại kẹp vào khung `[margin, 1−margin]` theo tia từ tâm (0.5, 0.5), góc tính bằng `Atan2` theo độ, 0° = sang phải. Viewport có `z < 0` (sau camera) không xảy ra với camera 2D trực giao → không xử lý.

- [ ] **Step 1: Write the failing tests:**

```csharp
[Test] public void TutorialSteps_HappyPathReachesDoneOnce()
{ var t = new TutorialSteps(); int fin = 0; t.Finished += () => fin++;
  foreach (var s in new[]{ TutorialSignal.DialogueFinished, TutorialSignal.Moved, TutorialSignal.DishPicked,
      TutorialSignal.TimerElapsed, TutorialSignal.DishLoaded, TutorialSignal.BowlWashed, TutorialSignal.DialogueFinished })
      Assert.IsTrue(t.Signal(s));
  Assert.AreEqual(TutorialStep.Done, t.Current); Assert.AreEqual(1, fin); }

[Test] public void TutorialSteps_IgnoresWrongSignal()
{ var t = new TutorialSteps();
  Assert.IsFalse(t.Signal(TutorialSignal.DishPicked));
  Assert.AreEqual(TutorialStep.Welcome, t.Current); }

[Test] public void TutorialSteps_SkipFromAnyStepFinishesOnce()
{ var t = new TutorialSteps(); int fin = 0; t.Finished += () => fin++;
  t.Signal(TutorialSignal.DialogueFinished); t.Skip(); t.Skip();
  Assert.AreEqual(TutorialStep.Done, t.Current); Assert.AreEqual(1, fin);
  Assert.IsFalse(t.Signal(TutorialSignal.Moved)); }

[Test] public void TutorialProgress_RoundTrip()
{ TutorialProgress.Reset(); Assert.IsFalse(TutorialProgress.IsDone);
  TutorialProgress.MarkDone(); Assert.IsTrue(TutorialProgress.IsDone);
  TutorialProgress.Reset(); }

[Test] public void EdgePointer_OnScreenUnchanged()
{ Assert.IsTrue(EdgePointerMath.Place(new Vector2(0.3f, 0.7f), 0.05f, out var p, out _));
  Assert.AreEqual(new Vector2(0.3f, 0.7f), p); }

[Test] public void EdgePointer_OffRightClampsToRightEdge()
{ Assert.IsFalse(EdgePointerMath.Place(new Vector2(2f, 0.5f), 0.05f, out var p, out var a));
  Assert.AreEqual(0.95f, p.x, 1e-4); Assert.AreEqual(0.5f, p.y, 1e-4); Assert.AreEqual(0f, a, 1e-3); }

[Test] public void EdgePointer_OffTopLeftPointsUpLeft()
{ EdgePointerMath.Place(new Vector2(-1f, 2f), 0.05f, out var p, out var a);
  Assert.That(p.x, Is.InRange(0.05f, 0.95f)); Assert.That(p.y, Is.InRange(0.05f, 0.95f));
  Assert.AreEqual(135f, a, 1e-3); }
```

- [ ] **Step 2: Run tests** → Expected: FAIL. **Step 3: Implement** 3 file. **Step 4: Run tests** → PASS.
- [ ] **Step 5: Commit** (khi người dùng bảo): message `Add tutorial step machine, progress and edge pointer math`.

---

### Task 6: Tutorial trong game (controller, mũi tên, UI mục tiêu)

**Files:**
- Create: `Assets/Scripts/Tutorial/TutorialPointer.cs`, `TutorialController.cs`
- Create: `Assets/Textures/UI/Dialogue/pointer_arrow.png`
- Create: `Assets/Resources/TutorialUI.prefab`, `Assets/Prefabs/Tutorial.prefab`
- Modify (scene): `Assets/Scenes/GamePlay.unity` — thêm 1 instance `Tutorial`, gán tham chiếu
- Create: `TUTORIAL.md`

**Interfaces:**
- Consumes: Task 1 (`Hold/Release`, `SpawnNow`, `DishPicked`, `BowlWashedEvent`), `Dishwasher.DishLoaded` (có sẵn), Task 3 (`DialogueBox`, `OwnerDialogueSO`), Task 4 (`OwnerNpc.Silenced`, `ReplayTutorialRequested`), Task 5 (toàn bộ).
- Produces:
  - `public sealed class TutorialPointer : MonoBehaviour`: `void Point(Transform target)`, `void Clear()`. Mũi tên thế giới nhấp nhô trên mục tiêu (biên độ **0.15**, chu kỳ **1 s**, sorting layer Walk_Behind order 30); khi mục tiêu ngoài màn hình hiện mũi tên UI ở mép theo `EdgePointerMath.Place(viewport, 0.05)`.
  - `public sealed class TutorialController : MonoBehaviour`: tham chiếu Inspector `OwnerNpc owner`, `Dishwasher dishwasher`, `BowlSpawn bowlSpawn`, `CountDownTime timer`, `CustomerSpawner customers`, `PlayerInteractor player`, `OwnerDialogueSO dialogue`, `TutorialPointer pointer`; `bool IsRunning`; `void Begin()`; `void SkipNow()`.
- Hành vi:
  - `Awake`: nếu `!TutorialProgress.IsDone` → `timer.Hold()`, `bowlSpawn.Hold()`, `customers.Hold()`. `Start`: nếu đã xong → không làm gì (không giữ gì cả); chưa xong → `Begin()`.
  - Mỗi bước: cập nhật khung mục tiêu (`stepObjectives[(int)step]`), mũi tên, `owner.Silenced = true`.
    - Welcome: `DialogueBox.Show(welcome, () => Signal(DialogueFinished))`.
    - Move: tín hiệu `Moved` khi người chơi đi tổng **2.0** đơn vị.
    - PickUp: `bowlSpawn.SpawnNow()`, chỉ mũi tên vào chồng đó; nếu chồng biến mất (vỡ / `null`) mà chưa nhặt → sinh lại.
    - Stamina: chỉ mũi tên vào thanh thể lực (UI) — hoặc không mũi tên; `TimerElapsed` sau **4 s** thời gian game (dừng khi tạm dừng).
    - LoadWasher: mũi tên vào `dishwasher`; tín hiệu từ `Dishwasher.DishLoaded`.
    - Scrub: không mũi tên; tín hiệu từ `GameManager.BowlWashedEvent` (sạch hay bẩn đều tính).
    - StartShift: chờ màn rửa đóng (`!DishWashingMode.IsOpen`) rồi `DialogueBox.Show(startShift, …)`.
  - `Finished` (cả khi Skip): `DialogueBox.Close()` nếu đang mở, `pointer.Clear()`, ẩn UI, `owner.Silenced = false`, `TutorialProgress.MarkDone()`, `timer.Release()`, `bowlSpawn.Release()`, `customers.Release()`.
  - Nút **Bỏ qua** (góc trên phải `TutorialUI`) → `SkipNow()`.
  - `owner.ReplayTutorialRequested` → `TutorialProgress.Reset()` rồi chạy lại từ Welcome **mà không giữ đồng hồ** (ca đang chạy không bị dừng); bước PickUp/LoadWasher vẫn dùng bát thật.
  - `TutorialUI.prefab`: canvas `sortingOrder` **25**; khung mục tiêu trên giữa (dòng "Nhiệm vụ: …"), nút Bỏ qua, mũi tên mép màn hình.

- [ ] **Step 1:** Sinh `pointer_arrow.png`; **implement** `TutorialPointer`; dựng `TutorialUI.prefab`.
- [ ] **Step 2: Implement** `TutorialController`; tạo `Tutorial.prefab`; thêm vào `GamePlay`, gán tham chiếu, lưu scene.
- [ ] **Step 3: Play Mode — đường chính:** `TutorialProgress.Reset()` trước khi Play. Kiểm: lúc vào ca `TimeRemaining == totalTime` và không chồng bát nào sinh trong 6 s; đi qua 7 bước bằng eval (dịch chuyển nhân vật, gọi `Interact`, chà bằng `DirtMask`, bấm hộp thoại) → mỗi bước đổi đúng dòng nhiệm vụ; sau bước cuối `TimeRemaining` bắt đầu giảm, bát và khách bắt đầu sinh, `TutorialProgress.IsDone == true`. Chụp hình bước PickUp (mũi tên trên bát) và LoadWasher (mũi tên mép màn hình khi máy rửa ngoài khung).
- [ ] **Step 4: Play Mode — đã xong:** Play lại (không Reset) → không có tutorial, đồng hồ chạy ngay.
- [ ] **Step 5: Play Mode — Bỏ qua:** Reset, Play, ở bước Scrub với màn rửa đang mở bấm Bỏ qua → hộp thoại/mũi tên biến mất, đồng hồ chạy, `IsDone == true`, `InputModeManager.IsUIMode` khớp trạng thái màn rửa; đóng màn rửa → Vanh đi lại được.
- [ ] **Step 6: Play Mode — bát tutorial biến mất:** ở bước PickUp, `Destroy` chồng bát tutorial → trong 1 s có chồng mới và mũi tên chỉ vào nó.
- [ ] **Step 7: Play Mode — tạm dừng:** ở bước Stamina gọi `PauseGame()` 5 s → bước chưa qua; `UnPauseGame()` → qua sau ~4 s.
- [ ] **Step 8: Play Mode — nghe lại:** sau khi xong, nói chuyện với bà chủ → "Nghe lại hướng dẫn" → tutorial chạy lại, đồng hồ **không** dừng.
- [ ] **Step 9:** Viết `TUTORIAL.md` (luật, cách sửa lời thoại trong `OwnerDialogue.asset`, thông số, cách reset tutorial khi test: xoá key `DishRushing.TutorialDone`).
- [ ] **Step 10: Commit** (khi người dùng bảo): message `Add first-shift tutorial led by the shop owner`.

---

### Task 7: Rà soát cuối

- [ ] **Step 1:** Chạy toàn bộ test EditMode → PASS, Console 0 lỗi, 0 cảnh báo mới từ code trong plan.
- [ ] **Step 2:** Chơi một ca đầy đủ từ MainMenu → GamePlay (tutorial bật) bằng CLI, rồi quay về MainMenu qua Pause → Thoát → vào lại: tutorial không lặp, không có object `DialogueUI`/`TutorialUI` mồ côi, `Time.timeScale == 1`.
- [ ] **Step 3:** `/code-review` trên diff; sửa các phát hiện đúng.
- [ ] **Step 4:** `git status` → chỉ các file trong File Structure thay đổi; không có file cấm ở Global Constraints.

---

## Lời thoại nháp (`OwnerDialogue.asset`)

- **welcome:** "À, em là Vanh hả? Vào đây, vào đây!" · "Việc nhẹ lương cao, chị không lừa em đâu… chắc thế." · "Chị chỉ qua một lượt, nhớ kỹ vào nhé."
- **stepObjectives:** "Nghe bà chủ nói" · "Dùng WASD để đi lại" · "Lại gần bàn có bát, nhấn E để nhặt" · "Để ý thanh thể lực: bê nhiều thì mệt, hết sức là rơi vỡ" · "Mang bát vào bếp, nhấn E ở máy rửa" · "Giữ chuột trái và chà cho sạch đĩa" · "Sẵn sàng vào ca"
- **startShift:** "Được đấy, có khiếu!" · "Rửa hết bát trước khi hết giờ. Mệt thì đứng yên cho lại sức. Esc để nghỉ." · "Bắt đầu ca! Làm tốt cuối tháng chị… xem xét."
- **tips:** "Đứng yên một chút là hồi thể lực." · "Bê nhiều bát thì đi chậm hơn, liệu sức mà bê." · "Chà sạch hết là xong luôn, khỏi bấm Xong." · "Bát bẩn chị trừ tiền đấy, đừng có ẩu!" · "Máy rửa nhận hết bát em đang cầm trong một lần."
- **barkBroken:** "Lại vỡ! Trừ lương!" · "Bát nhà chị mua bằng vàng đấy à?" · **barkDirty:** "Rửa thế mà gọi là sạch à?" · "Khách nhìn thấy là chị mất mặt!" · **barkPileUp:** "Bát chất như núi rồi kìa!" · **barkTimeLow:** "Sắp hết ca rồi, nhanh lên!" · **barkCleanStreak:** "Ngoan, cuối tháng chị thưởng!" · "Đấy, chăm thế có phải tốt không."
