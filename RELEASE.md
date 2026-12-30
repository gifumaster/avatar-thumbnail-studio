## v3.13.3 での変更

- **ペア制作** を追加しました。二人の資料と13種類の構図を組み合わせ、役割交換、左右反転、表情、視線、身長差を指定できます。外見資料は一人につき1枚から使えます。
- ソロとペアでアバターの登録・呼び出しを共通化しました。ペアでは二人の組み合わせと設定も保存できます。
- ペア履歴で検索、★採用、画像のみ表示、名前・タグの編集、部分修正、ごみ箱への移動ができます。ペアアイコン用に左右の正方形を書き出せます。
- ソロでは左右の余白が広い場合に顔アップを追加する設定を用意し、構図67番を更新しました。ソロの構図は計79種類です。
- 旧版の構図が残らないよう、新しいフォルダーに展開してください。Unity Bridge の機能変更はありません。

下の **Assets** で **AvatarThumbnailStudio-v3.13.3-win-x64.zip** をダウンロードし、展開して AvatarThumbnailStudio.exe を起動してください。Windows 10 / 11 x64、.NET Framework 4.8 向けです。コード署名はありません。ZIP の SHA-256 は同名の .sha256 ファイルで確認できます。

- 顔と構図をそれぞれ名前付きで保存し、別の衣装でも再利用できます。
- 画像の貼り付け、生成履歴からの再生成、衣装タグの判定に対応しました。
- 手動生成は ChatGPT に画像と指示を貼り付けます。自動生成は別途公式 Codex CLI とログインが必要です。参照画像を外部 AI に送信できるか、事前に各素材の利用条件をご確認ください。

## Unity から使う場合

VCC または ALCOM に次のリポジトリ URL を登録し、**Avatar Thumbnail Studio Bridge** を追加してください。

`https://github.com/gifumaster/avatar-thumbnail-studio/releases/latest/download/index.json`

Unity で三面図を撮影して Studio に送り、生成結果を VRChat SDK に反映できます。アップロードは SDK で内容を確認してから行ってください。旧版を Assets に導入済みの場合は、二重導入を避けてください。

[導入手順と使い方](https://github.com/gifumaster/avatar-thumbnail-studio/blob/v3.13.3/README.md) · [不具合の報告](https://github.com/gifumaster/avatar-thumbnail-studio/issues)
