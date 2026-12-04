# Phần mở đầu (Intro) + viết lại lời thoại tutorial theo giọng hài — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Ở lần chơi đầu, trước tutorial, chiếu một đoạn mở đầu kiểu truyện tranh hài khoảng 2–3 phút (6 cảnh): Vanh lên Hà Nội, bị chị khóa trên dụ đi làm "việc nhẹ lương cao", gặp bà chủ quán. Đoạn này nối thẳng vào tutorial, và toàn bộ lời thoại tutorial được viết lại theo cùng giọng hài.

**Architecture:** Đoạn mở đầu là một chuỗi "cảnh" (ảnh nền pixel, nhân vật đứng trên nền, chữ tiêu đề cảnh) chạy trên một canvas toàn màn hình (`IntroUI`). Lời thoại dùng lại `DialogueBox` có sẵn, mỗi câu mang tên và chân dung người nói. Nội dung nằm trong ScriptableObject để nhóm sửa câu chữ không đụng code. Logic con trỏ cảnh/câu là C# thuần để test EditMode. `TutorialController` gọi intro trước bước Welcome ở lần đầu; "Nghe lại hướng dẫn" không chiếu lại intro.

**Tech Stack:** Unity 6000.3.13f1, URP 2D, uGUI + TextMesh Pro, Input System, Unity Test Framework (EditMode), Unity CLI để kiểm tra Play Mode, Python + Pillow để sinh art pixel (như màn rửa bát).

**Spec:** `../Nhom3_Tai_lieu_thiet_ke.docx`: Phần 2.3 Nội dung, Phần 3 Cốt truyện / Bối cảnh / Nhân vật, Phần 2.7 "Hài hước và châm biếm nhẹ", sơ đồ Game Flow (Loading → **Cutscene** → Gameplay). Plan trước: `docs/superpowers/plans/2026-11-24-owner-npc-tutorial.md` (đã làm xong).

## Global Constraints

- Như plan trước: không sửa tay YAML, giữ `.meta`, mỗi MonoBehaviour một file, font `LiberationSans SDF`, art Point / None / không mipmap, sprite nhân vật PPU 16, lưới 32×32, pivot (0.5, 0.125).
- Ảnh nền intro: **320×180 px** (hiển thị ×4 trên 1280×720), import Single, Point, None, PPU 100.
- Mỗi câu thoại **không quá 150 ký tự** (vừa khung thoại 4 dòng). Tên người nói **không quá 14 ký tự** (vừa bảng tên).
- Intro chỉ chạy khi tutorial chạy ở lần đầu (`TutorialProgress.IsDone == false`). Không có lưu riêng cho intro.
- Giọng văn: hài nhẹ, châm biếm kiểu phim sitcom Việt, không tục, không xúc phạm vùng miền/ngoại hình; bà chủ "khó tính nhưng buồn cười", không độc ác.
- Không thêm hệ thống âm thanh (chưa có `AudioManager` dùng được). Hiệu ứng chỉ là hình: rung, nháy trắng, phóng to, nhân vật nhảy.
- Git: như plan trước, chỉ commit khi người dùng bảo, không `Co-Authored-By`.

## Review Focus

1. **Bỏ qua intro giữa câu thoại**: Mong đợi tutorial bắt đầu đúng một lần ở bước Welcome, hộp thoại không kẹt câu intro. Test: `IntroCursor_SkipFinishesOnce` (Task 2) + Play Mode Task 4.
2. **Câu quá dài tràn khung thoại** khi nhóm sửa nội dung. Test: `IntroContent_AllLinesFit`, `OwnerDialogue_AllLinesFit` (Task 3) — chạy lại được mỗi khi sửa asset.
3. **Thoát ra menu giữa intro** rồi vào lại. Mong đợi intro chạy lại từ đầu, không sót canvas, đồng hồ vẫn giữ. Play Mode Task 4.
4. **Tạm dừng (Esc) giữa intro.** Mong đợi chữ và hiệu ứng đứng yên, Tiếp tục thì chạy tiếp; không lộ màn chơi phía sau. Play Mode Task 4.
5. **"Nghe lại hướng dẫn"** sau khi xong. Mong đợi chỉ chạy tutorial, không chiếu lại intro. Play Mode Task 4.

---

## Nội dung

**Toàn bộ lời thoại nằm ở `docs/design/intro-tutorial-script.md`** — đó là nguồn duy nhất; Task 3 chép từ file này vào asset. Tóm tắt những gì kịch bản yêu cầu code phải hỗ trợ:

- **Intro 6 cảnh, 50 câu**, 5 người nói (Người kể, Vanh, Chị Linh, Bà chủ, Chú Tư). Cảnh 5 và 6 dùng chung nền "bên trong quán".
- **Tutorial**, mỗi bước 1–6 có: câu mở bước (bong bóng), dòng nhiệm vụ, **tối đa 3 câu nhắc khi người chơi đứng yên 12 giây** (nhắc lại sau mỗi 12 giây, lần lượt, dừng sau câu thứ 3), câu xong bước; bước Scrub có câu riêng cho bát sạch và bát bẩn; bước PickUp và LoadWasher có câu riêng khi bát bị vỡ.
- **Nói chuyện:** 4 câu hỏi mở chọn ngẫu nhiên; 8 bí kíp nói lần lượt; câu "easter egg" khi xin bí kíp đủ 8 lần liền; câu đáp khi chọn "dạy lại".
- **Bong bóng trong ca:** 5 loại, mỗi loại 3–5 câu, nói lần lượt.
- **Dự phòng thắng/thua:** chỉ lưu vào asset, chưa dùng.

## File Structure

| File | Trách nhiệm |
|---|---|
| `Assets/Scripts/Intro/IntroContentSO.cs` (mới) | ScriptableObject: danh sách nhân vật và cảnh. |
| `Assets/Scripts/Intro/IntroCursor.cs` (mới) | Logic thuần: vị trí cảnh/câu, Next, Skip, Finished. |
| `Assets/Scripts/Intro/IntroPlayer.cs` (mới) | Chạy intro: nền, nhân vật, hiệu ứng, gọi `DialogueBox`, nút bỏ qua, mờ vào/ra. |
| `Assets/Resources/IntroUI.prefab` (mới) | Canvas toàn màn hình, sortingOrder **15** (dưới DialogueUI 20 và TutorialUI 25). |
| `Assets/Data/IntroContent.asset` (mới) | Kịch bản trong `docs/design/intro-tutorial-script.md`. |
| `Assets/Textures/Intro/Backgrounds/*.png` (mới) | 5 nền 320×180: `intro_street`, `intro_dorm`, `intro_gate` (sinh bằng script), `intro_storefront`, `intro_inside` (chụp từ bản đồ game). |
| `Assets/Textures/Intro/Characters/*.png` (mới) | Vanh, chị Linh, chú Tư (dải Idle Front 160×32). |
| `Assets/Scripts/Owner/OwnerDialogueSO.cs` (sửa) | Thêm `talkPrompts[]`, `stepIntro[]`, `stepIdle[]` (dạng `StepLines`), `stepCompleted[]`, `scrubDirtyReaction`, `dishBrokenDuringTutorial[]`, `tipsEasterEgg`, `replayAck`, `winShift[]`, `loseTime`, `loseBroken`, `chefEndShift`. |
| `Assets/Scripts/Tutorial/TutorialController.cs` (sửa) | Gọi intro ở lần đầu; nói câu "xong bước". |
| `Assets/Data/OwnerDialogue.asset` (sửa) | Lời thoại mới ở trên. |
| `Assets/Tests/Editor/IntroCursorTests.cs`, `DialogueContentTests.cs` (mới) | Test logic và độ dài câu. |
| `TUTORIAL.md` (sửa) | Thêm mục Intro: cách sửa kịch bản, thêm cảnh. |

---

### Task 1: Art nhân vật + nền intro

**Files:** Create `Assets/Textures/Intro/Characters/{Vanh,Linh,ChuTu}_Idle_Front.png`, `Assets/Textures/Intro/Backgrounds/intro_{street,dorm,gate,storefront,inside}.png`; script sinh art trong scratchpad (`make_intro_art.py`, cùng bảng màu với `make_wash_art.py`).

**Interfaces:** Produces: 3 dải nhân vật import như bà chủ (5 sprite `_0…_4`), 5 sprite nền Single.

- [ ] **Step 1:** Chép 3 dải Idle Front, import (Multiple, PPU 16, lưới 32, pivot 0.5/0.125, Point, None). Kiểm tra: mỗi file 5 sprite.
- [ ] **Step 2:** Viết `make_intro_art.py` vẽ `intro_street` (phố cổ: nhà ống 3–4 màu, ban công, dây điện, biển hiệu chữ ô vuông, xe đạp, gánh hàng), `intro_dorm` (tường xanh nhạt, giường tầng, bàn học, chồng mì tôm, quạt cây, lịch), `intro_gate` (cổng trường, biển tên trống chữ, bảng tin dán tờ rơi). Kiểm tra: xem ảnh phóng ×4, nhân vật 32 px đặt lên không lạc tông.
- [ ] **Step 3:** Chụp `intro_storefront` và `intro_inside` từ bản đồ bằng camera tạm (như `shot_area.cs`), thu về 320×180 bằng Point. Kiểm tra: không lộ HUD, không có nhân vật Vanh trong ảnh.
- [ ] **Step 4:** Import 5 nền (Single, Point, None, PPU 100).

### Task 2: Dữ liệu intro + con trỏ (TDD)

**Files:** Create `Assets/Scripts/Intro/IntroContentSO.cs`, `IntroCursor.cs`; Test `Assets/Tests/Editor/IntroCursorTests.cs`.

**Interfaces:**
- Produces:
  - `public enum IntroEffect { None, Shake, Flash, ZoomIn, SlowZoom }`
  - `public enum ActorMove { None, EnterLeft, EnterRight, ExitRight, Jump }`
  - `[Serializable] public struct IntroCharacter { public string key; public string displayName; public Sprite portrait; public Sprite[] idleFrames; }`
  - `[Serializable] public struct IntroLine { public string speakerKey; [TextArea] public string text; public IntroEffect effect; public string actorKey; public ActorMove move; }` — `speakerKey == "narrator"` nghĩa là không tên, chữ nghiêng.
  - `[Serializable] public struct IntroScene { public string title; public Sprite background; public string[] actorsOnStage; public IntroLine[] lines; }`
  - `public sealed class IntroContentSO : ScriptableObject { public IntroCharacter[] characters; public IntroScene[] scenes; public bool TryGetCharacter(string key, out IntroCharacter c); }`
  - `public sealed class IntroCursor` (thuần): `IntroCursor(int[] linesPerScene)`, `int Scene`, `int Line`, `bool IsSceneStart`, `bool Next()` (trả `false` khi hết), `void Skip()`, `event Action Finished` (đúng một lần).

- [ ] **Step 1: Write failing tests:**

```csharp
[Test] public void IntroCursor_WalksScenesInOrder()
{ var c = new IntroCursor(new[]{ 2, 1 });
  Assert.AreEqual((0,0), (c.Scene, c.Line)); Assert.IsTrue(c.IsSceneStart);
  Assert.IsTrue(c.Next()); Assert.AreEqual((0,1), (c.Scene, c.Line)); Assert.IsFalse(c.IsSceneStart);
  Assert.IsTrue(c.Next()); Assert.AreEqual((1,0), (c.Scene, c.Line)); Assert.IsTrue(c.IsSceneStart);
  Assert.IsFalse(c.Next()); }

[Test] public void IntroCursor_SkipFinishesOnce()
{ var c = new IntroCursor(new[]{ 3 }); int n = 0; c.Finished += () => n++;
  c.Skip(); c.Skip(); Assert.IsFalse(c.Next()); Assert.AreEqual(1, n); }

[Test] public void IntroCursor_EndOfLastLineFinishesOnce()
{ var c = new IntroCursor(new[]{ 1 }); int n = 0; c.Finished += () => n++;
  Assert.IsFalse(c.Next()); Assert.IsFalse(c.Next()); Assert.AreEqual(1, n); }

[Test] public void IntroCursor_SkipsEmptyScenes()
{ var c = new IntroCursor(new[]{ 1, 0, 1 }); c.Next(); Assert.AreEqual(2, c.Scene); }
```

- [ ] **Step 2:** Run → FAIL. **Step 3:** Implement. **Step 4:** Run → PASS.

### Task 3: Nội dung + kiểm tra độ dài (TDD)

**Files:** Create `Assets/Data/IntroContent.asset` (sinh bằng script editor từ `docs/design/intro-tutorial-script.md`); Modify `Assets/Scripts/Owner/OwnerDialogueSO.cs` (các trường ở File Structure; `[Serializable] public struct StepLines { [TextArea] public string[] lines; }` cho `stepIdle`; `stepIntro`, `stepIdle`, `stepCompleted` có **6 phần tử** theo thứ tự Move, PickUp, Stamina, LoadWasher, Scrub, (dự phòng); `talkPrompt` cũ thay bằng mảng `talkPrompts`), `Assets/Data/OwnerDialogue.asset` (lời mới); Test `Assets/Tests/Editor/DialogueContentTests.cs`.

**Interfaces:** Consumes Task 2 types. Produces các trường mới của `OwnerDialogueSO` (tên ở File Structure); `OwnerNpc` đổi sang dùng `talkPrompts` (chọn ngẫu nhiên), đếm số lần xin bí kíp liên tiếp để nói `tipsEasterEgg`, và nói `replayAck` trước khi chạy lại tutorial.

- [ ] **Step 1: Write failing tests** (đọc asset bằng `AssetDatabase.LoadAssetAtPath`):

```csharp
[Test] public void IntroContent_AllLinesFit()
{ var intro = AssetDatabase.LoadAssetAtPath<IntroContentSO>("Assets/Data/IntroContent.asset");
  Assert.IsNotNull(intro); Assert.AreEqual(6, intro.scenes.Length);
  foreach (var s in intro.scenes) foreach (var l in s.lines) {
    Assert.That(l.text, Is.Not.Empty); Assert.LessOrEqual(l.text.Length, 150, l.text);
    Assert.IsTrue(l.speakerKey == "narrator" || intro.TryGetCharacter(l.speakerKey, out _), l.speakerKey); } }

[Test] public void IntroContent_CharacterNamesFitNameTag()
{ var intro = AssetDatabase.LoadAssetAtPath<IntroContentSO>("Assets/Data/IntroContent.asset");
  foreach (var c in intro.characters) Assert.LessOrEqual(c.displayName.Length, 14, c.displayName); }

[Test] public void OwnerDialogue_AllLinesFit()
{ var d = AssetDatabase.LoadAssetAtPath<OwnerDialogueSO>("Assets/Data/OwnerDialogue.asset");
  Assert.AreEqual(7, d.stepObjectives.Length); Assert.AreEqual(8, d.tips.Length);
  foreach (var s in d.stepIdle) Assert.LessOrEqual(s.lines.Length, 3);
  foreach (var s in d.stepIdle) foreach (var t in s.lines) Assert.LessOrEqual(t.Length, 150, t);
  foreach (var arr in new[]{ d.welcome, d.startShift, d.stepObjectives, d.talkPrompts, d.tips, d.barkBroken,
                             d.barkDirty, d.barkPileUp, d.barkTimeLow, d.barkCleanStreak })
    foreach (var t in arr) { Assert.That(t, Is.Not.Empty); Assert.LessOrEqual(t.Length, 150, t); } }
```

- [ ] **Step 2:** Run → FAIL (thiếu asset/trường). **Step 3:** Thêm trường; viết script editor tạo `IntroContent.asset` và cập nhật `OwnerDialogue.asset` từ kịch bản ở trên (gán sprite nền/chân dung từ Task 1). **Step 4:** Run → PASS.

### Task 4: IntroPlayer + nối vào tutorial

**Files:** Create `Assets/Scripts/Intro/IntroPlayer.cs`, `Assets/Resources/IntroUI.prefab`; Modify `Assets/Scripts/Tutorial/TutorialController.cs`, `Assets/Prefabs/Tutorial.prefab` (gán `IntroContentSO`), `TUTORIAL.md`.

**Interfaces:**
- Consumes: `IntroContentSO`, `IntroCursor` (Task 2), `DialogueBox.Show` (có sẵn), các trường mới của `OwnerDialogueSO` (Task 3), `SpeechBubble.Say` (có sẵn, qua `OwnerNpc`).
- Produces:
  - `public sealed class IntroPlayer : MonoBehaviour`: `static bool IsPlaying`, `static void Play(IntroContentSO content, Action onFinished)`, `static void Stop()`.
  - `OwnerNpc.Say(string line)` (mới, công khai) để tutorial gọi bong bóng "xong bước" không qua bộ hẹn giờ.
- Hành vi `IntroPlayer`:
  - Canvas Screen Space Overlay, sortingOrder 15, CanvasScaler 1280×720 Expand; khung 16:9 có viền đen hai bên khi màn hình khác tỉ lệ; nền `Image` 1280×720 (Point).
  - Đầu mỗi cảnh: mờ đen vào **0.4 s**, đổi nền, hiện tiêu đề cảnh **1.5 s** (bảng gỗ giữa trên, như bảng "RỬA BÁT"), đặt nhân vật trong `actorsOnStage` (ảnh 32 px phóng ×6 = 192 px, đứng trên ⅓ dưới, chạy 5 frame Idle 5 FPS).
  - Mỗi câu: áp `effect` (Shake = rung khung 0.3 s biên độ 8 px; Flash = phủ trắng 0.15 s; ZoomIn = nền phóng 1.0→1.15 trong 0.4 s; SlowZoom = 1.0→1.08 suốt câu) và `move` của `actorKey` (EnterLeft/EnterRight = trượt vào 0.4 s; ExitRight = trượt ra 0.3 s; Jump = nhảy 24 px 0.25 s); rồi `DialogueBox.Show` một câu với tên + chân dung (narrator: tên rỗng, không chân dung, chữ nghiêng bằng thẻ `<i>`), xong câu thì `cursor.Next()`.
  - Mọi thời gian dùng `Time.deltaTime` (đứng yên khi tạm dừng).
  - Nút **"BỎ QUA PHẦN MỞ ĐẦU"** góc trên phải → `DialogueBox.Close()`, `cursor.Skip()`.
  - `Finished`: mờ đen ra 0.5 s, huỷ canvas, gọi `onFinished` đúng một lần.
- Sửa `TutorialController`:
  - `Start`: lần đầu → `IntroPlayer.Play(intro, Begin)` thay vì `Begin()` ngay; `TutorialHud` chỉ hiện trong `Begin`.
  - `Replay` gọi `Begin()` trực tiếp (không intro).
  - Khi vào bước 1–5 → `owner.Say(stepIntro[i])`; khi rời bước → `owner.Say(stepCompleted[i])`, riêng Scrub dùng `scrubDirtyReaction` khi bát bẩn.
  - Nhắc khi đứng yên: đồng hồ riêng mỗi bước, reset khi người chơi di chuyển hoặc tương tác; mỗi **12 s** nói câu tiếp theo trong `stepIdle[i]`, dừng sau câu cuối. Ở bước Scrub (đang ở màn rửa) câu nhắc hiện ở khung nhiệm vụ thay cho bong bóng.
  - Bát tutorial vỡ ở PickUp / LoadWasher → `owner.Say(dishBrokenDuringTutorial[0 hoặc 1])` trước khi sinh chồng mới.
  - `OnFinished` nếu intro đang chạy (bị Skip tutorial từ đâu đó) → `IntroPlayer.Stop()`.

- [ ] **Step 1:** Implement `IntroPlayer`, dựng `IntroUI.prefab`, sửa `TutorialController` + `OwnerNpc.Say`; recompile → 0 lỗi.
- [ ] **Step 2: Play Mode — chạy hết:** Reset `TutorialProgress`, Play: đồng hồ = 120 và không sinh bát trong suốt intro; đi qua 6 cảnh bằng `DialogueBox.Continue()` → chụp mỗi cảnh 1 hình (nền đúng, nhân vật đúng chỗ, tên + chân dung đúng người nói, chữ không tràn); sau cảnh 6 → tutorial ở bước Welcome với lời mới.
- [ ] **Step 3: Play Mode — bỏ qua giữa câu cảnh 3:** tutorial ở Welcome đúng một lần, không còn `IntroUI`.
- [ ] **Step 4: Play Mode — tạm dừng giữa hiệu ứng ZoomIn:** tỉ lệ nền không đổi trong 1.5 s; tiếp tục thì chạy tiếp.
- [ ] **Step 5: Play Mode — thoát ra menu giữa intro rồi vào lại:** intro chạy lại từ cảnh 1, không có canvas sót.
- [ ] **Step 6: Play Mode — "Chị dạy lại từ đầu đi ạ":** chỉ tutorial chạy, không có intro.
- [ ] **Step 7: Play Mode — câu mở bước / xong bước / nhắc khi đứng yên:** đúng câu theo kịch bản; đứng yên 12 s ở bước Move → câu nhắc 1, 24 s → câu 2, 36 s → câu 3, sau đó không nhắc thêm; di chuyển thì đếm lại; nộp bát bẩn ở bước Scrub → câu bẩn.
- [ ] **Step 8:** Cập nhật `TUTORIAL.md` (mục Intro: sửa câu, đổi nền, thêm cảnh/nhân vật; chạy lại `DialogueContentTests` sau khi sửa).

### Task 5: Rà soát cuối

- [ ] Chạy toàn bộ test EditMode → PASS. Console 0 lỗi.
- [ ] Chơi một lượt từ MainMenu: intro → tutorial → ca, chụp 3 hình đại diện.
- [ ] Đọc lại toàn bộ lời thoại trên màn hình một lượt (giọng thống nhất, không lỗi chính tả, không tràn khung).
- [ ] `git status` chỉ gồm các file trong File Structure.
