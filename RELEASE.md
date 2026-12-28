## Bridge の三面図撮影を自動補正

頭頂部や靴底の見切れを減らすため、仮撮影した輪郭から中心と倍率を自動調整します。3方向の倍率を統一し、上下約5%以上、左右約3%以上の余白を目安にします。追加設定は不要です。

**撮影の自動補正を使うには、VCC または ALCOM で Bridge を 3.7.0 に更新してください。**

## Studio の更新

- 「背景・世界観」に「白背景＋シルエット影」を追加しました。人物の輪郭に沿った薄いグレーの影を右下に少しずらすよう指示します。
- 標準の構図プリセットを10種類追加し、全34種類にしました。

「構図ライブラリ」→「標準プリセット」でサンプルを選び、「選択した構図を適用」を押してください。保存済みの構図は「自分の構図」から使えます。

**更新時も ZIP 全体を展開し、AvatarThumbnailStudio.exe と LayoutPresets フォルダーを同じ場所に置いてください。**

### 新しい構図

- 25 片膝を立てて座る
- 26 二面：煽りと俯瞰
- 27 かめはめ波
- 28 走り出し
- 29 両手で頬を包む
- 30 手をかざして遠くを見る
- 31 高台に腰掛ける
- 32 両腕を伸ばす
- 33 片膝で着地
- 34 横顔で投げキス

## Windows 版を使う

下の **Assets** で **AvatarThumbnailStudio-v3.7.0-win-x64.zip** をダウンロードし、展開して AvatarThumbnailStudio.exe を起動してください。Windows 10 / 11 x64、.NET Framework 4.8 向けです。コード署名はありません。ZIP の SHA-256 は同名の .sha256 ファイルで確認できます。

- 顔と構図をそれぞれ名前付きで保存し、別の衣装でも再利用できます。
- 画像の貼り付け、生成履歴からの再生成、衣装タグの判定に対応しました。
- 手動生成は ChatGPT に画像と指示を貼り付けます。自動生成は別途公式 Codex CLI とログインが必要です。参照画像を外部 AI に送信できるか、事前に各素材の利用条件をご確認ください。

## Unity から使う場合

VCC または ALCOM に次のリポジトリ URL を登録し、**Avatar Thumbnail Studio Bridge** を追加してください。

`https://github.com/gifumaster/avatar-thumbnail-studio/releases/latest/download/index.json`

Unity で三面図を撮影して Studio に送り、生成結果を VRChat SDK に反映できます。アップロードは SDK で内容を確認してから行ってください。旧版を Assets に導入済みの場合は、二重導入を避けてください。

[導入手順と使い方](https://github.com/gifumaster/avatar-thumbnail-studio/blob/v3.7.0/README.md) · [不具合の報告](https://github.com/gifumaster/avatar-thumbnail-studio/issues)
