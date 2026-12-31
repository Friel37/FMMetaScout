<p align="center">
  <img src="app/logo.svg" width="96" height="96" alt="FMMetaScout logo">
</p>

<h1 align="center">FMMetaScout <sub>for FM27</sub></h1>

<p align="center">
  <strong>Football Manager 27 scouting — local, read-only, and built around the meta.</strong><br>
  Pull the entire database out of your FM27 save and explore it in a full-featured web app:<br>
  real CA/PA, hidden attributes, positional meta scores, development over time, staff training stars, notes and squad tools.
</p>

<p align="center">
  <a href="https://github.com/Friel37/FMMetaScout/releases/latest"><strong>Download</strong></a>
  ·
  <a href="https://github.com/Friel37/FMMetaScout/tree/main">Source</a>
  ·
  <a href="#-how-this-differs-from-fmsuperscout">How it differs</a>
  ·
  <a href="#-quick-start">Quick start</a>
  ·
  <a href="#-feature-tour">Features</a>
  ·
  <a href="#-credits--lineage">Credits</a>
</p>

<p align="center">
  <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%20x64-0078D6">
  <img alt="Football Manager 27" src="https://img.shields.io/badge/Football%20Manager-27%20%C2%B7%2027.2.1%2B2536568-1f6feb">
  <img alt="Version" src="https://img.shields.io/badge/version-1.7.0--fm27.2-16a34a">
  <img alt="Export speed" src="https://img.shields.io/badge/322k%20people%20%E2%86%92%20~7%20s-reader%20export-f59e0b">
  <img alt="Network" src="https://img.shields.io/badge/network-local%20only%20%C2%B7%20optional%20GitHub%20update%20check-6b7280">
  <img alt="License" src="https://img.shields.io/badge/license-MIT-blue">
</p>

<p align="center">
  <a href="https://friel37.github.io/FMMetaScout/video/fmmetascout-promo.mp4">▶ Watch the 40-second promo video</a> (1920×1080 · MP4 · 11 MB · <a href="fmmetascout-cinetic/">source</a>)
</p>

---

Press **New data** with FM27 running and the whole loaded database — every player, staff member and club — is exported read-only from the game's memory into a local JSON dump, and the viewer loads it automatically. Nothing is written to your game folder, no plugin or BepInEx is involved, no F9 hotkey is needed, and scouting data stays on your PC: the local server only listens on `127.0.0.1:8765`. The only outbound call is an optional GitHub release check.

On a 256,000-player / 67,000-staff save (390 MB dump) the export takes **about 7 seconds** end-to-end; the viewer then gives you instant search, filters, profiles, growth tracking, squad tools and exports.

> [!NOTE]
> **Credit where it is due.** FMMetaScout is a derivative of **[FMSuperScout](https://github.com/mavarobli/FMSuperScout)** by **[mavarobli](https://github.com/mavarobli)** — a genuinely excellent open-source scout. Growth tracking, the intake radar, the original meta-score idea, PA meta, player cards, comparison, squad analysis, shortlists, saved presets and the four-language UI all started there. If you play FM26, use a Mac, or want the original installer and update flow, use [the original project](https://github.com/mavarobli/FMSuperScout) and consider [buying its author a coffee](https://ko-fi.com/fmsuperscout). Full lineage is at the [bottom](#-credits--lineage).

<p align="center">
  <img src="docs/img/players.png" alt="FMMetaScout player table: 132,602 results with CA, PA, growth, Meta, PA Meta, value and wage" width="92%">
</p>
<p align="center"><sub>The full loaded database in one table: real CA/PA, positional Meta and PA Meta, value, wage and contract.</sub></p>

---

## 🧭 How this differs from FMSuperScout

FMMetaScout keeps the original idea — pull the FM database into a local viewer instead of clicking through menus — and then takes a different route for **current FM27 on Windows**.

| | [FMSuperScout](https://github.com/mavarobli/FMSuperScout) (original) | FMMetaScout |
|---|---|---|
| **Game target** | FM26 + FM27 (docs currently list 27.0 / 27.1), Windows + macOS | **FM27 only**, Windows x64, pinned to Steam build `27314995` / `27.2.1+2536568` |
| **Reading the game** | Windows scanner / Mac module; **F9** or **New data** | Standalone external reader. Click **New data** while FM stays open. No plugin, no hotkey, no game-folder files |
| **Meta score** | One outfield weighting plus a goalkeeper table | **Positional FM27 weights** for ST, AM/W, WB/FB, CB and DM/CM, plus GK — a centre-back and a striker are scored on the attributes that actually matter for that job |
| **Staff** | Role, preferred job and suitability | **FM27 training star ratings** across nine categories, with dual-role and workload simulation, plus Authority / Adaptability |
| **Squad tools** | Squad analysis, comparison, shortlist | Adds **Best XI**, **contract & wage planner**, **spread chart**, **transfer report**, **clubs & divisions** browser |
| **Scouting workflow** | Filters, presets, CSV shortlist | Adds **notes & tags**, **similar players**, **Export to FM27** (`.fmf` shortlist), current-view CSV, backup/restore |
| **Look & launch** | Installer / `.dmg`, optional auto-update | Redesigned **Scout Command Center** UI with locally bundled Fira Sans / Fira Code, per-user installer **or** portable ZIP, chromeless Edge app window, Dark or **Light Mocha** theme, Settings update check that opens the GitHub release page (install is still manual) |

### Added in FMMetaScout

These are the pieces that are new here, not inherited from the original:

- **Positional meta.** Meta and PA Meta use separate FM27 weight tables per position group, with a match-impact multiplier (strikers count more than holding midfielders). Similar-player search uses the same weights.
- **FM27 staff training stars.** Exact 0.5–5.0★ ratings for the nine FM27 training categories, sortable, filterable, with *Dual role* and *Workload %* simulation. See [`docs/fm27-staff-attributes.md`](docs/fm27-staff-attributes.md).
- **Multi-value filter UI.** Multi-term search, multiple nationalities and multiple divisions as searchable OR chips, plus a mode-aware attribute filter that filters the 22 FM27 staff attributes (Coaching / Mental / Knowledge / Medical) separately from player attributes in the Staff tab.
- **Notes & tags.** Private `buy` / `loan` / `watch` / `sell` / `doubt` / `no` tags and up to 4,000 characters of notes per player, stored in the browser and surviving new scans.
- **Similar players.** From any profile, the closest matches by weighted attribute distance, pre-filtered on position group, age and PA.
- **Best XI.** Pick a formation, get the optimal XI on a pitch plus a bench, scored with the same positional meta.
- **Contract & wage planner.** Expiry buckets, wage bill, wages freed in the next 12 months, and one-click filters per bucket.
- **Clubs & divisions.** Every club grouped by division, with average meta, top player and total value; drill in or shift-click to combine clubs.
- **Spread chart & transfer report.** Scatter the filtered list on selectable axes; build a target list by interest, price, attainability and quality-per-price.
- **Export to FM27.** Write the shortlist as a real `.fmf` file into the FM27 shortlists folder. Game memory is never touched.
- **Light Mocha theme**, click-to-filter table cells, configurable columns, keyboard shortcuts, and a standalone `FMMetaScout.exe` launcher.

### Kept from the original, and still central

Growth over time, the intake radar, wonderkid filters, hidden attributes, player cards, three-player comparison, saved presets, women's football (men / women / both), four languages, currency options, and the hide-CA/PA toggle all remain. FMMetaScout is a continuation of that work, specialised for this FM27 build.

<p align="center">
  <img src="docs/img/profile.png" alt="Player profile with CA/PA, development trends, notes and tags, interest estimate and meta score" width="92%">
</p>
<p align="center"><sub>A player profile: CA/PA, key facts, notes and tags, interest estimate, development trends, best roles, similar players and the full attribute grid.</sub></p>

## ⚡ Speed

The reader in this project used to take ~91 s on a large save. It now finishes the same save in about **7 seconds** — the whole export, not just a phase.

| Phase (256,214 players · 67,187 staff · 390 MB dump) | Before | After |
|---|---:|---:|
| Native database arrays | 82.16 s | **3.2–3.4 s** |
| Squad walks (2 passes) | 6.03 s | 1.3 s |
| Linking + date + season | 0.09 s | 0.08 s |
| JSON write | 2.06 s | 1.4 s |
| **Reader total** | **90.97 s** | **6.1–7.3 s** (7 s end-to-end via the server) |
| `ReadProcessMemory` time | ~82 s | 2.2–2.5 s |
| Memory allocated | 2,272 MB | 317 MB |
| GC collections (gen0/1/2) | 205 / 122 / 25 | 25 / 20 / 7 |

How: one `ReadProcessMemory` per field was replaced by a per-thread 4 KB page-window cache and direct window reads; pointer caches collapse repeated name/nation/club lookups; attributes are stored as compact byte arrays; positions/names avoid per-row LINQ allocations; contract dates are cached; `status.json` writes are throttled. Full write-up: **[`docs/reader-performance.md`](docs/reader-performance.md)**.

> The viewer's JSON parse (~6 s for 390 MB) is now the larger half of a *New data* click. A compact/binary dump format and moving the history merge off the server's main thread are the next planned performance steps.

## ✨ Feature tour

### 🔎 Live database, on demand
- One click on **New data** exports every loaded player, staff member and club — **256k+ players and 67k+ staff** on a fully loaded save. The reload button re-reads the last dump.
- Data comes straight from FM's native player/staff/club arrays (no whole-process heap scan).
- FM stays open; the reader replaces `dump.json` only after a complete export, so the last good dump remains available if anything fails mid-scan.
- Scan feedback: progress bar, "scan appears stalled" warning when FM is closed/crashes mid-scan, "request not picked up" hint, and a version banner if a dump comes from a different game build.

<p align="center">
  <img src="docs/img/wonderkids.png" alt="Wonderkids filter: 736 results with CA, PA, growth, Meta and PA Meta" width="92%">
</p>
<p align="center"><sub>Wonderkids only: 736 of 132,602 players, sorted by CA.</sub></p>

### 🎛 Search, filters & presets
- Free-text search on name **and** club, with multiple search terms as chips (ORed together) and the live typed text always filtering as you type.
- **Positions** on a clickable pitch (plus *All* / *None*), with position cells in the table acting as filters.
- **Quality & age**: age range, CA, PA, Meta, PA Meta, world and club reputation (players), wonderkids-only, plus a mode-aware **attribute filter**: min/max rules over the player attributes (hidden and personality included) for players/shortlist, and over the 22 FM27 staff attributes (Coaching, Mental, Knowledge, Medical) in the Staff tab.
- **Development**: growth range since a reference period (since last dump, 6 months, a year, this season, since tracking began) and *only new players*.
- **Physical**: height, foot. **Financial**: max value, max asking price, max wage.
- **Origin & competition**: multiple nationalities (OR) and multiple divisions (OR) as searchable chips, plus EU/EEA-only; nationality cells in the table toggle membership.
- **Availability**: minimum interest, transfer status (for sale / for loan / either), contract (free, < 6 months, < 1 year), *My club* (with first team / reserves / youth chips), shortlist-only, note/tag filter.
- **Staff**: staff role filter, the **Staff list** dropdown, the staff **attribute filter**, and the **Training** section (category + minimum stars + dual-role/workload simulation).
- **Saved presets** keep the whole setup under a name; **active-filter chips** show (and remove) everything that is filtering the list; one click clears all filters.

<p align="center">
  <img src="docs/img/filters.png" alt="Multi-select filter UI: search chips, nationality chips and division chips in the sidebar and active-filter bar" width="92%">
</p>
<p align="center"><sub>Multi-value filters: search terms, nationalities and divisions combine as OR chips, shown in both the sidebar and the active-filter bar.</sub></p>

### 📈 Development over time
- **It remembers.** Every load stores a compact, delta-only snapshot in `history\<manager>.json` (per manager/career; only changed values are written; capped at 120 dates with old dates folded into a baseline; atomic writes).
- **Growth** column and filter: CA change since the chosen reference date — green for growth, red for decline, `new` for players who did not exist yet at that date.
- **Intake radar**: when the database grows by ≥ 200 players in one jump and most are 17 or younger, a banner reports the youth intake worldwide and highlights the best prospect.
- Growth is suppressed below CA 40 to avoid noise; players who only existed later are detected via first-seen index.

### 🏟 Squad, contracts & transfers
- **Squad analysis** per position group: numbers, average CA and age, and where there is no young successor.
- **Best XI**: pick a formation, get the optimal XI on a pitch plus a bench.
- **Contract & wage planner**: four expiry buckets with head-count and wage per bucket, wage bill, wages freed within 12 months, and *Filter* buttons that reproduce each bucket in the grid.
- **Since the previous reading**: squad risers/fallers and squad members first seen after the reference index.
- **Spread**: scatter plot of the filtered list with selectable axes and click-through to the profile.
- **Transfer report**: target list filtered by minimum interest, max price, attainability (listed / free / expiring) and quality-per-price.

<p align="center">
  <img src="docs/img/bestxi.png" alt="Best XI 4-3-3 on a pitch with bench and positional meta scores" width="92%">
</p>
<p align="center"><sub>Best XI: a 4-3-3 picked from the current squad, with bench and average XI Meta.</sub></p>

<p align="center">
  <img src="docs/img/analysis.png" alt="Analysis tab with contract buckets, wage bill, squad risers and a spread chart" width="92%">
</p>
<p align="center"><sub>Analysis: contract and wage buckets, squad movement since the last reading, and a spread chart.</sub></p>

### 🏘 Clubs & divisions
- Browse clubs grouped by division with squad counts, average meta, top player and total value; drill into a club's players, or shift-click to combine clubs into one filter set.

<p align="center">
  <img src="docs/img/clubs.png" alt="Clubs and divisions overview for the Premier League" width="92%">
</p>
<p align="center"><sub>Clubs & divisions: Premier League clubs ranked with average Meta, PA Meta, top player and total value.</sub></p>

### 🧑‍🏫 Staff suite
- Staff tab with roles and FM27 staff attributes, including **Authority** and **Adaptability**.
- **Training star ratings** for the nine FM27 training categories, with optional **dual-role** (×0.75) and **Workload %** split simulation.
- **Staff list** dropdown: *Training ratings* (default), *Coaching + Mental*, *Knowledge + Mental* and *Medical + Mental*.
- Full method and weight tables: [`docs/fm27-staff-attributes.md`](docs/fm27-staff-attributes.md).

<p align="center">
  <img src="docs/img/staff.png" alt="Staff table showing FM27 training star ratings by category" width="92%">
</p>
<p align="center"><sub>Staff training stars: FM27 category ratings, sortable and filterable.</sub></p>

<p align="center">
  <img src="docs/img/staff-attributes.png" alt="Staff attribute filter dialog with FM27 staff attributes such as Attacking, Motivating, Tactical, Judging Player Ability and Determination" width="92%">
</p>
<p align="center"><sub>Staff attribute filter: the Staff tab's Attribute filter works on the 22 FM27 staff attributes, with rules stored separately from player attribute rules.</sub></p>

### ⭐ Shortlist, exports & backups
- Star players from the table or profile; the **Shortlist** tab shows only your picks.
- **Export to FM27** builds a real `.fmf` shortlist in `Documents\Sports Interactive\Football Manager 27\shortlists` — load it in FM via the shortlist screen.
- CSV export of the shortlist, or of the **current view** (visible columns, up to 50,000 rows).
- **Backup / restore** (Settings) exports and imports shortlist IDs + saved presets as JSON; notes have their own JSON export/import.

### 🌍 Languages, theme & settings
- **Nederlands, English, Français, Deutsch** for the whole UI.
- Currency £/€/$, wage per week/month/year, profile mode (side panel or popup).
- **Theme**: Dark (default) or **Light Mocha**, both rebuilt on the 1.6 design system (Fira Sans UI, Fira Code numerals, floodlight-lime and sky-blue accents, icon-led navigation).
- **Database**: men / women / both (applies from the next export).
- Toggles to **hide CA/PA, hidden stats and meta** if you consider them cheating.

<p align="center">
  <img src="docs/img/mocha.png" alt="Light Mocha theme showing the same player table on a warm cream background" width="92%">
</p>
<p align="center"><sub>Light Mocha: the same table on a warm cream theme.</sub></p>

### ✨ Quality-of-life details
- Virtualised table that stays smooth at 300k+ rows; streaming dump parser with true progress; column order/visibility per tab.
- Click-to-filter cells, shift-click multi-club, active-filter chips, saved presets, recent profiles, scroll memory per tab.
- Keyboard: `Space` toggles shortlist on the selected player, `C` toggles compare, `↑`/`↓` browse, `Esc` closes dialogs.
- Empty-state walkthrough, crash/OOM recovery message, incomplete-dump warning, build-mismatch banner, scan-stall detection.
- `?perf` URL flag shows load phases, filter duration and JS heap.

## 🎯 Supported FM27 build

This build is intentionally pinned to **one exact game version** — that is what makes the memory offsets trustworthy:

| | Value |
|---|---|
| Game | Football Manager 27 (Steam App ID **4530370**) |
| Steam build ID | **27314995** |
| `game_plugin.dll` product version | **27.2.1+2536568** |
| Reader | `1.5.0-fm27.2`, external .NET 10 x64 (`dist\reader\`) |
| Shipped reader DLL SHA256 | `4D01D68328ACF109044A8206587C41DCF180F42FCA8DFAB92BEFBD6A3D07AA39` |

Anything else is rejected with a clear message instead of producing quiet garbage. Each game patch moves the pinned arrays and vtables; the [re-pin workflow](docs/fm27-build-coupling.md) records how offsets are re-validated, and the [validation ledger](docs/fm27-validation.md) holds the dated evidence. The reader also enforces per-record layout self-checks, re-reads the arrays after the scan to detect a save swap, runs single-instance, and uses read-only process access (`OpenProcess` 0x410).

## 🚀 Quick start

**Install (recommended)** — download [`FMMetaScout-Setup-1.7.0-fm27.2.exe`](https://github.com/Friel37/FMMetaScout/releases/download/v1.7.0-fm27.2/FMMetaScout-Setup-1.7.0-fm27.2.exe) from [Releases](https://github.com/Friel37/FMMetaScout/releases/latest). It installs per-user (no admin rights) to `%LOCALAPPDATA%\Programs\FMMetaScout`, adds a Start-menu shortcut and an uninstaller, and leaves your data alone. Nothing extra is downloaded: Node and the .NET runtime are bundled.

**Portable** — or download [`FMMetaScout-1.7.0-fm27.2-windows-x64.zip`](https://github.com/Friel37/FMMetaScout/releases/download/v1.7.0-fm27.2/FMMetaScout-1.7.0-fm27.2-windows-x64.zip), extract it anywhere and double-click `FMMetaScout.exe`.

1. **Start FM27** (the supported build above) and **load your save**.
2. **Start the app** — double-click `FMMetaScout.exe` (or the Start-menu shortcut). It starts the local server hidden and opens a chromeless Edge app window; closing that window stops the server.
   - `Start FMMetaScout.cmd` is the console/browser fallback: opens `http://localhost:8765` in your normal browser and shows the server log in a console window (close it to stop).
3. Click **New data** in the viewer. While the export runs you get a progress bar; when it finishes the data loads by itself (≈ 7 s on a 256k-player save).

No admin rights, no BepInEx, no in-game hotkey; FM may stay open the whole time. Pause the simulation during **New data** — the scan is not an atomic snapshot (a swapped save is detected and aborted safely, but ticking simulation can shift a few values).

> [!NOTE]
> The release binaries are not code-signed yet, so Windows SmartScreen may warn the first time you run the installer or the portable exe — choose **More info → Run anyway**. You can verify a download against `SHA256SUMS.txt` in the release.

## 🧩 How it works

```
FMMetaScout.exe  (or Start FMMetaScout.cmd)
        │
        ▼
dist\runtime\node.exe app\server.js   ── 127.0.0.1:8765 ──►  browser / Edge app window (app\)
        │  POST /api/refresh
        ▼
dist\reader\FMSuperScout.Reader.exe dump --data-dir %LOCALAPPDATA%\FMSuperScout\FM27
        │  OpenProcess + ReadProcessMemory  (read-only)
        ▼
fm.exe  (Football Manager 27)
        │  writes dump.json (atomic) · status.json · diagnostics.txt · reader.log
        ▼
viewer streams dump.json → virtualised table, filters, profiles, history merge
```

- **Reader** (`reader\` → `dist\reader\`): .NET 10, IL-only, no dependencies; reads the three native pointer arrays (players, staff, clubs) plus two squad walks for club linking, resolves manager/club/date/season, writes the JSON dump and diagnostics.
- **Server** (`app\server.js`, zero npm dependencies): static files, JSON API, dump streaming, delta-only history store, `.fmf` export, window lifecycle.
- **Viewer** (`app\app.js`): one plain ES2020 file — streaming dump parser, virtualised table, filters, profiles, squad tools, notes, history charts, i18n.

More detail: [`docs/architecture.md`](docs/architecture.md), [`reader/README.md`](reader/README.md), [`docs/reader-performance.md`](docs/reader-performance.md).

## 🔒 Data, privacy & safety

- **Read-only.** The reader opens `fm.exe` with query/read rights only and uses `ReadProcessMemory`. It never writes to game memory, never injects a DLL, never edits save files or the game folder.
- **Local-only server.** Binds `127.0.0.1:8765` only; every request must carry a localhost `Host` header and any non-local `Origin` is rejected (DNS-rebinding / cross-site protection).
- **Offline.** No accounts, no telemetry, no cloud; scouting data is never uploaded. Bundled fonts and scripts. The only outbound request is `GET https://api.github.com/repos/Friel37/FMMetaScout/releases/latest` (once at launch, and again if you click **Check for updates** in Settings). There is no polling. If a newer release exists, Settings shows a link that opens the GitHub release page. Offline use is unchanged. There is still no auto-download or self-installer; to update, run the new Setup over the old install or replace the folder (your data stays in `%LOCALAPPDATA%`).
- **Single-player use only.** Not designed for, or tested against, online play.

**Where your data lives**

| Location | Content |
|---|---|
| `%LOCALAPPDATA%\FMSuperScout\FM27\dump.json` | Latest full export (~390 MB for 256k players; the viewer picks the newest `dump*.json` by mtime) |
| `%LOCALAPPDATA%\FMSuperScout\FM27\status.json` | Scan state machine (`scanning` / `done` / `error`, progress) |
| `%LOCALAPPDATA%\FMSuperScout\FM27\diagnostics.txt`, `reader.log` | Telemetry: phase timings, `Leesprofiel`, counts, samples, errors |
| `%LOCALAPPDATA%\FMSuperScout\FM27\scan-config.json` | Men / women / both setting for the next scan |
| `%LOCALAPPDATA%\FMSuperScout\FM27\history\<manager>.json` | Delta-only development history per career |
| `%LOCALAPPDATA%\FMSuperScout\FM27\window\` | Edge profile for the standalone app window |
| Browser `localStorage` (for `http://localhost:8765`) | Notes/tags, saved presets, shortlist, settings, recent profiles |

Delete the `FM27` folder and the site data to remove everything. Notes are the only data a new scan cannot regenerate — export them first (Settings → Notes → Export). The `FMSuperScout` folder name comes from the shipped reader binary (`FMSuperScout.Reader.exe`) and is kept as-is so existing data and the reader keep working.

## 📐 Accuracy — what is read vs. estimated

**Read straight from FM27 memory (reliable):** name (common/first/second), nationality, birth date (year + day-of-year), age, height, foot; **CA and PA**; all visible and hidden attributes and positions; wage, contract expiry and transfer-status flags (listed, loan-listed, not-for-sale, set-for-release); current club, competition and squad type (first/reserve/youth); club and world reputation; **FM's own transfer value** for most players (the `300000000` "unknown" sentinel is masked); personality attributes; staff CA/PA, attributes, role/job and contract data. "Ghost" newgens that FM keeps in memory before they exist in the world (no club **and** reputation `0xFFFF`) are filtered out of the viewer.

**Computed exactly from those attributes:** **training star ratings** for staff, using the FM27 formula (validated against in-game stars). Dual role and workload are optional simulation inputs on top of that exact base rating.

**Estimates (clearly labelled, not FM numbers):**

- **Market value fallback** for the minority of players without a stored value (log-linear reputation/age/contract model).
- **Asking price**, **wage rank**, **transfer interest** (reputation gap, affordability, availability, personality, age, FIFA Article 19) and **attainability**.
- **Potential attributes** projected toward PA (physical growth stops at 23), **role scores** for tactical roles, and **Meta** / **PA Meta** (positional FM27 weighting).
- **In-game date** is derived/estimated from the team schedule and season data — shown as approximate; growth, intake and contract maths inherit that approximation.

The value/interest/role models stem from the FM26-era original and have **not** been fully recalibrated for FM27. Treat them as indicative; read values are shown exactly as stored. Method notes: [`docs/architecture.md`](docs/architecture.md) §7, [`docs/fm27-staff-attributes.md`](docs/fm27-staff-attributes.md).

## ⚠️ Known limits

- **FM27 only**, and only the pinned build above; a game patch needs a re-pin before this reader will run.
- **Windows x64 only.** No macOS build.
- **Not an atomic snapshot** — pause the simulation while clicking *New data*.
- **Estimated in-game date** and FM26-calibrated heuristics (see above).
- **Very large saves** can stress a browser tab's memory (the viewer detects a crashed load and shows a recovery message); closing FM after the export frees a lot of RAM for the viewer.
- **Updates** — the app checks GitHub for a newer release and opens the download page; installing the update is still manual (run the new Setup over the old install or replace the portable folder).
- **Unsigned binaries** — SmartScreen may warn on first run until the launcher and installer are code-signed.
- Original FMSuperScout features that this build does **not** carry over include FM26, macOS, the F9 hotkey, preferred-job staff search, agreed-transfer labels, and the original auto-updater.

## 🩺 Troubleshooting

| Symptom | What to do |
|---|---|
| *"Start Football Manager 27 and load your save first"* | FM is not running or the save is still loading. Start FM27, load the save, retry. |
| *"Unsupported FM build…"* | Your game build differs from the pinned build. Do not bypass the gate — see [`docs/fm27-build-coupling.md`](docs/fm27-build-coupling.md). |
| *"The scan appears to have stopped"* | FM was closed or crashed mid-scan. Restart FM and retry. |
| *"The dump is incomplete"* | FM was still writing or the read was cut short. Retry in a moment; the previous dump stays usable. |
| Load crashed / ran out of memory | Close FM (the dump is already on disk) and retry the load in the viewer. |
| *"Reader missing"* | `dist\reader\FMSuperScout.Reader.exe` is missing — re-extract the ZIP or rebuild it (`reader\README.md`). |
| Nothing happens when you click **New data** | Check the pinned build and that a save is loaded; give the status banner a few seconds. |
| Need details | `reader.log`, `status.json`, `diagnostics.txt` in `%LOCALAPPDATA%\FMSuperScout\FM27`. |

Double-clicking the launcher again re-opens the window if port `8765` is already in use; the standalone window stops its server automatically when closed, and the console-mode server stops when you close its console window.

## 🗂 Repository layout

| Path | Contents |
|---|---|
| `FMMetaScout.exe` | Launcher (C# source in `launcher\`): starts the local server hidden and lets it open the app window; `/browser` runs the console + default browser. Built by `tools\build-launcher.ps1` |
| `Start FMMetaScout.cmd` | Console/browser fallback launcher |
| `app\` | Local web app: `server.js`, `app.js`, `index.html`, `style.css`, `nations.js`, `fmf.js`, `reader-process.js`, `logo.svg`, `logo.ico`, bundled Fira Sans, Fira Code and DM Sans fonts (`app\fonts\`) |
| `launcher\Program.cs` | C# source of the launcher (compiled with the in-box .NET Framework compiler — no SDK needed) |
| `installer\FMMetaScout.iss` | Inno Setup script for `FMMetaScout-Setup-<version>.exe` (per-user install, no admin, Start-menu shortcut, uninstaller) |
| `tools\` | Release tooling: `make-icon.ps1`, `build-launcher.ps1`, `build-release.ps1` |
| `reader\` | C# source of the FM27 reader + [`README.md`](reader/README.md) |
| `dist\reader\` | Shipped self-contained .NET 10 reader (`FMSuperScout.Reader.exe` + runtime pack) |
| `dist\runtime\node.exe` | Bundled Node.js (v24) — no npm install needed |
| `docs\` | [Architecture](docs/architecture.md) · [Reader performance](docs/reader-performance.md) · [Build coupling / re-pin](docs/fm27-build-coupling.md) · [Validation ledger](docs/fm27-validation.md) · [Staff attributes & training ratings](docs/fm27-staff-attributes.md) · screenshots in `docs\img\` |
| `notices\` | Licenses for bundled Node.js and .NET |
| `LICENSE` | MIT license (see the copyright notices inside) |
| `BUILD-INFO.json`, `package.json` | Build/version metadata (`1.7.0-fm27.2`) |

## 🛠 Build & run from source

- **Run the app:** `.\FMMetaScout.exe` (hidden server + Edge app window), `.\FMMetaScout.exe /browser` (console + default browser), or `.\dist\runtime\node.exe app\server.js` (or `node app\server.js`) and open `http://localhost:8765`. Zero JavaScript dependencies; there is no transpiler or bundler.
- **Build the release packages:** `pwsh -File tools\build-release.ps1` (or `npm run release`) writes `release\FMMetaScout-<version>-windows-x64.zip`, `release\FMMetaScout-Setup-<version>.exe` and `release\SHA256SUMS.txt`. The launcher `FMMetaScout.exe` is compiled with the in-box .NET Framework C# compiler; the installer needs Inno Setup 6 (`winget install JRSoftware.InnoSetup`, or pass `-SkipInstaller` to build only the ZIP).
- **Rebuild the reader** (only needed if you change the C# — e.g. re-pinning a new FM27 build): requires the .NET 10 SDK. `dotnet publish reader\FMSuperScout.Reader.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o <out>`, then copy `FMSuperScout.Reader.dll` into `dist\reader\`. Full instructions: [`reader/README.md`](reader/README.md).
- **Validate a rebuild:** `dist\reader\FMSuperScout.Reader.exe probe` and a live `dump --data-dir %TEMP%\fmss-reader-test`; compare counts and records against the previous dump (see [`docs/reader-performance.md`](docs/reader-performance.md)).

## 🔭 What's next

- Faster viewer load: compact or binary dump format (the JSON parse for 390 MB currently takes ~6 s) and streaming/gzip delivery.
- Move the large history merge off the server's main thread so the UI and server stay responsive on huge careers.
- More FM27 calibration for the value/interest/role models and further re-pin automation.

## 🙏 Credits & lineage

- **FMSuperScout — original project:** [**mavarobli/FMSuperScout**](https://github.com/mavarobli/FMSuperScout), MIT License, Copyright (c) 2026 mavarobli. The concept, the viewer, growth tracking, the intake radar, the first meta-score approach, PA meta, shareable player cards, the value/interest models and much more started there. FMMetaScout is a derivative that specialises that work for this FM27 Windows build. If you want FM26, macOS, F9, or the original installer and update flow, use the original. ☕ [Support the original author](https://ko-fi.com/fmsuperscout).
- **Meta weighting sources:** [FM-Arena attribute testing](https://fm-arena.com/table/26-player-attributes-testing) and [harvestgreen22's goalkeeper retest](https://fm-arena.com/thread/18816-fm24-i-re-tested-the-goalkeeper-s-attributes-using-newer-test-league/). FMMetaScout applies those ideas as **positional** FM27 tables rather than a single outfield weighting.
- **FM27 reader lineage:** `BUILD-INFO.json` records source revision `9b04e1e…` of `Laurentiu-Andronache/FMSuperScout`; the FM27 field-layout leads were checked live against the Windows process. Re-pin evidence: [`docs/fm27-build-27314995-reader-binary-patch.md`](docs/fm27-build-27314995-reader-binary-patch.md), [`docs/fm27-build-27154886-reader-binary-patch.md`](docs/fm27-build-27154886-reader-binary-patch.md), [`docs/fm27-build-26797085-reader-binary-patch.md`](docs/fm27-build-26797085-reader-binary-patch.md).
- **Bundled software:** Node.js (see `notices\Node-LICENSE.txt`), .NET runtime (`notices\DotNet-LICENSE.txt`, `notices\DotNet-THIRD-PARTY-NOTICES.txt`), Fira Sans and Fira Code fonts (`app\fonts\OFL-Fira.txt`, `app\fonts\OFL-FiraCode.txt`) and DM Sans (`app\fonts\LICENSE`).
- **License:** MIT — see [`LICENSE`](LICENSE). It keeps the original copyright notice (© 2026 mavarobli) alongside this project's; if you fork or redistribute, keep both.

## ⚖️ Disclaimer

Not affiliated with Sports Interactive or SEGA. Football Manager is a trademark of Sports Interactive. For personal, single-player use. This tool only reads memory; it does not modify your game, your save, or any game file. Use at your own risk and respect the game's terms of service.
