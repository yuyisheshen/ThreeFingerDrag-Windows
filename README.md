# ThreeFingerDrag for Windows

Bring macOS-style three-finger window dragging to a Windows precision touchpad.

ThreeFingerDrag reads touch contacts from the HID Raw Input API. When exactly three
contacts are present, it holds the left mouse button and moves the pointer using the
average position of those contacts.

> This is an independent open-source utility. It is not affiliated with Apple or Microsoft.

## Download

Download the latest installer from [GitHub Releases](../../releases/latest):

- `ThreeFingerDragInstaller.exe`
- `SHA256SUMS.txt`

The executable is currently unsigned, so Windows SmartScreen may show a warning.
Verify the SHA-256 checksum before running the installer.

## Requirements

- Windows 10 or Windows 11
- A precision touchpad that exposes compatible HID digitizer reports
- .NET Framework 4.x (included with supported Windows installations)

Touchpad HID layouts vary by manufacturer. The utility is tested on the hardware it
was developed for, but compatibility with every laptop is not guaranteed.

## Install

1. Download `ThreeFingerDragInstaller.exe` from Releases.
2. Run the installer.
3. Choose an installation directory. The default is `D:\MyApp\ThreeFingerDrag`.
4. Start the app from the desktop shortcut.

The installer supports in-place updates. You do not need to uninstall an older version first.

## Usage

- Place exactly three fingers on the touchpad.
- Move all three fingers to drag the focused window or selected object.
- Lift a finger to release the drag.
- Use **Sensitivity** to adjust pointer movement.
- Use **Hide to tray** to close and dispose the settings window while keeping the drag engine active.
- Double-click the tray icon to show the settings window again.
- Use **Enable / Pause** from the window or tray menu.

When ThreeFingerDrag is enabled, it may compete with Windows native three-finger
gestures such as switching apps. Pause ThreeFingerDrag when you want to use the
native Windows gesture.

## Diagnostics and privacy

- The app does not send telemetry or touch data over the network.
- Normal informational messages stay in a bounded in-memory buffer.
- Disk logs are written only for errors or when **Diagnostics** is enabled.
- The in-memory log is limited to the latest 300 lines.
- Disk logs are capped and truncated after 512 KiB.

Logs are stored under the selected installation directory in `logs\ThreeFingerDrag.log`.

## Performance design

- Single-instance background process
- Reused unmanaged Raw Input buffer
- HID preparsed data released when devices disconnect or the app exits
- Drag release timer runs only while a drag is active
- Hidden settings UI does not receive status or log updates
- Settings UI is disposed when hidden

The app uses .NET Framework and WinForms, so its working set is higher than a native
Win32 utility even when idle. Idle CPU usage should remain near zero.

## Build from source

Open Windows PowerShell in the repository root:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

Outputs:

```text
build\ThreeFingerDrag.exe
dist\ThreeFingerDragInstaller.exe
dist\SHA256SUMS.txt
```

The build uses the .NET Framework compiler at:

```text
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
```

## Uninstall

1. Exit ThreeFingerDrag from the tray menu.
2. Delete the desktop shortcut.
3. Delete the selected installation directory.

The app does not install a service or driver and does not modify the registry.

## Known limitations

- Compatibility depends on the touchpad's HID report layout.
- The app is not code-signed.
- Three-finger drag and Windows native three-finger gestures cannot reliably operate at the same time.
- Multi-monitor movement uses the Windows virtual-screen dimensions and may feel different across mixed-DPI displays.

## License

[MIT](LICENSE)
