# Avatar Thumbnail Studio

VRChat アバターの二面図・三面図から、ChatGPT でサムネイルや立ち絵を作る Windows アプリです。ソロ79種類とペア13種類の構図からポーズを選べます。Unity 連携を使えば、アバターの撮影から VRChat SDK への画像設定まで進められます。

**v3.16.0 の生成履歴**　単体・ペアとも新しい履歴から順次表示します。読み込み中も検索でき、「画像のみ」では表示範囲の周辺だけを読み込みます。厚塗り・色鉛筆・アニメ調の描画指示も見直しました。

**v3.15.1 の構図管理**　公式構図と自作構図の保存先を分けました。「構図ライブラリ」→「自分の構図」→「保存先を開く」から画像を追加できます。[更新とバックアップ](docs/guide.md#studio-の更新)

**v3.15.0 の画風プリセット**　ソロとペアで同じ6種類の見本を比較できます。ソロの初期値は「元画像の画風を維持」、ペアは「アニメ調」です。[画風の選び方](docs/guide.md#画風プリセット)

**v3.14.0 の更新機能**　設定から GitHub の正式版を確認できます。起動時の確認は初期設定でオフです。[更新手順](docs/guide.md#studio-の更新)

**v3.13.3 のペア制作**　ソロの「アバター ▾」とペアの「資料」で登録済みアバターを共有できます。上部の「ペア」から二人の外見資料を指定できます。1枚絵にも対応し、役割交換・左右反転・個別の表情や視線・ペア履歴・部分修正・アイコン分割が使えます。[ペアの操作ガイド](docs/guide.md#ペア制作)

**[Windows 版をダウンロード](https://github.com/gifumaster/avatar-thumbnail-studio/releases/latest)** · [紹介サイト](https://gifumaster.github.io/avatar-thumbnail-studio/) · [操作ガイド](https://github.com/gifumaster/avatar-thumbnail-studio/blob/main/docs/guide.md)

> [!WARNING]
> **画像生成とアカウントに関する注意**
>
> 素材の利用規約を確認し、外部 AI への送信・生成・加工が許可された画像だけを使ってください。
>
> 手動・自動ともに、入力画像や指示文、生成画像の内容によっては、画像の生成や出力がブロックされることがあります。ブロックだけでアカウントの制限が決まるわけではありませんが、[OpenAI 利用規約](https://openai.com/ja-JP/policies/terms-of-use/)や[使用に関するポリシー](https://openai.com/ja-JP/policies/usage-policies/)への違反と判断されると、利用制限・停止・アカウント削除の可能性があります。
>
> **入力内容と生成画像の取り扱いは利用者ご自身の責任です。これらに起因するアカウントへの措置について、開発者は責任を負いません。**

![Studio の操作画面。プレビューにはテスト用の図形を使用](preview.png)

## 最初の1枚を作る

Windows 10 / 11 x64、.NET Framework 4.8、インターネット接続、ChatGPT アカウントが必要です。配布版は未署名です。

1. **起動**　最新版の Assets から `AvatarThumbnailStudio-v…-win-x64.zip` を入手し、新しいフォルダーに展開します。`LayoutPresets` は EXE と同じ場所に置き、`AvatarThumbnailStudio.exe` を起動します。
2. **画像を追加**　正面・背面（あれば側面も）を1枚にまとめた PNG / JPEG を左側にドロップします。画像欄にマウスを置いて Ctrl+V でも貼り付けられます。
3. **構図を選択**　「構図ライブラリ」でポーズを選び、背景や表情を設定します。顔アップの追加は任意です。素材の利用条件を確認してチェックを入れます。
4. **生成**　下のどちらかの方法で画像を作ります。手や衣装などを直すには「部分修正」で範囲を塗り、元画像と比較して新しい履歴に保存できます。仕上がりを確認したら「PNG 保存」で書き出します。

| 生成方法 | 操作 |
|---|---|
| 手動（ChatGPT） | 「指示文をコピー」を押して ChatGPT に貼り付け、メイン画像 → 顔アップ → 構図画像の順に、使用する画像を同じチャットに貼り付けて送信します。完成画像を Studio 中央にドロップします。 |
| 自動（Codex CLI） | 「設定」で公式の `codex.exe` を指定し、ログイン後に「生成する」を押すと、画像と指示文を OpenAI に送信します。無料プランでの自動生成は未確認です。[設定手順](https://github.com/gifumaster/avatar-thumbnail-studio/blob/main/docs/guide.md#自動生成任意) |

設定と履歴は既定で `%LOCALAPPDATA%\AvatarThumbnailStudio` に保存されます。生成履歴の「画像のみ」で結果を見比べ、右クリックで画像や保存フォルダーを開けます。生成中も履歴の閲覧・検索、ログの確認ができます。構図画像を選んだ場合は「顔の向きを構図に忠実に合わせる」オプションを利用できます。

## Unity 連携（Windows）

Unity から撮影する場合は、手順2の代わりに **Avatar Thumbnail Studio Bridge** を使います。

1. VCC または ALCOM に次のリポジトリを登録し、プロジェクトに Bridge を追加します。旧 unitypackage 版との二重導入は避けてください。

   ```text
   https://github.com/gifumaster/avatar-thumbnail-studio/releases/latest/download/index.json
   ```

2. Unity でアバターのルートを選び、**Tools → Avatar Thumbnail Studio** を開き、「撮影して Studio を開く」を押します。初回は Studio の EXE を指定します。
3. 生成結果を確認して「Unity に送る」を押します。VRChat SDK の Builder で同じアバターを選び、Bridge の「VRCSDK に反映」を押します。

本アプリは個人開発の非公式ツールです。VRChat への自動アップロードは行いません。SDK で内容を確認してから保存・アップロードしてください。

[Avatar Changer](https://github.com/gifumaster/vrc_avatar_changer3/releases/latest) 0.1.25 以降と Bridge 3.11.0 以降を使うと、Studio を閉じていても SDK でのアップロードや保存後に該当アバターの情報とサムネイルが更新されます。通知にはアバター ID と作者 ID を含み、同じ PC のユーザーフォルダーに保存されます。

## 詳しく見る

- [操作ガイド](https://github.com/gifumaster/avatar-thumbnail-studio/blob/main/docs/guide.md) — 顔の差し替え、デッサン作成、衣装タグ、保存先とプライバシー
- [ビルドとテスト](https://github.com/gifumaster/avatar-thumbnail-studio/blob/main/docs/development.md)
- [不具合を報告](https://github.com/gifumaster/avatar-thumbnail-studio/issues) — 個人情報、認証情報、未加工のログは含めないでください。
