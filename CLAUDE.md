# The Last Tower

Unity 6（6000.3.12f1）。Unity プロジェクトは `The Last Tower/` の中。返答・コメントは日本語。

## 気持ちよさの核
- **カードで選んだブロックを積み上げ、崩さずに高さラインまで届かせながら、攻撃ブロックで敵からタワーを守り切る**
- 判断の問い：積む⇔守るの迷いを強めるか／タワーが高く・強くなっていく手応えが出るか／白黒の世界に色が戻る瞬間が気持ちいいか

## やらないこと
- 積み上げたもの（素材・制作済みブロック・クリア記録）を失敗で奪わない。失敗の罰は時間だけ
- 理由のわからない崩れ・被弾を作らない（敵の攻撃は予兆で読めるように）

## プレイモード
- ソロのみ（ネットワークなし）。キーボード・マウス・パッドの全部で遊べるようにする
- 言語は Localization で日本語・英語・中国語・韓国語（TMP フォント：JA_KO / ZH / EN）

## チーム
- 複数人で開発（MarchrainDeng ほか）。ささきの担当は主にストーリーモード（`Assets/Story/`）と `Assets/Sasaki/`
- ほかの人の担当（`Assets/Scripts/` のブロック・カード・敵など）に手を入れるときは、変更点をはっきり伝える。既存コメントは中国語＋日本語の併記

## 必ず使う既存の仕組み
- メニュー入力：`MenuInput`（決定・戻る・マウス判定）
- 一時停止：`GameStateManager.IsPaused`
- 白黒と色の戻り：`MonochromeWorld` / `ColorRestoreArea`
- ストーリーの進行：`WorldMapProgress`（ステージ結果）、`MyTownProgress`（町の場所の解放）、`LabInventory`（素材と特殊ブロックの制作済み）
- 釣りの記録：`FishingRecord`
- シーンはビルダーで組む：`Tools/Story/Build MyTown Scene` など（`Assets/Story/Editor/*SceneBuilder*.cs`）。仮の絵は `InkCanvas`（白黒のペン画）でコードで描く
- ラボだけ作り直す：`Tools/Story/Add Lab To MyTown Scene`（町の他の部分は触らない）

## 既知の落とし穴
- Unity エディタは開いていることが多い。MCP・CLI はつながらないので、`Assets/Story/Editor/` に一度だけ動く `[InitializeOnLoad]` スクリプトを置き、Temp/ に結果を書いて自分を消す形で動かす
- その一度きりスクリプトは、消えた直後に同じ名前で置き直すと Unity が拾わない。毎回別の名前にする
- プレイモードのテストは、エディタが前面にないとゲームが止まる。テスト中だけ runInBackground を入れ、待ちは `Time.frameCount` と `Time.unscaledTime` で数える
- カメラで画面を撮ると TMP の SDF フォント（JA_KO / ZH / EN / LCD2）が書き換わる。コミットに含めるかは確認する
- MyTownScene をビルダーで丸ごと作り直すと、手で触った部分が消える。部分だけ足す方法を先に考える
