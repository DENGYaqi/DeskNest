# Release notes · 版本记录

## 1.0.0 · 2026-12-14

- A tray popup in Simplified Chinese, English, Japanese and French. Starts with a layout snapshot and a single Analyze button.
- File families and connected regions drive suggestions. Preview highlights the original and proposed cells.
- Explicit Organize and Restore actions. Up to 50 local layouts with duplicate suppression and checks for occupied cells.
- Portable x64 EXE and per-user Windows MSI, with SHA-256 checksums.

首次公开版本支持四语界面、启动记录、分析预览、按确认优化及连续恢复。安装版和免安装版共用本机历史。暂未提供数字签名。

### Validation · 验证范围

Windows x64 checks cover 40 layout tests and 25 UI checks in each language. On a disposable Windows Server 2022 VM we verified an MSI install and uninstall, and moved one synthetic icon in Explorer, reloaded history and restored all positions. Mixed-DPI configurations remain unverified. Downloads are unsigned.

在独立 Windows 测试机上完成安装、卸载、单个测试图标移动和历史恢复。未验证多显示器混合缩放。

### Roadmap · 后续方向

- Validate more Windows display configurations, including mixed DPI and taskbars on other edges.
- Improve filename grouping for unsegmented Chinese and Japanese text using false-positive tests.
- Evaluate code signing and WinGet distribution after the initial release.
