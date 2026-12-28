## 構図プリセットの更新

標準プリセット全34種類を、単体26種類、二面8種類の順に並べました。番号はそのままです。ファイル名に「二面」が含まれる画像は一覧の末尾にまとまります。

- 11 風になびく振り向きの左手を修正
- 13 正面と肩越しの振り返りを全身で並べた二面構図
- 14 ピースと前かがみの二面構図
- 23 背中合わせの左右を異なるポーズに変更
- 27 腕組みで見下ろす
- 34 膝に手をついて覗き込む

## v3.7.0 から更新する場合

**ZIP は新しいフォルダーに展開してください。** 旧版に上書きすると、名前が変わった13・14・27・34の古い画像も一覧に残ります。LayoutPresets に独自に追加した画像があれば、その画像だけ新しいフォルダーにコピーしてください。EXE の場所を変えた場合は Bridge の設定で選び直してください。

Bridge はバージョン番号のみの更新です。今回の変更は Studio 単体の更新で利用できます。

## Windows 版を使う

下の **Assets** で **AvatarThumbnailStudio-v3.7.1-win-x64.zip** をダウンロードし、展開して AvatarThumbnailStudio.exe を起動してください。Windows 10 / 11 x64、.NET Framework 4.8 向けです。コード署名はありません。ZIP の SHA-256 は同名の .sha256 ファイルで確認できます。

- 顔と構図をそれぞれ名前付きで保存し、別の衣装でも再利用できます。
- 画像の貼り付け、生成履歴からの再生成、衣装タグの判定に対応しました。
- 手動生成は ChatGPT に画像と指示を貼り付けます。自動生成は別途公式 Codex CLI とログインが必要です。参照画像を外部 AI に送信できるか、事前に各素材の利用条件をご確認ください。

## Unity から使う場合

VCC または ALCOM に次のリポジトリ URL を登録し、**Avatar Thumbnail Studio Bridge** を追加してください。

`https://github.com/gifumaster/avatar-thumbnail-studio/releases/latest/download/index.json`

Unity で三面図を撮影して Studio に送り、生成結果を VRChat SDK に反映できます。アップロードは SDK で内容を確認してから行ってください。旧版を Assets に導入済みの場合は、二重導入を避けてください。

[導入手順と使い方](https://github.com/gifumaster/avatar-thumbnail-studio/blob/v3.7.1/README.md) · [不具合の報告](https://github.com/gifumaster/avatar-thumbnail-studio/issues)
