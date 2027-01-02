## v3.16.0 での変更

- 単体とペアの生成履歴を新しい順に最大30件ずつ表示します。読み込み中も検索や採用済みの絞り込みができます。
- 履歴情報と縮小画像を再利用し、「画像のみ」では表示位置の周辺だけを描画します。
- 厚塗り・色鉛筆・アニメ調の線、陰影、髪や衣装の描き方を具体的に指定するようにしました。
- Unity Bridge の機能変更はありません。

**旧版からの更新**　v3.14.0 以降は設定の「今すぐ更新を確認」を押し、更新後に Studio を再起動してください。既存の履歴は移行作業なしで使えます。

**手動での導入**　AvatarThumbnailStudio-v3.16.0-win-x64.zip を新しいフォルダーに展開してください。別の場所にある旧版の自作構図は、元ファイルを残したまま「自分の構図」の保存先へコピーし、「再読み込み」を押してください。Unity から開く場合は新しい EXE を指定してください。

Windows 10 / 11 x64、.NET Framework 4.8 向けです。署名対象は更新情報（.manifest）です。EXE の Authenticode 署名はありません。ZIP の SHA-256 は .sha256 で確認できます。

## Unity から使う場合

VCC または ALCOM に次のリポジトリ URL を登録し、**Avatar Thumbnail Studio Bridge** を追加してください。

`https://github.com/gifumaster/avatar-thumbnail-studio/releases/latest/download/index.json`

Unity で三面図を撮影して Studio に送り、生成結果を VRChat SDK に反映できます。アップロードは SDK で内容を確認してから行ってください。旧版を Assets に導入済みの場合は、二重導入を避けてください。

[導入手順と使い方](https://github.com/gifumaster/avatar-thumbnail-studio/blob/v3.16.0/README.md) · [不具合の報告](https://github.com/gifumaster/avatar-thumbnail-studio/issues)
