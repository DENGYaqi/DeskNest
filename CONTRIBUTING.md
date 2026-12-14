# Contributing · 参与贡献

Start with a reproducible example using invented names and row/column numbers. Open an issue or submit a focused pull request from your fork. Do not include personal desktop snapshots, absolute user paths or registry exports.

## Local development

Use Windows x64, Windows PowerShell 5.1 and .NET Framework 4.8. No Visual Studio installation or package restore is needed for the app. Build from the repository root.

```powershell
.\scripts\build.ps1 -Test
.\scripts\package.ps1
```

The second step downloads [WiX 3.14.1](https://github.com/wixtoolset/wix3/releases/tag/wix3141rtm) and checks its SHA-256 before packaging. For offline packaging, pass `-WixBin` with the path to an extracted copy. Do not commit the generated `out` folder.

- Keep the default mode conservative. Any change to scoring needs a positive example and an ambiguous case that leaves icons alone.
- Preserve the distinction between inspection and explicit execution. Do not use a personal Windows desktop as a write test.
- Check all four languages in the tray and README. Keep the screenshot fixture synthetic.
- By submitting changes you agree to license your contributions under [Apache-2.0](LICENSE).

请使用虚构文件名和格子坐标描述问题。先运行模拟测试，再提交变更。请勿上传历史、真实桌面截图、个人路径或构建目录。界面和首页变更请同步检查中英日法四个版本。
