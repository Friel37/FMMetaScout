<#
  Compiles the FMMetaScout launcher (launcher\Program.cs) into FMMetaScout.exe using the
  .NET Framework C# compiler that ships with Windows (no SDK install needed).

  Usage:  pwsh -File tools\build-launcher.ps1 [-Version 1.5.0-fm27.2] [-OutFile path\FMMetaScout.exe]
#>
param(
  [string]$Version = '',
  [string]$OutFile = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $Version) { $Version = (Get-Content -LiteralPath (Join-Path $root 'package.json') -Raw | ConvertFrom-Json).version }
if (-not $OutFile) { $OutFile = Join-Path $root 'FMMetaScout.exe' }
elseif (-not [System.IO.Path]::IsPathRooted($OutFile)) { $OutFile = Join-Path $root $OutFile }

$csc = @(
  (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'),
  (Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe')
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $csc) { throw '.NET Framework 4.x C# compiler (csc.exe) not found.' }

# "1.5.0-fm27.2" -> 1.5.0.0 for AssemblyVersion / FileVersion
$m = [regex]::Match($Version, '^\d+(\.\d+){0,3}')
if (-not $m.Success) { throw "Cannot derive a numeric version from '$Version'" }
$parts = @($m.Value.Split('.') + @('0', '0', '0', '0'))[0..3]
$numeric = $parts -join '.'

$work = Join-Path $env:TEMP ('fmmetascout-launcher-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $work | Out-Null
try {
  $asmInfo = Join-Path $work 'AssemblyInfo.cs'
  $asm = @"
using System.Reflection;
[assembly: AssemblyTitle("FMMetaScout")]
[assembly: AssemblyDescription("Local read-only scouting viewer for Football Manager 27")]
[assembly: AssemblyProduct("FMMetaScout")]
[assembly: AssemblyVersion("$numeric")]
[assembly: AssemblyFileVersion("$numeric")]
[assembly: AssemblyInformationalVersion("$Version")]
[assembly: AssemblyCopyright("MIT License - see LICENSE")]
"@
  Set-Content -LiteralPath $asmInfo -Value $asm -Encoding UTF8

  $icon = Join-Path $root 'app\logo.ico'
  $src = Join-Path $root 'launcher\Program.cs'
  if (-not (Test-Path -LiteralPath $icon)) { throw "Missing $icon (run tools\make-icon.ps1 first)." }

  $cscArgs = @(
    '/nologo', '/target:winexe', '/platform:anycpu', '/optimize+', '/warn:4',
    '/r:System.dll',
    "/win32icon:$icon",
    "/out:$OutFile",
    $asmInfo, $src
  )
  & $csc @cscArgs
  if ($LASTEXITCODE -ne 0) { throw "csc failed with exit code $LASTEXITCODE" }
  Write-Host ("Built {0} ({1:N0} bytes, version {2})" -f $OutFile, (Get-Item -LiteralPath $OutFile).Length, $Version)
} finally {
  Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
}
