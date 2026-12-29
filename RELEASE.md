## v3.11.4 での変更

- 構図画像を設定すると「顔の向きを構図に忠実に合わせる」を選べます。オンにすると頭部・顎・首の角度を構図に合わせ、視線だけを調整するよう生成指示を追加します。初期値はオフで、生成履歴・プリセットにも保存します。
- 生成中でも履歴の閲覧・検索、画像や保存フォルダーの表示、三面図の拡大・切り替え、スクロールが可能になりました。履歴の復元・採用・削除、生成条件の変更は生成完了までロックします。
- 画面下部の「ログ」から生成ログを別ウィンドウで確認・コピーできます。
- 構図56種類・Bridgeの機能に変更はありません。v3.11.3のBridgeはそのまま利用できます。

下の **Assets** で **AvatarThumbnailStudio-v3.11.4-win-x64.zip** をダウンロードし、展開して AvatarThumbnailStudio.exe を起動してください。Windows 10 / 11 x64、.NET Framework 4.8 向けです。コード署名はありません。ZIP の SHA-256 は同名の .sha256 ファイルで確認できます。

- 顔と構図をそれぞれ名前付きで保存し、別の衣装でも再利用できます。
- 画像の貼り付け、生成履歴からの再生成、衣装タグの判定に対応しました。
- 手動生成は ChatGPT に画像と指示を貼り付けます。自動生成は別途公式 Codex CLI とログインが必要です。参照画像を外部 AI に送信できるか、事前に各素材の利用条件をご確認ください。

## Unity から使う場合

VCC または ALCOM に次のリポジトリ URL を登録し、**Avatar Thumbnail Studio Bridge** を追加してください。

`https://github.com/gifumaster/avatar-thumbnail-studio/releases/latest/download/index.json`

Unity で三面図を撮影して Studio に送り、生成結果を VRChat SDK に反映できます。アップロードは SDK で内容を確認してから行ってください。旧版を Assets に導入済みの場合は、二重導入を避けてください。

[導入手順と使い方](https://github.com/gifumaster/avatar-thumbnail-studio/blob/v3.11.4/README.md) · [不具合の報告](https://github.com/gifumaster/avatar-thumbnail-studio/issues)
