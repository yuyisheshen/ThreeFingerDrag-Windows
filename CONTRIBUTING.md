# Contributing

Bug reports and compatibility reports are welcome.

When reporting a touchpad parsing issue, include:

- Windows version
- Laptop and touchpad model
- Whether the touchpad is listed as a precision touchpad
- The status text shown by the app
- Diagnostic logs with personal paths or device identifiers redacted if needed

For code changes:

1. Create a focused branch.
2. Build with `build.ps1`.
3. Test enable/pause, drag release, tray behavior, and installer overwrite behavior.
4. Keep unrelated refactors out of the pull request.
