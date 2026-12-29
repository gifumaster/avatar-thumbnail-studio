## v3.12.0 での変更

- 生成結果のボタンや履歴の右クリックメニューから「部分修正」を開けます。手や顔、衣装などをブラシで指定し、手動・自動のどちらでも修正できます。
- 元画像と修正後を重ね、境界をドラッグして比較できます。標準では生成結果全体を保存します。「修正範囲外を元画像に戻す」をオンにすると、塗った部分だけを合成します。元の履歴は残ります。
- 部分修正では、切り抜き前の生成画像全体とマスク、必要に応じて顔や衣装の参照画像を使用します。[使い方と送信内容](https://github.com/gifumaster/avatar-thumbnail-studio/blob/v3.12.0/docs/guide.md#部分修正)
- Studio の更新だけで利用できます。Bridge の機能に変更はありません。

下の **Assets** で **AvatarThumbnailStudio-v3.12.0-win-x64.zip** をダウンロードし、展開して AvatarThumbnailStudio.exe を起動してください。Windows 10 / 11 x64、.NET Framework 4.8 向けです。コード署名はありません。ZIP の SHA-256 は同名の .sha256 ファイルで確認できます。

- 顔と構図をそれぞれ名前付きで保存し、別の衣装でも再利用できます。
- 画像の貼り付け、生成履歴からの再生成、衣装タグの判定に対応しました。
- 手動生成は ChatGPT に画像と指示を貼り付けます。自動生成は別途公式 Codex CLI とログインが必要です。参照画像を外部 AI に送信できるか、事前に各素材の利用条件をご確認ください。

## Unity から使う場合

VCC または ALCOM に次のリポジトリ URL を登録し、**Avatar Thumbnail Studio Bridge** を追加してください。

`https://github.com/gifumaster/avatar-thumbnail-studio/releases/latest/download/index.json`

Unity で三面図を撮影して Studio に送り、生成結果を VRChat SDK に反映できます。アップロードは SDK で内容を確認してから行ってください。旧版を Assets に導入済みの場合は、二重導入を避けてください。

[導入手順と使い方](https://github.com/gifumaster/avatar-thumbnail-studio/blob/v3.12.0/README.md) · [不具合の報告](https://github.com/gifumaster/avatar-thumbnail-studio/issues)
