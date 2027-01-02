## v3.15.0 での変更

- ソロとペアの画風プリセットを共通化しました。「画風」のボタンを押すと、同じ人物を描いた6種類の見本から選べます。
- 「元画像の画風を維持」「アニメ調」「セル塗り」「水彩画」「厚塗り」「色鉛筆」に対応します。初期値はソロが「元画像の画風を維持」、ペアが「アニメ調」です。
- 見本はアプリに内蔵しています。選ぶだけで画像生成や外部送信が行われることはありません。以前のペア設定も引き継げます。
- Unity Bridge の機能変更はありません。

**v3.14.0 からの更新**　設定の「今すぐ更新を確認」を押し、更新後に Studio を再起動してください。自作構図はバックアップから必要なものを戻してください。

**手動での導入**　AvatarThumbnailStudio-v3.15.0-win-x64.zip を新しいフォルダーに展開し、AvatarThumbnailStudio.exe を起動してください。Unity から開く場合は新しい EXE を指定してください。

Windows 10 / 11 x64、.NET Framework 4.8 向けです。署名対象は更新情報（.manifest）です。EXE の Authenticode 署名はありません。ZIP の SHA-256 は .sha256 で確認できます。

## Unity から使う場合

VCC または ALCOM に次のリポジトリ URL を登録し、**Avatar Thumbnail Studio Bridge** を追加してください。

`https://github.com/gifumaster/avatar-thumbnail-studio/releases/latest/download/index.json`

Unity で三面図を撮影して Studio に送り、生成結果を VRChat SDK に反映できます。アップロードは SDK で内容を確認してから行ってください。旧版を Assets に導入済みの場合は、二重導入を避けてください。

[導入手順と使い方](https://github.com/gifumaster/avatar-thumbnail-studio/blob/v3.15.0/README.md) · [不具合の報告](https://github.com/gifumaster/avatar-thumbnail-studio/issues)
