<p align="center"><a href="./README.md">简体中文</a> · <a href="./README.en.md">English</a> · <a href="./README.ja.md">日本語</a> · <a href="./README.fr.md">Français</a></p>

<h1 align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="./assets/logo/wordmark-dark.svg">
    <img src="./assets/logo/wordmark-light.svg" alt="DeskNest" width="320">
  </picture>
  <br>
  Desktop icon layouts for Windows
</h1>

<p align="center"><strong>Your desktop, your habits.</strong></p>

<p align="center">
  <a href="#start"><img src="./assets/logo/platform.svg" alt="Platform · Windows x64"></a>
  <a href="#start"><img src="./assets/logo/ui.svg" alt="UI · 4 languages"></a>
  <a href="./LICENSE"><img src="./assets/logo/license.svg" alt="License · Apache 2.0"></a>
  <a href="https://github.com/DENGYaqi/DeskNest/actions/workflows/windows.yml"><img src="https://github.com/DENGYaqi/DeskNest/actions/workflows/windows.yml/badge.svg?branch=main" alt="Windows CI"></a>
  <a href="./CHANGELOG.md"><img src="./assets/logo/version.svg" alt="Version · v1.0.0"></a>
</p>

<p align="center">
  <strong><a href="https://github.com/DENGYaqi/DeskNest/releases/latest/download/DeskNest-Setup.msi">Install MSI ↗</a></strong>
  &nbsp; · &nbsp; <a href="https://github.com/DENGYaqi/DeskNest/releases/latest/download/DeskNest.exe">Portable EXE</a>
  &nbsp; · &nbsp; <a href="#start">Quick start</a>
</p>

<p align="center">
  <img src="./assets/demo/layout.gif" width="920" alt="Simulated desktop · Analyze, organize and restore. Two icons move. Ten stay put.">
  <br><sub>Simulated desktop · Analyze, organize and restore. Two icons move. Ten stay put.</sub>
</p>

Projects on the left, spreadsheets on the right, and a new PDF in the middle of your wallpaper. **DeskNest** looks for an empty spot in the groups you already use.

This small Windows tray app remembers your layout. Inspect its suggestions, apply them when ready and step back to a previous layout when needed.

## From a snapshot to a restore

1. **Open the app.** It records the layout immediately and docks above the taskbar. Hide it with the minus button and reopen it from the tray.
2. **Analyze.** When the progress bar finishes, select **Details** to compare positions. Select **Preview**, switch to the desktop and press Esc to end the overlay.
3. **Organize.** One click applies all suggestions after a fresh layout check and backup. Review Details first if unsure.
4. **Restore.** Step back to the previous usable layout. Repeat to go further back. Identical consecutive layouts count only once.

<p align="center">
  <img src="./assets/screenshots/en-ready.png" width="315" alt="From a snapshot to a restore">
  &nbsp; <img src="./assets/screenshots/en-restore.png" width="315" alt="Check the destination. Organize when ready. Restore when needed.">
</p>

<a id="start"></a>

## Quick start

Windows x64 with .NET Framework 4.8. The app follows your system language. Right-click the tray icon and choose **Language · 语言** to switch between Chinese, English, Japanese and French. This returns you to the start screen.

- **Installer** · Run [DeskNest-Setup.msi](https://github.com/DENGYaqi/DeskNest/releases/latest/download/DeskNest-Setup.msi) and launch from Start. Installs for the current user without adding a desktop shortcut.
- **Portable** · Run [DeskNest.exe](https://github.com/DENGYaqi/DeskNest/releases/latest/download/DeskNest.exe) directly. Both builds share local history.
- Verify the source and `SHA256SUMS.txt` on [Releases](https://github.com/DENGYaqi/DeskNest/releases). The binaries are unsigned. Compare each SHA-256 hash before installing or running.

## Why these two cells?

| File | Before | Proposed | Evidence |
|---|:---:|:---:|---|
| Atlas July.pdf | R05C06 | R02C12 | Two Atlas PDFs share a region with one matching gap. |
| Budget v2.xlsx | R05C08 | R02C10 | One empty cell between v1 and v3 in the same column. |

Rows (R) and columns (C) start at 1 in the top left. DeskNest maps occupied cells, then counts file types and name tokens in connected regions. It only proposes destinations on the same screen. Ties and competing claims leave the icons in place.

**Cautious** mode considers isolated files and outliers that complete a three-file series. **Full** mode also considers folders, shortcuts and other files, counting visible files by type one level inside each folder. System icons stay locked.

| [![Before](./assets/screenshots/before.png)](./assets/screenshots/before.png) | [![Proposed](./assets/screenshots/after.png)](./assets/screenshots/after.png) |
|:---:|:---:|
| Before | Proposed |

## Data and boundaries

Up to 50 snapshots live in `%LOCALAPPDATA%\DeskNest\History`. They include paths, positions, creation times and display configuration. No cloud analysis or telemetry. DeskNest leaves file names, file locations, icon colors, wallpaper and auto-arrange settings alone. Restoring a layout cannot recover deleted files.

Disabled controls may indicate no clear matches, no older layout, an unaligned grid or Windows auto-arrange. Right-click the tray icon and select **Analyze again** after external changes. Mixed-DPI displays still need hardware validation.

## Build from source

Run in Windows PowerShell from the repository root. The first command compiles and runs simulated tests. The second fetches a hash-checked WiX package and builds the MSI. Outputs go to `out`.

```powershell
.\scripts\build.ps1 -Test
.\scripts\package.ps1
```

[Architecture and privacy](docs/architecture.md) · [Roadmap](CHANGELOG.md) · [Contributing](CONTRIBUTING.md) · [Security](SECURITY.md)

## About the Author

<a href="https://github.com/DENGYaqi"><img align="right" src="https://avatars.githubusercontent.com/u/24281553?s=200" alt="GitHub avatar" width="100" height="100"></a>

**[@DENGYaqi](https://github.com/DENGYaqi)** · AI R&D lead and independent developer

I earned my master’s degree at Sorbonne University, where I specialized in natural language processing. I now work on AI agents and their harnesses, knowledge graphs, and backend architecture.

**DeskNest started with a PDF in the middle of my desktop.**

I keep projects on the left and spreadsheets and reference material on the right. One day I tried to tidy up just that PDF and a spreadsheet. Even my most-used folders ended up somewhere else. So I built DeskNest to remember your layout, show you what would move, and let you restore it all in one click.

**Make everyday life more fun with AI.**

| Platform | Link or handle |
|---|---|
| Website | [dengyaqi.github.io](https://dengyaqi.github.io/en/) |
| Tech blog | [Read my articles](https://dengyaqi.github.io/en/blog/) |
| GitHub | [Public repositories](https://github.com/DENGYaqi?tab=repositories) |
| Email | [yaqidengtravail@gmail.com](mailto:yaqidengtravail@gmail.com) |
| WeChat | `bah_oui_cest_moi` |

Get in touch to talk about engineering, open source, or business opportunities.

---

Commercial use, modification and redistribution are permitted under Apache-2.0. Follow its attribution, licensing and change notice requirements when redistributing.

<p align="center"><strong>Check the destination. Organize when ready. Restore when needed.</strong></p>
<p align="center"><a href="./AUTHORS.md">Credits</a> · <a href="./LICENSE">Apache-2.0</a> · <a href="./NOTICE">NOTICE</a> · <a href="./TRADEMARK.md">Brand</a></p>
