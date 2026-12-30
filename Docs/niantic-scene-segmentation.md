# Niantic Spatial SDK と場所の判定

## 環境

| 項目 | 版 |
|---|---|
| Unity | 6000.3.14f1（[Unity Hub で開く](unityhub://6000.3.14f1/d68c3f99a318)） |
| Niantic Spatial SDK（NSDK） | 4.5.0（`4.5.0-26110800`） |
| AR Foundation / ARCore / ARKit | 6.4.2 |
| XR Plug-in Management | 4.5.4 |
| URP | 17.3.0 |

NSDK は Git URL で取得するため、開発用の PC に Git が必要です。
6000.6 で開いたことがある場合は、`Library` フォルダーを消してから 6000.3.14f1 で開いてください。`Packages/packages-lock.json` は初回に Unity が作り直すので、そのままコミットしてください。

## 設定済みの内容

- Android と iOS の XR ローダーを NSDK のものに切り替え、`NIANTICSPATIAL_NSDK_AR_LOADER_ENABLED` を定義しました。
- `Assets/XR/Settings/NSDK Settings.asset` では SceneSegmentation だけを有効にしています。位置情報を使う VPS とスキャンは無効にしています。
- Android の描画は OpenGLES3、スクリプトは IL2CPP と ARM64 です。

## 認証（各自で行う作業）

認証情報はリポジトリに含めていません。認証がなくてもビルドは通ります。SceneSegmentation だけを使う場合に認証が必須かどうかは、公式資料からは確認できませんでした。

開発中は次のどちらかを行います。

1. [Scaniverse](https://scaniverse.nianticspatial.com/signin) のアカウントを用意し、Unity の **NSDK > Settings** からサインインする。
2. Scaniverse Web の **Credentials > Developer Tokens** で開発者トークン（最長 90 日）を作り、**Project Settings > XR Plug-in Management > Niantic Spatial Development Kit > Credentials > Niantic Spatial Access Token** に貼る。

トークンは `Assets/XR/Settings/AuthBuildSettings.asset` に保存されます。このファイルは `.gitignore` で除外しており、なければ SDK が作り直します。

一般公開では、自前のサーバーでサービスアカウントから短期のアクセストークンを発行し、アプリから `NsdkAccess.SetToken(token)` に渡します。サーバー側の実装は含んでいません。

## 場所の判定

使えるチャンネルは `sky`、`ground`、`natural_ground`、`artificial_ground`、`grass` の 5 つです。

「現場へ」を押すとカメラが起動し、条件の場所が画面の 10% 以上を 0.6 秒以上占めると現場へ進みます。条件は `Notebook` シーンの `NotebookApp` のインスペクターで変えられます。

- 一度見つけたら、その起動中は探し直しません。
- 痕跡のない日と二度目の撮影では判定しません。
- 8 秒たっても見つからなければ、次に試すことを表示します。
- 結果が届かないときは再試行か戻るかを選ばせ、先へは進めません。初回は認識モデルをダウンロードするので通信が必要です。
- エディターとデスクトップでは、開発用のボタンで映す場所を選べます。

コードから使う例です。

```csharp
// 次に現場へ入るときの条件を差し替える
app.PlaceRequirement = SceneRequirement.Of(SceneChannel.ArtificialGround | SceneChannel.Ground);

// 任意の処理の前に挟む。条件は順に満たす
gate.Require(new SceneRequirement(
    new SceneStep(SceneChannel.Sky),
    new SceneStep(SceneChannel.Ground, guide: "足元を映してください")), () => StartEvent());
```

見つけた結果は `NotebookApp.FoundPlace` と `NotebookApp.FoundGround` で読めます。判定中の画面上の位置は `gate.Flow.Detector.Latest.At(x, y)` で調べられます。

同じチャンネルを続けて並べると、2 つ目はすぐに満たされます。向きを変えることや広さを条件にする判定は、まだありません。

## クレジットと規約

[利用規約](https://www.nianticspatial.com/terms-business)に沿って、表紙に Niantic Spatial のロゴと名前を表示しています。ロゴは[公式のプレスキット](https://www.nianticspatial.com/press)のものです。

公開前に次の対応が必要です。

- [問い合わせ窓口](https://www.nianticspatial.com/contact)からブランドガイドラインを取り寄せ、ロゴの出し方を合わせる。
- アプリのプライバシーポリシーを公開し、次の趣旨を書く。「本アプリには Niantic Spatial の技術を利用した機能があります。これに関連して Niantic Spatial が行う個人情報の収集と処理には、Niantic Spatial プライバシーポリシー（https://www.nianticspatial.com/privacy）が適用されます。」
- 商用で出す場合は、必要なプランを Niantic Spatial に確認する。商用利用の権利は Pro プラン以上にだけ記載があります。
