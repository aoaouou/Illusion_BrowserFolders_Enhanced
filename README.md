# Illusion 游戏文件夹浏览器 · 增强版 / Browser Folders Enhanced

基于 [ManlyMarco/Illusion_BrowserFolders](https://github.com/ManlyMarco/Illusion_BrowserFolders) v4.0.2 的增强分支，为 **AI少女（AI-Syoujyo）** 和 **HoneySelect2（HS2）** 的**游戏内选角色场景**补上子文件夹浏览支持。

原版只支持 Maker（角色创建）和 Studio 的子文件夹浏览；游戏本体里选择角色的场景（AI 的 STR/设置场景、HS2 的设置/组队/男性/玩家选择等）不弹文件夹窗口。本分支用一个轻量独立的浏览器窗口补齐这些场景。

> 这是第三方修改版，与原插件不兼容共存（本版已包含原版全部功能）。如需回退，用原版 dll 覆盖即可。

![folder preview](https://user-images.githubusercontent.com/39247311/77538502-230b7e80-6ea0-11ea-8722-79f93138e2f6.PNG)

---

## 中文

### 功能
- 保留原版全部功能：Maker / Studio 的角色、服装、场景子文件夹浏览。
- **新增**：游戏内所有选角色场景的子文件夹浏览（覆盖原版空白）。
- **Ctrl+R** 在任何场景打开/关闭文件夹窗口（快捷键可在配置里改）。
- 轻量窗口：树形层级列表、打开当前文件夹、刷新列表、可拖拽缩放、吞鼠标防误触。
- 切换子文件夹后角色列表自动刷新，能读取子文件夹里的角色卡。

### 支持的场景
| 游戏 | 场景 |
|---|---|
| AI少女 | 游戏内通用选角色窗口（STR 场景、设置等） |
| HoneySelect2 | 设置角色选择 / 组队 / 男性角色 / 玩家选择（`ConfigCharaSelectUI`、`GroupCharaSelectUI`、`MaleCharaSelectUI`、`STRPlayerCharaSelectUI`） |

> 说明：HS2 的 `STRCharaSelectUI`（后宫/特殊场景）的角色来自存档已登记列表、不扫描目录，本次未改动该场景。

### 使用方法
1. 先安装对应游戏最新版 [Illusion ModdingAPI](https://github.com/IllusionMods/IllusionModdingAPI) 及其依赖。
2. 从 [Releases](../../releases) 下载对应游戏的 dll，放进游戏的 `BepInEx\plugins` 目录（覆盖原 `*_BrowserFolders.dll`）。
3. 启动游戏。Maker / Studio 的用法与原版一致；游戏内任意场景按 **Ctrl+R** 打开文件夹窗口。
4. 点文件夹切换角色目录；「打开当前文件夹」用资源管理器定位；「刷新列表」重建缓存。
5. 快捷键可在 `BepInEx\config\marco.FolderBrowser.cfg` 的 `Toggle folder window hotkey` 修改。

### 为何这样实现（技术说明）
游戏内场景**不能**复用原版的 `BaseFolderBrowser` / `FolderTreeView`：实测在主游戏场景绘制该树会导致游戏无响应。因此新增的 `MainGameCharaBrowser` 是一个完全独立的轻量 IMGUI 窗口，只用两个经过验证安全的手段：
1. Harmony Transpiler 改写 `GameCharaFileInfoAssist.CreateCharaFileInfoList` 的扫描路径；
2. 极简 IMGUI 绘制（不建 FileSystemWatcher、不用 FolderTreeView）。
Maker / Studio 仍走原版逻辑，互不影响。

### 编译
1. 克隆本仓库。
2. 用 Visual Studio 2022 打开 `Illusion_BrowserFolders.sln`，安装 .NET Framework 4.6 开发工具。
3. 或用命令行：`cd src\AI_BrowserFolders && dotnet build -c Release`（HS2 同理进 `src\HS2_BrowserFolders`）。
4. 产物在 `bin\AI` / `bin\HS2`。

### 致谢与许可
基于 ManlyMarco 的开源项目（GPL-3.0），保留原许可。新增代码同样遵循 GPL-3.0。

---

## English

An enhanced fork of [ManlyMarco/Illusion_BrowserFolders](https://github.com/ManlyMarco/Illusion_BrowserFolders) v4.0.2, adding subfolder browsing to the **in-game character picker scenes** of **AI-Syoujyo** and **HoneySelect2**.

The upstream plugin only supports subfolders in Maker and Studio. In-game character selection scenes had no folder window. This fork fills that gap with a small standalone browser window.

> This is a third-party modified build and is not meant to be installed alongside the original (it already includes all original features). To revert, overwrite with the original dll.

### Features
- All upstream features kept: subfolder browsing in Maker / Studio (characters, outfits, scenes).
- **New**: subfolder browsing for all in-game character pickers.
- **Ctrl+R** toggles the folder window in any scene (configurable).
- Lightweight window: tree-style list, open current folder, refresh, draggable/resizable, consumes mouse input to avoid clicking through.
- Switching folders refreshes the character list automatically; cards in subfolders load correctly.

### Covered scenes
| Game | Scenes |
|---|---|
| AI-Syoujyo | Shared in-game character picker (STR scenes, settings, etc.) |
| HoneySelect2 | Config character select / group / male / player select (`ConfigCharaSelectUI`, `GroupCharaSelectUI`, `MaleCharaSelectUI`, `STRPlayerCharaSelectUI`) |

> Note: HS2 `STRCharaSelectUI` (harem/special scenes) reads characters registered in the save rather than scanning folders, so it is not modified.

### How to use
1. Install the latest [Illusion ModdingAPI](https://github.com/IllusionMods/IllusionModdingAPI) for your game (with prerequisites).
2. Download the dll for your game from [Releases](../../releases) and put it in `BepInEx\plugins` (overwriting the original `*_BrowserFolders.dll`).
3. Start the game. Maker / Studio work as before; in-game press **Ctrl+R** to open the folder window.
4. Click folders to switch directories; "Open current folder" reveals it in Explorer; "Refresh list" rebuilds the cache.
5. Change the hotkey via `BepInEx\config\marco.FolderBrowser.cfg` → `Toggle folder window hotkey`.

### Why it is implemented this way
Reusing upstream `BaseFolderBrowser` / `FolderTreeView` in main-game scenes makes the game hang (verified). The new `MainGameCharaBrowser` is therefore a fully independent lightweight IMGUI window using only two verified-safe techniques:
1. A Harmony transpiler rewriting the scan path in `GameCharaFileInfoAssist.CreateCharaFileInfoList`;
2. Minimal IMGUI drawing (no FileSystemWatcher, no FolderTreeView).
Maker / Studio still use upstream logic, so nothing conflicts.

### How to compile
1. Clone this repository.
2. Open `Illusion_BrowserFolders.sln` in Visual Studio 2022 with .NET Framework 4.6 dev tools installed.
3. Or via CLI: `cd src\AI_BrowserFolders && dotnet build -c Release` (same for `src\HS2_BrowserFolders`).
4. Outputs are in `bin\AI` / `bin\HS2`.

### Credits & license
Based on ManlyMarco's open-source project (GPL-3.0); original license retained. New code is also GPL-3.0.
