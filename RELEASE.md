## v3.15.1 での変更

- 公式構図と自作構図の保存先を分けました。公式構図は LayoutPresets、自作構図は更新対象外の %LOCALAPPDATA%\AvatarThumbnailStudio\CustomPresets に保存します。「構図ライブラリ」→「自分の構図」→「保存先を開く」で確認できます。
- 起動時に同じフォルダー内の公式構図フォルダーと認識できた旧バックアップを調べ、追加・編集された PNG / JPEG を取り込みます。同名で内容が違う場合は連番を付けます。
- v3.15.1 以降から次の版への更新に成功すると、直前のバックアップを1世代残します。安全に整理できない世代は削除しません。初回起動だけでは旧バックアップは削除しません。
- Unity Bridge の機能変更はありません。

**v3.14.0・v3.15.0 からの更新**　設定の「今すぐ更新を確認」を押し、更新後に Studio を再起動してください。「自分の構図」で移行結果を確認できます。

**手動での導入**　AvatarThumbnailStudio-v3.15.1-win-x64.zip を新しいフォルダーに展開してください。別の場所にある旧版の自作構図は、元ファイルを残したまま「自分の構図」の保存先へコピーし、「再読み込み」を押してください。Unity から開く場合は新しい EXE を指定してください。

Windows 10 / 11 x64、.NET Framework 4.8 向けです。署名対象は更新情報（.manifest）です。EXE の Authenticode 署名はありません。ZIP の SHA-256 は .sha256 で確認できます。

## Unity から使う場合

VCC または ALCOM に次のリポジトリ URL を登録し、**Avatar Thumbnail Studio Bridge** を追加してください。

`https://github.com/gifumaster/avatar-thumbnail-studio/releases/latest/download/index.json`

Unity で三面図を撮影して Studio に送り、生成結果を VRChat SDK に反映できます。アップロードは SDK で内容を確認してから行ってください。旧版を Assets に導入済みの場合は、二重導入を避けてください。

[導入手順と使い方](https://github.com/gifumaster/avatar-thumbnail-studio/blob/v3.15.1/README.md) · [不具合の報告](https://github.com/gifumaster/avatar-thumbnail-studio/issues)
