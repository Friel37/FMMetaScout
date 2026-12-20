# FM27 build 27314995 (27.2.1+2536568) — shipped-reader byte patch

The 2026-12-15 game update (FM 27.2.1) moved every pinned database array and vtable by +0x1000.
Because this ZIP ships neither `reader/*.cs` nor a .NET SDK, the re-pin was applied as a
**byte patch** to `dist\reader\FMSuperScout.Reader.dll` (62,464 bytes) instead of a rebuild.
Companion documents: [fm27-build-coupling.md](fm27-build-coupling.md) and
[fm27-build-27154886-reader-binary-patch.md](fm27-build-27154886-reader-binary-patch.md).

| Artefact | SHA256 |
|---|---|
| `dist\reader\FMSuperScout.Reader.dll` — patched, current | `2FB392E8ED9A84C7B391784781F818B5CB946AEC4FE0689195D6CBF76A6028A5` |
| `dist\reader-fm27.2.0-backup\FMSuperScout.Reader.dll` — previous (patched for 27154886) | `ECE5938AC6F975566F9A582D0EB1EF7F72610E03CE267D06AFEF7211BE9196B1` |

Roll back with `Copy-Item dist\reader-fm27.2.0-backup\FMSuperScout.Reader.dll dist\reader\ -Force`.

---

## 1. Measurements taken before touching the binary

Read-only `OpenProcess(0x0410)` + `ReadProcessMemory` against the running `fm.exe`
(pid 17864, `game_plugin.dll` base `0x7FF9A0B20000`, module size `0x188FF000`, file
411,553,240 bytes, written 2026-12-15 20:25, product `27.2.1+2536568`). Steam `buildid`
`27314995`. Classes were identified from MSVC RTTI (`CompleteObjectLocator` offset at
`U32(Ptr(vtable - 8) + 4)`), which is the reader's `DynamicOffsetFromVtable`.

| Item | Pinned for 27154886 | Found in 27314995 | Action |
|---|---|---|---|
| Player pointer array | `0x58D86C8` | `0x58D96C8` (+0x1000) — 129,120 pointers | patch |
| Staff pointer array | `0x58D8710` | `0x58D9710` (+0x1000) — 62,470 pointers | patch |
| Club pointer array | `0x58D8880` | `0x58D9880` (+0x1000) — 29,899 pointers | patch |
| Player-coach vtable (player array) | `0x5141848` | `0x5142848`, person at `+0x380` (person vtable `0x5142D78`, dyn `0x380`) | patch |
| Player-coach vtable (staff array, skipped) | `0x5141830` | `0x5142830` (389 objects, skipped) | patch |
| Human manager vtable | `0x4E7BF7C` | `0x4E7CF7C`, 2 objects, person at `+0x440` (person vtable `0x4E7CFE8`, dyn `0x440`) | patch |
| Ordinary player | (not pinned) | primary vtable `0x4EE6638`, person at `+0x288` (person vtable `0x4EE6B68`, dyn `0x288`) | none |
| Ordinary staff | (not pinned) | primary vtable `0x4F49E38`, person at `+0x100` (person vtable `0x4F49EA8`, dyn `0x100`) | none |
| Clubs | (not pinned) | primary vtable `0x4E97948` (29,896) + `0x50E0BF8` (3) | none |
| Gate: `appmanifest` buildid | `27154886` | `27314995` | patch (string) |
| Gate: `game_plugin.dll` product | `27.2.0+2531741` | `27.2.1+2536568` | patch (string) |

RTTI names for the primary vtables: `ACTUAL_PLAYER@db`, `ACTUAL_PLAYER_AND_NON_PLAYER@db`,
`ACTUAL_NON_PLAYER@db` (person sub-object), `HUMAN_NON_PLAYER@db`, `CLUB@db`.

Full primary-vtable histogram of that snapshot (players 129,120 / staff 62,470 / clubs 29,899):

- player array: `0x4EE6638` × 128,731, `0x5142848` × 389 — nothing else;
- staff array: `0x4F49E38` × 62,079, `0x5142830` × 389 (skipped), `0x4E7CF7C` × 2 — nothing else;
- club array: `0x4E97948` × 29,896, `0x50E0BF8` × 3.

All three arrays and all three pinned vtables moved by the same **+0x1000**. Person offsets are
unchanged (`0x288` / `0x380` / `0x100` / `0x440`). A full-walk reproduction of the reader loop
reported **0 layout mismatches and 0 unreadable UIDs** on all 129,120 players. On staff, 389
player-coach entries were skipped and one ordinary object (index 279) had a heap pointer at
`+0x100` instead of person vtable `0x4F49EA8` (CA 158 / PA 175). That was the only miss. The
process exited before an export; a later process (pid 19708) confirmed the new gate and then
exited while the save was still coming up.

---

## 2. The edits as applied

| Kind | Offset | Before → after |
|---|---|---|
| `ldc.i4` operand (opcode `0x20` at `0xD08`) | `0xD09` | `C8 D8 8D 05` (`0x58D86C8`) → `C8 D6 8D 05` (`0x58D96C8`) |
| `ldc.i4` operand (opcode `0x20` at `0xD17`) | `0xD18` | `10 D8 8D 05` (`0x58D8710`) → `10 D7 8D 05` (`0x58D9710`) |
| `ldc.i4` operand (opcode `0x20` at `0xD26`) | `0xD27` | `80 D8 8D 05` (`0x58D8880`) → `80 D8 8D 05` (`0x58D9880`) |
| `ldc.i4` operand (opcode `0x20` at `0x1D08`) | `0x1D09` | `0x58D86C8` → `0x58D96C8` (identity check, players) |
| `ldc.i4` operand (opcode `0x20` at `0x1D28`) | `0x1D29` | `0x58D8710` → `0x58D9710` (identity check, staff) |
| `ldc.i4` operand (opcode `0x20` at `0xD9B`) | `0xD9C` | `30 18 51 05` (`0x5141830`) → `30 28 51 05` (`0x5142830`) |
| `ldc.i4` operand (opcode `0x20` at `0xDBC`) | `0xDBD` | `7C BF E7 04` (`0x4E7BF7C`) → `7C CF E7 04` (`0x4E7CF7C`) |
| `ldc.i4` operand (opcode `0x20` at `0xDDC`) | `0xDDD` | `48 18 51 05` (`0x5141848`) → `48 28 51 05` (`0x5142848`) |
| UTF-16 `#US` literal | `0xB54F`, `0xD5CA`, `0xE332` | `27154886` → `27314995` |
| UTF-16 `#US` literal | `0xB256`, `0xBBAA`, `0xD5E0`, `0xE315` | `27.2.0+2531741` → `27.2.1+2536568` |

Deliberately untouched: the person-offset literals at `0xDC5` (`0x100`), `0xDCC` (`0x440`),
`0xDE5` (`0x288`) and `0xDEC` (`0x380`).

All edits keep their original width: the seven `#US` string sites stay 8 and 14 UTF-16 characters
long, and every `ldc.i4` site keeps a 4-byte int32 operand behind a verified `ldc.i4` opcode.
The patch script reads the old bytes and aborts on any mismatch. Source hash guard:
`ECE5938AC6F975566F9A582D0EB1EF7F72610E03CE267D06AFEF7211BE9196B1`. `ReaderHost.Version` was left
at `1.5.0-fm27.2`.

---

## 3. Verification performed

- `FMSuperScout.Reader.exe probe` →
  `{"installed":true,"running":true,"supported":true,"processId":19708,"gameDir":"c:\\program files (x86)\\steam\\steamapps\\common\\Football Manager 27","productVersion":"27.2.1+2536568","steamBuildId":"27314995"}`.
- No isolated export. The measuring process exited after the walk above, and the follow-up process
  exited while the player array was populating. Witnesses (Haaland, Yamal, Mbappé) were not
  compared with the 2026-12-15 dump. Pause the simulation and run **New data** to complete that check.

---

## 4. Why the gate was not simply widened

The gate pair is the last line of defence. The RVAs in §1 were measured before the constants were
changed. Widening the gate without that evidence is the failure mode `fm27-build-coupling.md` §6
warns about: a moved layout can still produce plausible-looking numbers.

---

## 5. Limits

- Byte-patched, not rebuilt: no source review and no compiler checks. The array and vtable edits
  have been checked by a live memory walk, not yet by a completed export.
- One staff object in that walk failed the person-vtable check. The reader aborts the whole export
  on `Unexpected person layout`. If that object is still present on a paused save, pause and retry;
  a repeating failure on the same index means the object itself is not a readable staff record.
- Attribute-level correctness is not re-checked on this build. The ledger's existing caveats still
  apply (estimated in-game date, inherited history, non-atomic snapshot, FM26-calibrated models).
- If a future patch moves the object layout rather than the arrays and vtables alone, the person
  offsets fail the dynamic self-check. Do **not** extend this byte patch to a later build; repeat §1.
