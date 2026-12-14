<p align="center"><a href="./README.md">简体中文</a> · <a href="./README.en.md">English</a> · <a href="./README.ja.md">日本語</a> · <a href="./README.fr.md">Français</a></p>

<h1 align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="./assets/logo/wordmark-dark.svg">
    <img src="./assets/logo/wordmark-light.svg" alt="DeskNest" width="320">
  </picture>
  <br>
  桌面小窝
</h1>

<p align="center"><strong>让桌面记住你的习惯。</strong></p>

<p align="center">
  <a href="#start"><img src="./assets/logo/platform.svg" alt="Platform · Windows x64"></a>
  <a href="#start"><img src="./assets/logo/ui.svg" alt="UI · 4 languages"></a>
  <a href="./LICENSE"><img src="./assets/logo/license.svg" alt="License · Apache 2.0"></a>
  <a href="https://github.com/DENGYaqi/DeskNest/actions/workflows/windows.yml"><img src="https://github.com/DENGYaqi/DeskNest/actions/workflows/windows.yml/badge.svg?branch=main" alt="Windows CI"></a>
  <a href="./CHANGELOG.md"><img src="./assets/logo/version.svg" alt="Version · v1.0.0"></a>
</p>

<p align="center">
  <strong><a href="https://github.com/DENGYaqi/DeskNest/releases/latest/download/DeskNest-Setup.msi">一键安装 MSI ↗</a></strong>
  &nbsp; · &nbsp; <a href="https://github.com/DENGYaqi/DeskNest/releases/latest/download/DeskNest.exe">免安装 EXE</a>
  &nbsp; · &nbsp; <a href="#start">快速上手</a>
</p>

<p align="center">
  <img src="./assets/demo/layout.gif" width="920" alt="模拟桌面演示 · 分析、确认整理、恢复原位。只移动 2 个图标，其余 10 个保持原位。">
  <br><sub>模拟桌面演示 · 分析、确认整理、恢复原位。只移动 2 个图标，其余 10 个保持原位。</sub>
</p>

你把项目放在左边，把表格和资料排在右边。新下载的 PDF 却落在了桌面正中。**DeskNest** 会在原来的分区里寻找合适的空格，先让你看到它准备放在哪里。

这款 Windows 托盘工具会记录桌面布局。你可以只看建议，满意后再整理，也可以回到上一次布局。

## 从记录到恢复

1. **打开即记录。** 面板停在任务栏上方。点减号隐藏，点托盘图标再打开。
2. **开始分析。** 进度条完成后，点「查看详情」比较原位和目标格。点「在桌面预览」，切到桌面查看标记，按 Esc 结束。
3. **一键优化。** 点击即执行全部建议。软件先复核和备份，再调整坐标。有疑问就先看详情。
4. **一键恢复。** 回到上一份可用布局。连续点击可继续回退，重复分析不会把同一布局存两次。

<p align="center">
  <img src="./assets/screenshots/zh-ready.png" width="315" alt="从记录到恢复">
  &nbsp; <img src="./assets/screenshots/zh-restore.png" width="315" alt="先看位置，再决定。想回去时，点一键恢复。">
</p>

<a id="start"></a>

## 快速上手

适用于 Windows x64，需 .NET Framework 4.8。界面跟随系统语言，右键托盘图标，打开 **Language · 语言** 可切换中、英、日、法。切换后回到开始界面。

- **安装版**　运行 [DeskNest-Setup.msi](https://github.com/DENGYaqi/DeskNest/releases/latest/download/DeskNest-Setup.msi)，从开始菜单打开。只为当前用户安装，不创建桌面快捷方式。
- **免安装版**　直接运行 [DeskNest.exe](https://github.com/DENGYaqi/DeskNest/releases/latest/download/DeskNest.exe)。两版共用本机布局历史。
- 在 [Releases](https://github.com/DENGYaqi/DeskNest/releases) 核对来源和 `SHA256SUMS.txt`。当前版本未签名。安装或运行前，请核对文件的 SHA-256。

## 两个空格是怎么找到的？

| 文件 | 原始布局 | 计划布局 | 依据 |
|---|:---:|:---:|---|
| Atlas July.pdf | R05C06 | R02C12 | 右侧同一区域已有两份 Atlas 系列 PDF，只有一个匹配空位。 |
| Budget v2.xlsx | R05C08 | R02C10 | 同列 v1 和 v3 之间有一格空位。 |

R 表示行，C 表示列，从左上角的 1 开始计数。DeskNest 先记录格子，再统计相邻区域中的类型和文件名关键词。它只在同一屏幕内推荐位置。候选得分相同或两个文件争抢同一格时，都留在原位。

**保守模式**默认只考虑孤立的普通文件和能补齐三份同系列文件空位的项目。**全面模式**还会评估文件夹、快捷方式和其他文件，并统计文件夹首层可见文件的类型。系统图标始终锁定。

| [![原始布局](./assets/screenshots/before.png)](./assets/screenshots/before.png) | [![计划布局](./assets/screenshots/after.png)](./assets/screenshots/after.png) |
|:---:|:---:|
| 原始布局 | 计划布局 |

## 数据与边界

布局历史保存在 `%LOCALAPPDATA%\DeskNest\History`，最多 50 份，含路径、坐标、创建时间与屏幕配置。程序没有联网分析或遥测，不会修改文件名、文件位置、图标颜色、壁纸或自动排列设置。恢复布局不能找回已删除的文件。

如果按钮变灰，可能是没有明确建议、没有旧布局、网格未对齐或 Windows 自动排列已开启。桌面发生变化后请右键托盘，选择「重新分析」。多屏混合缩放仍需实机验证。

## 源码构建

在 Windows PowerShell 中从项目根目录运行。第一条生成程序并执行模拟测试，第二条下载经校验的 WiX 工具并生成 MSI。输出在 `out`。

```powershell
.\scripts\build.ps1 -Test
.\scripts\package.ps1
```

[实现与隐私](docs/architecture.md) · [版本与路线图](CHANGELOG.md) · [参与贡献](CONTRIBUTING.md) · [安全反馈](SECURITY.md)

## 关于作者

<a href="https://github.com/DENGYaqi"><img align="right" src="https://avatars.githubusercontent.com/u/24281553?s=200" alt="GitHub 头像" width="100" height="100"></a>

**[@DENGYaqi](https://github.com/DENGYaqi)** · AI 研发主管，独立开发者

我在法国索邦大学读硕士时主修自然语言处理。现在主要做 AI 工程，关注智能体及其运行环境（Agent Harness）、知识图谱和后端架构。

**DeskNest 的故事，从桌面正中间的一份 PDF 开始。**

我习惯把项目放在左边，表格和资料放在右边。有一次，我只想整理那份 PDF 和一张表格，结果连常用的文件夹也换了位置。于是我做了 DeskNest，让它先记住你的布局。整理前可以预览，整理后也能一键恢复。

**用 AI 让生活更有趣。**

| 平台 | 链接或账号 |
|---|---|
| 个人网站 | [dengyaqi.github.io](https://dengyaqi.github.io/zh/) |
| 技术博客 | [阅读技术文章](https://dengyaqi.github.io/zh/blog/) |
| GitHub | [公开项目](https://github.com/DENGYaqi?tab=repositories) |
| 邮箱 | [yaqidengtravail@gmail.com](mailto:yaqidengtravail@gmail.com) |
| 微信 | `bah_oui_cest_moi` |

欢迎交流技术、开源项目与商业合作。

---

允许商业使用、修改和分发。再分发时请遵守 Apache-2.0 的许可、归属及修改声明要求。

<p align="center"><strong>先看位置，再决定。想回去时，点一键恢复。</strong></p>
<p align="center"><a href="./AUTHORS.md">项目署名</a> · <a href="./LICENSE">Apache-2.0</a> · <a href="./NOTICE">NOTICE</a> · <a href="./TRADEMARK.md">Brand</a></p>
