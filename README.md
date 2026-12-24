# Avatar Thumbnail Studio

二面図・三面図と顔アップをもとに、アバターのサムネイルや立ち絵を作る Windows 向けツールです。ポーズ、表情、カメラ、頭身を選んで生成指示を作り、結果を見比べて PNG に書き出せます。

**[Windows 版をダウンロード](https://github.com/gifumaster/avatar-thumbnail-maker/releases/latest)** · [不具合を報告](https://github.com/gifumaster/avatar-thumbnail-maker/issues)

![バトルカットインの設定画面。画像はテスト用の図形です](preview.png)

## はじめに

Windows 10 / 11 x64、.NET Framework 4.8 を想定しています。Releases の Assets から AvatarThumbnailStudio で始まる ZIP を取得し、展開して AvatarThumbnailStudio.exe を起動してください。インストーラーはありません。配布版はコード署名されていません。配布元を確認し、必要に応じて同梱先の Releases にある SHA-256 と照合してください。

1. 左側に正面・背面、または側面も含む画像を1枚ドロップします。入力は PNG / JPEG に対応します。
2. 必要なら顔アップを追加し、差し替え範囲を選びます。髪型まで合わせるときは頭頂から毛先まで見える資料がおすすめです。
3. 用途、スタイル、ポーズ、表情、撮影範囲などを選びます。バトルカットインでは専用のポーズと表情が使えます。
4. **アバター、衣装、髪型、アクセサリー、追加の顔画像すべてについて、外部AIへの送信・生成・加工が許可されていることを確認してください。** 不明な場合は送信を控えてください。チェックは利用者自身の確認であり、本アプリが規約への適合を保証するものではありません。

| 差し替え範囲 | 顔アップを基準にする部分 | 二面図・三面図を基準にする部分 |
|---|---|---|
| 顔のみ（初期値） | 顔立ち、目、メイク | 髪型、髪色、頭部装飾、衣装 |
| 顔＋髪型 | 顔、髪型、髪色 | 頭部装飾、衣装 |
| 頭部全体 | 顔、髪、耳、角、帽子、眼鏡、ピアスなど | 首から下の衣装、マフラーなど |

「固定」はメイン画像を変更しても顔画像と範囲を保持します。送信前に組み合わせを確認してください。生成結果の一致は保証できません。

## 2つの生成方法

### 手動生成（初回の設定）

CLI は不要です。「ChatGPTを開く」でブラウザを開き、「指示文をコピー」で貼り付けます。続けてメイン画像、顔アップの順にコピーし、その都度同じ入力欄に貼り付けてください。送信はご自身で行います。ChatGPT から保存した PNG / JPEG を右側へドロップすると履歴に入ります。ブラウザ側の指示文編集は履歴に反映されません。

### 自動生成（任意）

[公式 Codex CLI](https://developers.openai.com/codex/cli) が必要です。右上で自動生成を選び、「設定」から信頼できる公式 codex.exe を指定します。PowerShell で以下を実行すると候補を確認できます。

```powershell
Get-Command codex.exe -ErrorAction SilentlyContinue | Select-Object Source
Get-AppxPackage OpenAI.Codex | ForEach-Object { Join-Path $_.InstallLocation 'app\resources\codex.exe' }
```

指定した実行ファイルで login status を確認し、必要な場合は login から ChatGPT にログインしてください。「動作確認」は CLI の版・認証・機能フラグを調べます。アカウントの利用可否や画像生成の成功を保証しません。CLI 更新で場所や出力形式が変わった場合は再設定やアプリの更新が必要です。

「生成する」を押すと画像と指示が OpenAI のクラウドへ送られます。画像を読み込むだけでは送信されません。組み込み画像生成を使い、別途 API キーへの自動切り替えは行いません。モデル、利用枠、費用はサービスとアカウントの条件を確認してください。処理の停止後も送信済みの処理が続く場合があります。

## 保存とプライバシー

- 設定とモードは `%LOCALAPPDATA%\AvatarThumbnailStudio` にあります。履歴は既定でその下の projects、PNG 書き出し先は exports です。設定でそれぞれ変更できます。履歴フォルダの切り替えは既存データを移動しません。
- 画像と指示、名前、日時、設定を端末に保存します。アバター名欄は履歴用です。参照画像のコピーは失敗後も残る場合があります。履歴を削除しても書き出し済みの PNG や CLI 側のコピーは別に残ります。クリップボードの同期や保管は OS の設定に依存します。
- 「採用」は履歴の星印です。「PNG 保存」でプレビューを別ファイルに書き出せます。透明部分の有無を確認でき、比率が合わないときは切り抜き位置を調整できます。
- 問題報告に画像・個人名・認証情報・未加工ログを含めないでください。利用中のバージョンと再現手順を添えてください。

## ソースからのビルド

Windows x64 の .NET Framework 付属コンパイラと WPF を使用します。リポジトリのルートで実行します。

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\test.ps1
```

Studio.cs と Studio.xaml は UI と履歴、Engine.cs は CLI 連携、Manual.cs は手動生成を担当します。icon.ps1 はアイコンの再作成用です。通常のビルドにネットワークや CLI は不要です。

本ツールは個人開発の非公式アプリです。VRChat へのログインや自動アップロードは行いません。
