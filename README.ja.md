<p align="center"><a href="./README.md">简体中文</a> · <a href="./README.en.md">English</a> · <a href="./README.ja.md">日本語</a> · <a href="./README.fr.md">Français</a></p>

<h1 align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="./assets/logo/wordmark-dark.svg">
    <img src="./assets/logo/wordmark-light.svg" alt="DeskNest" width="320">
  </picture>
  <br>
  Windows のデスクトップ配置を記録
</h1>

<p align="center"><strong>いつもの場所に、いつものアイコンを。</strong></p>

<p align="center">
  <a href="#start"><img src="./assets/logo/platform.svg" alt="Platform · Windows x64"></a>
  <a href="#start"><img src="./assets/logo/ui.svg" alt="UI · 4 languages"></a>
  <a href="./LICENSE"><img src="./assets/logo/license.svg" alt="License · Apache 2.0"></a>
  <a href="https://github.com/DENGYaqi/DeskNest/actions/workflows/windows.yml"><img src="https://github.com/DENGYaqi/DeskNest/actions/workflows/windows.yml/badge.svg?branch=main" alt="Windows CI"></a>
  <a href="./CHANGELOG.md"><img src="./assets/logo/version.svg" alt="Version · v1.0.0"></a>
</p>

<p align="center">
  <strong><a href="https://github.com/DENGYaqi/DeskNest/releases/latest/download/DeskNest-Setup.msi">MSI でインストール ↗</a></strong>
  &nbsp; · &nbsp; <a href="https://github.com/DENGYaqi/DeskNest/releases/latest/download/DeskNest.exe">ポータブル版 EXE</a>
  &nbsp; · &nbsp; <a href="#start">使い方</a>
</p>

<p align="center">
  <img src="./assets/demo/layout.gif" width="920" alt="デモ用のデスクトップで分析、整理、復元。移動するのは 2 個だけで、残りの 10 個はそのままです。">
  <br><sub>デモ用のデスクトップで分析、整理、復元。移動するのは 2 個だけで、残りの 10 個はそのままです。</sub>
</p>

左側にはプロジェクト、右側には表計算ファイル。ところが、ダウンロードしたばかりの PDF は画面の中央に。**DeskNest** は、すでにあるグループの中から、その PDF に合う空きマスを探します。

Windows の通知領域で動作し、アイコンの配置を記録します。提案を確認してから整理でき、必要なときは以前の配置に戻せます。

## 記録から復元まで

1. **開くと自動で記録。** パネルはタスクバーのすぐ上に表示されます。マイナスボタンで隠し、通知領域のアイコンで再表示できます。
2. **分析を開始。** 進行バーが消えたら「詳細」で変更前後を比較します。「プレビュー」を押してデスクトップに切り替えると移動先が表示されます。Esc キーで終了できます。
3. **整理する。** クリックすると配置を再確認して保存し、すべての提案を適用します。気になる場合は先に「詳細」を確認してください。
4. **元に戻す。** 直前の有効な配置を復元します。繰り返すとさらに前の配置に戻れます。同じ配置を続けて記録しても履歴は増えません。

<p align="center">
  <img src="./assets/screenshots/ja-ready.png" width="315" alt="記録から復元まで">
  &nbsp; <img src="./assets/screenshots/ja-restore.png" width="315" alt="移動先を確認してから整理。必要なときは元の配置へ。">
</p>

<a id="start"></a>

## 使い方

Windows x64 と .NET Framework 4.8 が必要です。初回はシステムの言語に従います。通知領域のアイコンを右クリックし、**Language · 语言** から中国語、英語、日本語、フランス語を選ぶと開始画面に戻ります。

- **インストーラー**　[DeskNest-Setup.msi](https://github.com/DENGYaqi/DeskNest/releases/latest/download/DeskNest-Setup.msi) を実行し、スタートメニューから起動します。現在のユーザーにのみインストールし、デスクトップにはショートカットを作成しません。
- **ポータブル版**　[DeskNest.exe](https://github.com/DENGYaqi/DeskNest/releases/latest/download/DeskNest.exe) を直接実行します。どちらの版も同じローカル履歴を使います。
- [Releases](https://github.com/DENGYaqi/DeskNest/releases) で配布元と `SHA256SUMS.txt` を確認してください。配布ファイルは未署名です。インストールや実行の前に SHA-256 を照合してください。

## この 2 マスを選ぶ理由

| ファイル | 変更前 | 整理案 | 根拠 |
|---|:---:|:---:|---|
| Atlas July.pdf | R05C06 | R02C12 | 同じ領域に Atlas の PDF が 2 つあり、条件に合う空きは 1 つです。 |
| Budget v2.xlsx | R05C08 | R02C10 | 同じ列の v1 と v3 の間が空いています。 |

左上を 1 行 1 列として、R が行、C が列を表します。DeskNest は上下左右に隣接するマスをまとめ、種類やファイル名の語句を集計します。移動先は同じ画面内に限ります。候補が同点の場合や複数のファイルが同じマスを必要とする場合は移動しません。

既定の**慎重モード**では、孤立した通常ファイルと、3 ファイルで構成されるシリーズの空きを埋める候補を調べます。**詳細モード**ではフォルダー、ショートカット、ほかのファイルも対象とし、フォルダー直下の表示ファイルを種類別に数えます。システムアイコンは常に固定です。

| [![変更前](./assets/screenshots/before.png)](./assets/screenshots/before.png) | [![整理案](./assets/screenshots/after.png)](./assets/screenshots/after.png) |
|:---:|:---:|
| 変更前 | 整理案 |

## データと制限事項

`%LOCALAPPDATA%\DeskNest\History` にパス、座標、作成日時、画面構成を含む履歴を最大 50 件保存します。クラウド解析やテレメトリはありません。ファイル名、保存場所、アイコンの色、壁紙、自動整列の設定は変更しません。削除したファイルは復元できません。

候補や履歴がない場合、グリッドがずれている場合、自動整列が有効な場合はボタンが無効になることがあります。配置が変わったら通知領域のメニューで「再分析」を選択してください。倍率の異なる複数画面は引き続き実機検証が必要です。

## ソースからビルド

プロジェクトのルートで Windows PowerShell を開きます。最初のコマンドでコンパイルと模擬テストを行い、次のコマンドで WiX をダウンロードしてハッシュ値を照合し、MSI を生成します。出力先は `out` です。

```powershell
.\scripts\build.ps1 -Test
.\scripts\package.ps1
```

[仕組みとプライバシー](docs/architecture.md) · [開発予定](CHANGELOG.md) · [開発への参加](CONTRIBUTING.md) · [セキュリティ](SECURITY.md)

## 作者について

<a href="https://github.com/DENGYaqi"><img align="right" src="https://avatars.githubusercontent.com/u/24281553?s=200" alt="GitHub のアバター" width="100" height="100"></a>

**[@DENGYaqi](https://github.com/DENGYaqi)** · AI 研究開発責任者・個人開発者

フランスのソルボンヌ大学の修士課程で自然言語処理を専攻しました。現在は AI エージェントとその実行環境（Agent Harness）、知識グラフ、バックエンドの設計に取り組んでいます。

**DeskNest を作るきっかけは、デスクトップの真ん中にあった PDF ファイルでした。**

私は左側にプロジェクト、右側に表計算ファイルや資料を置いています。ある日、その PDF と表計算ファイルの 2 つだけを整理するつもりが、よく使うフォルダーまで別の場所に移ってしまいました。そこで、いつもの配置を覚えておく DeskNest を作りました。整理する前に移動先を確認でき、元の配置にもワンクリックで戻せます。

**AI で毎日をもっと楽しく。**

| プラットフォーム | リンク・アカウント |
|---|---|
| 個人サイト | [dengyaqi.github.io](https://dengyaqi.github.io/ja/) |
| 技術ブログ | [記事を読む](https://dengyaqi.github.io/ja/blog/) |
| GitHub | [公開リポジトリ](https://github.com/DENGYaqi?tab=repositories) |
| メール | [yaqidengtravail@gmail.com](mailto:yaqidengtravail@gmail.com) |
| WeChat | `bah_oui_cest_moi` |

技術やオープンソースの話題、お仕事のご相談など、お気軽にご連絡ください。

---

Apache-2.0 の条件で商用利用、変更、再配布が可能です。再配布時はライセンス、帰属表示、変更通知に関する条件を守ってください。

<p align="center"><strong>移動先を確認してから整理。必要なときは元の配置へ。</strong></p>
<p align="center"><a href="./AUTHORS.md">クレジット</a> · <a href="./LICENSE">Apache-2.0</a> · <a href="./NOTICE">NOTICE</a> · <a href="./TRADEMARK.md">Brand</a></p>
