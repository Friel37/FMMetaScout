# Reader performance — block-cached scan (2026-12-20)

The 1.5.0-fm27.2 reader took **~91 s** for a 256k-player save while the actual data is only
~390 MB. Profiling showed the time was almost entirely *how* memory was read, not the data size.
This note records the measurements, the changes and the verification. Source: `reader\`, build
notes: `reader\README.md`.

## Baseline (2026-12-20 21:33, FM 27.2.1+2536568, 390,109,001-byte dump)

`diagnostics.txt` phase timings of the shipped reader:

| Phase | Time |
|---|---|
| MemScan ctor (image reads) | 0.53 s |
| **native database arrays** | **82.16 s** |
| squad-walk 1 / 2 | 2.99 / 3.04 s |
| linking + date + season | 0.09 s |
| JSON write (390 MB) | 2.06 s |
| **Total** | **90.97 s** |

Root causes (confirmed by disassembling the shipped IL):

1. **One `ReadProcessMemory` per field.** `MemScan.U8/U16/U32/I32/Ptr` each went through
   `ReadBlock` → `ReadProcessMemory`. `ReadPlayer` reads 52 attributes, 15 positions, two foot
   values and ~20 other fields plus string pointer-chains, i.e. ~70–80 syscalls per player.
   With 397,219 candidates (~player array + staff array pointers) that is ~20–25 M cross-process
   reads at ~3 µs each.
2. **Allocations / GC.** Every `Person` carried `Dictionary<string,int>` attribute maps (52 + 22
   entries), `List<string>` for nationality, LINQ chains for positions/names and a
   `DateTime.ToString` per contract date: **2,272 MB allocated**, 205/122/25 GC collections.
3. **Status file thrash.** `status.json` (tmp + rename) was written every 128 candidates —
   ~3,100 file writes per scan.
4. Nothing was threaded; one shared 16-byte `Tls` scratch buffer.

On the same data the viewer's JSON streaming parser (`parseDumpStream`) measures **~5.8 s** in V8
(Node 24, same algorithm) with a 289 MB heap, so the reader was ~94 % of the wait.

## Changes

`reader\FMSuperScout\MemScan.cs`:

- **4 KB page-window cache** in `ReadBlock`: small reads are served from a per-thread, 512-slot
  direct-mapped cache of whole 4 KB pages (`WIN_SLOTS`); a miss does one `ReadProcessMemory` for
  the aligned page. Unreadable pages fall back to the exact-size read of the old code; large
  reads (`ArrayAt`, long strings) bypass the cache; the `fixture` test path is untouched.
- **Direct window reads** for `U8/U16/U32/I32/Ptr` (no `BlockCopy` into `Tls` on a hit).
- **Pointer caches** for `NestedString` / `IndirectString` / `CStr` (FM reuses name and text
  objects: measured 940k nested calls for 189k objects, 1.1 M indirect calls for 31k objects) and
  a thread-static string scratch buffer instead of `new byte[128]` per string.

`reader\FMSuperScout\Dumper.cs`:

- **Nation cache** (323k lookups for 228 nations) and **club/team cache** (259k lookups for 23k
  teams) keyed by object address.
- **Compact attributes**: `Person.Attrs` / `StaffAttrs` are `byte[]` in the fixed table order
  (`PlayerAttrTable` / `StaffAttrTable`, emitted in the same JSON key order as before) instead of
  `Dictionary<string,int>`; pre-sized dictionary capacities for the scan collections.
- Positions computed without per-player `List`/LINQ chains; name assembly without `string[]` +
  LINQ; `Attr()` uses integer rounding (`(raw * 2 + 5) / 10`) which is exactly
  `floor(raw / 5.0 + 0.5)`; contract-date strings cached by raw value.
- **Status writes throttled to ≤ 4/s** (was every 128 candidates).

`diagnostics.txt` / `reader.log` gain one `Leesprofiel:` line: page reads, direct reads, time in
`ReadProcessMemory`, GC counts, MB allocated and the `ReadPlayer` / `ReadStaff` totals.

## Result (same save, 2026-12-20 22:20–22:22)

| Phase | Before | After |
|---|---|---|
| MemScan ctor | 0.53 s | 0.30 s |
| native database arrays | 82.16 s | **3.15–3.36 s** |
| squad-walk 1 / 2 | 2.99 / 3.04 s | 0.28–0.37 / 0.87–0.96 s |
| linking + date + season | 0.09 s | 0.08 s |
| JSON write | 2.06 s | 1.41–1.50 s |
| **Total (reader)** | **90.97 s** | **6.4–7.3 s** |
| Wall clock process run | ~91 s | 7.9 s |
| `ReadProcessMemory` time | ~82 s | 2.15–2.46 s |
| Page reads (4 KB) | ~25 M field reads | 617,737 |
| Allocations | 2,272 MB | 317 MB |
| GC collections (0/1/2) | 205/122/25 | 24/20/7 |

Output is byte-for-byte the same shape and order: 256,214 players / 67,187 staff, 389.9 MB
`dump.json`, identical attribute key order.

## Verification

- `FMSuperScout.Reader.exe probe` → `{"installed":true,"running":true,"supported":true,…,"productVersion":"27.2.1+2536568","steamBuildId":"27314995"}`.
- **Back-to-back old vs new** on the live save (old reader copied from
  `dist\reader-1.5.0-fm27.2-pre-perf-backup\`, run 22:21:58; new run 22:22:19):
  `meta` identical except `generated`; **staff 67,187 / 67,187 identical**; **players 256,202 /
  256,214 identical**. The 12 differing players are live-simulation drift during the old reader's
  74 s scan (position familiarity reaching 15, temperament/attribute ticks).
- **Back-to-back new vs new** (22:22:19 vs 22:22:50): **256,214 / 256,214 players and
  67,187 / 67,187 staff identical**, `meta` identical, same attribute key order — the new reader
  is deterministic and the old-vs-new delta is game drift, not a read difference.

## Rollback

```powershell
Copy-Item dist\reader-1.5.0-fm27.2-pre-perf-backup\FMSuperScout.Reader.dll dist\reader -Force
```

| Artefact | SHA256 |
|---|---|
| Pre-change DLL (`dist\reader-1.5.0-fm27.2-pre-perf-backup\`) | `1C03FB2F537FEDAA1640F47731DD1BDD9B13CE03899BF65D578E7B814904AD46` |
| Shipped block-cached DLL (`dist\reader\`) | `4D01D68328ACF109044A8206587C41DCF180F42FCA8DFAB92BEFBD6A3D07AA39` |

## Limits

- Offsets, gate, layout self-check, array identity check, single-instance mutex and read-only
  access are unchanged; no game memory is written.
- The caches are valid for one scan. Like before, the scan assumes memory is stable while reading
  (pause the simulation); the array identity check at the end is still there.
- In-game date remains an estimate, history inherits it, and no atomic snapshot is taken.
- The viewer side is now the larger part of a "New data" click (~6 s JSON parse for 390 MB).
  Follow-ups (not part of this change): a compact dump shape or binary format, and moving the
  232 MB history merge off the server's main thread.
