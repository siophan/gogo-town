# gogo-town 恢复项目

这是一个私有的工作仓库，目标是把 Go-Go Town（试玩版，IL2CPP 构建）恢复成可以在 Unity 6000.6 中打开和运行的项目。

## 目录结构

- `ExportedProject/`：Unity 项目本体，用 Unity 6000.6.9f1 打开这个文件夹。
  - `Assets/Recovery/`：恢复出来的游戏代码。这些是带 `[Restores("Type","Method")]` 标记的辅助代码，由 `Recovery/claude_rebuild.py` 织入 `Assets/Plugins/DWC.Core.dll`。
  - `Assets/Shaders/`：手写的 URP 替代着色器，依据原版的 D3D11 着色器字节码翻译而来。
- `Recovery/`：构建流程、工具、原生代码分析（ISIL 导出）、进度数据和备份。
- `AuxiliaryFiles/`：材质备份、隔离出来的资源，以及从导出结果中移除的桩 DLL。

## 在新电脑上运行

只要克隆仓库（或者从 GitHub 下载 ZIP），就能在编辑器里打开并游玩，不需要额外文件。

2026-12-11 在一台全新的 Windows 11 ARM64（D3D12）电脑上验证过：资源导入、启动检查和一整套走查全部通过，0 个错误。走查依次经过主菜单、新建小镇、开场剧情、角色走动，以及手机、地图、储物、目标、暂停五个界面。日常开发用的是 macOS（Metal）。

1. **仓库权限**：仓库是私有的，需要先被加为协作者。克隆下来大约 1 GB，没有使用 Git LFS。
2. **必须使用 Unity 6000.6.9f1**（changeset `8c45277fb9c5`）。可以通过 Unity Hub 安装（`unityhub://6000.6.9f1/8c45277fb9c5`），也可以直接下载安装包：
   - Windows x64：`https://download.unity3d.com/download_unity/8c45277fb9c5/Windows64EditorInstaller/UnitySetup64-6000.6.9f1.exe`
   - Windows ARM64：`https://download.unity3d.com/download_unity/8c45277fb9c5/WindowsArm64EditorInstaller/UnitySetupArm64-6000.6.9f1.exe`

   在中国大陆，Hub 和 `download.unity3d.com` 可能会被重定向到中国镜像，而中国镜像上没有这个版本。遇到这种情况，就在其他网络环境下载好安装包再拷过去。
3. **在 Unity Hub 里打开 `ExportedProject/` 文件夹**，不要打开仓库根目录。第一次导入大约需要 12 分钟，之后再打开就快了。
4. **打开 `Assets/Scenes/Loader.unity`，点 Play。** 这是唯一的启动场景，运行后进入主菜单，点"新小镇"开始新游戏。

只是在编辑器里玩的话，下一节列出的东西都不需要。只有重新跑恢复流程（`Recovery/claude_rebuild.py`）时才用得到。

已知限制：
- Windows x64 用的是同一套着色器和代码，但还没有实际运行过，目前只测过 ARM64。
- 联机和 Twitch 功能保持关闭（由 `P7Gates` 控制），游戏不会连接原开发商的服务器。

## 不在仓库里的内容

下面这些已被 `.gitignore` 排除，只有恢复流程才需要。新克隆的仓库要用到时，需要手动补回：

| 路径 | 如何补回 |
|---|---|
| `ExportedProject/Library`、`Temp`、`Logs`、`UserSettings` | Unity 第一次打开项目时会自动生成 |
| `AuxiliaryFiles/StreamingAssets_raw/` | 从游戏安装目录复制 `GGT_Data/StreamingAssets` |
| `Recovery/tools/dotnet/` | 构建用的 .NET SDK（参见 `Recovery/dotnet-install.log`） |
| `Recovery/tools/ilspy/`、`Recovery/tools/Cpp2IL/`、`Recovery/tools/Cpp2IL-source/` | 第三方工具，重新安装或重新克隆 |
| `Recovery/tools/asset-python/` | 装有 UnityPy 的 Python 虚拟环境，供 `Recovery/tools/shaders/*.py` 使用 |
| `Recovery/tools/**/bin`、`obj` | 对自研工具运行 `dotnet build` 生成 |
| `Recovery/codex-validation/` | Codex 的隔离验证副本（12 GB） |
| `Recovery/editor-profile/` | 批处理运行用的 Unity 编辑器配置 |
| `Captures/` | 走查录像（帧图和视频，几个 GB） |

## 构建

先关闭 Unity，然后运行：`python3 Recovery/claude_rebuild.py [--no-play]`。

默认关闭的功能代码，运行时开关在 `Recovery/par7-gates.txt`（参见 `ExportedProject/Assets/Recovery/States/P7Gates.cs`）。
