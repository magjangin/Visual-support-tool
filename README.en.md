[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> This is a translation of the Korean README. Linked documents are written in Korean.

# 🛠️ Visual C++ Runtime Helper (Visual Support Tool)

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 10.0" />
  <img src="https://img.shields.io/badge/Avalonia-12.2.1-8B5CF6?style=for-the-badge&logo=avalonia&logoColor=white" alt="Avalonia UI" />
  <img src="https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D6?style=for-the-badge&logo=windows&logoColor=white" alt="Windows" />
  <img src="https://img.shields.io/badge/License-MIT-green?style=for-the-badge" alt="License" />
</p>

<p align="center">
  <b>An all-in-one management tool that compares Steam's <code>_CommonRedist\vcredist</code> files against the system registry so you can see the runtimes you need at a glance, and then download, install and even uninstall them right away</b>
</p>

---

## 📌 Key features

* 🎮 **Automatic Steam vcredist discovery & offline cache use**
  * Automatically scans `Steamworks Shared\_CommonRedist\vcredist` and `libraryfolders.vdf` to detect installer files (2005–2022) already stored locally.
  * If the files are already in the Steam folder, it performs an **ultra-fast offline installation** without any separate internet download.

* 🔍 **Real-time Windows system registry check**
  * Accurately diagnoses which versions (2005, 2008, 2010, 2012, 2013, 2015-2022) of the **x86 (32-bit)** and **x64 (64-bit)** runtimes are currently installed on your PC.

* 💡 **Smart OS environment diagnosis & recommendations (Smart Advisor)**
  * Precisely detects the Windows edition and build, and suggests recommended actions tailored to your system in real time.
  * Reflecting the fact that many Steam/indie/modding tools require 32-bit binaries even on 64-bit Windows, it points out missing core runtimes and guides you to a one-click fix.

* 🔎 **Direct PE (`.exe` / `.dll`) dependency diagnosis & drag and drop**
  * Select a game executable (`.exe`) or plugin (`.dll`), or drag and drop it onto the window, and it analyzes the PE Import Table to immediately show the required Visual C++ runtimes (2005–2022) and DirectX/OpenAL hints, and automatically selects the missing packages.

* 🌐 **Asynchronous download from Microsoft's official CDN & digital signature verification**
  * When there is no local file or the latest official build is needed, it downloads safely from Microsoft's official CDN servers (`aka.ms`, `download.microsoft.com`) into a `.part` temporary file, and only files that pass Microsoft Authenticode signature verification are applied in the end.

* ⚡ **One-click silent (unattended) batch install · repair · job cancellation**
  * With a single press of the **[미설치 패키지 원클릭 설치] (One-click install of missing packages)** button, it picks out only the missing packages and installs them automatically one after another with silent switches (`/quiet`, `/q`, `/norestart`) and UAC administrator rights.
  * Packages that are already installed can have damaged runtimes repaired with **`[🔧 복구]`** ("Repair", `/repair`), and a running job can be stopped safely with the **`[⏹ 취소]`** ("Cancel") button.

* 🗑️ **Safe unattended uninstall and clean management**
  * When runtimes conflict or are damaged, you can cleanly uninstall them in unattended mode with each row's **`[🗑️ 제거]`** ("Remove") button or the **`[선택 항목 일괄 제거]`** ("Remove selected items") button at the top.
  * It intelligently analyzes the bundle uninstaller switches (`/uninstall /quiet /norestart`) and the MSI product codes (`MsiExec.exe /X{GUID} /qn /norestart`) to uninstall safely.

---

## 💡 Real-world use cases & troubleshooting

* ❓ **"The DLL file is definitely in the plugins folder, so why do I get a `DllNotFoundException`?"**
  * For how the **false `DllNotFoundException` (Win32 Error 126)** that often occurs when running Unity (Mono/Il2Cpp) and Steam games works, and a real-world case analysis of why the Visual C++ runtime (especially 32-bit x86) is needed, see the [**practical troubleshooting guide (docs/troubleshooting-guide.md)**](docs/troubleshooting-guide.md).

---

## 📋 Supported packages

| Package | Architecture | Install options | Uninstall options | Source |
| :--- | :---: | :---: | :---: | :--- |
| **Visual C++ v14 (2015-2026+)** | x64 / x86 | `/install /quiet /norestart` | `/uninstall /quiet /norestart` | MS `aka.ms/vc14` / Steam v14·2022+ (newest `FileVersion` first) |
| **Visual C++ 2013 (v120)** | x64 / x86 | `/install /quiet /norestart` | `/uninstall /quiet /norestart` | MS CDN / Steam 2013 |
| **Visual C++ 2012 Update 4 (v110)** | x64 / x86 | `/install /quiet /norestart` | `/uninstall /quiet /norestart` | MS CDN / Steam 2012 |
| **Visual C++ 2010 SP1 (v100)** | x64 / x86 | `/q /norestart` | `MsiExec /X{GUID} /qn` | MS CDN / Steam 2010 |
| **Visual C++ 2008 SP1 (v90)** | x64 / x86 | `/q` | `MsiExec /X{GUID} /qn` | MS CDN / Steam 2008 |
| **Visual C++ 2005 SP1 (v80)** | x64 / x86 | `/q` | `MsiExec /X{GUID} /qn` | MS CDN / Steam 2005 |
| **DirectX End-User Runtime (Jun 2010)** | x86 / x64 | `/silent` (`dxwebsetup`: `/Q`) | — | Steam `_CommonRedist\DirectX` / MS CDN |
| **OpenAL 2.0.7.0 (Audio Runtime)** | x86 / x64 | `/s` | — | Steam `_CommonRedist\OpenAL` |

---

## 🛠️ Tech stack and architecture

* **Language & Framework:** C# (.NET 10.0 LTS Windows)
* **UI Framework:** [Avalonia UI 12.2.1](https://avaloniaui.net/) (Fluent Theme)
* **Architecture Pattern:** MVVM (CommunityToolkit.Mvvm)
* **Services:**
  * `SteamFinderService`: Steam installation path and VDF library parsing & vcredist file search
  * `RegistryCheckerService`: Queries runtime keys and uninstall GUIDs in the 32-bit / 64-bit Windows registry
  * `SystemAdvisorService`: Windows OS version and build detection, smart installation recommendation algorithm
  * `PeDependencyScannerService`: `PEReader`-based PE Import Table parsing and diagnosis of the required VC++/DirectX/OpenAL runtimes
  * `DownloaderService`: `HttpClient`-based asynchronous `.part` downloads, Microsoft digital signature verification and progress reporting
  * `InstallerService`: UAC administrator process control, unattended install/repair (`/repair`) and cancellation support
  * `UninstallerService`: Unattended background uninstall engine based on bundle wrappers and MsiExec (with cancellation and exit code verification)

---

## 🚀 Getting started

### Requirements
* Windows 10 (1809 or later) or Windows 11
* [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or later (when building from source)

### Build and run
```powershell
# 1. Clone the repository
git clone https://github.com/magjangin/Visual-support-tool.git
cd Visual-support-tool

# 2. Restore and run
dotnet run
```

---

## 📄 License

This project is distributed under the [MIT License](LICENSE).
