# FM27 build 27154886 (27.2.0+2531741) — shipped-reader byte patch

Superseded on 2026-12-16 by [fm27-build-27314995-reader-binary-patch.md](fm27-build-27314995-reader-binary-patch.md).
The DLL described below is kept at `dist\reader-fm27.2.0-backup\FMSuperScout.Reader.dll`.

The 2026-12-11 game update (FM 27.2) moved the three database pointer arrays and re-pinned every
vtable. Because this ZIP ships neither `reader/*.cs` nor a .NET SDK, the re-pin was applied as a
**byte patch** to `dist\reader\FMSuperScout.Reader.dll` (62,464 bytes) instead of a rebuild.
Companion documents: [fm27-build-coupling.md](fm27-build-coupling.md) and
[fm27-build-26797085-reader-binary-patch.md](fm27-build-26797085-reader-binary-patch.md).

| Artefact | SHA256 |
|---|---|
| `dist\reader\FMSuperScout.Reader.dll` — patched, current | `ECE5938AC6F975566F9A582D0EB1EF7F72610E03CE267D06AFEF7211BE9196B1` |
| `dist\reader-fm27.1.1-backup\FMSuperScout.Reader.dll` — previous (patched for 26797085) | `7B71FD83FFAAA987746235A794EEBE9E75C153C8C7887015A9F63DE179393AC1` |

Roll back with `Copy-Item dist\reader-fm27.1.1-backup\FMSuperScout.Reader.dll dist\reader\ -Force`, or
`git checkout -- dist/reader/FMSuperScout.Reader.dll` (restores the untouched 1.5.0-fm27.2 DLL).

---

## 1. Measurements taken before touching the binary

Read-only `OpenProcess(0x0410)` + `ReadProcessMemory` against the running `fm.exe`
(pid 33500, `game_plugin.dll` base `0x7FF9A4710000`, module size `0x17FCC000`, file
401,909,208 bytes, written 2026-12-11 09:08). Arrays were located by scanning the module's readable
regions for data/end pointer pairs whose pointed-to objects start with a vtable inside
`game_plugin.dll`; classes were classified with the reader's own
`MemScan.DynamicOffsetFromVtable` (= `U32(Ptr(vtable - 8) + 4)`, the MSVC RTTI CompleteObjectLocator
offset of the embedded person sub-object).

| Item | Pinned for 26797085 | Found in 27154886 | Action |
|---|---|---|---|
| Player pointer array | `0x587B8B8` | `0x58D86C8` (+0x5CE10) — 327,945 pointers | patch |
| Staff pointer array | `0x587B900` | `0x58D8710` (+0x5CE10) — 68,382 pointers | patch |
| Club pointer array | `0x587BA70` | `0x58D8880` (+0x5CE10) — 30,184 pointers | patch |
| Player-coach vtable (player array) | `0x50EAAF8` | `0x5141848`, person at `+0x380` (person vtable `0x5141D78`, dyn `0x380`) | patch |
| Player-coach vtable (staff array, skipped) | `0x50EAAE0` | `0x5141830`, same person vtable `0x5141D78` (dyn `0x380`) | patch |
| Human manager vtable | `0x4E2170C` | `0x4E7BF7C`, 2 objects, person at `+0x440` (person vtable `0x4E7BFE8`, dyn `0x440`) | patch |
| Ordinary player | (not pinned) | primary vtable `0x4EE5638`, person at `+0x288` (person vtable `0x4EE5B68`, dyn `0x288`) | none |
| Ordinary staff | (not pinned) | primary vtable `0x4F48E38`, person at `+0x100` (person vtable `0x4F48EA8`, dyn `0x100`) | none |
| Clubs | (not pinned) | primary vtable `0x4E96948` (30,176) + `0x50DFBF8` (8) | none |
| Gate: `appmanifest` buildid | `26797085` | `27154886` | patch (string) |
| Gate: `game_plugin.dll` product | `27.1.1+2511875` | `27.2.0+2531741` | patch (string) |

Full primary-vtable histograms of one snapshot (players 327,945 / staff 68,382 / clubs 30,184):

- player array: `0x4EE5638` × 324,178, `0x5141848` × 3,767 — nothing else;
- staff array: `0x4F48E38` × 64,613, `0x5141830` × 3,767 (skipped), `0x4E7BF7C` × 2 — nothing else;
- club array: `0x4E96948` × 30,176, `0x50DFBF8` × 8.

All three arrays moved by the same **+0x5CE10** (the 27.1.0 milestone also moved them as one block);
the two player-coach vtables and the human-manager vtable were re-pinned individually. Person
offsets are unchanged (`0x288` / `0x380` / `0x100` / `0x440`). A full-walk reproduction of the
reader loop over every array entry (327,833 players / 67,452 staff at that instant) returned
**0 layout mismatches and 0 unreadable UIDs**; the 3,694–3,767 staff-side player-coach duplicates are
skipped exactly as before.

---

## 2. The edits as applied

| Kind | Offset | Before → after |
|---|---|---|
| `ldc.i4` operand (opcode `0x20` at `0xD08`) | `0xD09` | `B8 B8 87 05` (`0x587B8B8`) → `C8 D8 8D 05` (`0x58D86C8`) |
| `ldc.i4` operand (opcode `0x20` at `0xD17`) | `0xD18` | `00 B9 87 05` (`0x587B900`) → `10 D8 8D 05` (`0x58D8710`) |
| `ldc.i4` operand (opcode `0x20` at `0xD26`) | `0xD27` | `70 BA 87 05` (`0x587BA70`) → `80 D8 8D 05` (`0x58D8880`) |
| `ldc.i4` operand (opcode `0x20` at `0x1D08`) | `0x1D09` | `0x587B8B8` → `0x58D86C8` (identity check, players) |
| `ldc.i4` operand (opcode `0x20` at `0x1D28`) | `0x1D29` | `0x587B900` → `0x58D8710` (identity check, staff) |
| `ldc.i4` operand (opcode `0x20` at `0xD9B`) | `0xD9C` | `E0 AA 0E 05` (`0x50EAAE0`) → `30 18 51 05` (`0x5141830`) |
| `ldc.i4` operand (opcode `0x20` at `0xDBC`) | `0xDBD` | `0C 17 E2 04` (`0x4E2170C`) → `7C BF E7 04` (`0x4E7BF7C`) |
| `ldc.i4` operand (opcode `0x20` at `0xDDC`) | `0xDDD` | `F8 AA 0E 05` (`0x50EAAF8`) → `48 18 51 05` (`0x5141848`) |
| UTF-16 `#US` literal | `0xB54F`, `0xD5CA`, `0xE332` | `26797085` → `27154886` |
| UTF-16 `#US` literal | `0xB256`, `0xBBAA`, `0xD5E0`, `0xE315` | `27.1.1+2511875` → `27.2.0+2531741` |

Deliberately untouched: the person-offset literals at `0xDC5` (`0x100`), `0xDCC` (`0x440`),
`0xDE5` (`0x288`) and `0xDEC` (`0x380`).

All edits keep their original width: the seven `#US` string sites stay 8 and 14 UTF-16 characters
long (so the `#US` compressed length prefixes and every metadata token stay valid), and every
`ldc.i4` site keeps a 4-byte int32 operand behind a verified `ldc.i4` opcode. The patch script reads
the old bytes and aborts on any mismatch, so it cannot half-apply. Source hash guard:
`7B71FD83FFAAA987746235A794EEBE9E75C153C8C7887015A9F63DE179393AC1`. `ReaderHost.Version` was left
at `1.5.0-fm27.2`: use the hashes above to tell the binaries apart, and `meta.readerVersion` alone
will not.


---

## 3. Verification performed

- `FMSuperScout.Reader.exe probe` →
  `{"installed":true,"running":true,"supported":true,"processId":33500,"gameDir":"c:\\program files (x86)\\steam\\steamapps\\common\\Football Manager 27","productVersion":"27.2.0+2531741","steamBuildId":"27154886"}`.
- Isolated export (`dump --data-dir %TEMP%\fmss-revalidate-27154886`) so the live data folder was
  not touched: 257,214 players and 58,790 staff in **70.2 s**, `dump.json` 385,990,020 bytes.
  `meta`: `steamBuildId 27154886`, `gameVersion = supportedVersion = 27.2.0+2531741`,
  `versionOk true`, reader `1.5.0-fm27.2`; manager Ryan Friel, club R. Madrid, derived season 2032,
  estimated in-game date 2032-06-24 (team-schedule cross-check, 3 team votes). Diagnostics:
  391,321 vtable candidates, 30,184 clubs, class-offset histogram `0x288` 324,097 · `0x100` 63,510 ·
  `0x380` 3,712 · `0x440` 2 (matches per offset 254,070 / 58,789 / 3,144 / 1), i.e. the same shape
  as the 26797085 ledger. No `Unexpected person layout`, no `No loaded save found`.
- Witnesses against the 2026-12-08 dump (build 26797085, same save family, manager Ryan Friel,
  in-game date 2032-05-29). Identical: names, UIDs, ages, CA/PA, wages, contracts, clubs and the
  52-attribute count.

| Player | 26797085 dump (2026-12-08) | 27154886 dump (2026-12-15) |
|---|---|---|
| Erling Haaland | id 29179241, CA 195 / PA 195, wage 518873, Arsenal, exp 2034-06-30 | CA 195 / PA 195, wage 518873, Arsenal, exp 2034-06-30 (worldRep 9974 → 9986) |
| Lamine Yamal | id 2000256231, CA 186 / PA 195, wage 487000, Barcelona, value 220505088 | CA 186 / PA 195, wage 487000, Barcelona, value 220267424 (date-driven) |
| Toni Micevski | id 12315, CA 40 / PA 122, FK Poeševo | CA 40 / PA 122, FK Poeševo, identical record |

- Kylian Mbappé (id 85139014, PA 197 unchanged) moved from Manchester City (CA 186, wage 684596,
  contract 2032-06-30) to free agent (CA 183, no club/wage/expiry), as did ~14k other records:
  `"club":null` 51,951 → 66,207, `"wage":null` 51,103 → 65,452, `"expires":null` 154,625 → 171,206
  for 318,902 → 316,007 total records. That is the end-of-season contract rollover between the two
  in-game dates (late May → late June), not a shifted field.
- Three earlier export attempts aborted with `Unreadable person identity.` while the game was
  actively changing: the array counts drifted (players 328,140 → 327,777, staff 68,617 → 66,490) in
  bursts between reads, and the reader's guard rejects transient objects whose UID is `0`/`0xFFFFFFFF`.
  Full-walk reproductions of the reader loop over every entry reported 0 unreadable UIDs and 0 layout
  mismatches immediately before and after, and the next attempts completed: a live-folder export at
  19:45 produced 257,174 players / 57,939 staff in 137.2 s (`dump.json` 385,525,114 bytes, same
  manager/date, `versionOk true`). Pause the simulation (or stay off the Continue button) during
  **New data**, as the earlier ledger already advises.

---

## 4. Why the gate was not simply widened

The gate pair is the last line of defence. Everything in §1 was measured *before* the constants were
changed, and the export was then compared with the previous build's dump. Widening the gate without
that evidence is the failure mode `fm27-build-coupling.md` §6 warns about: a moved layout can still
produce plausible-looking numbers.

---

## 5. Limits

- Byte-patched, not rebuilt: no source review and no compiler checks. The array/vtable edits are only
  exercisable through runtime behaviour (probe, a full export, the witnesses above).
- Attribute-level correctness is spot-checked, not proven; the ledger's existing caveats still apply
  (estimated in-game date, inherited history, non-atomic snapshot, FM26-calibrated models).
- If a future patch moves the object layout rather than the arrays/vtables alone, the person offsets
  fail the dynamic self-check. Do **not** extend this byte patch to a later build; repeat §1 for that
  build.
