# GameJam Project - Baba Is You Clone

## Tổng quan (Overview)
Project này là một bản sao học hỏi (clone) của tựa game giải đố nổi tiếng **"Baba Is You"**, được phát triển trên Unity (C#). Trong game này, các quy tắc (rules) có thể thay đổi bằng cách đẩy các khối chữ (text blocks) trên lưới để tạo thành câu cú pháp (ví dụ: "CHỊ LÀ BẠN", "HOA LÀ THẮNG").

---

## Cấu trúc Thư mục Scripts

```
Assets/Scripts/
├── Core/           ← Logic lõi game (rule engine, entity, grid)
├── Input/          ← Nhận phím bấm từ người chơi
├── Camera/         ← Hệ thống camera theo nhân vật
├── Scene/          ← Chuyển scene + trigger thắng
├── Dialogue/       ← Hệ thống hội thoại Visual Novel
├── UI/             ← Giao diện phụ trợ (hint text...)
├── MainMenu/       ← Menu chính, buttons, hiệu ứng
├── Cutscene/       ← Cutscene (Timeline Playable Director)
├── Editor/         ← Tool nội bộ Unity Editor
└── ReadMe/         ← Tài liệu này
```

---

## Kiến trúc Hệ thống (Architecture)

Dự án được thiết kế theo nguyên lý **Phân tách trách nhiệm (Separation of Concerns)** — đặc trưng của SOLID — để dễ bảo trì và mở rộng.

### Sơ đồ luồng dữ liệu tổng quan
```
[Input/]                [Core/]                    [Scene/]
InputHandler ──event──▶ GameManager ──event──────▶ WinZone
                           │                            │
                     MovementController        SceneTransition.Load()
                           │                            │
                        Entity                 SceneTransitionManager
                           │                   (FadeOut → Load → FadeIn)
                       GridManager
                           │
                      GridConfig (ScriptableObject)
```

---

## 📁 Core/ — Logic Lõi Game

| Script | Vai trò |
|---|---|
| `GameManager.cs` | **Trái tim game**: quản lý entities, parse rules, điều phối toàn bộ |
| `Entity.cs` | Đại diện mọi object trong game (nhân vật, tường, chữ...) |
| `GameConfig.cs` | Chứa **Enum `ObjectName`** (tên vật) và **Enum `WordType`** (loại chữ) |
| `GameState.cs` | Snapshot trạng thái game dùng cho Undo |
| `GridConfig.cs` | **ScriptableObject** lưu thông số lưới + hàm chuyển đổi tọa độ |
| `GridManager.cs` | Singleton cầu nối GridConfig với các script khác |
| `IGridEntity.cs` | Interface chung cho mọi object trên lưới |
| `MovementController.cs` | Logic di chuyển và đẩy object trên lưới (đệ quy, wrap biên) |
| `UndoManager.cs` | Quản lý lịch sử undo (Z / Ctrl+Z) |

---

## 📁 Input/ — Xử lý Phím Bấm

| Script | Vai trò |
|---|---|
| `InputHandler.cs` | Nhận phím bấm → phát events (`OnMoveInput`, `OnUndoInput`...) — **không** gọi thẳng logic |

---

## 📁 Camera/ — Hệ thống Camera

| Script | Vai trò |
|---|---|
| `CameraFollow.cs` | Camera smooth-follow entity có `isYou = true` |
| `CameraWrapSnap.cs` | Teleport camera tức thì khi player wrap qua biên lưới (tránh hiệu ứng quét màn hình xấu) |

---

## 📁 Scene/ — Chuyển Cảnh

| Script | Vai trò |
|---|---|
| `SceneTransitionManager.cs` | Singleton fade đen khi chuyển scene (`DontDestroyOnLoad`). Cũng chứa static class `SceneTransition` để gọi từ bất kỳ đâu |
| `SceneChange.cs` | Component nhỏ (`SceneLoader`) — gắn vào GameObject hoặc Button để chuyển scene |
| `WinZone.cs` | Khối trigger: entity `isYou` bước vào → thắng → chuyển scene (dùng `SceneTransition.Load()`) |

---

## 📁 Dialogue/ — Hệ thống Hội Thoại

| Script | Vai trò |
|---|---|
| `DialogueSequence.cs` | **ScriptableObject** chứa `List<DialogueLine>` — nội dung toàn bộ một đoạn thoại |
| `DialogueManager.cs` | Singleton điều khiển UI hộp thoại VN-style (typewriter, paper shake, `DontDestroyOnLoad`) |
| `DialogueTrigger.cs` | Khối grid-based trigger — khi entity `isYou` bước vào → mở hội thoại (1 sequence cố định) |
| `ConditionalDialogueTrigger.cs` | Trigger nâng cao: **chọn sequence khác nhau tùy điều kiện** (cửa đóng/mở, luật game...) |

---

## 📁 UI/ — Giao Diện Phụ Trợ

| Script | Vai trò |
|---|---|
| `TextHintManager.cs` | Hiện/ẩn các khối chữ khi nhấn T: fade in → visible → nhấp nháy → ẩn hẳn (isText = false) |

---

## 📁 MainMenu/ — Menu Chính

| Script | Vai trò |
|---|---|
| `MainMenuManager.cs` | Quản lý UI menu chính (fade in, chuyển settings, chuyển scene start game) |
| `MenuButton.cs` | Component nút bấm với hover animation, toggle music/sfx, gọi `MainMenuManager` |
| `GlitchText.cs` | Hiệu ứng chữ glitch (nhiễu) dùng trên màn hình menu |
| `PaperShakeEffect.cs` | Hiệu ứng rung giấy — dùng cho UI elements trong menu |
| `ShakeTextEffect.cs` | Hiệu ứng rung của từng ký tự text trong menu |

---

## 📁 Cutscene/ — Cutscene

| Script | Vai trò |
|---|---|
| `CutsceneManager.cs` | Phát Timeline (PlayableDirector), xử lý bỏ qua (hold Space/Esc), chuyển scene khi xong |

---

## Hệ thống Grid (Grid System)

### Sơ đồ quan hệ
```
GridConfig (ScriptableObject — Core/)
    │  Lưu: cellSize, gridWidth, gridHeight, autoCenter, gridOrigin
    │  Cung cấp: WorldToGrid(), GridToWorld(), SnapToGrid(), IsValidGridPosition()
    │
    ▼
GridManager (Singleton MonoBehaviour — Core/)
    │  Kéo GridConfig vào Inspector
    │  Wrap các hàm GridConfig → gọi qua GridManager.Instance
    │
    ▼
Entity / WinZone / DialogueTrigger / ConditionalDialogueTrigger ([ExecuteAlways])
    │  Lưu _gridPos (Vector2Int) — tọa độ ô lưới, hiển thị trong Inspector
    │  Edit Mode: tự tìm GridConfig qua FindGridConfigInEditor()
    │  Play Mode: dùng GridManager.Instance
    └─ OnValidate() → SnapToGrid() → _gridPos tự cập nhật khi kéo object
```

### Cách tọa độ hoạt động
| Tọa độ | Giải thích | Ví dụ |
|---|---|---|
| **World Position** | Tọa độ Unity thực tế (float) | `(0.5f, 1.5f, 0f)` |
| **Grid Position** | Tọa độ ô lưới (int) | `(0, 1)` |

- `GridToWorld(0, 1)` → trả về tâm ô `(0,1)` trong không gian Unity.
- `WorldToGrid(0.5f, 1.5f)` → trả về ô `(0, 1)`.
- Khi `autoCenter = true`, lưới được căn giữa tại `(0,0)` của thế giới.

### Cấu hình GridConfig (ScriptableObject)
Tạo: **Assets → Create → Game → Grid Config**

| Trường | Mô tả | Mặc định |
|---|---|---|
| `cellSize` | Kích thước mỗi ô (Unity units) | `1.0` |
| `gridWidth` | Số ô theo chiều ngang | `20` |
| `gridHeight` | Số ô theo chiều dọc | `15` |
| `autoCenter` | Căn giữa lưới tại origin `(0,0)` của thế giới | `true` |
| `gridOrigin` | Góc dưới-trái của lưới (chỉ dùng khi `autoCenter = false`) | `(0,0)` |
| `gridColor` | Màu đường lưới trong Scene view | gray 30% |
| `showGridCoordinates` | Hiển thị số tọa độ `(x,y)` trong mỗi ô | `true` |

### Cách thiết lập Grid trong Scene
1. Tạo `GridConfig` asset: **Assets → Create → Game → Grid Config**
2. Điều chỉnh `cellSize`, `gridWidth`, `gridHeight` cho màn chơi.
3. Tạo GameObject trống, gắn `GridManager`, kéo `GridConfig` vào Inspector.
4. Kéo Entity prefab vào Scene → `_gridPos` tự snap đúng ngay trong Edit Mode.
5. Chuột phải vào component **Entity** → **"Snap to Grid Now"** để snap thủ công.

---

## WinZone — Khối Trigger Hoàn Thành Màn Chơi

### Mô tả
`WinZone` là khối vô hình đặt trong Scene. Khi entity có `isYou = true` bước vào cùng ô lưới với WinZone → màn chơi hoàn thành → `SceneTransition.Load()` chuyển scene với hiệu ứng fade đen.

> **Tại sao không dùng Unity Collider / OnTriggerEnter2D?**  
> Game là grid-based: entity không di chuyển liên tục mà "dịch chuyển tức thì" từng ô.  
> Physics trigger không tin cậy với kiểu di chuyển này.  
> WinZone so sánh `Vector2Int GridPosition` sau mỗi bước đi — chính xác 100%.

### Luồng hoạt động
```
Người chơi nhấn phím
    → InputHandler phát event OnMoveInput
        → GameManager xử lý di chuyển → ParseRules() → CheckWinCondition()
        → GameManager.OnMoveProcessed?.Invoke()        ← event báo hiệu bước xong
            → WinZone.OnMoveProcessed()
                → Duyệt entities: tìm entity có isYou=true VÀ GridPosition == _gridPos
                → Nếu trùng → TriggerWin()
                    → InputHandler.DisableInput()      ← tắt điều khiển
                    → SceneTransition.Load("Cutscene") ← FadeOut → Load → FadeIn
```

### Cách thiết lập WinZone
1. Hierarchy → chuột phải → **Create Empty** → đặt tên `WinZone`
2. **Add Component** → tìm `WinZone`
3. Kéo GameObject vào đúng vị trí ô lưới muốn trigger
4. Điền `targetSceneName` trong Inspector

### Các trường Inspector của WinZone

| Trường | Mô tả | Mặc định |
|---|---|---|
| `targetSceneName` | **Bắt buộc.** Tên scene muốn chuyển đến khi thắng. Phải khớp chính xác với Build Settings. VD: `"Cutscene"`, `"Level2"` | `""` |
| `_gridPos` | Tọa độ ô lưới — **tự động cập nhật** khi kéo thả trong Scene. | tự động |
| `gizmoColor` | Màu hình vuông hiển thị vùng trigger trong Scene view | vàng 40% |

### Gizmo trong Scene view
- **Hình vuông vàng** = vùng trigger (hiển thị kể cả khi không select)
- **Label vàng** = `WIN ZONE (x,y) → 'TenScene'`
- **Label đỏ + ⚠** = chưa điền `targetSceneName` → nhắc nhở lỗi ngay trong Editor
- **Viền vàng đậm** = khi select GameObject

---

## Hệ thống Chuyển Scene (Scene Transition System)

### Mô tả
Gồm 2 phần phối hợp:
- **`SceneTransitionManager.cs`**: Singleton tự tồn tại qua mọi scene (`DontDestroyOnLoad`). Quản lý canvas overlay đen và coroutine FadeOut/FadeIn. File này cũng chứa static class `SceneTransition` (helper pattern) để gọi từ bất kỳ đâu mà không cần reference.
- **`SceneChange.cs`** (`class SceneLoader`): Component nhỏ để gắn vào GameObject hoặc Button — thực ra chỉ wrap `SceneTransition.Load()`.

### Luồng Fade
```
SceneTransition.Load("TenScene")
    → Tìm hoặc tự tạo SceneTransitionManager (Lazy Singleton)
        → Coroutine FadeOut:
            Canvas overlay bật → Image alpha: 0 ──→ 1 (màn tối dần)
        → SceneManager.LoadScene("TenScene")
        → OnSceneLoaded callback:
            → Coroutine FadeIn:
                Image alpha: 1 ──→ 0 (màn sáng dần) → Canvas overlay tắt
```

### Cách gọi từ code (không cần reference)
```csharp
// Chuyển scene theo tên — kèm fade đen
SceneTransition.Load("Cutscene");

// Chuyển scene theo Build Index — kèm fade đen
SceneTransition.Load(2);

// Reload scene hiện tại — kèm fade đen
SceneTransition.Reload();

// Tất cả đều có optional callback khi scene mới đã load xong
SceneTransition.Load("Level2", () => Debug.Log("Scene đã load xong!"));
```

---

## Hệ thống Hội thoại Visual Novel (Dialogue System)

### Mô tả
Khi entity `isYou` bước vào ô `DialogueTrigger` → hộp thoại style visual novel hiện lên. Mỗi dòng thoại tự chứa: ảnh nhân vật, tên, sprite khung thoại, nội dung. Text gõ từng chữ (typewriter) kèm hiệu ứng rung nhẹ. Nhấn **Enter hoặc Click chuột** để tiếp.

### Cấu trúc `DialogueLine` (nested class trong DialogueSequence)

| Field | Type | Mô tả |
|---|---|---|
| `portraitImage` | `Sprite` | Ảnh nhân vật dòng này |
| `characterName` | `string` | Tên nhân vật dòng này |
| `dialoguePanel` | `Sprite` | Sprite khung hộp thoại dòng này |
| `text` | `string` | Nội dung lời thoại (TextArea) |
| `enablePaperShake` | `bool` | Bật hiệu ứng rung ký tự cho dòng này |

### Luồng hoạt động
```
Entity isYou bước vào ô DialogueTrigger
    → GameManager.OnMoveProcessed bắn
    → DialogueTrigger phát hiện overlap
    → InputHandler.DisableInput()
    → (chờ delayAfterMove giây, mặc định 0 = ngay lập tức)
    → DialogueManager.StartDialogue(sequence)
        → panel SetActive(true)
        → ShowLine(0): swap sprite, typewriter effect
        → Enter / Click:
            ├─ Đang gõ → hiện ngay
            └─ Xong → ShowLine kế / End()
    → End(): HideAll() → InputHandler.EnableInput()
```

### Thiết lập từng bước

#### Bước 1 — Tạo DialogueSequence asset
1. Project window → chuột phải → **Create → Game → Dialogue Sequence**
2. Đặt tên VD: `DS_GapChi`, `DS_NhanVatB`
3. Nhấn **"+"** để thêm dòng, điền từng field của `DialogueLine`

#### Bước 2 — Thiết lập DialogueManager trong scene
1. Tạo GameObject → **Add Component → DialogueManager**
2. Kéo các UI component từ Canvas vào Inspector:

| Trường Inspector | Kéo gì vào |
|---|---|
| `_dialogueRoot` | GameObject gốc của toàn bộ panel thoại |
| `_panelImage` | `Image` nền khung thoại |
| `_portraitImage` | `Image` ảnh nhân vật |
| `_nameText` | `TextMeshProUGUI` tên nhân vật |
| `_dialogueText` | `TextMeshProUGUI` nội dung thoại |
| `_nextIndicator` | GameObject chỉ báo ▶ (tùy chọn) |

#### Bước 3 — Đặt DialogueTrigger trong Scene
1. Hierarchy → **Create Empty** → Add Component → `DialogueTrigger`
2. Kéo DialogueSequence asset vào `dialogueSequence`
3. Đặt vào đúng ô lưới muốn trigger

### Điều khiển khi đọc thoại
| Hành động | Tác dụng |
|---|---|
| **Enter** hoặc **Click trái** | Đang gõ → hiện ngay; Xong → dòng kế |

---

## Hệ thống Vòng Lặp Biên Lưới (Infinite Loop World)

### Mô tả
Khi nhân vật bước ra ngoài biên lưới thay vì bị chặn lại, entity sẽ **xuất hiện từ phía đối diện** — giống như thế giới là một vòng lặp liên tục (kiểu Pac-Man / toroidal map).

- Không có hiệu ứng fade, loading hay camera rung.
- Camera **không lerp qua màn hình** (tránh hiệu ứng "quét" xấu).
- Camera **teleport tức thì** đến vị trí mới khi wrap xảy ra.

### Cơ chế hoạt động
```
Nhân vật ở ô (0, y) đi sang TRÁI:

  rawTarget = (-1, y)  → ra ngoài biên!
  │
  ├─ targetPos  = modulo(-1, width) = (width-1, y)   ← ô grid logic
  ├─ destWorld  = GridToWorld(width-1, y)             ← tọa độ đích
  └─ entryWorld = destWorld - 1 cell theo hướng trái ← 1 ô ngoài cạnh PHẢI

  player.transform → entryWorld        (teleport, 1 frame)
  CameraWrapSnap.OnPlayerWrapped()     (camera snap tức thì đến entryWorld)
  SmoothMove(entryWorld → destWorld)   (player trượt 1 bước vào trong)
  CameraFollow smooth theo bình thường
```

### Công thức Modulo an toàn với số âm
```csharp
// C# trả về số âm khi dùng % với số âm:
//   -1 % 10 = -1   ← SAI cho mục đích wrap
// Công thức đúng:
int wrapped = ((x % width) + width) % width;
// Ví dụ: x = -1, width = 10  →  ((-1 % 10) + 10) % 10 = 9  ✅
// Ví dụ: x = 10, width = 10  →  ((10 % 10) + 10) % 10 = 0  ✅
```

### Thiết lập CameraWrapSnap
1. Trong **Hierarchy**, chọn **Main Camera**.
2. **Add Component** → tìm `CameraWrapSnap`.
   > ⚠️ `[RequireComponent(typeof(CameraFollow))]` — CameraFollow phải đã có trên cùng GameObject.
3. Kết quả trong Inspector:
```
📷 Main Camera
├── CameraFollow       ← đã có sẵn
└── CameraWrapSnap     ← vừa thêm
       ☑ Snap On Wrap  ← giữ tick để bật
```
4. Không cần kéo thả reference nào thêm — script tự tìm nhau qua `Instance`.

---

## Hệ thống Hiện/Ẩn Khối Chữ (Text Hint System)

### Mô tả
Khi người chơi nhấn **T**, tất cả các khối chữ (`isText = true`) toggle hiện/ẩn với hiệu ứng fade:

```
Nhấn T lần 1 (đang ẩn)  →  Fade In  → khối chữ hiện, giữ mãi
Nhấn T lần 2 (đang hiện) →  Fade Out → khối chữ ẩn
```

> ⚠️ Dù block đang ẩn, **luật game vẫn có hiệu lực** (VD: cụm "CHỊ LÀ BẠN" vẫn hoạt động).
> Chỉ **vật lý** bị tắt — player đi xuyên qua block ẩn được.

### Thiết lập trong scene
1. Chọn GameObject chứa GameManager (hoặc tạo một GameObject riêng).
2. **Add Component → TextHintManager**.
3. Cấu hình trong Inspector.

### Các trường Inspector

| Trường | Mô tả | Mặc định |
|---|---|---|
| `requireKeyToShow` | BẬT = phải nhấn T; TẮT = tự hiện khi start | `true` |
| `showKey` | Phím toggle | `T` |
| `fadeInDuration` | Thời gian fade hiện (giây) | `0.4` |
| `fadeOutDuration` | Thời gian fade ẩn (giây) | `0.3` |
| `startVisible` | Khối chữ hiện ngay khi bắt đầu scene | `false` |
| `requireDialogueFirst` | Khóa phím T cho đến khi đọc xong hội thoại gateDialogue | `false` |

---

## Design Patterns & Kiến thức áp dụng

| Pattern | Script dùng | Giải thích |
|---|---|---|
| **Singleton** | `GameManager`, `GridManager`, `MovementController`, `InputHandler`, `SceneTransitionManager`, `DialogueManager`, `CameraFollow` | Gọi từ bất kỳ đâu qua `.Instance` mà không cần reference trong Inspector |
| **Observer (Events)** | `InputHandler` (`OnMoveInput`...), `GameManager` (`OnMoveProcessed`) | Script thông báo qua event; các script khác subscribe để phản hồi → đúng Open/Closed (SOLID) |
| **ScriptableObject** | `GridConfig`, `DialogueSequence` | Tách dữ liệu cấu hình ra khỏi logic runtime; dễ swap giữa các level |
| **[ExecuteAlways]** | `Entity`, `WinZone`, `DialogueTrigger`, `ConditionalDialogueTrigger` | Chạy code trong Edit Mode → vị trí grid luôn đúng khi thiết kế scene |
| **Strategy Pattern** | `ConditionalDialogueTrigger` | Duyệt danh sách điều kiện từ trên xuống, dùng sequence đầu tiên thỏa mãn — dễ mở rộng điều kiện mới mà không sửa code cũ (Open/Closed SOLID) |
| **Coroutine** | `SceneTransitionManager`, `MovementController`, `TextHintManager`... | Xử lý animation theo thời gian mà không block main thread |
| **Lazy Singleton** | `SceneTransition` static class | Tự tạo `SceneTransitionManager` khi cần, không yêu cầu setup thủ công |
| **Separation of Concerns** | Toàn bộ cấu trúc folder | Mỗi folder = 1 chức năng rõ ràng, dễ tìm, dễ bảo trì |

---

## Hướng dẫn Mở rộng

- **Thêm loại object mới**: Cập nhật Enum `ObjectName` và `WordType` trong `GameConfig.cs` → tạo Prefab → gắn `Entity`.
- **Thêm luật game mới**: Thêm case trong `ApplyRule()` ở `GameManager.cs`.
- **Thay đổi kích thước màn**: Chỉnh `GridConfig` ScriptableObject (cellSize, gridWidth, gridHeight).
- **Thêm màn chơi**: Tạo scene mới → thêm vào Build Settings → đặt `WinZone.targetSceneName` trỏ sang scene đó.
- **Tùy chỉnh hiệu ứng win**: Thêm animation/sound vào `TriggerWin()` trong `WinZone.cs` trước khi gọi `SceneTransition.Load()`.
- **Đổi màu/tốc độ fade**: Chỉnh `fadeColor`, `fadeInDuration`, `fadeOutDuration` trong Inspector của `SceneTransitionManager`.
- **Thêm nhân vật thoại mới**: Tạo `DialogueSequence` asset mới → thêm dòng vào List → kéo vào `DialogueTrigger`.
- **Thoại thay đổi theo sự kiện**: Dùng `ConditionalDialogueTrigger` thay cho `DialogueTrigger` → thêm entries với ConditionType phù hợp (VD: `DoorClosed`, `DoorOpen`) → kéo `DoorEntity` tương ứng → kéo sequence cho từng trạng thái.
- **Thêm điều kiện thoại mới**: Thêm case vào `ConditionType` enum và `EvaluateCondition()` trong `ConditionalDialogueTrigger.cs`.

---

## Tác giả / Đóng góp
Dự án được viết và phát triển bởi Xuân (XuanKio).
