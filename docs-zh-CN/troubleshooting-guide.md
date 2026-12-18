[한국어](../docs/troubleshooting-guide.md) · [English](../docs-en/troubleshooting-guide.md) · [日本語](../docs-ja/troubleshooting-guide.md) · [简体中文](troubleshooting-guide.md)

> 本文档为韩语原版的翻译。

# 🔍 实战故障排除指南 (Troubleshooting Guide)

本文档深入分析在运行游戏及应用程序时经常遇到的 **“虚假 `DllNotFoundException`”** 与 **运行时依赖问题** 的成因，并说明如何通过 **Visual Support Tool** 进行诊断与解决。

---

## 📌 1. 核心问题：“文件夹里明明有 DLL 文件，为什么还是提示找不到？”

在运行 Unity 游戏（基于 Mono/Il2Cpp）、Steam 游戏或模组工具时，经常会遇到如下错误日志：

```text
Fallback handler could not load library .../Ziggurat_Data/Plugins/CommunityExpressSW.dll
DllNotFoundException: H:/steam/steamapps/common/Ziggurat/Ziggurat_Data/Plugins/CommunityExpressSW.dll
  at (wrapper managed-to-native) CommunityExpressNS.CommunityExpress:SteamUnityAPI_Init (intptr,intptr)
  at CommunityExpressNS.CommunityExpress.Initialize ()
  at Milkstone.Game.Steam.SteamPlatformInterface._Init (Int32 appId)
```

当用户亲自打开错误信息中给出的路径（`Plugins/CommunityExpressSW.dll`）时，**该文件确实原封不动地就在那里**。即便如此，为什么引擎还是会抛出 `DllNotFoundException` 呢？

---

## ⚙️ 2. Windows 操作系统的 DLL 加载机制与 Error 126 的真相

这一现象的根本原因在于 **Windows 操作系统加载动态链接库（DLL）的方式** 以及 **.NET/Mono 运行时的错误处理机制**。

```mermaid
flowchart TD
    A["启动游戏 (32 位进程)"] --> B["C# P/Invoke: DllImport('CommunityExpressSW.dll')"]
    B --> C["调用 Windows API: LoadLibraryEx('CommunityExpressSW.dll')"]
    C --> D{"CommunityExpressSW.dll<br/>文件本身是否存在?"}
    D -- 不存在 --> E["ERROR_MOD_NOT_FOUND (Win32 Error 126)"]
    D -- 存在 --> F["解析 PE 头的 Import Directory<br/>(检查依赖 DLL)"]
    F --> G{"MSVCR110.dll (VC++ 2012 x86)<br/>是否存在于系统中?"}
    G -- 不存在 (缺失) --> E
    G -- 存在 --> H["库加载成功"]
    E --> I[".NET/Mono 引擎收到 Error 126"]
    I --> J["抛出 DllNotFoundException<br/>(以目标 DLL 名称显示)"]
```

### 1) Win32 API 的 `ERROR_MOD_NOT_FOUND (126)`
在 Windows 中通过 `LoadLibrary` 或 `LoadLibraryEx` 函数将特定 DLL 加载到内存时，操作系统不仅检查目标 DLL 文件本身，还会一并查找并加载 **该 DLL 所依赖的所有下级 DLL（Dependent Libraries）**。

此时，**以下两种情况 Windows 都会返回完全相同的 `ERROR_MOD_NOT_FOUND`（错误码 126）**：
1. 目标 DLL 文件本身不存在
2. 目标 DLL 文件存在，但 **该 DLL 所引用的下级依赖 DLL（例如 Visual C++ 运行时）在系统中缺失**

### 2) .NET / Mono 引擎的误判
Mono 与 .NET 运行时在收到来自 Windows 的 `ERROR_MOD_NOT_FOUND (126)` 后，不会区分究竟是下级依赖缺失还是顶层文件缺失，而是一律抛出 **`DllNotFoundException: <调用的 DLL 路径>`** 异常。

这便导致用户产生困惑：“文件明明就在那里，为什么说找不到？”

---

## 🔎 3. 实战案例分析：Ziggurat (`CommunityExpressSW.dll`)

深入分析实际发生案例 `Ziggurat` 游戏的 `output_log.txt`，可以看到其依赖结构如下：

* **可执行文件（`Ziggurat.exe`）架构**: `x86 (32-bit)`
* **插件文件（`CommunityExpressSW.dll`）架构**: `x86 (32-bit)`
* **PE Import 依赖列表**:
  * `KERNEL32.dll`（Windows 基础系统库）
  * `steam_api.dll`（Steam 客户端通信库）
  * **`MSVCR110.dll` 👈 Microsoft Visual C++ 2012 Redistributable (x86)**

### 💡 64 位 Windows 用户常踩的坑
如今几乎所有 PC 都使用 **64 位 Windows**。因此用户通常只会安装面向现代 64 位程序的运行时（如 VC++ 2015-2022 x64 等）。

但大量 Steam 游戏、独立游戏、基于 Unity 4.x/5.x 的游戏以及经典老游戏都是以 **32 位（x86）** 进程构建的。
* **32 位进程无法加载 64 位 DLL。**
* 因此，无论电脑上把 64 位 Visual C++ 运行时安装得多么齐全，只要缺少 **Visual C++ 2012 x86（32 位）** 安装包，上述崩溃就会 100% 发生。

---

## 🛠️ 4. 通过 Visual Support Tool 一键诊断并解决

**Visual Support Tool** 正是为了预先诊断此类问题并在数秒内解决而设计的。

1. **系统注册表精确诊断**:
   * 分别检查 64 位与 32 位（`SysWOW64` / `Wow6432Node`）注册表，并将缺失的版本（尤其是 **2012 x86、2010 x86、2008 x86**）以醒目的红色/警告状态标出。
2. **优先利用 Steam 离线缓存**:
   * 若 `Steamworks Shared\_CommonRedist\vcredist` 中已存有安装包，则无需下载，直接在本地执行离线静默安装。
3. **一键静默（无人值守）批量安装**:
   * 只需点击一次 **`[미설치 패키지 원클릭 설치]`（一键安装未安装的安装包）** 按钮，即可仅筛选缺失架构的安装包，并在后台（`/quiet`、`/norestart`）以 UAC 管理员权限自动安装。
4. **结果**:
   * 随着 `MSVCR110.dll` 正常部署到 `C:\Windows\SysWOW64\`，启动游戏时即可顺利加载 `CommunityExpressSW.dll`，游戏正常运行。

---

## 📋 5. 安装运行时后问题仍持续时的检查清单

如果已通过 Visual Support Tool 安装了所有对应的 Visual C++ x86/x64 运行时，但仍出现相同错误，请检查以下项目：

| 检查项目 | 原因与解决方法 |
| :--- | :--- |
| **Steam 客户端是否正在运行** | `steam_api.dll` 会尝试与后台运行的 Steam 客户端进程进行 IPC 通信。如果 Steam 未运行或处于退出登录状态，可能在 DLL 初始化（`SteamUnityAPI_Init`）阶段失败。 |
| **工作目录（Working Directory）问题** | 通过快捷方式、外部启动器或自定义脚本启动游戏时，若“工作目录”未设为游戏根目录，可能无法找到 `steam_api.dll`。 |
| **DirectX 9 / 图形设备丢失（`HandleD3DDeviceLost`）** | 如果日志中反复出现 `Skipped rendering frame because GfxDevice is in invalid state`，可能是全屏分辨率不匹配或显示器刷新率兼容性问题，请尝试以窗口模式（`-screen-fullscreen 0`）选项启动。 |
