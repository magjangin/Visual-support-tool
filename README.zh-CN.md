[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文是韩文 README 的翻译。

# 🛠️ Visual C++ Runtime Helper (Visual Support Tool)

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 10.0" />
  <img src="https://img.shields.io/badge/Avalonia-12.2.2-8B5CF6?style=for-the-badge&logo=avalonia&logoColor=white" alt="Avalonia UI" />
  <img src="https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D6?style=for-the-badge&logo=windows&logoColor=white" alt="Windows" />
  <img src="https://img.shields.io/badge/License-MIT-green?style=for-the-badge" alt="License" />
</p>

<p align="center">
  <b>将 Steam 的 <code>_CommonRedist\vcredist</code> 文件与系统注册表进行比对，一目了然地确认所需的运行时，并支持立即下载、安装乃至卸载的集成管理工具</b>
</p>

---

## 📌 主要特点

* 🎮 **自动查找 Steam vcredist & 利用离线缓存**
  * 自动扫描 `Steamworks Shared\_CommonRedist\vcredist` 和 `libraryfolders.vdf`，检测本地已保存的安装文件（2005～2022）。
  * 如果 Steam 文件夹中已有文件，则无需另外从网络下载，直接进行 **超高速离线安装**。

* 🔍 **实时检查 Windows 系统注册表**
  * 准确诊断当前电脑上安装了哪些版本（2005、2008、2010、2012、2013、2015-2022）的 **x86（32 位）** 和 **x64（64 位）** 运行时。

* 💡 **智能 OS 环境诊断 & 推荐指南（Smart Advisor）**
  * 精确检测 Windows 版本和内部版本号，实时提出适合用户系统的推荐操作。
  * 考虑到在 64 位 Windows 环境中仍有大量 Steam／独立游戏／模组工具需要 32 位二进制文件，会提示缺失的核心运行时，并引导一键解决。

* 🔎 **直接诊断 PE（`.exe` / `.dll`）依赖 & 拖放**
  * 选择游戏可执行文件（`.exe`）或插件（`.dll`），或将其拖放到窗口中，即可分析 PE Import Table，立即提示所需的 Visual C++ 运行时（2005～2022）以及 DirectX/OpenAL 提示，并自动选中缺失的安装包。

* 🌐 **从微软官方 CDN 异步下载 & 数字签名校验**
  * 当本地没有文件或需要最新的官方构建时，会从微软官方 CDN 服务器（`aka.ms`、`download.microsoft.com`）安全地下载为 `.part` 临时文件，只有通过 Microsoft Authenticode 签名校验的文件才会最终生效。

* ⚡ **一键静默（无人值守）批量安装 · 修复 · 取消任务**
  * 只需按一下 **[미설치 패키지 원클릭 설치]（一键安装未安装的安装包）** 按钮，即可只挑出缺失的安装包，带上静默开关（`/quiet`、`/q`、`/norestart`）并以 UAC 管理员权限依次自动安装。
  * 已安装的安装包可以通过 **`[🔧 복구]`**（“修复”，`/repair`）修复损坏的运行时，正在进行的任务可以通过 **`[⏹ 취소]`**（“取消”）按钮安全中止。

* 🗑️ **安全的无人值守卸载与清洁管理**
  * 当运行时发生冲突或损坏时，可以通过各行的 **`[🗑️ 제거]`**（“移除”）按钮或顶部的 **`[선택 항목 일괄 제거]`**（“批量移除所选项目”）按钮，以无人值守模式干净地卸载。
  * 智能分析捆绑卸载程序开关（`/uninstall /quiet /norestart`）以及 MSI 唯一产品代码（`MsiExec.exe /X{GUID} /qn /norestart`），安全地进行卸载。

---

## 💡 实战应用案例 & 故障排除（Troubleshooting）

* ❓ **“插件文件夹里明明有 DLL 文件，为什么还会出现 `DllNotFoundException`？”**
  * 关于运行 Unity（Mono/Il2Cpp）及 Steam 游戏时经常出现的 **虚假 `DllNotFoundException`（Win32 Error 126）** 的原理，以及为什么需要 Visual C++ 运行时（尤其是 32 位 x86）的实战案例分析，请参阅 [**实战故障排除指南（docs-zh-CN/troubleshooting-guide.md）**](docs-zh-CN/troubleshooting-guide.md)。

---

## 📋 支持的安装包列表

| 安装包 | 架构 | 安装选项 | 卸载选项 | 提供来源 |
| :--- | :---: | :---: | :---: | :--- |
| **Visual C++ v14 (2015-2026+)** | x64 / x86 | `/install /quiet /norestart` | `/uninstall /quiet /norestart` | MS `aka.ms/vc14` / Steam v14·2022+（优先使用 `FileVersion` 最新者） |
| **Visual C++ 2013 (v120)** | x64 / x86 | `/install /quiet /norestart` | `/uninstall /quiet /norestart` | MS CDN / Steam 2013 |
| **Visual C++ 2012 Update 4 (v110)** | x64 / x86 | `/install /quiet /norestart` | `/uninstall /quiet /norestart` | MS CDN / Steam 2012 |
| **Visual C++ 2010 SP1 (v100)** | x64 / x86 | `/q /norestart` | `MsiExec /X{GUID} /qn` | MS CDN / Steam 2010 |
| **Visual C++ 2008 SP1 (v90)** | x64 / x86 | `/q` | `MsiExec /X{GUID} /qn` | MS CDN / Steam 2008 |
| **Visual C++ 2005 SP1 (v80)** | x64 / x86 | `/q` | `MsiExec /X{GUID} /qn` | MS CDN / Steam 2005 |
| **DirectX End-User Runtime (Jun 2010)** | x86 / x64 | `/silent` (`dxwebsetup`: `/Q`) | — | Steam `_CommonRedist\DirectX` / MS CDN |
| **OpenAL 2.0.7.0 (Audio Runtime)** | x86 / x64 | `/s` | — | Steam `_CommonRedist\OpenAL` |

---

## 🛠️ 技术栈与架构

* **Language & Framework:** C# (.NET 10.0 LTS Windows)
* **UI Framework:** [Avalonia UI 12.2.2](https://avaloniaui.net/) (Fluent Theme)
* **Architecture Pattern:** MVVM (CommunityToolkit.Mvvm)
* **Services:**
  * `SteamFinderService`：解析 Steam 安装路径和 VDF 库 & 搜索 vcredist 文件
  * `RegistryCheckerService`：查询 32-bit / 64-bit Windows 注册表中的运行时键和卸载 GUID
  * `SystemAdvisorService`：检测 Windows OS 版本和内部版本号，智能安装推荐算法
  * `PeDependencyScannerService`：基于 `PEReader` 解析 PE Import Table，并诊断所需的 VC++/DirectX/OpenAL 运行时
  * `DownloaderService`：基于 `HttpClient` 的 `.part` 异步下载、Microsoft 数字签名校验及进度报告
  * `InstallerService`：UAC 管理员权限进程控制，支持无人值守安装／修复（`/repair`）及取消
  * `UninstallerService`：基于捆绑包装程序和 MsiExec 的无人值守后台卸载引擎（支持取消和退出代码校验）

---

## 🚀 开始使用

### 环境要求
* Windows 10（1809 及以上）或 Windows 11
* [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) 及以上（从源码构建时）

### 构建与运行
```powershell
# 1. 克隆仓库
git clone https://github.com/magjangin/Visual-support-tool.git
cd Visual-support-tool

# 2. 还原并运行
dotnet run
```

---

## 📄 许可证

本项目依据 [MIT License](LICENSE) 发布。
