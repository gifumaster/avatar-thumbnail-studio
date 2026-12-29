## v3.11.3 での変更

- 女性向けの二面構図に43「立ち姿と顎に指を添えた顔アップ」と44「顎に両手を寄せた立ち姿と額に手をかざすポーズ」を追加しました。女性向け44種類、男性向け12種類の計56種類です。
- 構図画像で人物や手足が重なるとき、前後関係と隠れる範囲を保つよう生成指示を変更しました。
- 既存の構図番号はそのままです。Bridge の機能変更はありません。

下の **Assets** で **AvatarThumbnailStudio-v3.11.3-win-x64.zip** をダウンロードし、展開して AvatarThumbnailStudio.exe を起動してください。Windows 10 / 11 x64、.NET Framework 4.8 向けです。コード署名はありません。ZIP の SHA-256 は同名の .sha256 ファイルで確認できます。

- 顔と構図をそれぞれ名前付きで保存し、別の衣装でも再利用できます。
- 画像の貼り付け、生成履歴からの再生成、衣装タグの判定に対応しました。
- 手動生成は ChatGPT に画像と指示を貼り付けます。自動生成は別途公式 Codex CLI とログインが必要です。参照画像を外部 AI に送信できるか、事前に各素材の利用条件をご確認ください。

## Unity から使う場合

VCC または ALCOM に次のリポジトリ URL を登録し、**Avatar Thumbnail Studio Bridge** を追加してください。

`https://github.com/gifumaster/avatar-thumbnail-studio/releases/latest/download/index.json`

Unity で三面図を撮影して Studio に送り、生成結果を VRChat SDK に反映できます。アップロードは SDK で内容を確認してから行ってください。旧版を Assets に導入済みの場合は、二重導入を避けてください。

[導入手順と使い方](https://github.com/gifumaster/avatar-thumbnail-studio/blob/v3.11.3/README.md) · [不具合の報告](https://github.com/gifumaster/avatar-thumbnail-studio/issues)
