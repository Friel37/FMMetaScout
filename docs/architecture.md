# FMMetaScout 1.7.0-fm27.2 — architecture and data flow

Scope: the shipped portable Windows x64 ZIP (FM27 branch). Derived from a full read of
`app/*.js`, `app/index.html`, `docs/*`, and from the live runtime directory
`%LOCALAPPDATA%\FMSuperScout\FM27` (dump 274.9 MB, 181,682 players / 64,745 staff, scan of
2026-11-22 08:50; re-validated for build 26797085 on 2026-11-26: 292.3 MB, 184,582 players / 64,758 staff; re-validated for build 27154886 (27.2.0+2531741) on 2026-12-15: isolated dump 386.0 MB, 257,214 players / 58,790 staff). `tools/` and `test/` are **not** part of this ZIP; the README references
them for a source checkout only.

Read [fm27-build-coupling.md](fm27-build-coupling.md) together with this file: the reader is
pinned to one exact game build and each game patch needs new evidence.

---

## 1. Components

| Path | Role |
|---|---|
| `FMMetaScout.exe` | Launcher (`launcher\Program.cs`, compiled with the in-box .NET Framework `csc`): checks the layout, sets `FMMS_APP=1`, starts `dist\runtime\node.exe app\server.js` hidden and waits for `/api/status`; the server opens the chromeless Edge `--app` window and the watchdog exits when that window closes. `/browser` runs the server in a visible console (closing it stops the server) and opens the default browser. |
| `Start FMMetaScout.cmd` | Console fallback launcher: opens `http://localhost:8765`, then runs `dist\runtime\node.exe app\server.js` in the console. |
| `launcher\Program.cs` | Source of `FMMetaScout.exe` (see above). |
| `installer\FMMetaScout.iss` | Inno Setup script: per-user install to `{autopf}\FMMetaScout` (= `%LOCALAPPDATA%\Programs\FMMetaScout`, no admin prompt), Start-menu shortcut, uninstaller; user data in `%LOCALAPPDATA%\FMSuperScout\FM27` is left untouched on uninstall. |
| `tools\make-icon.ps1`, `tools\build-launcher.ps1`, `tools\build-release.ps1` | Release tooling: `app\logo.svg` → `app\logo.ico` (headless Edge + ICO writer), launcher compile (in-box .NET Framework `csc`), staging + portable ZIP + installer + `SHA256SUMS.txt` into `release\` (git-ignored). |
| `dist\runtime\node.exe` | Bundled Node (v24.22.2). No npm dependencies are required. |
| `app\server.js` | Local HTTP server: static files, JSON API, history store, shortlist export, window lifecycle. |
| `app\reader-process.js` | Spawns and supervises `dist\reader\FMSuperScout.Reader.exe`; owns `status.json` placeholders and `reader.log`. |
| `dist\reader\` | Self-contained .NET 10 x64 reader (`FMSuperScout.Reader.exe`/`.dll`, coreclr, host, BCL). CLI: `probe`, `dump --data-dir <dir>`. Since 2026-12-20 the DLL is the block-cached build (SHA256 `4D01D683…7AA39`); see `docs\reader-performance.md`. |
| `reader\` | C# source of the reader (recovered from the shipped DLL, then patched for performance). Build notes: `reader\README.md`. |
| `dist\reader-1.5.0-fm27.2-pre-perf-backup\` | Pre-block-cache DLL (SHA256 `1C03FB2F…4AD46`), kept for rollback of the 2026-12-20 performance change. |
| `dist\reader-fm27.1-backup\` | Previous reader DLL (62,464 → 61,952 bytes), kept for rollback. |
| `dist\reader-fm27.2-backup\` | Untouched 1.5.0-fm27.2 DLL from before the 26797085 byte patch (see `docs\fm27-build-26797085-reader-binary-patch.md`), kept for rollback. |
| `dist\reader-fm27.1.1-backup\` | 26797085-patched DLL (SHA256 `7B71FD83…393AC1`) from before the 27154886 re-pin (see `docs\fm27-build-27154886-reader-binary-patch.md`), kept for rollback. |
| `dist\reader-fm27.2.0-backup\` | 27154886-patched DLL (SHA256 `ECE5938A…9196B1`) from before the 27314995 re-pin (see `docs\fm27-build-27314995-reader-binary-patch.md`), kept for rollback. |
| `app\app.js` | Entire viewer: i18n (nl/en/fr/de), streaming dump parser, virtualised table, filters, profiles, best XI, transfer report, squad analysis, clubs view, history/growth, shortlist, player cards. |
| `app\index.html`, `style.css` | Shell and styling: Scout Command Center design system (Fira Sans / Fira Code tokens, dark and Light Mocha themes). |
| `app\fmf.js` | Reads an existing FM shortlist `.fmf` as byte template and builds a new one. |
| `app\nations.js` | Nation table keyed by FM's stable nation ID: `[nl, en, fr, de, eu]`. |
| `docs\fm27-validation.md` | Build-validation ledger: gate, pinned RVAs, witness players, live counts. |
| `docs\fm27-build-26340721-reader.patch` | Historical source diff for the 26340721 milestone (not the shipped binary revision). |
| `docs\fm27-build-27314995-reader-binary-patch.md` | Byte-level record of the 27314995 (27.2.1+2536568) re-pin: measured RVAs, exact edit offsets and hashes, verification, limits. |
| `docs\fm27-build-27154886-reader-binary-patch.md` | Byte-level record of the 27154886 (27.2.0+2531741) re-pin (historical). |
| `docs\fm27-build-26797085-reader-binary-patch.md` | Byte-level record of the previous 26797085 re-pin (historical). |

No frameworks, no bundler, no transpiler: plain ES2020 in the browser, CommonJS in Node, C# in the reader.

---

## 2. Process lifecycle

- Port `8765` (`PORT` env overrides), bound to `127.0.0.1` only.
- Data directory is `%LOCALAPPDATA%\FMSuperScout\FM27` — taken from `LOCALAPPDATA` explicitly, not
  from `os.homedir()`, so a redirected profile resolves to the same folder the reader writes.
- `APP_MODE` (`FMMS_APP=1`, set by `FMMetaScout.exe` unless `/browser` is passed; the `.cmd`
  launcher leaves it unset): a watchdog exits the server when no request arrived for 90 s;
  `POST /api/bye` (pagehide beacon) schedules exit after 2.5 s unless a heartbeat cancels it.
  The viewer heartbeats every 4 s and again on focus/visibility change.
- Every request must carry a `localhost` / `127.0.0.1` `Host` header, and any `Origin` must be
  local, else 403 (DNS-rebinding and cross-site protection).
- `EADDRINUSE` → the already-running instance's window is re-opened and the new process exits.
  `uncaughtException` is logged; the server keeps running.

```
launcher ──> node app\server.js (127.0.0.1:8765)
                │
       ┌────────┴─────────┐
  static + JSON API   filesystem: %LOCALAPPDATA%\FMSuperScout\FM27
  (browser/Edge)        dump.json  status.json  reader.log  diagnostics.txt
                        scan-config.json  history\<manager>.json
                              ▲                │ spawn
                              │                ▼
                     reader writes      FMSuperScout.Reader.exe
                                       probe | dump --data-dir <dir>
                                                │ OpenProcess + ReadProcessMemory (read-only)
                                                ▼
                                            fm.exe (Steam 4530370)
```

---

## 3. HTTP API

All routes are served from `app/server.js`; `reader` below means `reader-process.js`.
Viewer call sites are in `app/app.js`.

| Route | Method | Behaviour | Viewer consumer |
|---|---|---|---|
| `/api/status` | GET | Newest `dump*.json` by mtime (name, time, size from the same stat) + parsed `status.json` + its mtime. Returns `dataDir, hasDump, dumpFile, dumpTime, dumpSize, appMode, reader, plugin` (`plugin` is a compatibility alias of `reader`). | `poll()`, `loadDump()`, fetch timeout, `initHeartbeat()` |
| `/api/scan-config` | GET/POST | `{db: "men"|"women"|"both"}` in `scan-config.json`. Legacy `includeWomen:true` is read as `both`. The reader reads this file on every scan. | Settings → Database |
| `/api/heartbeat` | ANY | 204; resets the app-mode watchdog and cancels a pending exit. | every 4 s in app mode |
| `/api/bye` | POST | 204; schedules exit in 2.5 s (reload sends a heartbeat). | `pagehide` beacon |
| `/api/fmstatus` | GET | Direct `probe` result, wrapped with `known` / `readerInstalled`. | "New data" gate |
| `/api/setup` | GET | Same probe via `checkSetup` (legacy name from the BepInEx era). | `checkSetupState()` |
| `/api/refresh` | POST | Starts one export. 202 accepted, 409 already running, 503 + error status when the exe is missing, 500 on spawn failure. | "New data" |
| `/api/dump` | GET | Streams the newest dump with `Content-Length` and `no-store`; read errors destroy the response instead of killing the process. | `loadDump()` |
| `/api/history` | POST | Delta-only merge into `history\<manager-slug>.json`; body limit 64 MB. | `postHistorySnapshot()` |
| `/api/history/deltas` | GET | `?manager=` alone → `{dates, ref:null, p:{}}` (small probe). With `?since=` → per uid `[ca, pa, firstSeenIndex]`. | `loadHistDeltas()`, `refreshHistDeltas()` |
| `/api/history/series` | GET | `?manager=&uid=` → `{dates, attrKeys, entries}` for one player. | development chart |
| `/api/shortlist-fmf` | POST | Writes `<name>.fmf` into the FM27 shortlist folder (resolved from the shell-folder registry key, `FMMS_SHORTLIST_DIR` overrides). Name sanitised, ids deduped and range-checked, 409 unless `overwrite`. | "Export to FM27" |
| everything else | GET | Static files from `app\`, path-normalised, `..` stripped, `no-store`. | page load |

---

## 4. Reader contract

### CLI

```
FMSuperScout.Reader.exe probe
FMSuperScout.Reader.exe dump --data-dir "%LOCALAPPDATA%\FMSuperScout\FM27"
```

Observed `probe` output (2026-12-16, FM running, save not yet required):

```json
{"installed":true,"running":true,"supported":true,"processId":19708,
 "gameDir":"c:\\program files (x86)\\steam\\steamapps\\common\\Football Manager 27",
 "productVersion":"27.2.1+2536568","steamBuildId":"27314995"}
```

`dump` exits non-zero on any failure and prints the reason to stdout/stderr, which the server
redirects into `reader.log`.

### Server-side supervision (`app/reader-process.js`)

- `probe`: `execFile(..., ['probe'], {timeout: 10000})`. Missing exe → `readerInstalled: false`
  plus "Reader missing. Run tools/setup-local.ps1." Unparsable output → `running: false` plus the
  error message.
- `refresh`: rejects with 409 while a child is alive; writes the `scanning` placeholder itself
  (atomically via `.server.tmp` → rename), truncates `reader.log`, spawns the child with
  stdout+stderr on that log. If the child exits non-zero and the reader did not already write
  `state: "error"`, the wrapper replaces the status with "Reader stopped before completing.
  Load your save and retry."

### `status.json`

`{"state":"scanning"|"done"|"error","players":n,"staff":n,"at":"<iso>","progress":0..1,"error":"…"}`

Live example: `{"state":"done","players":257214,"staff":58790,"at":"2026-12-15T19:37:31"}` (build 27154886).
`progress` and `error` are optional; the viewer tolerates older shapes.

### Telemetry

`reader.log` records the read source, available memory, scan regions, the `game_plugin.dll`
product version against the pinned offsets, vtable candidate counts, squad-walk passes, resolved
manager/club, derived season year, in-game date plus cross-check votes, player/staff dedupe and
total timing. `diagnostics.txt` adds the class-offset histogram and phase timings.

Run for the 27.1.0 layout: 301,526 vtable candidates, 181,682 players / 64,745 staff, native array walk 93.9 s,
two squad walks 4.4 s each, JSON write 1.7 s, total 104.8 s, 274.9 MB written.
Run for 27.1.1+2511875 (26797085, 2026-11-26): 304,394 vtable candidates, 184,582 players / 64,758 staff kept from 232,428 player and 79,649 staff array pointers, 30,184 clubs, total 52.5 s, 292,296,546 bytes written.
Run for 27.2.0+2531741 (27154886, 2026-12-15, isolated export): 391,321 vtable candidates, 257,214 players / 58,790 staff from ~327.8k player and ~67k staff array pointers, 30,184 clubs, total 70.2 s, 385,990,020 bytes written.
Run for 27.2.1+2536568 (27314995, 2026-12-20, shipped pre-change build): 397,219 vtable candidates, 256,215 players / 67,186 staff, 30,184 clubs, native array walk 82.2 s, two squad walks 3.0 / 3.0 s, JSON write 2.1 s, total 91.0 s, 390,109,001 bytes written.
Run for the same save with the block-cached reader (2026-12-20, `docs/reader-performance.md`): native array walk 3.2–3.4 s, squad walks 0.3–0.4 / 0.9 s, JSON write 1.4–1.5 s, total 6.4–7.3 s (7.9 s wall), 617,737 page reads, 2.2 s in `ReadProcessMemory`, 317 MB allocated, 389.9 MB written. `diagnostics.txt` now also carries a `Leesprofiel:` line with those counters.

---

## 5. `dump.json` schema

Shape as observed on disk (values trimmed for readability):

```jsonc
{
  "meta": {
    "generated": "2026-12-15T19:37:29",
    "gameDate": "2032-06-24", "gameDateSource": "estimated", "gameYear": 2032,
    "readerVersion": "1.5.0-fm27.2",
    "steamBuildId": "27154886",
    "gameVersion": "27.2.0+2531741", "supportedVersion": "27.2.0+2531741", "versionOk": true,
    "manager": "Ryan Friel", "myClub": "Newcastle United", "myClubRep": 7233,
    "currency": "GBP",
    "source": "FMSuperScout external reader v1.5.0-fm27.2"
  },
  "players": [
    {
      "id": 12315, "name": "Toni Micevski", "age": 24, "dob": "2005",
      "birthYear": 2005, "birthDoy": 313,
      "nat": ["North Macedonia"], "natId": 781,
      "club": "FK Poeševo", "div": "North Macedonian Fourth League",
      "ca": 40, "pa": 122, "wage": 0, "expires": null,
      "pos": "ST", "posArr": ["ST"], "teamType": 0,
      "foot": "Rechts", "height": 188,
      "value": 0, "askingPrice": 0, "wageDemand": null,
      "listed": false, "loanListed": false, "notForSale": false, "setForRelease": false,
      "clubRep": 300, "worldRep": 927,
      "ambition": 5, "loyalty": 2, "professionalism": 8, "adaptability": 15,
      "pressure": 8, "sportsmanship": 8, "temperament": 12, "controversy": 6,
      "attrs": { "Crossing": 12, "Dribbling": 9, "...": "49 keys, Latin names" }
    }
  ],
  "staff": [
    {
      "id": 1, "name": "…", "age": 47, "dob": "1979",
      "birthYear": 1979, "birthDoy": 100,
      "nat": ["England"], "natId": 797,
      "club": null, "div": null, "ca": 91, "pa": 183,
      "wage": null, "expires": null, "job": "Staflid",
      "staffAttrs": { "Aanvallen": 12, "...": "22 keys: 20 legacy Dutch keys + Authority/Adaptability (legacy GK keys dropped)" }
    }
  ]
}
```

Schema asymmetries that cost time if forgotten:

- Player attribute keys are Latin (FM UI names), staff attribute keys are Dutch — separate
  lookup tables in `app.js` (the FM27 `Authority`/`Adaptability` staff keys are English;
  see `docs/fm27-staff-attributes.md`).
- `foot` is Dutch (`Rechts` / `Links` / `Beide`) because it is read from a game string; the
  viewer maps it for display.
- `job` is the internal value `Staflid` for most staff; the viewer translates it by `jobId`.
- Sentinels: `worldRep: 65535` (`0xFFFF`) means "no reputation set" and is treated as a ghost
  record for newgens without a club; `value: 300000000` means "unknown value".
- `gameDateSource` is `memory` when the date came from one authoritative field and `estimated`
  when it was derived from fixtures/season data (shown with a leading `~` in the header).
- Players carry the visible personality attributes; staff records do not.

---

## 6. Viewer pipeline

1. **Start a scan** — `#btn-fetch` → `GET /api/fmstatus`. Aborts with "Start FM and load your
   save first" when `running` is false, or shows `st.error` when the exe is missing. Then
   `POST /api/refresh`; any non-2xx body is displayed verbatim.
2. **Watch it** — `poll()` runs every 2 s (750 ms while scanning):
   - `scanning` → progress bar from `reader.progress`; if the status file's mtime is older than
     15 s the scan is declared stalled (FM closed or crashed).
   - `error` → red banner with `reader.error`.
   - `done` → "new dump" when `dumpTime` changed, or a `scanning` state was seen, or a pending
     click now sees a different `dumpTime`.
   A 15 s "request not picked up" timer is armed at click time and cancelled by either signal;
   it points the user at the troubleshooting section.
3. **Load** — `loadDump()`:
   - `GET /api/status`; without a dump the empty state (3 steps) is shown.
   - `localStorage.fmss27_loadmark` still set from a previous attempt means that load killed the
     tab (OOM) → dedicated crash message with an explicit retry instead of a reload loop.
   - `GET /api/dump` with an `AbortController` (a newer click aborts the load in flight).
   - `parseDumpStream()` scans the byte stream incrementally: metadata first, then one `players`
     element and one `staff` element at a time, yielding to the UI every 8 MB. The dump counts as
     complete only when the top-level brace depth is back to 0, no string is open and at least one
     record was read; otherwise the fallback `resp.json()` is tried.
   - Ghost newgens are dropped (`club` set or `worldRep !== 0xFFFF`).
   - State is committed, caches invalidated, `refYear`/`refDoy` derived from `meta.gameDate` (or
     `meta.gameYear`), `dumpStamp` recorded, then header, club badge, version banner, chips,
     filters and divisions are rendered and the table filtered.
   - After 100 ms the snapshot is uploaded, deltas are fetched and the growth column, filters and
     intake banner are refreshed, so "new since" includes the snapshot just written.
4. **History** — `postHistorySnapshot()` streams `{manager, gameDate, attrKeys, players:{uid:[ca,
   pa, value, attrs…]}}` with attribute values in `attrKeys` order. Skipped when `fmss27_hist_at`
   equals the current `dumpStamp`.
5. **Growth** — `histRefDate()` resolves `last | m6 | y1 | season | all` against the delta dates;
   `caGrowth` is suppressed below CA 40 (noise); the first-seen index drives the "new" marker; the
   intake banner triggers when the database grew by ≥ 200 players, more than 70 % of the additions
   are 17 or younger, and that cohort is under 40 % of the database.

### Table click-filters

The club, nationality and position cells of the player/staff list render as `span.cellfilter`
(`clubCell` / `natCell` / `posCell`); each carries `data-club`, `data-nat` or `data-pos`. The row
handler in `renderVisible` routes such a click to `filterByClub` / `filterByNat` / `filterByPos`
instead of opening the profile. Club filtering uses an exact `state.clubFilter` match — the search
box stays a substring match over name *and* club. Position filtering reuses the pitch selection
(`activePos`, mirrored back onto the pitch nodes — the pitch section's *All positions* / *No
positions* buttons fill and empty that same set).
A composite value (`"DM, MC"`) yields one span per code, so a click filters on exactly the clicked
one. Clicking the same value again clears the filter; each click also resets the table scroll,
because the row that was clicked can fall outside the much shorter result list.

Nationality is a multi-select (`state.natSel`, OR across the chosen countries): `f-nat` is a
combobox with removable chips; typed but unpicked text only searches the suggestion list (which
offers nations present in the loaded players + staff, sorted alphabetically in the UI language,
accent-insensitive with small typo tolerance) and never filters by itself. Selections are stored
as canonical `id:<natId>` keys from `nations.js`, with a `raw:<name>` fallback for names not in
the table, so they survive UI-language switches. Matching per selected country keeps the old
case-insensitive substring test over the player's `p.nat` strings, `natLabel`, and `natsLabel`
(Ireland also matches Northern Ireland), plus canonical `natId`/name identity so old dumps and
other UI languages still match. Clicking a nationality cell toggles that country in and out of
the set; the chip bar shows one `Nationality: <name>` chip per selected country. Presets persist
the set as `nats`; old presets with a single `f-nat` text value are migrated when the string
resolves to a known nation and dropped otherwise.

The general search (`f-name`) is also a token field (`state.nameChips`): committed terms and the
live typed text are ORed, each as a case-insensitive substring over the player's name or club;
Enter commits the input as a chip, Backspace in an empty input removes the last chip, Escape
clears the uncommitted text, and blur keeps it active. There is no suggestion dropdown. The chip
bar shows one `Search: "<term>"` chip per committed term plus the live text (deduped
case-insensitively); presets store the combined list as `search` and migrate an old `f-name`
string as one term.

The competition filter (`f-div`) is a suggestions-only multi-select combobox
(`state.divSel`, OR across exact division names compared case-insensitively). Its index unions
divisions from players and staff (staff-only entries get strength 0), keeps the existing
own-division/strength ranking, excludes already-selected divisions, and searches with the same
accent/typo-tolerant scorer as before. Typed text never filters by itself; chips read
`Division: <name>`. Presets store the selection as `divs`; an old `f-div` text value is selected
only when it resolves to an existing division name exactly, otherwise dropped.

### Staff training ratings

`TRAINING_CATEGORIES` (in `app.js`) holds the nine FM27 training categories and their attribute
weights (2.0 + 1.0 = 3, or 3.0 for the single-attribute Fitness/Goalkeeping rows; Possession
weights the Tactical/Technical aspect 2× and `Balbezit` 1×). Per coach
the viewer derives a 0–100 raw score — `trunc(Σ weight × attr)` + `trunc(40 × (Motivating +
Authority + Determination) / 60)` — then optionally applies the dual-role penalty
(`trunc(raw × 0.75)`) and the workload split (`raw − floor(floor(raw/2) × (100 − timePct) / 100)`).
Half-star thresholds: 90–100 = 5.0★, stepping down 0.5★ per 10 points to 0.5★ (1–9); 0 renders as
`–`. The dump stores the staff attributes, and the viewer computes the exact FM27 training stars
from them; **Dual role** and **Workload %** are simulation inputs (`f-tr-dual`, `f-tr-time`,
preserved in localStorage) because neither value exists in the dump. Ratings show as sortable staff columns (after PA, with a tooltip
breakdown), a *Training* filter section (category + minimum stars, preset-aware) and a box in the
staff profile. Full weight table and cross-check: `docs/fm27-staff-attributes.md` §6.

The staff sidebar's **Staff list** dropdown (`f-stafflist`, `state.staffList`, persisted as
`localStorage.fmss27_stafflist`) picks which column set the staff table shows after PA:
*Training ratings* (the nine star columns above, default) or an attribute group from
`STAFF_ATTR_GROUPS` — `coach` = Coaching + Mental, `knowledge` = Knowledge + Mental, `medical` =
Medical + Mental. Attribute columns (`sa_<key>`, built by `staffListCols` / `staffCols`) are
sortable on the raw 1–20 value, rendered in the FM attribute colours, sorted alphabetically by
translated attribute name within each group (as in the profile) and show the full name in a
header tooltip. Each list keeps its own column order, hidden set and column widths, because
`modeKey()` returns `staff` for *Training ratings* (backwards compatible with existing saved
column configs) and `staff_<list>` for the other three; `colCfg()`/`colW` are keyed on it.

The **Attribute filter** (`#btn-adv`, `advDialog`) is mode-aware. Players and Shortlist use
`state.advF` (`fmss27_adv`) over the player catalog (`ATTR_GROUPS_OUTFIELD` / `ATTR_GROUPS_GK`,
plus hidden/personality attributes gated by the hidden-stats toggle) matched against `p.attrs` /
personality fields. The Staff tab uses its own rule set `state.staffAdvF` (`fmss27_adv_staff`)
over the 22 staff attributes in `STAFF_ATTR_GROUPS` (Coaching / Mental / Knowledge / Medical,
labels via `staffAttrName`), matched against `p.staffAttrs`; missing or 0 values never match.
Rules are `{k, min, max}`, ANDed. The button counter, chip bar and Quality-section active dot
follow the active tab's set; switching tabs refreshes them. `Clear filters` clears both sets,
while the dialog's own Clear button clears only the active tab's set. Presets store/restore both
`adv` (players) and `staffAdv` (staff); older presets load with empty staff rules.

### Notes and tags

Personal scouting notes live in `localStorage.fmss27_notes`, keyed by FM uid — never on the dump
records, so a new scan keeps them and the dump shape stays untouched. A record is
`{t, tags[], at, n, c}`: free text (max 4000 chars), tags from the fixed vocabulary
`buy | loan | watch | sell | doubt | no`, the timestamp, and a name/club snapshot so a note stays
readable after the player leaves the scanned database. `noteOf` / `noteHas` / `noteCell` /
`noteDot` render it; the editor in `showDetail` saves on a 400 ms debounce through
`saveNoteInput`, and `flushNote()` runs first thing in `showDetail` so a pending edit is written
before the panel is rebuilt (the textarea element travels with the pending record — looking it up
again would attach the text to the next player). Notes surface as a coloured dot before the name,
an optional `note` column (hidden by default), the `f-note` filter select (all / has note / tag,
chipped and preset-aware), two extra CSV columns, and a JSON export/import pair in Settings —
the only data here a dump cannot regenerate. A full storage quota is caught and reported, the
note stays in memory.

### Analysis, exports, shortcuts

- **Contracts & wages** (`contractPlan` / `contractsHtml`, Analyse tab): four expiry buckets
  (≤6 m, 6–12 m, 1–2 yr, 2 yr+) with head-count and wage per bucket, a wage-bill line, the wage
  freed within 12 months and the number of players without a contract date. Each short bucket has
  a *Filter* button that reproduces the query in the grid (`f-myclub` + `f-contract`).
- **Since the reference date** (`scanReport` / `scanReportHtml`): local, no server call — squad
  risers/fallers by `caGrowth` (capped list of 5 each) and squad members whose first observation is
  after the reference index (`isNewSince`). Renders only when `histReady()`.
- **Spread** (`drawScatter`, Analyse tab): canvas scatter of up to 2500 evenly sampled rows from the
  current filtered list, axes selectable between CA/PA/age/value/meta/growth/interest, points
  coloured by position group, hover tooltip, click opens the profile.
- **Similar players** (`similarPlayers`, profile → *Vergelijkbare spelers*): weighted absolute
  attribute distance using the same FM27 positional weights as `metaScore`, scaled so 20 points of
  difference on an attribute scores 0 %. Candidates are filtered first on position group, age ±4 and
  PA ±25, so the 181k scan stays interactive; the search runs on click, not on every profile open.
- **Club drill-down and multi-select**: club names in *Clubs & Divisions* set `state.clubFilter` and
  jump to the grid; shift-click (there or on a club cell) toggles membership in `state.clubSet`,
  which is chipped and preset-aware. `f-note`-style single-select behaviour is unchanged.
- **Export current view / backup**: `.chip-csv` in the chip bar writes the visible columns of
  `state.filtered` (capped at 50 000 rows) as CSV; Settings → *Shortlist & presets* exports/imports
  a JSON backup (shortlist ids + presets, newest preset with the same name wins).
- **`?perf`** (`PERF` / `perfMark` / `perfRender`): opt-in overlay with load phases, the duration of
  the last `applyFilters` and the JS heap, for deciding whether a columnar rewrite is warranted.
- **Shortcuts and continuity**: `Space` toggles the shortlist for the selected profile, `c` toggles
  compare, arrow keys keep browsing; scroll positions are remembered per tab in `state.scrollMem`
  and the profile shows a *Recent* strip from `fmss27_recent`.

---

## 7. Values the viewer derives (not stored in the dump)

`estValue` / `estValueCalc` (sentinel-aware), `feeEstimate` / `feeMultiplier`, `wageRankInClub`,
`myWageCeiling`, `interestEstimate` (reputation gap, wages, personality, age, availability,
FIFA art. 19 minors), `statusHtml` (free / listed / loan / release / not-for-sale),
`isAttainable`, `roleScore` / `rolesForPos` / `bestRoles`, `metaScore` / `metaPaScore` /
`metaAtRole` (positional FM27 weighting, multi-position players weighted by impact),
`projectAttrs` / `physGrowthFactor` (physical growth stops at 23), `getAge` (birth year and
day-of-year against `refYear`/`refDoy`), `monthsUntil` / `expiresHtml`, `loanStatus`,
`clubLabel`, `isEu` (nation ID first, multi-language name fallback), `trainingRatings` /
`trainingParts` (exact FM27 training-category stars from the staff attributes; see §6 and
`docs/fm27-staff-attributes.md` §6).

The README states these models were **not recalibrated for FM27**; they are FM26-era heuristics
applied to FM27 data. Treat fees, interest and role scores as indicative.

---

## 8. Persistence

| Location | Content |
|---|---|
| `dump.json` | Full export, 274.9 MB in the observed save (386.0 MB for the 2026-12-15 export: 257,214 players + 58,790 staff). |
| `status.json` | Scan state machine (see §4). |
| `reader.log`, `diagnostics.txt` | Telemetry for support. |
| `scan-config.json` | `{db}`; read by the reader on every scan. |
| `history\<manager-slug>.json` | Delta-only history: `{manager, dates[], attrKeys[], players{uid:{date:[ca,pa,value,flatAttrs?]}}}`. 113.7 MB with dates from 2028-05-31 to 2030-03-02. |
| browser localStorage | `fmss27_loadmark`, `fmss27_hist_at`, `fmss27_histperiod`, `fmss27_loads`, `fmss27_intake_seen`, `fmss27_cur`, `fmss27_lang`, `fmss27_wageper`, `fmss27_hidemeta`, `fmss27_hidecapa`, `fmss27_profmode`, `fmss27_fmf_name`, `fmss27_notes` (personal notes/tags per uid), `fmss27_recent` (last viewed profiles), `fmss27_tr_dual`, `fmss27_tr_time` (staff training simulation options), `fmss27_stafflist` (staff table list: `train` \| `coach` \| `knowledge` \| `medical`), `fmss27_adv` / `fmss27_adv_staff` (player / staff attribute-filter rules), column/preset/shortlist state, `fmss27_updchk`, `fmss27_upd_dismiss`. |
| FM shortlists folder | `<name>.fmf` built from a byte template (`fmf.js`); the game is never modified in memory. |

History rules (server side): a row is written only when CA/PA changed, the value moved by more
than max(10 000, 2.5 %), or any attribute changed; attribute diffs are stored as a flat
`[keyIndex, value, …]` list and folded forward on read; a game date at or before the last stored
date truncates the "future" (save reload or rewind); history is capped at 120 dates and older
dates are collapsed into a new baseline; writes are atomic (`.tmp` → rename).

---

## 9. Failure paths

| Symptom | Signal | User-facing result |
|---|---|---|
| No dump yet | `hasDump: false` | Empty state with the 3-step instructions |
| Reader exe missing | `readerInstalled: false`, refresh 503 | Banner "Reader missing…" |
| FM not running | `probe.running: false` | "Start FM and load your save first" |
| Unsupported game build | reader refuses to write, status `error`; `probe` / `/api/fmstatus` report `supported: false` plus the found `productVersion` / `steamBuildId` | Reader's message in the red banner (it names only the *expected* pair) |
| Request never picked up | 15 s timer, no `scanning`, unchanged `dumpTime` | "Not picked up" banner |
| FM crashed mid-scan | `scanning` with status file older than 15 s | "Scan stalled" |
| Half-written dump | stream parser `_complete === false` / no `meta.generated` | "Dump incomplete" |
| Parse failure on a readable dump | exception with `hasDump` true | Error state: size, detail, Retry / New data |
| Tab killed by memory | `fmss27_loadmark` left set | Crash message: close FM, retry manually |
| Server gone | fetch rejects | "Server gone" with restart hint |
| Anything else | `/api/status`, `reader.log`, `diagnostics.txt` | Error state plus the data-dir paths from the README troubleshooting table |

---

## 10. Known divergences in this build

1. **`/api/setup` is vestigial.** The first-run box needs `setupState.pluginInstalled &&
   !setupState.interopReady`, but the external reader's `probe` never returns those fields
   (`installed` / `running` / `supported` / `processId` / `gameDir` / `productVersion` /
   `steamBuildId` only). The BepInEx-era setup box can therefore not appear.
2. **FM26-era copy fixed in user-facing text**: the reader-missing message says
   "Re-extract FMMetaScout or rebuild it (see reader/README.md)" instead of `tools/setup-local.ps1`
   (there is no `tools\` in the ZIP); the data dir `%LOCALAPPDATA%\FMSuperScout\FM27` is cited
   with its real file names (`diagnostics.txt`, `status.json`, `reader.log`) instead of
   `BepInEx\LogOutput.log`. The in-app bug reporter (`reportBug()`) and the "not picked up"
   README link were removed together with the old update check. The viewer can open the GitHub release page via `/api/open-release`.
   Legacy `/api/setup` copy and some source comments still mention BepInEx/F9. The `verWarn`
   fallback `supportedVersion` follows the current pin (`27.2.1+2536568`). The
   `%LOCALAPPDATA%\FMSuperScout\FM27` folder name comes from the shipped reader binary
   (`FMSuperScout.Reader.exe`) and is kept so existing data keeps loading.
3. **Size profile**: 275 MB dump, 181k players × 49 attributes, 114 MB history file; the OOM
   marker path exists because a large save can kill the tab. History is bounded by date count
   (120), not by bytes.
4. **`worldRep === 0xFFFF` filter** also hides genuine free agents whose reputation field is unset
   — intentional, but a silent loss for free-agent scouting.
5. **In-game date is estimated** in the observed dump (`gameDateSource: "estimated"`), so growth,
   intake and contract maths inherit that approximation.
6. **Update check, no self-installer**: `GET /api/version` compares `package.json` to GitHub
   `releases/latest`; `GET /api/open-release` opens a validated `github.com` HTTPS URL in the
   default browser. There is no auto-download or self-installer. Install by running the new
   Setup over the old install or replacing the folder.
7. Fee, interest and role models are FM26-calibrated; see §7.
