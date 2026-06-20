# Security policy

## Reporting a vulnerability

Please do not publish sensitive security details in a public issue.

Use GitHub's private vulnerability reporting feature for this repository when
available. Include the affected version, reproduction steps, and expected impact.

## Executable verification

Release assets are currently unsigned. Each release includes `SHA256SUMS.txt`.
Verify the installer before running it:

```powershell
Get-FileHash -Algorithm SHA256 .\ThreeFingerDragInstaller.exe
```

Compare the result with the checksum attached to the same GitHub Release.

## Data handling

ThreeFingerDrag processes local HID reports and does not transmit them. Diagnostic
logs remain on the local machine in the selected installation directory.
