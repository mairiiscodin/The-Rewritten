# GameJam Project - Baba Is You Clone

## Tổng quan
Game puzzle 2D kiểu Baba Is You, ngườii chơi di chuyển các khối để tạo luật và hoàn thành màn chơi.

## Cấu trúc Project

### 📁 Scripts/GamePlay/
Các script gameplay chính:

| File | Mô tả |
|------|-------|
| **GameManager.cs** | Quản lý entities, rules, win condition |
| **MovementController.cs** | Xử lý di chuyển, đẩy entities, smooth animation |
| **Entity.cs** | Đại diện cho mọi đối tượng trong game (player, đá, tường, chữ...) |
| **IGridEntity.cs** | Interface cho entities trên grid |
| **GridManager.cs** | Quản lý hệ thống lưới, hiển thị grid trong Scene |
| **GridConfig.cs** | ScriptableObject cấu hình kích thước và vị trí lưới |
| **InputHandler.cs** | Xử lý input từ bàn phím (di chuyển, undo, restart) |
| **UndoManager.cs** | Quản lý lịch sử để undo (Ctrl+Z) |
| **GameState.cs** | Lưu trữ state cho undo system |
| **GameConfig.cs** | Enums: ObjectName, WordType |

### 📁 Scripts/MainMenuController/
- **MainMenuManager.cs** - Quản lý main menu
- **MenuButton.cs** - Xử lý button trong menu
- **SceneTransitionManager.cs** - Chuyển scene
- **GlitchText.cs** - Hiệu ứng text glitch

### 📁 Scripts/CutSceneController/
- **CutsceneManager.cs** - Quản lý cutscene

## Entity System

### Entity.cs
Mọi đối tượng trong game đều là Entity:

**Properties:**
- `objectName` - Loại object (Chi, TheWatcher, Em, Da, Tuong, Hoa)
- `isText` - Có phải cục chữ không
- `wordType` - Loại chữ (nếu là text)
- `isYou/isPush/isStop/isWin` - Trạng thái luật hiện tại
- `dustParticle` - Particle effect khi di chuyển (tùy chọn)

**Methods:**
- `SetGridPosition(Vector2Int)` - Di chuyển đến vị trí grid
- `SetMovingAnimation(bool, Vector2Int)` - Bật/tắt animation + dust theo hướng
- `SnapToGrid()` - Snap về vị trí lưới gần nhất

### Luật (Rules)
Ngữ pháp: `[CHỦ] LÀ [VỊ]`
- Ví dụ: "CHỊ LÀ BẠN" → Object Chi có isYou = true
- "THE WATCHER LÀ BẠN" → Object TheWatcher có isYou = true (ngang hàng với CHỊ)
- "ĐÁ LÀ ĐẨY" → Object Da có isPush = true

## Grid System

### GridConfig (ScriptableObject)
- `cellSize` - Kích thước mỗi ô (mặc định 1)
- `gridWidth/gridHeight` - Kích thước lưới
- `autoCenter` - Tự động căn giữa tại (0,0)

### GridManager
- Chuyển đổi World ↔ Grid position
- Vẽ grid trong Scene view
- Kiểm tra bounds

## Input

### Phím tắt
| Phím | Chức năng |
|------|-----------|
| WASD / Arrow Keys | Di chuyển |
| Z hoặc Ctrl+Z | Undo |
| R | Restart level |
| G | Snap all to grid (debug) |

## Dust Particle Effect

### Cách setup:
1. Thêm ParticleSystem vào prefab entity
2. Cấu hình ParticleSystem:
   - **Emission**: Rate over Time = 0, Rate over Distance = 25
   - **Shape**: Circle, Radius = 0.2
   - **Start Lifetime**: 0.3-0.6
   - **Start Size**: 0.05-0.15
   - **Start Color**: (0.8, 0.8, 0.8, 0.6)
3. Kéo ParticleSystem vào slot `Dust Particle` trong Entity component

### Tính năng:
- Dust tự động bật khi di chuyển, tắt khi dừng
- Rotation của shape tự động xoay theo hướng di chuyển:
  - Up: 90°
  - Down: -90°
  - Left: 180°
  - Right: 0°

## Animation

Entity.cs không còn auto-find Animator nữa. Nếu cần animation:
1. Tự thêm Animator component vào GameObject
2. Tự viết script riêng để điều khiển animation

## Undo System

- UndoManager lưu stack các GameState
- Mỗi bước di chuyển tự động save state
- Max undo steps: 100 (có thể config)

## Scenes

- **MainMenu** - Menu chính
- **MainScence** - Gameplay chính
- **Cutscene** - Cutscene

## Dependencies

- Unity Input System (new)
- Unity Particle System

## Notes

- Tất cả entities tự động snap về grid khi start (nếu autoSnapOnStart = true)
- Nếu không có luật BẠN nào, CHỊ tự động là BẠN (autoEnableChiAsPlayer)
- Cache entities theo grid position để optimize collision check
- Các khối chữ sprite 24×24 px cần đặt **Scale = 3.6** để vừa khít với kích thước 1 ô entity
