[한국어](../docs/troubleshooting-guide.md) · [English](troubleshooting-guide.md) · [日本語](../docs-ja/troubleshooting-guide.md) · [简体中文](../docs-zh-CN/troubleshooting-guide.md)

> This is a translation of the Korean document.

# 🔍 Practical Troubleshooting Guide

This document provides an in-depth analysis of the causes of the **"false `DllNotFoundException`"** and **runtime dependency issues** frequently encountered when running games and applications, and explains how to diagnose and resolve them with **Visual Support Tool**.

---

## 📌 1. Core Problem: "The DLL file is right there in the folder, so why does it say it cannot be found?"

When running Unity games (Mono/Il2Cpp-based), Steam games, or modding tools, you will very often encounter error logs like the following:

```text
Fallback handler could not load library .../Ziggurat_Data/Plugins/CommunityExpressSW.dll
DllNotFoundException: H:/steam/steamapps/common/Ziggurat/Ziggurat_Data/Plugins/CommunityExpressSW.dll
  at (wrapper managed-to-native) CommunityExpressNS.CommunityExpress:SteamUnityAPI_Init (intptr,intptr)
  at CommunityExpressNS.CommunityExpress.Initialize ()
  at Milkstone.Game.Steam.SteamPlatformInterface._Init (Int32 appId)
```

When you open the path shown in the error message (`Plugins/CommunityExpressSW.dll`), **the file is already right there in place**. So why does the engine still throw a `DllNotFoundException`?

---

## ⚙️ 2. Windows OS DLL Loading Mechanism and the Truth About Error 126

The root cause of this phenomenon lies in **how the Windows operating system loads dynamic-link libraries (DLLs)** and **how the .NET/Mono runtime handles errors**.

```mermaid
flowchart TD
    A["Game launch (32-bit process)"] --> B["C# P/Invoke: DllImport('CommunityExpressSW.dll')"]
    B --> C["Windows API: LoadLibraryEx('CommunityExpressSW.dll') call"]
    C --> D{"Does CommunityExpressSW.dll<br/>itself exist?"}
    D -- No --> E["ERROR_MOD_NOT_FOUND (Win32 Error 126)"]
    D -- Yes --> F["Parse Import Directory in PE header<br/>(Check dependent DLLs)"]
    F --> G{"Does MSVCR110.dll (VC++ 2012 x86)<br/>exist on the system?"}
    G -- No (Missing) --> E
    G -- Yes --> H["Library loaded successfully"]
    E --> I[".NET/Mono engine receives Error 126"]
    I --> J["DllNotFoundException thrown<br/>(Reported under target DLL name)"]
```

### 1) Win32 API `ERROR_MOD_NOT_FOUND (126)`
When Windows loads a DLL into memory via `LoadLibrary` or `LoadLibraryEx`, the operating system does not check only the target DLL file—it also locates and loads **all dependent libraries (Dependent Libraries)** required by that DLL.

In doing so, **Windows returns the exact same `ERROR_MOD_NOT_FOUND` (error code 126) in both of the following cases**:
1. When the target DLL file itself is missing
2. When the target DLL file exists, **but a downstream dependent DLL it references (such as a Visual C++ runtime) is missing from the system**

### 2) Misinterpretation by the .NET / Mono Engine
When the Mono or .NET runtime receives `ERROR_MOD_NOT_FOUND (126)` from Windows, it does not distinguish whether a downstream dependency is missing or the top-level file is missing—it unconditionally throws **`DllNotFoundException: <called DLL path>`**.

This leaves users confused: "The file is clearly there, so why does it say it's missing?"

---

## 🔎 3. Real-World Case Study: Ziggurat (`CommunityExpressSW.dll`)

If we closely inspect `output_log.txt` from a real-world occurrence in the game `Ziggurat`, it shows the following dependency structure:

* **Executable (`Ziggurat.exe`) architecture**: `x86 (32-bit)`
* **Plugin file (`CommunityExpressSW.dll`) architecture**: `x86 (32-bit)`
* **PE Import dependency list**:
  * `KERNEL32.dll` (Windows core system library)
  * `steam_api.dll` (Steam client communication library)
  * **`MSVCR110.dll` 👈 Microsoft Visual C++ 2012 Redistributable (x86)**

### 💡 The Trap for 64-bit Windows Users
Almost all modern PCs run **64-bit Windows**. As a result, users commonly install only runtimes for modern 64-bit programs (such as VC++ 2015–2022 x64).

However, countless Steam games, indie games, Unity 4.x/5.x games, and classic titles are built as **32-bit (x86)** processes.
* **A 32-bit process cannot load a 64-bit DLL.**
* Therefore, no matter how properly the 64-bit Visual C++ runtimes are installed on the PC, if the **Visual C++ 2012 x86 (32-bit)** package is missing, a crash like the one above will happen 100% of the time.

---

## 🛠️ 4. One-Click Diagnosis and Fix with Visual Support Tool

**Visual Support Tool** is designed specifically to diagnose this kind of issue upfront and resolve it in seconds.

1. **Precise System Registry Diagnosis**:
   * Scans the 64-bit and 32-bit (`SysWOW64` / `Wow6432Node`) registries separately and clearly highlights missing versions (especially **2012 x86, 2010 x86, 2008 x86**) in red/warning status.
2. **Prioritize Steam Offline Cache**:
   * If installers are already stored in `Steamworks Shared\_CommonRedist\vcredist`, it immediately performs a local offline silent install without downloading.
3. **One-Click Silent (Unattended) Batch Install**:
   * With a single click on **`[미설치 패키지 원클릭 설치]` (One-click install of missing packages)**, it selects only the packages for the missing architectures and installs them automatically in the background (`/quiet`, `/norestart`) with UAC administrator rights.
4. **Result**:
   * Once `MSVCR110.dll` is properly placed in `C:\Windows\SysWOW64\`, launching the game loads `CommunityExpressSW.dll` without issue and the game runs normally.

---

## 📋 5. Checklist When the Problem Persists After Installing Runtimes

If the same error still occurs even after installing all matching Visual C++ x86/x64 runtimes through Visual Support Tool, check the following items:

| Check Item | Cause and Solution |
| :--- | :--- |
| **Whether the Steam client is running** | `steam_api.dll` attempts IPC communication with a running Steam client process in the background. If Steam is not running or is logged out, DLL initialization (`SteamUnityAPI_Init`) can fail. |
| **Working Directory issues** | When launching a game via a shortcut, external launcher, or custom script, if the "Working Directory" is not set to the game root directory, it may fail to locate `steam_api.dll`. |
| **DirectX 9 / Graphics device loss (`HandleD3DDeviceLost`)** | If `Skipped rendering frame because GfxDevice is in invalid state` repeats in the log, it may be a fullscreen resolution mismatch or monitor refresh rate compatibility issue—try launching in windowed mode (`-screen-fullscreen 0`). |
