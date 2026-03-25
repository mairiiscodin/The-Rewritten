# Repository Guidelines

## Project Structure & Module Organization
This repository is a Unity 6 project rooted at `D:\PJ\GameJam`. Gameplay code lives in `Assets/Scripts`, split by feature: `Core` for grid, entity, and rule systems; `Input`, `Scene`, `Dialogue`, `MainMenu`, `MiniGame`, `Camera`, `UI`, and `Effects` for supporting systems. Scenes are stored in `Assets/Scenes`. Art and content are under `Assets/Sprites`, `Assets/Resources`, `Assets/Font`, `Assets/GameData`, and `Assets/Effect`. Engine and package configuration live in `Packages/` and `ProjectSettings/`.

## Build, Test, and Development Commands
Open the project in Unity Editor `6000.3.9f1` for normal development.

```powershell
Unity.exe -projectPath D:\PJ\GameJam
```

Use batch mode for CI-style verification from the repo root:

```powershell
Unity.exe -batchmode -projectPath D:\PJ\GameJam -quit -logFile Logs\editmode.log -runTests -testPlatform EditMode
Unity.exe -batchmode -projectPath D:\PJ\GameJam -quit -buildWindows64Player Build\GameJam.exe
dotnet build GameJam.sln
```

`-runTests` executes Unity Test Framework suites when present. `dotnet build` is useful for a fast C# compile check, but Unity remains the source of truth.

## Coding Style & Naming Conventions
Use 4-space indentation and keep braces on their own lines, matching existing C# files. Public types, methods, and serialized fields use `PascalCase`; private fields use `_camelCase`; constants use `PascalCase`. Keep MonoBehaviour scripts focused on one responsibility and place them in the closest feature folder. Preserve Unity `.meta` files and avoid renaming asset folders without updating scene references.

## Testing Guidelines
The project includes `com.unity.test-framework`, but no dedicated test assemblies are checked in yet. Add new tests under `Assets/Tests/EditMode` or `Assets/Tests/PlayMode`, with filenames ending in `Tests.cs`. Prefer Edit Mode tests for rule parsing and grid logic, and Play Mode tests for scene flow, input, and transitions.

## Commit & Pull Request Guidelines
Recent history uses short, imperative commit messages such as `Add WinZone and CameraFollow components...` and `Update scene references...`. Follow that pattern: lead with the behavior change, keep the subject under about 72 characters when possible, and group related asset/meta changes in the same commit. PRs should include a concise summary, affected scenes or systems, linked issues, and screenshots or short clips for visual changes.

## Asset & Configuration Notes
Do not commit `Library/`, `Temp/`, or `Logs/` outputs. When adding scenes, register them in Build Settings and verify references in `SceneTransitionManager` and menu flow scripts.
