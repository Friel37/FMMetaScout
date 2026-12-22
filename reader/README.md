# FMSuperScout.Reader — C# source

> The reader keeps the historical assembly name `FMSuperScout.Reader` (and its `FMSuperScout`
> namespace) because the binary shipped in `dist\reader\` is built under that name and the app
> launches `dist\reader\FMSuperScout.Reader.exe`. Renaming it means a rebuild **and** updating the
> exe name in `app\server.js`, the messages in `app\reader-process.js` and `dist\reader\` itself.

This folder is the source code of the external .NET 10 reader (`FMSuperScout.Reader.exe`) that
`dist\reader\` ships. It was recovered from the shipped binary and then changed for performance:

- Baseline: `dist\reader\FMSuperScout.Reader.dll` as shipped in the 1.5.0-fm27.2 ZIP, SHA256
  `1C03FB2F537FEDAA1640F47731DD1BDD9B13CE03899BF65D578E7B814904AD46` (kept in
  `dist\reader-1.5.0-fm27.2-pre-perf-backup\`).
- Decompiled with `ilspycmd` 11.3 (`.NET SDK 10.0.405`). The output compiles as-is and keeps the
  shipped constants (arrays `0x58D96C8` / `0x58D9710` / `0x58D9880`, vtables `0x5142848` /
  `0x5142830` / `0x4E7CF7C`, gate `27314995` / `27.2.1+2536568`, `ReaderHost.Version`
  `1.5.0-fm27.2`) — see `docs/fm27-build-coupling.md`.
- Performance changes: see `docs/reader-performance.md`.

## Layout

| File | Role |
|---|---|
| `FMSuperScout\MemScan.cs` | Read-only process access: `OpenProcess` + `ReadProcessMemory`, page-window cache, pointer caches for strings, `ArrayAt`. |
| `FMSuperScout\Dumper.cs` | Scan + squad walks + date/season resolution + JSON export + `diagnostics.txt`. |
| `FMSuperScout\Fields.cs` | Pinned offsets and the attribute / position tables. |
| `FMSuperScout\Person.cs` | One player/staff record between reading and writing. |
| `FMSuperScout\JsonWriter.cs` | Buffered `dump.json` writer. |
| `FMSuperScout\ReaderHost.cs` | CLI (`probe` / `dump --data-dir`), Steam locator, build gate, single-instance mutex. |
| `FMSuperScout\ReaderLog.cs` | stderr logger (the server redirects it into `reader.log`). |
| `Properties\AssemblyInfo.cs` | Assembly attributes (from the original build). |

## Build

Requires a .NET 10 SDK (e.g. `winget install Microsoft.DotNet.SDK.10` or `dotnet-install.ps1`).

```powershell
dotnet publish reader\FMSuperScout.Reader.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=false -p:DebugType=none -o "$env:TEMP\fmss-reader-pub"
Copy-Item "$env:TEMP\fmss-reader-pub\FMSuperScout.Reader.dll" dist\reader\ -Force
```

Only the application DLL is replaced: `dist\reader\` keeps its bundled runtime pack, apphost
(`.exe`), `.deps.json` and `.runtimeconfig.json` (the rebuild targets `net10.0-windows7.0`, which
runs on the shipped 10.0.14 runtime).

## Verify after a build

```powershell
dist\reader\FMSuperScout.Reader.exe probe
dist\reader\FMSuperScout.Reader.exe dump --data-dir "%TEMP%\fmss-reader-test"
```

With FM27 running and a save loaded, `probe` must report `"supported": true` and `dump` must
finish with `state: "done"` in `status.json` (and the same player/staff counts as before). The
per-phase timings and a `Leesprofiel:` line (page reads, `ReadProcessMemory` time, allocations, GC
counts) land in `diagnostics.txt`.

## Re-pinning a new FM build

With the source present, re-pinning is a normal edit of `Fields.cs` / `Dumper.cs` followed by a
rebuild (`docs/fm27-build-coupling.md` §6). The byte-patch notes under `docs\fm27-build-*-reader-binary-patch.md`
remain as the record of how earlier re-pins were done without source, and as a fallback.
