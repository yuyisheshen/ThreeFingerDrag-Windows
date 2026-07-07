# 变更记录 / Changelog

[简体中文](#简体中文) | [English](#english)

本项目的所有重要变更都会记录在此文件中。

All notable changes to this project are documented in this file.

---

## 简体中文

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
