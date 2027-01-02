## v3.14.0 での変更

- 設定に「今すぐ更新を確認」と「起動時に自動更新を確認（GitHub）」を追加しました。起動時の確認は初期設定でオフです。
- 更新に同意すると、署名付きの更新情報と ZIP のサイズ・SHA-256 を検証し、本体と構図をバックアップして置き換えます。再起動後に反映されます。
- Unity Bridge の機能変更はありません。

旧版からは **AvatarThumbnailStudio-v3.14.0-win-x64.zip** を手動で新しいフォルダーに展開し、AvatarThumbnailStudio.exe を起動してください。Unity から開く場合は新しい EXE を指定してください。

Windows 10 / 11 x64、.NET Framework 4.8 向けです。署名対象は更新情報（.manifest）です。EXE の Authenticode 署名はありません。ZIP の SHA-256 は .sha256 で確認できます。

## Unity から使う場合

VCC または ALCOM に次のリポジトリ URL を登録し、**Avatar Thumbnail Studio Bridge** を追加してください。

`https://github.com/gifumaster/avatar-thumbnail-studio/releases/latest/download/index.json`

Unity で三面図を撮影して Studio に送り、生成結果を VRChat SDK に反映できます。アップロードは SDK で内容を確認してから行ってください。旧版を Assets に導入済みの場合は、二重導入を避けてください。

[導入手順と使い方](https://github.com/gifumaster/avatar-thumbnail-studio/blob/v3.14.0/README.md) · [不具合の報告](https://github.com/gifumaster/avatar-thumbnail-studio/issues)
