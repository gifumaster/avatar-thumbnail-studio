## Studio の更新

- 生成履歴の行を右クリックし「保存フォルダーを開く」を選ぶと、その履歴のフォルダーをエクスプローラーで開けます。
- 通常生成と戦闘カットインの表情リストの末尾に「狡猾な笑み」を追加しました。
- 標準の構図プリセットに5種類を追加し、全39種類になりました。

## 新しい構図

- 35 後頭部に手を添えて片膝を曲げる
- 36 両腕を広げて首をかしげる
- 37 肩に手を添えて歩く
- 38 横向き俯瞰の自撮り
- 39 片腕を預けて腰に手を添える

## 更新方法

ZIP 全体を新しいフォルダーに展開し、EXE と LayoutPresets を同じ場所に置いてください。独自に追加した画像は新しい LayoutPresets にコピーしてください。EXE の場所が変わった場合は Bridge の設定で選び直してください。

Bridge はバージョン番号のみの更新です。今回の機能は Studio の更新だけで利用できます。

## Windows 版を使う

下の **Assets** で **AvatarThumbnailStudio-v3.8.0-win-x64.zip** をダウンロードし、展開して AvatarThumbnailStudio.exe を起動してください。Windows 10 / 11 x64、.NET Framework 4.8 向けです。コード署名はありません。ZIP の SHA-256 は同名の .sha256 ファイルで確認できます。

- 顔と構図をそれぞれ名前付きで保存し、別の衣装でも再利用できます。
- 画像の貼り付け、生成履歴からの再生成、衣装タグの判定に対応しました。
- 手動生成は ChatGPT に画像と指示を貼り付けます。自動生成は別途公式 Codex CLI とログインが必要です。参照画像を外部 AI に送信できるか、事前に各素材の利用条件をご確認ください。

## Unity から使う場合

VCC または ALCOM に次のリポジトリ URL を登録し、**Avatar Thumbnail Studio Bridge** を追加してください。

`https://github.com/gifumaster/avatar-thumbnail-studio/releases/latest/download/index.json`

Unity で三面図を撮影して Studio に送り、生成結果を VRChat SDK に反映できます。アップロードは SDK で内容を確認してから行ってください。旧版を Assets に導入済みの場合は、二重導入を避けてください。

[導入手順と使い方](https://github.com/gifumaster/avatar-thumbnail-studio/blob/v3.8.0/README.md) · [不具合の報告](https://github.com/gifumaster/avatar-thumbnail-studio/issues)
