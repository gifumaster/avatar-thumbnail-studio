# 開発者向けガイド

[README に戻る](../README.md) · [操作ガイド](guide.md)

## ソースからのビルド

Windows x64 の .NET Framework 付属コンパイラと WPF を使用します。リポジトリのルートで実行します。

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\test.ps1
```

Studio.cs と Studio.xaml が画面と起動処理を担当します。Studio は partial class で分割しており、ビルド対象は build.ps1 の $sources に列挙しています。StudioTests.cs はテストビルド専用です。

| 機能 | Studio | Unity（Bridge/Editor） |
|---|---|---|
| 画面、Hierarchy | Studio.cs、Studio.xaml | StudioBridge.cs、HierarchyIcon.cs |
| 画像、顔ライブラリ、撮影 | Images.cs、FaceLibrary.cs、Sketch.cs | AvatarCapture.cs |
| 設定、生成履歴 | Settings.cs、Preferences.cs、Sessions.cs、History.cs | StudioBridge.cs |
| 生成と指示文 | Generation.cs、Prompts.cs、Engine.cs、Manual.cs | — |
| セッションと受信確認 | UnityBridge.cs | StudioSession.cs |
| タグ判定、SDK 登録 | Tags.cs | SDKIntegration.cs |

Unity 側も同じ StudioBridge クラスの各ファイルをまとめて導入してください。単一の .cs だけを差し替えるとコンパイルできません。

icon.ps1 はアイコンの再作成用です。通常のビルドにネットワークや CLI は不要です。

## 配布とテスト

`package-vpm.ps1` は dist に Bridge の ZIP と SHA-256 付き index.json を生成します。GitHub Actions は v3.11.0 形式のタグで Bridge と index.json をリリースの下書きに添付します。一覧は最新版のみです。VPM に移行する際は Assets/AvatarThumbnailStudio の旧インポート分を先に取り外してください。

`test.ps1` は Studio の入出力を確認します。Unity 側は空の検証専用プロジェクトに SDK 3.10.6、NDMF 1.15.4 と Bridge を導入し、tests/BridgeProbe.cs を Assets/Editor にコピーして Unity の `-batchmode -quit -executeMethod BridgeProbe.Run` で確認できます。プロジェクト直下に source.png と face.png を書き出します。SDK のテストは実際の Builder クラスと画像 UI にテストデータを設定して行い、ログイン・アップロードは行いません。

## 更新ファイルの署名（配布担当者向け）
Windows PowerShell 5.1 を使います。公開鍵は UpdateKey.xml からビルド時に埋め込まれます。対応する秘密鍵は初期化した Windows ユーザーの CSP コンテナー AvatarThumbnailStudio.Release.1 にあり、エクスポートできません。GitHub Actions には渡しません。通常鍵を失った場合は [復旧鍵の手順](recovery.md) に従います。

1. 信頼できるローカル環境で正式版の配布 ZIP を作成し、内容と版番号を確認します。GitHub から取得した未検証のファイルには署名しないでください。
2. この PC で .\sign-update.ps1 -Zip .\AvatarThumbnailStudio-v3.14.0-win-x64.zip を実行します。版番号は対象に合わせます。
3. 正式リリースに署名対象と同一の ZIP と、生成された .zip.manifest および .zip.manifest.sig を添付します。CI は Bridge と index.json を添付した下書きを作成します。署名した ZIP と .sha256、署名情報の計4点を追加し、全6点の照合後に公開します。署名情報は通常鍵・復旧鍵ともに発行から1年後（UTC の AddYears(1)）の UTC 日付の開始時に失効します。必要に応じて再署名し、両ファイルを更新します。
