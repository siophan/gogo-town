# gogo-town recovery project

Private working repository for restoring Go-Go Town (demo build, IL2CPP) as a Unity 6000.6 project.

## Layout

- `ExportedProject/` – the Unity project (open this folder in Unity 6000.6.9f1).
  - `Assets/Recovery/` – restored game code: `[Restores("Type","Method")]` helpers that `Recovery/claude_rebuild.py` weaves into `Assets/Plugins/DWC.Core.dll`.
  - `Assets/Shaders/` – hand-written URP stand-ins translated from the shipped D3D11 shader bytecode.
- `Recovery/` – build pipeline, tools, native analysis (ISIL dumps), progress data and backups.
- `AuxiliaryFiles/` – material backups, quarantined assets and removed stub DLLs from the export.

## Not in the repository

These are excluded by `.gitignore` and must be restored by hand on a fresh checkout:

| Path | How to get it back |
|---|---|
| `ExportedProject/Library`, `Temp`, `Logs`, `UserSettings` | Unity regenerates them on first open |
| `AuxiliaryFiles/StreamingAssets_raw/` | copy `GGT_Data/StreamingAssets` from the game install |
| `Recovery/tools/dotnet/` | .NET SDK used by the build (see `Recovery/dotnet-install.log`) |
| `Recovery/tools/ilspy/`, `Recovery/tools/Cpp2IL/`, `Recovery/tools/Cpp2IL-source/` | third-party tools, reinstall / reclone |
| `Recovery/tools/asset-python/` | Python venv with UnityPy, used by `Recovery/tools/shaders/*.py` |
| `Recovery/tools/**/bin`, `obj` | `dotnet build` the in-house tools |
| `Recovery/codex-validation/` | Codex's isolated validation copies (12 GB) |
| `Recovery/editor-profile/` | Unity editor profile for batch runs |

## Build

Unity must be closed: `python3 Recovery/claude_rebuild.py [--no-play]`.

Runtime switches for code that stays off by default: `Recovery/par7-gates.txt` (see `ExportedProject/Assets/Recovery/States/P7Gates.cs`).
