# Studio 更新署名の復旧手順

v3.14.0 から UpdateKey.xml と RecoveryKey.xml のどちらかの署名が必要です。予備鍵にも通常鍵と同じ更新権限があります。通常鍵の紛失時に限って使い、両方の秘密鍵を失った場合は手動での再配布が必要です。

## 今すぐ行う保管作業

1. 鍵を生成した Windows ユーザーで、エクスプローラーのアドレス欄に %LOCALAPPDATA%\StudioRecovery-3140 を入力します。recovery.pem は暗号化した PKCS#8 秘密鍵です。これだけを専用の USB メモリなどへコピーします。GitHub、共有フォルダー、同期ドライブには置かないでください。
2. 録画やログ取得のない自分専用の Windows PowerShell 画面で次のコマンドを実行します。表示されたパスワードを USB とは別の、PC を失っても使えるパスワード管理庫や紙の金庫に保管します。チャットに貼らないでください。password.dpapi は現在のユーザー用で、別の PC で使うバックアップにはなりません。

```powershell
$secret = Get-Content "$env:LOCALAPPDATA\StudioRecovery-3140\password.dpapi" | ConvertTo-SecureString
[Net.NetworkCredential]::new("",$secret).Password
```

3. 信頼できるオフライン環境で PowerShell 7.5 以降を開き、配布ソースのルートで以下を実行します。E: は実際の保存媒体に変更します。パスワードはプロンプトに入力します。Key matches が表示されることを確認します。sign-update.ps1 と公開鍵 XML も検証済みのコピーを保管してください。

```powershell
.\sign-update.ps1 -RecoveryPem E:\recovery.pem -VerifyOnly
```

4. コピーの検証後、元の PC の一時保管フォルダーから recovery.pem と password.dpapi を削除し、ごみ箱も確認します。媒体を取り外して施錠保管します。検証前に元のファイルを消さないでください。

## 通常の署名用 PC を失った場合

1. 信頼できる新しい Windows ユーザー環境と検証済みのソースを準備します。旧 UpdateKey.xml を退避してから Windows PowerShell 5.1 で .\sign-update.ps1 -Initialize を実行し、新しい通常鍵を生成します。RecoveryKey.xml は維持します。旧版の公開鍵と新しい通常公開鍵が異なることを確認します。
2. 既存の全正式版より高い版番号を指定し、新しい通常公開鍵と従来の予備公開鍵を含めてビルド・テストします。配布 ZIP を作り、内容を確認します。
3. オフラインの PowerShell 7.5 以降で次を実行します。パスと版番号は実際の値に変更します。秘密鍵をリポジトリにコピーしないでください。

```powershell
.\sign-update.ps1 -RecoveryPem E:\recovery.pem -Zip .\AvatarThumbnailStudio-v3.14.1-win-x64.zip
```

4. 媒体を外し、正式リリースに同一の ZIP、.sha256、.zip.manifest、.zip.manifest.sig を添付します。署名情報は署名から1年後（UTC の AddYears(1)）の UTC 日付開始時に失効します。旧クライアントは予備鍵で復旧版を検証します。その後は新しい通常鍵で署名できます。
5. 復旧版を飛ばした旧クライアントは新しい通常鍵を認識しません。最新版しか確認しないため、移行期間は最新の正式版にも予備鍵で署名するか、復旧版の手動導入を案内します。鍵の漏えいが疑われる場合、旧クライアントは漏えい鍵も信用するため、別経路での周知と信頼できる版の手動導入も必要です。
