# Changelog

All notable changes to this project are documented in this file.

## [1.0.0] - 2026-06-20

### Added

- Three-finger drag using Windows HID Raw Input.
- Adjustable movement sensitivity.
- Enable and pause controls.
- System tray menu with show, enable/pause, and exit commands.
- Optional diagnostic logging and copyable in-memory diagnostics.
- Installer with a customizable installation directory and desktop shortcut.
- Single-instance app and installer behavior.

### Performance

- Reused unmanaged Raw Input buffer.
- Bounded in-memory log history.
- Error/diagnostic-only disk logging.
- Dynamic drag-release timer.
- HID native-resource cleanup.
- Settings UI disposal when hidden.
