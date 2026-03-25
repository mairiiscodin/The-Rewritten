# The Rewritten

## Overview
A 2D puzzle game inspired by Baba Is You, where players move word blocks to construct rules and solve levels by altering world behavior.

## Project Structure

### 📁 Scripts/GamePlay/
Core gameplay scripts:

| File | Description |
|------|-------------|
| **GameManager.cs** | Manages entities, active rules, and win conditions |
| **MovementController.cs** | Handles movement, pushing logic, and smooth transitions |
| **Entity.cs** | Base representation of all game objects (player, rocks, walls, words, etc.) |
| **IGridEntity.cs** | Interface for grid based entities |
| **GridManager.cs** | Controls grid logic and scene visualization |
| **GridConfig.cs** | ScriptableObject for grid size and positioning settings |
| **InputHandler.cs** | Processes keyboard input (movement, undo, restart) |
| **UndoManager.cs** | Stores move history for undo functionality |
| **GameState.cs** | Saves state snapshots for undo system |
| **GameConfig.cs** | Defines enums such as ObjectName and WordType |

### 📁 Scripts/MainMenuController/
- **MainMenuManager.cs**: Controls main menu flow  
- **MenuButton.cs**: Handles menu button interactions  
- **SceneTransitionManager.cs**: Manages scene loading transitions  
- **GlitchText.cs**: Creates glitch text visual effects  

### 📁 Scripts/CutSceneController/
- **CutsceneManager.cs**: Handles cutscene progression and timing  

## Entity System

### Entity.cs
All interactive objects inherit from **Entity**.

### Main Properties
- `objectName`: Object category (Chi, TheWatcher, Em, Rock, Wall, Flower)  
- `isText`: Determines whether the object is a word block  
- `wordType`: Word classification for text entities  
- `isYou / isPush / isStop / isWin`: Active rule states  
- `dustParticle`: Optional movement particle effect  

### Main Methods
- `SetGridPosition(Vector2Int)` updates grid position  
- `SetMovingAnimation(bool, Vector2Int)` controls movement animation and particles  
- `SnapToGrid()` aligns entity to nearest grid cell  

## Rule System

Rule syntax follows:

**[SUBJECT] IS [PROPERTY]**

Examples:
- **NGUOI LA CHI** → Chi becomes controllable  
- **NGUOI LA TA** → The Watcher becomes controllable  
- **DA LA DAY** → Rocks become pushable  

## Grid System

### GridConfig (ScriptableObject)
- `cellSize`: Size of each grid cell (default = 1)  
- `gridWidth / gridHeight`: Grid dimensions  
- `autoCenter`: Automatically centers grid at origin  

### GridManager
- Converts world positions to grid positions  
- Draws grid in Scene view  
- Validates bounds  

## Input Controls

| Key | Function |
|-----|----------|
| WASD / Arrow Keys | Move |
| Z or Ctrl+Z | Undo |
| R | Restart level |
| G | Snap all entities to grid (debug) |

## Particle Effects

### Dust Movement Effect
Each entity can optionally use a particle system during movement.

### Features
- Activates while moving, stops when idle  
- Automatically rotates based on movement direction  

## Undo System

- Stores previous states using a stack based system  
- Saves automatically after each move  
- Maximum undo steps: 100  

## Scenes

- **MainMenu**: Main menu interface  
- **MainScene**: Core gameplay scene  
- **Cutscene**: Story cutscene scene  

## Dependencies

- Unity Input System  
- Unity Particle System  

## Notes

- Entities automatically snap to grid at start if enabled  
- If no active **YOU** rule exists, Chi becomes controllable by default  
- Grid position caching is used for collision optimization  
- Word block sprites (24×24 px) use **Scale = 3.6** for correct grid fit  
