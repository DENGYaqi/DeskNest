# Release notes · 版本记录

## 1.0.0 · Release candidate / 待发布

- A tray popup in Simplified Chinese, English, Japanese and French. Starts with a layout snapshot and a single Analyze button.
- File families and connected regions drive suggestions. Preview highlights the original and proposed cells.
- Explicit Organize and Restore actions. Up to 50 local layouts with duplicate suppression and checks for occupied cells.
- Portable x64 EXE and per-user Windows MSI, with SHA-256 checksums.

首次公开版本支持四语界面、启动记录、分析预览、按确认优化及连续恢复。安装版和免安装版共用本机历史。暂未提供数字签名。

### Before a stable release

Verify install and uninstall on a clean Windows x64 test profile. Test a real Explorer move and restore there. Keep auto-arrange and mixed-DPI limitations visible. This release candidate is unsigned.

### Roadmap · 后续方向

- Validate more Windows display configurations, including mixed DPI and taskbars on other edges.
- Improve filename grouping for unsegmented Chinese and Japanese text using false-positive tests.
- Evaluate code signing and WinGet distribution after the initial release.
