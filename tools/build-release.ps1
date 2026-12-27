<#
  FMMetaScout release builder.

  Produces, in release\ :
    FMMetaScout-<version>-windows-x64\            staged portable folder (repo root as-is,
                                                  minus reader rollback backups and release\)
    FMMetaScout-<version>-windows-x64.zip        portable ZIP (double-click FMMetaScout.exe)
    FMMetaScout-Setup-<version>.exe               Inno Setup installer (per-user, no admin)
    SHA256SUMS.txt                                hashes of the two artifacts

  Prerequisites on the build machine (nothing extra ships to users):
    - Windows 10/11 x64 with the in-box .NET Framework C# compiler (for FMMetaScout.exe)
    - Microsoft Edge (used once to rasterise app\logo.svg into app\logo.ico)
    - Inno Setup 6 for the installer:  winget install JRSoftware.InnoSetup
      (pass -SkipInstaller to build only the ZIP)

  Usage:
    pwsh -File tools\build-release.ps1
    pwsh -File tools\build-release.ps1 -SkipInstaller
    pwsh -File tools\build-release.ps1 -Version 1.6.0-fm27.2 -InnoPath "C:\path\ISCC.exe"
#>
param(
  [string]$Version = '',
  [switch]$SkipInstaller,
  [switch]$SkipIcon,
  [string]$InnoPath = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

if (-not $Version) {
  $Version = (Get-Content -LiteralPath (Join-Path $root 'package.json') -Raw | ConvertFrom-Json).version
}
$buildInfoPath = Join-Path $root 'BUILD-INFO.json'
if (Test-Path -LiteralPath $buildInfoPath) {
  $buildInfoVersion = (Get-Content -LiteralPath $buildInfoPath -Raw | ConvertFrom-Json).version
  if ($buildInfoVersion -ne $Version) {
    throw "Version mismatch: package.json says '$Version', BUILD-INFO.json says '$buildInfoVersion'."
  }
}

$m = [regex]::Match($Version, '^\d+(\.\d+){0,3}')
if (-not $m.Success) { throw "Cannot derive a numeric version from '$Version'" }
$numeric = (@($m.Value.Split('.') + @('0', '0', '0', '0'))[0..3]) -join '.'

Write-Host "== FMMetaScout release $Version ($numeric) =="

# 1. Icon (only when missing; tools\make-icon.ps1 regenerates it on demand).
$icon = Join-Path $root 'app\logo.ico'
if (-not $SkipIcon -and -not (Test-Path -LiteralPath $icon)) {
  Write-Host '-- generating app\logo.ico'
  & (Join-Path $PSScriptRoot 'make-icon.ps1')
}

# 2. Launcher exe (repo root, so a checkout/portable copy stays double-clickable).
$launcher = Join-Path $root 'FMMetaScout.exe'
Write-Host '-- building launcher'
& (Join-Path $PSScriptRoot 'build-launcher.ps1') -Version $Version -OutFile $launcher

# 3. Stage the portable folder.
$releaseDir = Join-Path $root 'release'
$stageName = "FMMetaScout-$Version-windows-x64"
$stage = Join-Path $releaseDir $stageName
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stage | Out-Null

$git = Get-Command git -ErrorAction SilentlyContinue
$files = @()
if ($git) {
  Push-Location $root
  try {
    $files = @(& git -c core.quotepath=false ls-files -co --exclude-standard 2>$null)
  } finally { Pop-Location }
}
if (-not $files -or $files.Count -eq 0) {
  # Fallback when git is unavailable: copy the working tree minus build output/.git/backups.
  $files = Get-ChildItem -LiteralPath $root -Recurse -File -Force |
    ForEach-Object { $_.FullName.Substring($root.Length + 1).Replace('\', '/') }
}

$skip = @(
  '^release/',
  '^\.git/',
  '^\.agents/',
  '^\.claude/',
  '^\.cursor/',
  '^fmmetascout-(film|promo|showcase)/',
  '^skills-lock\.json$',
  '^dist/reader-[^/]*-backup/'
)
$copied = 0
foreach ($rel in $files) {
  if ($skip | Where-Object { $rel -match $_ }) { continue }
  $src = Join-Path $root ($rel -replace '/', '\')
  if (-not (Test-Path -LiteralPath $src)) { continue }
  $dst = Join-Path $stage ($rel -replace '/', '\')
  $dir = Split-Path -Parent $dst
  if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
  Copy-Item -LiteralPath $src -Destination $dst -Force
  $copied++
}
if (-not (Test-Path -LiteralPath (Join-Path $stage 'FMMetaScout.exe'))) { throw 'Launcher missing from staging folder.' }
if (-not (Test-Path -LiteralPath (Join-Path $stage 'dist\runtime\node.exe'))) { throw 'dist\runtime\node.exe missing from staging folder.' }
if (-not (Test-Path -LiteralPath (Join-Path $stage 'dist\reader\FMSuperScout.Reader.exe'))) { throw 'Reader missing from staging folder.' }
Write-Host ("-- staged {0} files in {1}" -f $copied, $stage)

# 4. Portable ZIP.
$zip = Join-Path $releaseDir "$stageName.zip"
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
try { Add-Type -AssemblyName System.IO.Compression.FileSystem -ErrorAction SilentlyContinue } catch { }
[System.IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $true)
Write-Host ("-- wrote {0} ({1:N1} MB)" -f $zip, ((Get-Item -LiteralPath $zip).Length / 1MB))

# 5. Installer (Inno Setup).
if (-not $SkipInstaller) {
  $iscc = $InnoPath
  if (-not $iscc) {
    $iscc = @(
      'C:\Program Files (x86)\Inno Setup 6\ISCC.exe',
      'C:\Program Files\Inno Setup 6\ISCC.exe',
      (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe')
    ) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
  }
  if (-not $iscc -and (Get-Command ISCC.exe -ErrorAction SilentlyContinue)) { $iscc = (Get-Command ISCC.exe).Source }
  if (-not $iscc -or -not (Test-Path -LiteralPath $iscc)) {
    throw "Inno Setup compiler (ISCC.exe) not found. Install it with: winget install JRSoftware.InnoSetup   (or pass -SkipInstaller to build only the ZIP)."
  }
  $iss = Join-Path $root 'installer\FMMetaScout.iss'
  Write-Host '-- running Inno Setup'
  & $iscc "/DAppVersion=$Version" "/DVersionNumeric=$numeric" "/DSourceDir=$stage" $iss
  if ($LASTEXITCODE -ne 0) { throw "ISCC failed with exit code $LASTEXITCODE." }
  $setup = Join-Path $releaseDir "FMMetaScout-Setup-$Version.exe"
  if (-not (Test-Path -LiteralPath $setup)) { throw "Expected installer not found: $setup" }
  Write-Host ("-- wrote {0} ({1:N1} MB)" -f $setup, ((Get-Item -LiteralPath $setup).Length / 1MB))
}

# 6. Checksums.
$artifacts = Get-ChildItem -LiteralPath $releaseDir -File |
  Where-Object { $_.Name -eq "$stageName.zip" -or $_.Name -like "FMMetaScout-Setup-$Version*.exe" } |
  Sort-Object Name
$sums = $artifacts | ForEach-Object {
  "{0}  {1}" -f (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant(), $_.Name
}
$sumsFile = Join-Path $releaseDir 'SHA256SUMS.txt'
Set-Content -LiteralPath $sumsFile -Value $sums -Encoding ASCII
Write-Host '-- checksums:'
$sums | ForEach-Object { Write-Host ("   " + $_) }
Write-Host "Done. Output: $releaseDir"
