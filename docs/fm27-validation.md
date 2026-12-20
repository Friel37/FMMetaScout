# FM27 validation — reader performance change, 2026-12-20

Target unchanged: Steam 4530370 / build 27314995, native product 27.2.1+2536568. No offset, gate,
layout or JSON-schema change. The reader was rebuilt from recovered source (`reader\`) with a 4 KB
page-window cache, pointer caches and compact attribute storage — see `docs/reader-performance.md`.

Live evidence (pid 38096, save 2032-08-28, 256,214 players / 67,187 staff, 397,219 candidates,
389,929,957-byte dump): `probe` → `supported: true`; `dump` through the running server
(`POST /api/refresh`) finished in 7 s wall / 6.1 s reader time — native arrays 3.26 s, squad walks
0.35 / 0.91 s, JSON write 1.33 s; 618,202 page reads, 2.26 s in `ReadProcessMemory`, 317 MB
allocated. Baseline on the same save (shipped DLL, 21:33): 90.97 s total, 82.16 s native arrays.

Equivalence: old DLL vs new DLL back-to-back (22:21:58 vs 22:22:19) → `meta` identical except
`generated`, staff 67,187 / 67,187 identical, players 256,202 / 256,214 identical (the 12 diffs
are live simulation drift during the old reader's 74 s scan: position familiarity reaching 15,
temperament/attribute ticks). New vs new 31 s apart → 100 % identical records, same attribute key
order. Witness players were not re-read individually in this change (no field offsets moved);
counts and every record matched. Limits as before: caches are valid for one scan and the scan
still assumes a paused simulation; in-game date remains an estimate.
Rollback: `dist\reader-1.5.0-fm27.2-pre-perf-backup\FMSuperScout.Reader.dll`
(SHA256 `1C03FB2F…4AD46`); shipped rebuild `4D01D683…7AA39`.

# FM27 validation — 27.2.1+2536568, 2026-12-16

Target: Windows Steam 4530370 / build 27314995; native product 27.2.1+2536568 (`game_plugin.dll`
written 2026-12-15 20:25, 411,553,240 bytes). The 27.2.0 gate rejected this build with
`Unsupported FM build. Expected Steam 27154886 / 27.2.0+2531741.`

Every pinned RVA moved by exactly +0x1000. Arrays: players 0x58D96C8, staff 0x58D9710, clubs
0x58D9880. Primary vtables: player-coach 0x5142848 (player array, person offset 0x380) and
0x5142830 (staff array, skipped); human manager 0x4E7CF7C (person offset 0x440). Ordinary classes
are 0x4EE6638 (players, person 0x288, person vtable 0x4EE6B68) and 0x4F49E38 (staff, person 0x100,
person vtable 0x4F49EA8). Clubs are 0x4E97948 (29,896) plus 0x50E0BF8 (3). Person offsets are
unchanged. This ZIP has no reader source and no .NET SDK, so the re-pin is a byte patch — see
`fm27-build-27314995-reader-binary-patch.md`.

Live walk (2026-12-16, pid 17864, `game_plugin.dll` base 0x7FF9A0B20000): 129,120 player pointers
(128,731 ordinary + 389 player-coach) and 62,470 staff pointers (62,079 ordinary + 389 skipped
player-coach + 2 human managers). Players: 0 layout mismatches, 0 unreadable UIDs. Staff: the same,
except index 279, whose primary vtable was the ordinary staff vtable but whose qword at +0x100 was
a heap pointer rather than person vtable 0x4F49EA8 (CA 158 / PA 175 on that object). The process
then exited. A restarted process (pid 19708) accepted the new gate (`supported: true`) and showed
the same 129,120 player pointers once a save was loading; it exited before a second settled walk
and before an export. No witness comparison against the 2026-12-15 dump was made. Pause the
simulation and retry **New data** for the export.

# FM27 validation — 27.2.0+2531741, 2026-12-15

Target: Windows Steam 4530370 / build 27154886; native product 27.2.0+2531741 (`game_plugin.dll`
written 2026-12-11 09:08, 401,909,208 bytes). The 27.1.1 gate rejected this build with
`Unsupported FM build. Expected Steam 26797085 / 27.1.1+2511875.`

The three database arrays moved by +0x5CE10: players 0x58D86C8, staff 0x58D8710, clubs 0x58D8880.
Primary vtables were re-pinned: player-coach 0x5141848 (player array, person offset 0x380) and
0x5141830 (staff array, skipped); human manager 0x4E7BF7C (person offset 0x440). The ordinary
classes use 0x4EE5638 (players, person 0x288) and 0x4F48E38 (staff, person 0x100) — not pinned by
the reader. The person offsets stay 0x288 / 0x380 / 0x100 / 0x440 and their embedded person vtables
(0x4EE5B68, 0x5141D78, 0x4F48EA8, 0x4E7BFE8) still pass the reader's dynamic RTTI self-check. The two
gate constants, the three array literals (plus the two in the identity check) and the three vtable
literals changed; this ZIP has no reader source and no .NET SDK, so the re-pin is a byte patch to
the shipped DLL — see `fm27-build-27154886-reader-binary-patch.md`.

Isolated export (2026-12-15 19:37, `--data-dir %TEMP%\fmss-revalidate-27154886`): 257,214 players
and 58,790 staff in 70.2 s, 385,990,020-byte dump, 30,184 clubs, manager Ryan Friel at R. Madrid
(rep 9732), derived season 2032, estimated in-game date 2032-06-24. Witnesses against the 2026-12-08
dump of the same save were identical — Haaland CA 195 / PA 195 with wage 518873, Yamal CA 186 /
PA 195 with wage 487000, Toni Micevski CA 40 / PA 122; only date-driven values differed (Haaland
worldRep 9974 → 9986, Yamal value 220505088 → 220267424). Mbappé (PA 197 unchanged) became a free
agent (CA 186 → 183) with the end-of-season contract rollover; `"club":null` records rose 51,951 →
66,207 across 318,902 → 316,007 records. Three export attempts during active background processing hit
the reader's transient guard (`Unreadable person identity.`); full-walk checks over every array entry
before and after reported 0 layout mismatches and 0 unreadable UIDs, and a retried live-folder export
at 19:45 completed: 257,174 players / 57,939 staff in 137.2 s, 385,525,114-byte dump, same
manager/date, `versionOk true`, identical witness values. Pause the simulation during **New data**.

# FM27 validation — 27.1.1+2511875, 2026-11-26

Target: Windows Steam 4530370 / build 26797085; native product 27.1.1+2511875 (`game_plugin.dll`
written 2026-11-24 20:56). The 27.1.0 gate rejected this build with
`Unsupported FM build. Expected Steam 26620374 / 27.1.0+2505117.`

The database arrays did not move: players 0x587B8B8, staff 0x587B900, clubs 0x587BA70. Both
player-coach vtables moved by −0x130: 0x50EAC28 → 0x50EAAF8 (player array) and
0x50EAC10 → 0x50EAAE0 (staff array, skipped). The human-manager vtable stays 0x4E2170C and the person
offsets stay 0x288 / 0x380 / 0x100 / 0x440. Only the two gate constants and the two vtable literals
changed; this ZIP has no reader source and no .NET SDK, so the re-pin is a byte patch to the shipped
DLL — see `fm27-build-26797085-reader-binary-patch.md`.

Live read (2026-11-26 20:30): 232,428 player pointers, 79,649 staff pointers and 30,184 club pointers
in the native arrays; export of 184,582 players and 64,758 staff in 52.5 s (292,296,546-byte dump),
manager Ryan Friel at Newcastle United, derived season 2030, estimated in-game date 2030-03-16. The
witnesses, compared with the 2026-11-22 dump of the same save, were identical: Haaland 195/195 with
wage 518873, Mbappé 194/197 with wage 576610, Yamal 185/195 with the unknown-value sentinel. Only
Haaland's market value differed (205124288 → 200630736), as expected for a later in-game date.

# FM27 validation — 27.1.0+2505117, 2026-11-22

Target: Windows Steam 4530370 / build 26620374; native product 27.1.0+2505117.
Database arrays moved by +0x5B0A8 from the 27.0.1 pins: players 0x587B8B8,
staff 0x587B900, clubs 0x587BA70. Vtables: player-coach 0x50EAC28 (player array,
offset 0x380) and 0x50EAC10 (skipped in the staff array); human manager 0x4E2170C
(offset 0x440). Ordinary player and staff offsets stay 0x288 and 0x100.
Live read: 181,512 players and 64,742 staff, manager Ryan Friel at Newcastle United.

# FM27 validation — 27.0.1+2503222, 2026-11-12

Target: Windows Steam 4530370 / build 26577676; native product 27.0.1+2503222.
The version gate is the only reader change. Array and vtable RVAs stay on the
full-release layout below. Live check: 215,676 player pointers (ordinary vtable
0x4E2B4E8 offset 0x288, player-coach 0x508FCB8 offset 0x380) and 81,211 staff
pointers (ordinary 0x4E90848 offset 0x100, player-coach 0x508FCA0, human manager
0x4DC48CC offset 0x440). Toni Micevski still reads CA 40 / PA 122, and the high-CA
sample includes Haaland 195/195, Saka 188/188 and Vinícius Júnior 180/190.

# FM27 validation — full release, 2026-11-10

Target: Windows Steam 4530370 / build 26385295; native product 27.0.1+2494687.
Person offsets are unchanged (player 0x288, player-coach 0x380, staff 0x100,
human manager 0x440). The pinned RVAs moved: players 0x5820810, staff 0x5820858,
clubs 0x58209C8; player-coach vtables 0x508FCB8 / 0x508FCA0; human manager 0x4DC48CC.

# FM27 validation — Minor Update 1, 2026-11-03

Target: Windows Steam 4530370 / build 26340721; native product 27.0.0+2493426
(released 2026-11-02). Reader source change: `fm27-build-26340721-reader.patch`.

Every pinned game_plugin.dll RVA moved by exactly +0x2000; object layouts are unchanged.
Arrays: players 0x57057D0, staff 0x5705818, clubs 0x5705988. Vtables: player-coach
(player array) 0x4F77A08, player-coach (staff array) 0x4F779F0, human manager 0x4CC286C.
Every vtable found in the arrays passed the reader's dynamic person-offset self-check.

Live export of a 2028 Newcastle save: 94,833 players and 71,695 staff in 28 seconds,
human manager resolved, game date cross-checked by 24 team schedules. Witnesses kept
their PA from the original validation (Haaland 195, Mbappe 197, Yamal 195), Mbappe's
wage stayed 576610 and Yamal's value is still the unknown sentinel. All 35 JavaScript
tests and 14 .NET fixture assertions passed.

# FM27 validation — 2026-10-30

Target: Windows Steam 4530370 / build 26227640; native product 27.0.0+2486695.
The executable itself reports Unity 6000.3.18f1-custom, not the game version.

## Live evidence

Loaded Huelva save: native arrays contained 19,861 player pointers, 9,563 staff
pointers and 17,709 club pointers. Default men-only export contained 19,860 players
and 8,934 staff. The 30 player-coach staff facets are skipped, the platform account
placeholder is excluded, and gender filtering excludes 599 entries across both arrays.
No player/staff UID overlap remained. Export took approximately three seconds.

Native array data/end RVAs: players 0x57037D0/0x57037D8,
staff 0x5703818/0x5703820, clubs 0x5703988/0x5703990.
Human manager person offset changed from 0x450 to 0x440; this resolves Huelva.
Player-coach person offset 0x380; ordinary player 0x288; ordinary staff 0x100.

Independent read-only probes before implementation decoded:

| Player | CA / PA | Club | Wage GBP/week |
|---|---|---|---|
| Erling Haaland | 187 / 195 | Manchester City | 472500 |
| Kylian Mbappe | 192 / 197 | R. Madrid | 576610 |
| Lamine Yamal | 180 / 195 | Barcelona | 343612 |

The native value sentinel 300000000 (Yamal) remains unknown, triggering the viewer's
existing estimated value. Staff Youth is raw 1–20, unlike scaled coaching attributes.
Names, clubs, CA/PA and wages were checked in live exports. Full independent in-game
verification of every hidden attribute, transfer flag and women's record is not claimed.

## Checks

JavaScript model/i18n and reader-process lifecycle tests; .NET fixture checks for
invalid pointers, raw/scaled attributes, flagged dates, missing strings and monetary
sentinels. Repeat live export and HTTP readiness/refresh/status/dump checks.

## Limits

The game date remains an approximation; history is therefore approximate too.
The array identity check detects save unload/replacement but is not an atomic snapshot
of every changing field. Read while simulation is paused for best consistency.
Additional game builds require new evidence before the exact build gate is changed.

Final checks: 35 JavaScript tests and 14 .NET fixture assertions passed. HTTP refresh returned 202, an overlapping request returned 409, and the disabled updater returned 410. Desktop Chrome displayed the player list, Huelva search/My club results (40 including reserves/loans), and Jose Carlos’s attribute profile. Repeat exports retained the same counts and the three witness values above.
