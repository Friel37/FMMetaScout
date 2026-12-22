<#
  Builds app\logo.ico from app\logo.svg.

  The SVG is rasterised at the standard Windows icon sizes with headless Microsoft Edge
  (preinstalled on Windows 10/11) and the PNGs are packed into an ICO container
  (PNG-compressed entries, supported since Windows Vista).

  Usage:  pwsh -File tools\make-icon.ps1 [-Sizes 16,24,32,48,64,128,256] [-OutFile app\logo.ico]
#>
param(
  [int[]]$Sizes = @(16, 24, 32, 48, 64, 128, 256),
  [string]$OutFile = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$svg  = Join-Path $root 'app\logo.svg'
if (-not $OutFile) { $OutFile = Join-Path $root 'app\logo.ico' }
elseif (-not [System.IO.Path]::IsPathRooted($OutFile)) { $OutFile = Join-Path $root $OutFile }

if (-not (Test-Path $svg)) { throw "Missing $svg" }

$edgeCandidates = @(
  (Join-Path ${env:ProgramFiles(x86)} 'Microsoft\Edge\Application\msedge.exe'),
  (Join-Path $env:ProgramFiles 'Microsoft\Edge\Application\msedge.exe')
)
$edge = $edgeCandidates | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
if (-not $edge) { throw 'Microsoft Edge not found (needed to rasterise the SVG).' }

$work = Join-Path $env:TEMP ('fmmetascout-ico-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $work | Out-Null
try {
  Copy-Item $svg (Join-Path $work 'logo.svg')
  $prof = Join-Path $work 'edge-profile'
  $pngs = @()

  foreach ($size in $Sizes) {
    $html = Join-Path $work ("icon-$size.html")
    $png  = Join-Path $work ("icon-$size.png")
    $doc = "<!doctype html><html><body style=""margin:0;background:transparent;overflow:hidden"">" +
           "<img src=""logo.svg"" width=""$size"" height=""$size"" style=""display:block""></body></html>"
    Set-Content -LiteralPath $html -Value $doc -Encoding UTF8
    $url = 'file:///' + ($html -replace '\\', '/')
    $edgeArgs = @(
      '--headless=new', '--disable-gpu', '--hide-scrollbars', '--no-first-run',
      '--default-background-color=00000000',
      "--user-data-dir=$prof",
      "--window-size=$size,$size",
      "--screenshot=$png",
      $url
    )
    & $edge @edgeArgs 2>$null | Out-Null
    $deadline = (Get-Date).AddSeconds(15)
    while (-not (Test-Path -LiteralPath $png) -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 100 }
    if (-not (Test-Path -LiteralPath $png)) { throw "Edge did not produce $png" }
    $pngs += [pscustomobject]@{ Size = $size; Bytes = [System.IO.File]::ReadAllBytes($png) }
  }

  # ICO container: ICONDIR + one ICONDIRENTRY per image + the PNG payloads.
  $ms = New-Object System.IO.MemoryStream
  $bw = New-Object System.IO.BinaryWriter($ms)
  $bw.Write([uint16]0)                     # reserved
  $bw.Write([uint16]1)                     # type: icon
  $bw.Write([uint16]$pngs.Count)           # image count
  $offset = 6 + 16 * $pngs.Count
  foreach ($p in $pngs) {
    $dim = if ($p.Size -ge 256) { 0 } else { $p.Size }   # 0 means 256
    $bw.Write([byte]$dim)                  # width
    $bw.Write([byte]$dim)                  # height
    $bw.Write([byte]0)                     # palette colours
    $bw.Write([byte]0)                     # reserved
    $bw.Write([uint16]1)                   # colour planes
    $bw.Write([uint16]32)                  # bits per pixel
    $bw.Write([uint32]$p.Bytes.Length)     # payload size
    $bw.Write([uint32]$offset)             # payload offset
    $offset += $p.Bytes.Length
  }
  foreach ($p in $pngs) { $bw.Write($p.Bytes) }
  $bw.Flush()
  [System.IO.File]::WriteAllBytes($OutFile, $ms.ToArray())
  $bw.Dispose(); $ms.Dispose()
  Write-Host ("Wrote {0} ({1} bytes, sizes: {2})" -f $OutFile, (Get-Item -LiteralPath $OutFile).Length, (($pngs | ForEach-Object { $_.Size }) -join ', '))
} finally {
  Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
}
