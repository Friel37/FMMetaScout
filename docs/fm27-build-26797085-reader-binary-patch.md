# FM27 build 26797085 (27.1.1+2511875) — shipped-reader byte patch

The 2026-11-24 game patch left the database arrays and the human-manager vtable where they were and
moved only the two player-coach vtables. Because this ZIP ships neither `reader/*.cs` nor a .NET SDK,
the re-pin was applied as a **byte patch** to `dist\reader\FMSuperScout.Reader.dll` (62,464 bytes)
instead of a rebuild. Companion document: [fm27-build-coupling.md](fm27-build-coupling.md).

| Artefact | SHA256 |
|---|---|
| `dist\reader\FMSuperScout.Reader.dll` — patched, current | `7B71FD83FFAAA987746235A794EEBE9E75C153C8C7887015A9F63DE179393AC1` |
| `dist\reader-fm27.2-backup\FMSuperScout.Reader.dll` — untouched original | `C38C0AF69BD71BC2E1AE79EE2D81C406B5F48EBCA46755ABB1B76C353CA783ED` |

Roll back with `Copy-Item dist\reader-fm27.2-backup\FMSuperScout.Reader.dll dist\reader\ -Force`, or
`git checkout -- dist/reader/FMSuperScout.Reader.dll`.

---

## 1. Measurements taken before touching the binary

Read-only `OpenProcess(0x0410)` + `ReadProcessMemory` against the running `fm.exe`
(pid 19148, `game_plugin.dll` base `0x2926DE10000`), reading the RVAs pinned for 26620374:

| Item | Pinned for 26620374 | Found in 26797085 | Action |
|---|---|---|---|
| Player pointer array | `0x587B8B8` | same RVA — 232,428 pointers | none |
| Staff pointer array | `0x587B900` | same RVA — 79,649 pointers | none |
| Club pointer array | `0x587BA70` | same RVA — 30,184 pointers | none |
| Human manager vtable | `0x4E2170C` | exact match, 2 objects | none |
| Player-coach vtable (player array) | `0x50EAC28` | `0x50EAAF8` (−0x130) | patch |
| Player-coach vtable (staff array, skipped) | `0x50EAC10` | `0x50EAAE0` (−0x130) | patch |
| Person offsets | `0x288` / `0x380` / `0x100` / `0x440` | every sampled class resolves to an embedded person object with a stable vtable | none |
| Gate: `appmanifest` buildid | `26620374` | `26797085` | patch (string) |
| Gate: `game_plugin.dll` product | `27.1.0+2505117` | `27.1.1+2511875` | patch (string) |

A full vtable histogram of the staff array (79,649 objects) returned only `0x4EECF08` (70,934),
`0x50EAAE0` (8,713) and `0x4E2170C` (2) — no trace of the old `0x50EAC10`.

---

## 2. The edits as applied

| Kind | Offset | Before → after |
|---|---|---|
| `ldc.i4` operand (opcode `0x20` at `0xD9B`) | `0xD9C` | `10 AC 0E 05` (`0x50EAC10`) → `E0 AA 0E 05` (`0x50EAAE0`) |
| `ldc.i4` operand (opcode `0x20` at `0xDDC`) | `0xDDD` | `28 AC 0E 05` (`0x50EAC28`) → `F8 AA 0E 05` (`0x50EAAF8`) |
| UTF-16 `#US` literal | `0xB54F`, `0xD5CA`, `0xE332` | `26620374` → `26797085` |
| UTF-16 `#US` literal | `0xB256`, `0xBBAA`, `0xD5E0`, `0xE315` | `27.1.0+2505117` → `27.1.1+2511875` |

Deliberately untouched: manager vtable `0x4E2170C` at `0xDBD`; arrays at `0xD09`, `0xD18`, `0xD27`
and the identity check at `0x1D09`, `0x1D29`; person offsets at `0xDC5` (`0x100`), `0xDCC` (`0x440`),
`0xDE5` (`0x288`) and `0xDEC` (`0x380`).

Both kinds of edit keep their original width: the seven `#US` string sites stay 8 and 14 UTF-16
characters long, so the `#US` compressed length prefixes and every metadata token stay valid, and the
two vtable literals stay 4-byte int32 operands behind a verified `ldc.i4` opcode. The patch script
reads the old bytes and aborts on any mismatch, so it cannot half-apply. `ReaderHost.Version` was left
at `1.5.0-fm27.2`: use the hashes above to tell the patched binary from the original, and
`meta.readerVersion` alone will not.

---

## 3. Verification performed

- `FMSuperScout.Reader.exe probe` →
  `{"installed":true,"running":true,"supported":true,"processId":19148,…,"productVersion":"27.1.1+2511875","steamBuildId":"26797085"}`.
- Isolated export (`dump --data-dir %TEMP%\fmss-revalidate-26797085`) so the live data folder was not
  touched: 232,428 player pointers → **184,582 players**, 79,649 staff pointers → **64,758 staff**,
  30,184 clubs, **52.5 s**, 292,296,546-byte `dump.json`. Reader log: `game_plugin.dll versie
  27.1.1+2511875 (offsets gepind op 27.1.1+2511875 → ok)`, `Manager: Ryan Friel — club: Newcastle
  United`, derived season 2030, estimated in-game date 2030-03-16. No `Unexpected person layout`, no
  `No loaded save found`, and the array identity check did not fire.
- Witnesses against the 2026-11-22 dump of the same save — identical except Haaland's market value,
  which is date-dependent:

| Player | 26620374 dump | 26797085 dump |
|---|---|---|
| Erling Haaland | CA 195 / PA 195, wage 518873, value 205124288 | CA 195 / PA 195, wage 518873, value 200630736 |
| Kylian Mbappé | CA 194 / PA 197, wage 576610 | CA 194 / PA 197, wage 576610 |
| Lamine Yamal | CA 185 / PA 195, value unknown (`300000000`) | CA 185 / PA 195, value unknown (`300000000`) |

- `meta`: `steamBuildId 26797085`, `gameVersion = supportedVersion = 27.1.1+2511875`, `versionOk true`.

---

## 4. Why the gate was not simply widened

The gate pair is the last line of defence. Everything in §1 was measured *before* the constants were
changed, and the export was then compared with the previous build's dump of the same save. Widening the
gate without that evidence is the failure mode `fm27-build-coupling.md` §6 warns about: a moved layout
can still produce plausible-looking numbers.

---

## 5. Limits

- Byte-patched, not rebuilt: no source review and no compiler checks. The two vtable edits are only
  exercisable through runtime behaviour (probe, a full export, the witnesses above).
- Attribute-level correctness is spot-checked, not proven; the ledger's existing caveats still apply
  (estimated in-game date, inherited history, non-atomic snapshot, FM26-calibrated models).
- If a future patch moves the object layout rather than the vtables alone, the person offsets fail the
  dynamic self-check. Do **not** extend this byte patch to a later build; repeat §1 for that build.
