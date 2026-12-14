# 从桌面快照到恢复 · From capture to restore

```mermaid
flowchart LR
    A[Windows Shell] --> B[Local snapshot]
    B --> C[Grid and groups]
    C --> D[Suggestions]
    D --> E[Preview]
    D --> F{User action}
    E --> F
    F -->|Organize| G[Check and back up]
    G --> H[Position specific icons]
    H --> I[Verify all coordinates]
    F -->|Restore| J[Check previous layout]
    J --> H
```

## How it works

1. [DesktopReader.cs](../src/DesktopReader.cs) reads the Explorer desktop through the Shell folder view. Each capture includes parsing names, grid spacing and positions. DeskNest does not synthesize mouse input.
2. [Model.cs](../src/Model.cs) groups adjacent occupied cells horizontally and vertically per monitor. A layout is a source of clues, not a permanent preference profile. The app uses filename tokens and generic version suffixes. It does not infer meaning from file contents. Names without separators may produce fewer matches.
3. A clear gap in a three-file family takes precedence. Otherwise, look for empty cells inside another connected group of at least three items, next to a matching peer. Cautious mode expects two peers sharing a name token unless the file family matches. Shared terms, family, top types and top terms affect scores. Color and dates are descriptive. A tie or competing claim cancels the suggestion.
4. [TrayApp.cs](../src/TrayApp.cs) separates analysis, the optional preview overlay and explicit actions. [Program.cs](../src/Program.cs) renders the before and proposed grids. [Ui.cs](../src/Ui.cs) contains the four localizations.
5. [LayoutEngine.cs](../src/LayoutEngine.cs) checks the current layout and screen geometry, file identities and target occupancy. It records the starting layout before asking Explorer to reposition specific icons. It verifies the whole result. After a partial failure, rollback is attempted only for moved targets that can still be verified. Read the error if rollback stops.
6. Restore walks backwards through usable frames. It leaves new and missing files alone and never recreates files. It checks path and creation time, which are not cryptographic identities. Changed monitors, occupied cells and automatic arrangement can prevent restoration. Consecutive equal snapshots are deduplicated. After A → B → C, restore can return to B, then A.

## 隐私与移除 · Privacy and removal

- 程序在本机处理布局，不使用云服务、账户、遥测或自动更新。图标由 Windows Shell 提供。只打开或分析不会调整图标。
- 历史目录为 `%LOCALAPPDATA%\DeskNest\History`。本地 JSON 最多保留 50 份不同的连续布局记录，包含图标名称、路径、坐标、创建时间与屏幕配置。历史不加密，不应上传。语言选择保存在上一级的 `language.txt`。
- 分析时，程序在内存中使用文件属性、名称关键词、图标和颜色。全面模式额外统计首层文件类型，跳过隐藏项、系统项和重解析点。不会递归扫描或保存壁纸。
- 从托盘退出后，在 Windows 的「已安装的应用」中卸载，或移除免安装 EXE。卸载保留历史。若确定不再需要恢复，先退出程序，再手动删除上述历史目录。两种版本共用这份记录。

The app has no cloud service, telemetry or updater. Windows Shell provides icons. The local JSON history holds up to 50 layouts, including file paths, names, coordinates, creation times and screen metadata. It is unencrypted. Keep it private. Icon colors, other metadata and full-mode first-level file-type statistics are analyzed in memory. No recursive scan or wallpaper capture. A language preference is stored in `%LOCALAPPDATA%\DeskNest\language.txt`.

Quit from the tray before uninstalling from Windows Settings or deleting the portable EXE. History survives uninstall. Once you no longer need it, quit the app and remove only the History folder above. Both packages use the same history.

## Validation

Use [the simulated tests](../tests/SelfChecks.cs) to reproduce both README moves. The test executable compiles out real Shell capture and positioning. This protects developer desktops while exercising the layout engine, failure cases and WinForms flow. On the upstream main branch only, an additional [hosted check](../tests/hosted/verify.ps1) runs on a disposable GitHub Windows VM. It installs and removes the MSI, then builds a separate process to exercise Explorer with three synthetic files. That process verifies one proposed move and restores the full layout after reloading history. No VM history or desktop screenshots are uploaded. Mixed-DPI behavior still needs hardware validation.
