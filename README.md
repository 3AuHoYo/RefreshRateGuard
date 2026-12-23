# RefreshRateGuard · 多屏刷新率守护

**v1.0.1 · Codename: Truman**

**[English](#english) | [简体中文](#简体中文)**

---

<a id="english"></a>

## English

### Overview

**RefreshRateGuard** is a lightweight, zero-dependency Windows utility with a **Material Design 3** interface that automatically restores high-refresh-rate monitors when remote desktop software (such as ToDesk, GameViewer / UU Remote, Sunflower, AnyDesk, TeamViewer, RustDesk, Parsec, or Windows RDP) or driver glitches reset them to 59Hz / 60Hz.

Built directly on the Windows .NET Framework 4.x (`csc.exe`) and Win32 display APIs (`EnumDisplayDevices`, `EnumDisplaySettings`, `ChangeDisplaySettingsEx`), the entire app compiles from a single C# source file into a ~64 KB executable with no external packages or runtime installers.

### Key Features

- **Universal & OS-Level Detection**: Monitors Windows display state changes directly (`DisplaySettingsChanged`, `SessionUnlock`, `ConsoleConnect`) plus a configurable background poll (`5 / 10 / 15 / 30s`). Works regardless of which remote desktop client triggers the refresh rate drop.
- **Per-Monitor Independent Rules**: Dynamically detects every attached monitor (1, 2, 4, 5+ monitors with automatic scrolling) and persists rules by hardware model ID (e.g., `[Monitor.<ModelID>]`), so unplugging or rearranging displays won't mix up settings.
- **Resolution-Linked Refresh Rate Selector**: Pick a target resolution for each monitor and the target refresh rate dropdown updates automatically to match supported frequencies.
- **Optional Resolution Lock**: Disabled by default so fullscreen games switching to lower resolutions aren't interrupted; enable it if a remote client also leaves resolution changed.
- **Per-Monitor Anti-Flicker Cooldown**: If the same monitor is forced back below its target refresh rate twice within 20 seconds, it automatically pauses restoration on that monitor for 30 seconds to prevent flickering loops.
- **Material Design 3 UI (Light & Dark)**:
  - Left Navigation Rail (**Monitors / Settings / Logs**) with tonal pill indicators.
  - Custom anti-aliased M3 cards, pill buttons, checkmark switches, status chips, and themed dropdowns.
  - Instant **Light / Dark** theme toggle synchronized with the Windows titlebar (DWM) and scrollbars.
- **Number-Free Vector Logos & Custom Icon**: 4 built-in modern vector icons (**Shield**, **Smooth Frames**, **Gauge**, **Minimal Hz**) with no hardcoded refresh-rate numbers—suitable for 60 / 120 / 144 / 240 / 360Hz+ displays—plus custom `.ico / .png / .jpg / .bmp` image import and automatic pause badge overlay.
- **Tray-First & Silent Autostart**: Closing the window hides it to the system tray; single-instance activation brings the existing window forward. Launching with `--minimized` starts silently in the tray for clean Windows startup.
- **Trilingual UI with Auto-Detection**: Built-in **English**, **简体中文**, and **繁體中文** support. Automatically selects the default language from Windows display language (`zh-TW / zh-HK / zh-MO / Hant` → 繁體中文, `zh-*` → 简体中文, others → English), with instant live switching in **Settings**.

### Requirements

- Windows 10 or Windows 11 (x64 or x86)
- Built-in **.NET Framework 4.x** (no extra SDK or NuGet packages required)

### Build & Run

1. Clone or download this repository:
   ```powershell
   git clone https://github.com/3AuHoYo/RefreshRateGuard.git
   cd RefreshRateGuard
   ```
2. Run the one-click build script:
   ```powershell
   .\build.bat
   ```
3. Launch the generated executable:
   ```powershell
   .\RefreshRateGuard.exe
   ```
   To start silently in the system tray (e.g., on Windows boot):
   ```powershell
   .\RefreshRateGuard.exe --minimized
   ```

> **Tip**: Place `RefreshRateGuard.exe` in a permanent folder such as `%LOCALAPPDATA%\RefreshRateGuard\` rather than the Desktop to avoid accidental deletion. Toggle **Auto-start silently** inside the **Settings** tab to manage the Startup folder shortcut automatically.

### Project Structure

```text
RefreshRateGuard/
├── src/
│   └── RefreshRateGuard.cs   # Single-file C# 5 source (M3 UI, tray, Win32 display engine)
├── build.bat                 # Zero-dependency build script using built-in csc.exe
├── LICENSE                   # MIT License
├── .gitignore
└── README.md                 # Bilingual documentation (EN / ZH-CN)
```

Runtime files created beside `RefreshRateGuard.exe` (ignored by git):
- `settings.ini` — Global options (`Language`, `PollSeconds`, `AntiFlicker`, `EnforceResolution`, `LogoStyle`, `CustomLogoPath`, `DarkMode`) and per-monitor sections (`[Monitor.<Key>]`).
- `guard.log` — Rotating log capped at the latest 200 entries.
- `custom-logo.<ext>` — Copied custom icon when selected in Settings.

### FAQ

- **Does it affect games running at a different resolution?**
  No, as long as **Enforce target resolution** is left off, the guard skips any monitor currently running at a non-target resolution.
- **How about Windows RDP or remote privacy/virtual screens?**
  While a physical monitor is disconnected or inside a virtual RDP session, the guard won't fight the session. Once you disconnect and the physical display reconnects/unlocks, it restores the configured refresh rate within ~2.5 seconds.
- **How do I completely exit?**
  Clicking `×` minimizes to the tray. Right-click the tray icon and choose **Exit** (`退出程序`).

### License

[MIT License](./LICENSE) © 2026 3AuHoYo

---

<a id="简体中文"></a>

## 简体中文

### 项目简介

**RefreshRateGuard** 是一款轻量、零第三方依赖的 Windows 小工具，采用 **Android Material Design 3** 风格界面。当 ToDesk、网易 UU 远程（GameViewer）、向日葵、AnyDesk、TeamViewer、RustDesk、Parsec、Windows 自带远程桌面（RDP）或显卡驱动异常将高刷显示器重置回 `59Hz / 60Hz` 时，程序会自动将其拉回你设定的目标刷新率。

软件完全基于 Windows 自带的 `.NET Framework 4.x`（`csc.exe`）与 Win32 显示接口（`EnumDisplayDevices`、`EnumDisplaySettings`、`ChangeDisplaySettingsEx`）编写，单文件源码直接编译为约 `64 KB` 的原生可执行程序，无需安装额外运行库。

### 核心特性

- **系统底层通用检测**：直接监听 Windows 显示模式变更（`DisplaySettingsChanged`）、屏幕解锁（`SessionUnlock`）与本地会话重连（`ConsoleConnect`），辅以可配置定时轮询（`5 / 10 / 15 / 30 秒`）。**不限远程软件**，通用生效。
- **多显示器独立配置**：自动枚举所有已启用的屏幕（接 1 块显示 1 张卡片，接 4～5 块自动启用垂直滚动条），并按显示器硬件型号（如 `[Monitor.<型号>]`）保存独立规则，插拔或重启不串位。
- **分辨率与刷新率联动**：每个屏幕卡片可单独开关守护、选择目标分辨率，目标刷新率下拉框会自动更新为该分辨率下实际支持的全部档位。
- **可选锁定分辨率**：默认**关闭**，避免干扰全屏游戏切换低分辨率；如果某些远控会连分辨率一起改掉且断开不还原，可在「设置」中开启。
- **防闪屏冷却保护**：同一屏幕若在 20 秒内连续 2 次被其他软件压回低刷新率，会自动进入 30 秒冷却期，防止死循环闪屏；每块屏幕独立计时，互不影响。
- **Material Design 3 界面（浅色 / 深色）**：
  - 左侧导航栏（**显示器 / 设置 / 日志**）+ 胶囊高亮指示器。
  - 自定义抗锯齿圆角卡片、胶囊按钮、带对勾 M3 开关、圆点状态徽章与主题化下拉菜单。
  - 支持一键切换**浅色 / 深色主题**，并同步适配 Windows 标题栏（DWM）与滚动条暗色外观。
- **无数字矢量 Logo + 自定义图片**：内置 4 款不含具体帧率数字的现代矢量图标（**守护盾 / 流畅帧 / 高刷表 / 简约 Hz**），兼容 60 / 120 / 144 / 240 / 360Hz+ 任意高刷屏；支持导入本地 `.ico / .png / .jpg / .bmp`，暂停守护时右下角自动叠加暂停徽章。
- **托盘常驻与静默自启**：点击窗口 `×` 自动缩回右下角托盘继续守护；单实例互斥，再次运行可直接唤回现有窗口。附带 `--minimized` 参数可在开机时静默驻留托盘。
- **三语界面与自动检测**：内置 **English / 简体中文 / 繁體中文** 三种界面语言。默认自动检测 Windows 系统显示语言（`zh-TW / zh-HK / zh-MO / Hant` → 繁體中文，`zh-*` → 简体中文，其余 → English），也支持在「**设置**」页随时热切换，无需重启。

### 环境要求

- Windows 10 或 Windows 11（x64 / x86）
- 系统自带 **.NET Framework 4.x**（无需安装 Visual Studio 或第三方 NuGet 包）

### 编译与使用

1. 克隆或下载仓库：
   ```powershell
   git clone https://github.com/3AuHoYo/RefreshRateGuard.git
   cd RefreshRateGuard
   ```
2. 双击或运行一键编译脚本：
   ```powershell
   .\build.bat
   ```
3. 启动生成的程序：
   ```powershell
   .\RefreshRateGuard.exe
   ```
   静默启动到系统托盘（适合开机自启）：
   ```powershell
   .\RefreshRateGuard.exe --minimized
   ```

> **存放建议**：建议将编译出的 `RefreshRateGuard.exe` 放在固定目录（例如 `%LOCALAPPDATA%\RefreshRateGuard\`），避免放在桌面被误删。在「**设置**」页打开「**开机自动静默启动**」即可自动管理启动目录快捷方式。

### 目录结构

```text
RefreshRateGuard/
├── src/
│   └── RefreshRateGuard.cs   # 单文件 C# 5 源代码（M3 界面、托盘、Win32 显示引擎）
├── build.bat                 # 调用系统自带 csc.exe 的一键编译脚本
├── LICENSE                   # MIT 开源协议
├── .gitignore
└── README.md                 # 中英双语说明文档
```

程序运行后会在同目录生成以下文件（已加入 `.gitignore`）：
- `settings.ini`：全局参数（界面语言、检测间隔、防闪屏、锁定分辨率、Logo 风格、主题）及各屏幕独立规则（`[Monitor.<Key>]`）。
- `guard.log`：滚动运行日志（自动保留最近 200 条）。
- `custom-logo.<ext>`：选择自定义图标后自动复制保存的副本。

### 常见问题（FAQ）

- **全屏游戏切低分辨率会被强行拉回吗？**
  默认不会。只要「同时锁定目标分辨率」保持关闭，程序遇到非目标分辨率的屏幕会自动跳过。
- **使用 Windows RDP 或远程隐私屏/虚拟屏时怎么办？**
  物理显示器临时断开或处于 RDP 虚拟会话期间程序不会干预；断开远程、物理屏幕重新点亮或解锁后，会在约 2.5 秒内自动恢复目标刷新率。
- **如何彻底退出程序？**
  点主窗口右上角 `×` 只是隐藏到托盘；如需彻底关闭，请右键点击右下角托盘图标并选择「**退出程序**」。

### 开源协议

基于 [MIT License](./LICENSE) 开源 © 2026 3AuHoYo
