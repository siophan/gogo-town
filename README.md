# gogo-town recovery project

Private working repository for restoring Go-Go Town (demo build, IL2CPP) as a Unity 6000.6 project.

## Layout

- `ExportedProject/` – the Unity project (open this folder in Unity 6000.6.9f1).
  - `Assets/Recovery/` – restored game code: `[Restores("Type","Method")]` helpers that `Recovery/claude_rebuild.py` weaves into `Assets/Plugins/DWC.Core.dll`.
  - `Assets/Shaders/` – hand-written URP stand-ins translated from the shipped D3D11 shader bytecode.
- `Recovery/` – build pipeline, tools, native analysis (ISIL dumps), progress data and backups.
- `AuxiliaryFiles/` – material backups, quarantined assets and removed stub DLLs from the export.

## Running on a fresh machine

A plain clone (or GitHub ZIP) is enough to open and play the game in the editor. This was verified on a fresh Windows 11 ARM64 / D3D12 machine on 2026-12-11: import, boot check and a full walkthrough (front end → new town → intro → walking → phone, map, storage, goals, pause) ran with 0 errors. The macOS / Metal setup is the main development machine.

1. **Repository access.** The repository is private; ask to be added as a collaborator. A clone is about 1 GB (no Git LFS).
2. **Unity 6000.6.9f1 exactly** (changeset `8c45277fb9c5`). Install it through Unity Hub (`unityhub://6000.6.9f1/8c45277fb9c5`) or with the installer:
   - Windows x64: `https://download.unity3d.com/download_unity/8c45277fb9c5/Windows64EditorInstaller/UnitySetup64-6000.6.9f1.exe`
   - Windows ARM64: `https://download.unity3d.com/download_unity/8c45277fb9c5/WindowsArm64EditorInstaller/UnitySetupArm64-6000.6.9f1.exe`

   From mainland China, Hub and `download.unity3d.com` may redirect to the China mirror, which does not carry this build. In that case, download the installer somewhere else and copy it over.
3. **Open the `ExportedProject/` folder** in Unity Hub, not the repository root. The first import takes about 12 minutes; later opens are fast.
4. **Open `Assets/Scenes/Loader.unity` and press Play.** It is the only boot scene and leads to the front end ("新小镇" starts a new town).

You do not need any of the items in the next section to play in the editor. They are only needed to re-run the recovery pipeline (`Recovery/claude_rebuild.py`).

Known limits:
- Windows x64 uses the same shaders and code but has not been run yet; only ARM64 was tested.
- Online multiplayer and Twitch stay switched off (`P7Gates`). The game never contacts the original developer's servers.

## Not in the repository

These are excluded by `.gitignore`. They are only needed for the recovery pipeline, and must be restored by hand on a fresh checkout:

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
