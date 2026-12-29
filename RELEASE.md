## v3.11.7 での変更

- 生成結果に「画像をコピー」を追加しました。「PNG 保存」と同じ範囲をコピーできます。切り抜き設定も反映されます。
- 履歴の右クリックメニューから、選んだ生成画像を元のサイズでコピーできます。生成中も利用できます。
- 透過PNGとビットマップの両形式でコピーします。透過の扱いは貼り付け先によって異なります。
- 39番「二面：立ちと座り」の座り姿を片膝に肘をついた頬杖ポーズに更新しました。番号とファイル名はそのままで、全62種類です。
- Bridge の機能変更はありません。v3.11.6 の Bridge を引き続き利用できます。

下の **Assets** で **AvatarThumbnailStudio-v3.11.7-win-x64.zip** をダウンロードし、展開して AvatarThumbnailStudio.exe を起動してください。Windows 10 / 11 x64、.NET Framework 4.8 向けです。コード署名はありません。ZIP の SHA-256 は同名の .sha256 ファイルで確認できます。

- 顔と構図をそれぞれ名前付きで保存し、別の衣装でも再利用できます。
- 画像の貼り付け、生成履歴からの再生成、衣装タグの判定に対応しました。
- 手動生成は ChatGPT に画像と指示を貼り付けます。自動生成は別途公式 Codex CLI とログインが必要です。参照画像を外部 AI に送信できるか、事前に各素材の利用条件をご確認ください。

## Unity から使う場合

VCC または ALCOM に次のリポジトリ URL を登録し、**Avatar Thumbnail Studio Bridge** を追加してください。

`https://github.com/gifumaster/avatar-thumbnail-studio/releases/latest/download/index.json`

Unity で三面図を撮影して Studio に送り、生成結果を VRChat SDK に反映できます。アップロードは SDK で内容を確認してから行ってください。旧版を Assets に導入済みの場合は、二重導入を避けてください。

[導入手順と使い方](https://github.com/gifumaster/avatar-thumbnail-studio/blob/v3.11.7/README.md) · [不具合の報告](https://github.com/gifumaster/avatar-thumbnail-studio/issues)
