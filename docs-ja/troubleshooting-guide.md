[한국어](../docs/troubleshooting-guide.md) · [English](../docs-en/troubleshooting-guide.md) · [日本語](troubleshooting-guide.md) · [简体中文](../docs-zh-CN/troubleshooting-guide.md)

> このドキュメントは韓国語版の翻訳です。

# 🔍 実践トラブルシューティングガイド (Troubleshooting Guide)

このドキュメントでは、ゲームやアプリケーションの実行中によく遭遇する **「偽の `DllNotFoundException`」** と **ランタイム依存関係の問題** の原因を詳しく分析し、**Visual Support Tool** を使って診断・解決する方法を説明します。

---

## 📌 1. 核心的な問題：「DLL ファイルはフォルダにちゃんとあるのに、なぜ見つからないと言われるのか？」

Unity ゲーム（Mono/Il2Cpp ベース）、Steam ゲーム、またはモディングツールを実行する際、次のようなエラーログに遭遇することが非常に多くあります。

```text
Fallback handler could not load library .../Ziggurat_Data/Plugins/CommunityExpressSW.dll
DllNotFoundException: H:/steam/steamapps/common/Ziggurat/Ziggurat_Data/Plugins/CommunityExpressSW.dll
  at (wrapper managed-to-native) CommunityExpressNS.CommunityExpress:SteamUnityAPI_Init (intptr,intptr)
  at CommunityExpressNS.CommunityExpress.Initialize ()
  at Milkstone.Game.Steam.SteamPlatformInterface._Init (Int32 appId)
```

エラーメッセージに記載されたパス（`Plugins/CommunityExpressSW.dll`）を実際に開いてみると、**そのファイルはすでにその場所に正確に存在**しています。それにもかかわらず、なぜエンジンは `DllNotFoundException` を返すのでしょうか？

---

## ⚙️ 2. Windows OS の DLL 読み込み機構と Error 126 の真相

この現象の根本原因は、**Windows OS の動的リンクライブラリ（DLL）の読み込み方式** と **.NET/Mono ランタイムのエラー処理構造** にあります。

```mermaid
flowchart TD
    A["ゲーム実行 (32ビットプロセス)"] --> B["C# P/Invoke: DllImport('CommunityExpressSW.dll')"]
    B --> C["Windows API: LoadLibraryEx('CommunityExpressSW.dll') 呼び出し"]
    C --> D{"CommunityExpressSW.dll<br/>本体ファイルは存在するか?"}
    D -- なし --> E["ERROR_MOD_NOT_FOUND (Win32 Error 126)"]
    D -- 存在 --> F["PE ヘッダの Import Directory を解析<br/>(依存 DLL を検査)"]
    F --> G{"MSVCR110.dll (VC++ 2012 x86)<br/>はシステムに存在するか?"}
    G -- なし (不足) --> E
    G -- 存在 --> H["ライブラリの読み込み成功"]
    E --> I[".NET/Mono エンジンが Error 126 を受信"]
    I --> J["DllNotFoundException 発生<br/>(対象 DLL 名として表示)"]
```

### 1) Win32 API の `ERROR_MOD_NOT_FOUND (126)`
Windows で `LoadLibrary` または `LoadLibraryEx` 関数によって特定の DLL をメモリに読み込む際、OS は対象の DLL ファイルだけでなく、**その DLL が必要とするすべての依存 DLL（Dependent Libraries）** も一緒に探して読み込みます。

このとき、**次のどちらの場合でも Windows は同じく `ERROR_MOD_NOT_FOUND`（エラーコード 126）を返します**：
1. 対象の DLL ファイル自体が存在しないとき
2. 対象の DLL ファイルは存在するが、**その DLL が参照する下位の依存 DLL（例：Visual C++ ランタイム）がシステムに存在しないとき**

### 2) .NET / Mono エンジンの誤認
Mono および .NET ランタイムは、Windows から `ERROR_MOD_NOT_FOUND (126)` を受け取ると、下位の依存関係が欠けているのか最上位ファイルが欠けているのかを区別せず、無条件で **`DllNotFoundException: <呼び出した DLL パス>`** 例外を発生させます。

そのためユーザーは「ファイルは間違いなくあるのに、なぜ見つからないと言うのか？」という混乱に陥ることになります。

---

## 🔎 3. 実践事例分析：Ziggurat (`CommunityExpressSW.dll`)

実際の発生事例であるゲーム `Ziggurat` の `output_log.txt` を精査すると、次のような依存関係構造になっています：

* **実行ファイル（`Ziggurat.exe`）アーキテクチャ**: `x86 (32-bit)`
* **プラグインファイル（`CommunityExpressSW.dll`）アーキテクチャ**: `x86 (32-bit)`
* **PE Import 依存関係一覧**:
  * `KERNEL32.dll`（Windows 基本システムライブラリ）
  * `steam_api.dll`（Steam クライアント通信ライブラリ）
  * **`MSVCR110.dll` 👈 Microsoft Visual C++ 2012 Redistributable (x86)**

### 💡 64 ビット Windows ユーザーが陥る罠
現代のほぼすべての PC は **64 ビット Windows** を使用しています。そのためユーザーは通常、最新の 64 ビットプログラム向けランタイム（VC++ 2015-2022 x64 など）だけをインストールしていることが多いです。

しかし、数多くの Steam ゲーム、インディーゲーム、Unity 4.x/5.x ベースのゲーム、そしてクラシック名作タイトルは **32 ビット（x86）** プロセスとしてビルドされています。
* **32 ビットプロセスは 64 ビット DLL を読み込めません。**
* したがって、PC にどれほど 64 ビット Visual C++ ランタイムが正しく入っていたとしても、**Visual C++ 2012 x86（32 ビット）** パッケージが不足していれば、上記のようなクラッシュが 100% 発生します。

---

## 🛠️ 4. Visual Support Tool によるワンクリック診断と解決

**Visual Support Tool** は、まさにこのような問題を事前に診断し、数秒で解決できるように設計されています。

1. **システムレジストリの精密診断**:
   * 64 ビットと 32 ビット（`SysWOW64` / `Wow6432Node`）のレジストリを分けて検査し、不足しているバージョン（特に **2012 x86、2010 x86、2008 x86**）を赤色・警告ステータスで明確に表示します。
2. **Steam オフラインキャッシュの優先活用**:
   * `Steamworks Shared\_CommonRedist\vcredist` にすでに保存されているインストーラーファイルがあれば、ダウンロードせずにローカルから即座にオフラインサイレントインストールを実行します。
3. **ワンクリックのサイレント（無人）一括インストール**:
   * **`[미설치 패키지 원클릭 설치]`（未インストールパッケージをワンクリックでインストール）** ボタンを一度クリックするだけで、不足しているアーキテクチャのパッケージだけを選び、バックグラウンド（`/quiet`、`/norestart`）で UAC 管理者権限により自動インストールします。
4. **結果**:
   * `MSVCR110.dll` が `C:\Windows\SysWOW64\` に正しく配置されることで、ゲーム実行時に `CommunityExpressSW.dll` が問題なく読み込まれ、ゲームが正常に起動します。

---

## 📋 5. ランタイム導入後も問題が続く場合のチェックリスト

Visual Support Tool を通じて該当する Visual C++ x86/x64 ランタイムをすべてインストールしたにもかかわらず同じエラーが発生する場合は、次の項目を確認してください：

| チェック項目 | 原因と解決方法 |
| :--- | :--- |
| **Steam クライアントの起動状態** | `steam_api.dll` はバックグラウンドで動作中の Steam クライアントプロセスと IPC 通信を試みます。Steam が起動していない、またはログアウト状態の場合、DLL 初期化（`SteamUnityAPI_Init`）段階で失敗することがあります。 |
| **作業ディレクトリ（Working Directory）の問題** | ショートカットや外部ランチャー、カスタムスクリプトからゲームを起動する際、「作業フォルダ」がゲームルートディレクトリに設定されていないと、`steam_api.dll` を見つけられないことがあります。 |
| **DirectX 9 / グラフィックデバイスのロスト（`HandleD3DDeviceLost`）** | ログに `Skipped rendering frame because GfxDevice is in invalid state` が繰り返し出力される場合、フルスクリーン解像度の不一致やモニターのリフレッシュレート互換性の問題である可能性があるため、ウィンドウモード（`-screen-fullscreen 0`）オプションでの起動をお試しください。 |
