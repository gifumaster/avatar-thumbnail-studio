## v3.11.2 での変更

- Bridge が Unity エディター起動時に未処理の Avatar Changer 通知を削除します。スクリプトの再読み込み時には削除しません。
- 削除できないファイルはスキップします。Avatar Changer は未インストールでも構いません。Windows 版を既に v3.11.0 以降でお使いの場合は Bridge の更新のみで利用できます。

## Avatar Changer 連携と構図プリセットの整理

**旧版に上書きせず、ZIP を新しいフォルダーに展開してください。** 構図番号を変更したため、旧ファイルが残ると重複します。Unity で Studio の場所を指定済みの場合は、新しい EXE を選び直してください。

- Bridge を VCC / ALCOM で 3.11.2 に更新すると、SDK でのアバターアップロードやサムネイル・タグの保存後に、[Avatar Changer](https://github.com/gifumaster/vrc_avatar_changer3/releases/latest) 0.1.25 以降が該当アバターを再取得します。Studio の起動は不要です。
- 通知はアバター ID、作者 ID、日時、イベント名、形式のバージョンを含み、PC 内に保存されます。画像や認証情報は通知に含みません。[動作と保存先](https://github.com/gifumaster/avatar-thumbnail-studio/blob/v3.11.2/docs/guide.md#avatar-changer-との連携)
- 正面バストアップと見返り全身を並べた二面構図を追加し、計54種類になりました。女性向けは01〜42に振り直し、二面構図を33〜42にまとめました。男性向けの番号は変更ありません。[新旧番号表](https://github.com/gifumaster/avatar-thumbnail-studio/blob/v3.11.2/docs/preset-numbers.md)

## Windows 版を使う

下の **Assets** で **AvatarThumbnailStudio-v3.11.2-win-x64.zip** をダウンロードし、展開して AvatarThumbnailStudio.exe を起動してください。Windows 10 / 11 x64、.NET Framework 4.8 向けです。コード署名はありません。ZIP の SHA-256 は同名の .sha256 ファイルで確認できます。

- 顔と構図をそれぞれ名前付きで保存し、別の衣装でも再利用できます。
- 画像の貼り付け、生成履歴からの再生成、衣装タグの判定に対応しました。
- 手動生成は ChatGPT に画像と指示を貼り付けます。自動生成は別途公式 Codex CLI とログインが必要です。参照画像を外部 AI に送信できるか、事前に各素材の利用条件をご確認ください。

## Unity から使う場合

VCC または ALCOM に次のリポジトリ URL を登録し、**Avatar Thumbnail Studio Bridge** を追加してください。

`https://github.com/gifumaster/avatar-thumbnail-studio/releases/latest/download/index.json`

Unity で三面図を撮影して Studio に送り、生成結果を VRChat SDK に反映できます。アップロードは SDK で内容を確認してから行ってください。旧版を Assets に導入済みの場合は、二重導入を避けてください。

[導入手順と使い方](https://github.com/gifumaster/avatar-thumbnail-studio/blob/v3.11.2/README.md) · [不具合の報告](https://github.com/gifumaster/avatar-thumbnail-studio/issues)
