# 变更记录 / Changelog

[简体中文](#简体中文) | [English](#english)

本项目的所有重要变更都会记录在此文件中。

All notable changes to this project are documented in this file.

---

## 简体中文

### [1.2.0] - 2026-07-18

#### 新增

- 在文本光标下开始三指选择时，抬指后保留 2 秒续接窗口；三指重新落下可继续扩展原有文本选择。
- 窗口、文件和其他非文本拖移仍在抬起任意手指时立即释放。

#### 性能

- 复用 HID 触点集合和 Tip Switch 数组，消除输入报告热路径中的重复托管分配。
- `SendInput` 改为传入单个结构体，避免每次指针移动创建临时数组。
- 使用 Windows 当前进程伪句柄执行权限检查，避免拖移开始时产生等待 GC 回收的进程句柄。
- 每次拖移只读取一次虚拟屏幕尺寸，并缩小 Raw Input 初始缓冲区。
- 在创建首个窗口前为整个进程禁用无需使用的 IME，避免第三方输入法模块无意义地常驻进程。

### [1.1.0] - 2026-07-07

#### 新增

- 当三指拖移目标是管理员权限窗口、且 ThreeFingerDrag 当前不是管理员权限时，按需弹出提示。
- 提示窗口提供一键以管理员权限重启当前 ThreeFingerDrag 的按钮。

#### 修复

- 使用 `SendInput` 相对鼠标移动事件提升 Windows Terminal、Windows 设置等现代界面的拖移兼容性。
- 累积亚像素移动余量，改善慢速三指拖移的连续性。

### [1.0.0] - 2026-06-20

#### 新增

- 通过 Windows HID Raw Input 实现三指拖移。
- 可调节指针移动灵敏度。
- 支持启用和暂停，暂停后可恢复使用 Windows 原生三指手势。
- 托盘菜单支持显示窗口、启用/暂停和退出。
- 可选诊断日志，以及可复制的内存诊断信息。
- 安装器支持自定义安装目录和桌面快捷方式。
- 主程序和安装器均支持单实例运行。

#### 性能

- 复用 Raw Input 非托管缓冲区。
- 限制内存日志历史长度。
- 默认只将错误和诊断信息写入磁盘。
- 仅在拖移期间运行释放检测定时器。
- 程序退出或设备断开时释放 HID 原生资源。
- 隐藏到托盘时销毁设置窗口。

---

## English

### [1.2.0] - 2026-07-18

#### Added

- Keep a two-second continuation window after lifting fingers when a three-finger selection starts over a text cursor; placing three fingers again continues the original text selection.
- Window, file, and other non-text drags still release immediately when any finger is lifted.

#### Performance

- Reuse the HID contact collection and Tip Switch array to eliminate repeated managed allocations in the input-report hot path.
- Pass a single structure to `SendInput` instead of allocating a temporary array for each pointer movement.
- Use the Windows current-process pseudo handle for elevation checks instead of creating process handles that wait for GC cleanup.
- Read virtual-screen dimensions once per drag and reduce the initial Raw Input buffer size.
- Disable the unused IME process-wide before creating the first window, avoiding resident third-party input-method modules.

### [1.1.0] - 2026-07-07

#### Added

- Show an elevation prompt only when the active drag target is an administrator window and ThreeFingerDrag is not already elevated.
- Add a one-click button to restart the current ThreeFingerDrag executable as administrator.

#### Fixed

- Use relative `SendInput` mouse movement events for better drag compatibility with modern surfaces such as Windows Terminal and Windows Settings.
- Carry sub-pixel movement remainders to make slow three-finger drags smoother.

### [1.0.0] - 2026-06-20

#### Added

- Three-finger drag using Windows HID Raw Input.
- Adjustable pointer movement sensitivity.
- Enable and pause controls for restoring native Windows three-finger gestures.
- Tray commands for showing the window, enabling/pausing, and exiting.
- Optional diagnostic logging and copyable in-memory diagnostics.
- Installer with a customizable installation directory and desktop shortcut.
- Single-instance behavior for both the app and installer.

#### Performance

- Reused unmanaged Raw Input buffer.
- Bounded in-memory log history.
- Error/diagnostic-only disk logging by default.
- Drag release timer runs only while a drag is active.
- HID native resources are released when devices disconnect or the app exits.
- Settings UI is disposed when hidden to the tray.
