# 参与贡献 / Contributing

[简体中文](#简体中文) | [English](#english)

---

## 简体中文

欢迎提交缺陷报告、触摸板兼容性报告和代码改进。

### 提交问题

报告触摸板解析或拖移问题时，请尽量提供：

- Windows 版本
- 笔记本电脑和触摸板型号
- Windows 设置中是否显示为精确式触摸板
- 程序显示的状态文字
- 可复现步骤和预期结果
- 必要时提供诊断日志；提交前请删除个人路径或设备标识符

### 提交代码

1. 从 `main` 创建用途明确的分支。
2. 使用 `build.ps1` 完整构建主程序和安装器。
3. 测试启用/暂停、拖移释放、托盘操作和覆盖安装。
4. 不要在同一个 Pull Request 中混入无关重构。
5. 对用户可见行为的变化应同步更新 README 和 CHANGELOG。

---

## English

Bug reports, touchpad compatibility reports, and code improvements are welcome.

### Reporting an issue

When reporting a touchpad parsing or dragging issue, include:

- Windows version
- Laptop and touchpad model
- Whether Windows identifies it as a precision touchpad
- Status text shown by the app
- Reproduction steps and expected behavior
- Diagnostic logs when needed; redact personal paths and device identifiers first

### Contributing code

1. Create a focused branch from `main`.
2. Build the app and installer with `build.ps1`.
3. Test enable/pause, drag release, tray behavior, and installer overwrite behavior.
4. Keep unrelated refactors out of the same pull request.
5. Update README and CHANGELOG when user-facing behavior changes.
