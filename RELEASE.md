## デッサン作成と生成履歴の画像一覧

- 構図ライブラリの「＋ デッサン作成」で参考画像から素体を作成し、「自分の構図」に保存できます。手動生成と自動生成に対応しています。通常のサムネイル生成ではデッサン作成を実行しません。
- 生成履歴の「画像のみ」で結果画像を一覧表示できます。
- 構図35〜39は元の絵を維持し、白い余白を加えて横長の4:3に変更しました。
- 40「こちらを向いて座り込む」と41「二面：腰に手を当てて煽りと俯瞰」を追加しました。標準プリセットは計53種類です。

更新時は ZIP を新しいフォルダーに展開し、EXE と LayoutPresets を一緒に使用してください。Bridge の機能に変更はありません。

## Windows 版を使う

下の **Assets** で **AvatarThumbnailStudio-v3.10.0-win-x64.zip** をダウンロードし、展開して AvatarThumbnailStudio.exe を起動してください。Windows 10 / 11 x64、.NET Framework 4.8 向けです。コード署名はありません。ZIP の SHA-256 は同名の .sha256 ファイルで確認できます。

- 顔と構図をそれぞれ名前付きで保存し、別の衣装でも再利用できます。
- 画像の貼り付け、生成履歴からの再生成、衣装タグの判定に対応しました。
- 手動生成は ChatGPT に画像と指示を貼り付けます。自動生成は別途公式 Codex CLI とログインが必要です。参照画像を外部 AI に送信できるか、事前に各素材の利用条件をご確認ください。

## Unity から使う場合

VCC または ALCOM に次のリポジトリ URL を登録し、**Avatar Thumbnail Studio Bridge** を追加してください。

`https://github.com/gifumaster/avatar-thumbnail-studio/releases/latest/download/index.json`

Unity で三面図を撮影して Studio に送り、生成結果を VRChat SDK に反映できます。アップロードは SDK で内容を確認してから行ってください。旧版を Assets に導入済みの場合は、二重導入を避けてください。

[導入手順と使い方](https://github.com/gifumaster/avatar-thumbnail-studio/blob/v3.10.0/README.md) · [不具合の報告](https://github.com/gifumaster/avatar-thumbnail-studio/issues)
