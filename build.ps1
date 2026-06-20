param(
  [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $root 'src'
$assets = Join-Path $root 'assets'
$templatePath = Join-Path $root 'installer\Installer.cs.template'
$build = Join-Path $root 'build'
$dist = Join-Path $root 'dist'
$icon = Join-Path $assets 'ThreeFingerDrag.ico'
$app = Join-Path $build 'ThreeFingerDrag.exe'
$installerSource = Join-Path $build 'Installer.generated.cs'
$installer = Join-Path $dist 'ThreeFingerDragInstaller.exe'
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (!(Test-Path -LiteralPath $csc)) { throw "Missing .NET Framework compiler: $csc" }
if (!(Test-Path -LiteralPath $icon)) { throw "Missing icon: $icon" }

New-Item -ItemType Directory -Path $build -Force | Out-Null
New-Item -ItemType Directory -Path $dist -Force | Out-Null

$sources = Get-ChildItem -LiteralPath $src -Filter '*.cs' -File | ForEach-Object { $_.FullName }
& $csc /nologo /target:winexe /platform:anycpu /optimize+ "/win32icon:$icon" "/out:$app" `
  /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll `
  /reference:System.Windows.Forms.dll $sources
if ($LASTEXITCODE -ne 0) { throw "App compilation failed: $LASTEXITCODE" }

$appBytes = [IO.File]::ReadAllBytes($app)
$iconBytes = [IO.File]::ReadAllBytes($icon)
if ($appBytes.Length -lt 2 -or $appBytes[0] -ne 0x4D -or $appBytes[1] -ne 0x5A) {
  throw 'Compiled app is not a valid PE file.'
}

function Convert-ToChunks([byte[]]$bytes) {
  $base64 = [Convert]::ToBase64String($bytes)
  $chunks = New-Object System.Collections.Generic.List[string]
  for ($i = 0; $i -lt $base64.Length; $i += 7600) {
    $length = [Math]::Min(7600, $base64.Length - $i)
    $chunks.Add('"' + $base64.Substring($i, $length) + '"')
  }
  return [string]::Join(',' + [Environment]::NewLine, $chunks)
}

$sha = [Security.Cryptography.SHA256]::Create()
$hash = ($sha.ComputeHash($appBytes) | ForEach-Object { $_.ToString('x2') }) -join ''
$template = Get-Content -LiteralPath $templatePath -Raw -Encoding UTF8
$generated = $template.Replace('__APP_LENGTH__', [string]$appBytes.Length)
$generated = $generated.Replace('__ICON_LENGTH__', [string]$iconBytes.Length)
$generated = $generated.Replace('__APP_HASH__', $hash)
$generated = $generated.Replace('__APP_CHUNKS__', (Convert-ToChunks $appBytes))
$generated = $generated.Replace('__ICON_CHUNKS__', (Convert-ToChunks $iconBytes))
[IO.File]::WriteAllText($installerSource, $generated, [Text.UTF8Encoding]::new($true))

& $csc /nologo /target:winexe /platform:anycpu /optimize+ "/win32icon:$icon" `
  "/out:$installer" /reference:System.dll /reference:System.Core.dll `
  /reference:System.Drawing.dll /reference:System.Windows.Forms.dll $installerSource
if ($LASTEXITCODE -ne 0) { throw "Installer compilation failed: $LASTEXITCODE" }

$installerBytes = [IO.File]::ReadAllBytes($installer)
if ($installerBytes.Length -lt 2 -or $installerBytes[0] -ne 0x4D -or $installerBytes[1] -ne 0x5A) {
  throw 'Compiled installer is not a valid PE file.'
}

Get-FileHash -Algorithm SHA256 -LiteralPath $installer |
  ForEach-Object { $_.Hash.ToLowerInvariant() + '  ThreeFingerDragInstaller.exe' } |
  Set-Content -LiteralPath (Join-Path $dist 'SHA256SUMS.txt') -Encoding ASCII

Write-Host "Built: $installer"
Get-Item -LiteralPath $app, $installer | Select-Object FullName, Length, LastWriteTime
