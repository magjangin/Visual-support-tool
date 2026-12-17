[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> この文書は韓国語 README の翻訳です。リンク先のドキュメントは韓国語で書かれています。

# 🛠️ Visual C++ Runtime Helper (Visual Support Tool)

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 10.0" />
  <img src="https://img.shields.io/badge/Avalonia-12.2.1-8B5CF6?style=for-the-badge&logo=avalonia&logoColor=white" alt="Avalonia UI" />
  <img src="https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D6?style=for-the-badge&logo=windows&logoColor=white" alt="Windows" />
  <img src="https://img.shields.io/badge/License-MIT-green?style=for-the-badge" alt="License" />
</p>

<p align="center">
  <b>Steam の <code>_CommonRedist\vcredist</code> ファイルとシステムレジストリを照合して、必要なランタイムをひと目で確認し、すぐにダウンロード・インストール・アンインストールまで行える統合管理ツール</b>
</p>

---

## 📌 主な特徴

* 🎮 **Steam vcredist の自動探索 & オフラインキャッシュの活用**
  * `Steamworks Shared\_CommonRedist\vcredist` と `libraryfolders.vdf` を自動スキャンし、ローカルにすでに保存されているインストーラーファイル（2005〜2022）を検出します。
  * Steam フォルダにすでにファイルがあれば、インターネットから別途ダウンロードすることなく **超高速のオフラインインストール** を行います。

* 🔍 **Windows システムレジストリのリアルタイム検査**
  * 現在お使いの PC に、どのバージョン（2005、2008、2010、2012、2013、2015-2022）の **x86（32 ビット）** および **x64（64 ビット）** ランタイムがインストールされているかを正確に診断します。

* 💡 **スマートな OS 環境診断 & 推奨ガイド（Smart Advisor）**
  * Windows のエディションとビルドを精密に検出し、ユーザーのシステムに合わせた推奨対応をリアルタイムで提案します。
  * 64 ビット Windows 環境でも、多くの Steam／インディー／モディングツールが 32 ビットのバイナリを必要とする点を踏まえて、不足している主要ランタイムを案内し、ワンクリックでの解決へ導きます。

* 🔎 **PE（`.exe` / `.dll`）の依存関係の直接診断 & ドラッグ＆ドロップ**
  * ゲームの実行ファイル（`.exe`）またはプラグイン（`.dll`）を選択するかウィンドウにドラッグ＆ドロップすると、PE Import Table を解析して、必要な Visual C++ ランタイム（2005〜2022）と DirectX/OpenAL のヒントをすぐに案内し、不足しているパッケージを自動で選択します。

* 🌐 **Microsoft 公式 CDN からの非同期ダウンロード & デジタル署名の検証**
  * ローカルにファイルがない場合や最新の公式ビルドが必要な場合は、Microsoft 公式 CDN サーバー（`aka.ms`、`download.microsoft.com`）から `.part` 一時ファイルとして安全にダウンロードし、Microsoft Authenticode 署名の検証に合格したファイルだけを最終的に反映します。

* ⚡ **ワンクリックのサイレント（無人）一括インストール・修復・ジョブのキャンセル**
  * **[미설치 패키지 원클릭 설치]（未インストールパッケージをワンクリックでインストール）** ボタンを一度押すだけで、不足しているパッケージだけを選び、サイレントスイッチ（`/quiet`、`/q`、`/norestart`）を付けて UAC の管理者権限で順番に自動インストールします。
  * すでにインストール済みのパッケージは **`[🔧 복구]`**（「修復」、`/repair`）で破損したランタイムを修復でき、実行中のジョブは **`[⏹ 취소]`**（「キャンセル」）ボタンで安全に中断できます。

* 🗑️ **安全な無人アンインストールとクリーンな管理**
  * ランタイムが競合したり破損したりしたときは、各行の **`[🗑️ 제거]`**（「削除」）ボタン、または上部の **`[선택 항목 일괄 제거]`**（「選択項目を一括削除」）ボタンから、無人モードできれいにアンインストールできます。
  * バンドルのアンインストーラースイッチ（`/uninstall /quiet /norestart`）と MSI 固有の製品コード（`MsiExec.exe /X{GUID} /qn /norestart`）をインテリジェントに解析し、安全にアンインストールします。

---

## 💡 実践的な活用例 & トラブルシューティング（Troubleshooting）

* ❓ **「プラグインフォルダに DLL ファイルが確かにあるのに、なぜ `DllNotFoundException` が発生するのでしょうか？」**
  * Unity（Mono/Il2Cpp）や Steam のゲームを実行するときによく発生する **偽の `DllNotFoundException`（Win32 Error 126）** の仕組みと、なぜ Visual C++ ランタイム（特に 32 ビット x86）が必要なのかについての実践的な事例分析は、[**実践トラブルシューティングガイド（docs/troubleshooting-guide.md）**](docs/troubleshooting-guide.md) で詳しく確認できます。

---

## 📋 対応パッケージ一覧

| パッケージ | アーキテクチャ | インストールオプション | アンインストールオプション | 提供元 |
| :--- | :---: | :---: | :---: | :--- |
| **Visual C++ v14 (2015-2026+)** | x64 / x86 | `/install /quiet /norestart` | `/uninstall /quiet /norestart` | MS `aka.ms/vc14` / Steam v14·2022+（`FileVersion` が新しいものを優先） |
| **Visual C++ 2013 (v120)** | x64 / x86 | `/install /quiet /norestart` | `/uninstall /quiet /norestart` | MS CDN / Steam 2013 |
| **Visual C++ 2012 Update 4 (v110)** | x64 / x86 | `/install /quiet /norestart` | `/uninstall /quiet /norestart` | MS CDN / Steam 2012 |
| **Visual C++ 2010 SP1 (v100)** | x64 / x86 | `/q /norestart` | `MsiExec /X{GUID} /qn` | MS CDN / Steam 2010 |
| **Visual C++ 2008 SP1 (v90)** | x64 / x86 | `/q` | `MsiExec /X{GUID} /qn` | MS CDN / Steam 2008 |
| **Visual C++ 2005 SP1 (v80)** | x64 / x86 | `/q` | `MsiExec /X{GUID} /qn` | MS CDN / Steam 2005 |
| **DirectX End-User Runtime (Jun 2010)** | x86 / x64 | `/silent` (`dxwebsetup`: `/Q`) | — | Steam `_CommonRedist\DirectX` / MS CDN |
| **OpenAL 2.0.7.0 (Audio Runtime)** | x86 / x64 | `/s` | — | Steam `_CommonRedist\OpenAL` |

---

## 🛠️ 技術スタックとアーキテクチャ

* **Language & Framework:** C# (.NET 10.0 LTS Windows)
* **UI Framework:** [Avalonia UI 12.2.1](https://avaloniaui.net/) (Fluent Theme)
* **Architecture Pattern:** MVVM (CommunityToolkit.Mvvm)
* **Services:**
  * `SteamFinderService`：Steam のインストールパスと VDF ライブラリの解析 & vcredist ファイルの検索
  * `RegistryCheckerService`：32-bit / 64-bit Windows レジストリのランタイムキーとアンインストール GUID の照会
  * `SystemAdvisorService`：Windows OS のバージョンとビルドの検出、スマートなインストール推奨アルゴリズム
  * `PeDependencyScannerService`：`PEReader` ベースの PE Import Table の解析と、必要な VC++/DirectX/OpenAL ランタイムの診断
  * `DownloaderService`：`HttpClient` ベースの `.part` 非同期ダウンロード、Microsoft デジタル署名の検証と進捗レポート
  * `InstallerService`：UAC 管理者権限プロセスの制御、無人インストール／修復（`/repair`）とキャンセルへの対応
  * `UninstallerService`：バンドルラッパーと MsiExec をベースにした無人バックグラウンドアンインストールエンジン（キャンセルと終了コードの検証に対応）

---

## 🚀 はじめに

### 必要環境
* Windows 10（1809 以降）または Windows 11
* [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) 以降（ソースからビルドする場合）

### ビルドと実行
```powershell
# 1. リポジトリをクローン
git clone https://github.com/magjangin/Visual-support-tool.git
cd Visual-support-tool

# 2. 復元して実行
dotnet run
```

---

## 📄 ライセンス

このプロジェクトは [MIT License](LICENSE) のもとで配布されています。
