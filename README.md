<p align="center">
  <img src="app/logo.svg" width="96" height="96" alt="FMSuperScout logo">
</p>

<h1 align="center">FMSuperScout <sub>for FM27</sub></h1>

<p align="center">
  <strong>Football Manager 27 scouting — local, read-only, and fast.</strong><br>
  Pull the entire database out of your FM27 save and explore it in a full-featured web app:<br>
  real CA/PA, hidden attributes, development over time, squad &amp; contract tools, FM27 staff ratings, notes and more.
</p>

<p align="center">
  <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%20x64-0078D6">
  <img alt="Football Manager 27" src="https://img.shields.io/badge/Football%20Manager-27%20%C2%B7%2027.2.1%2B2536568-1f6feb">
  <img alt="Version" src="https://img.shields.io/badge/version-1.5.0--fm27.2-16a34a">
  <img alt="Export speed" src="https://img.shields.io/badge/322k%20people%20%E2%86%92%20~7%20s-reader%20export-f59e0b">
  <img alt="Offline" src="https://img.shields.io/badge/network-none%20%C2%B7%20local%20only-6b7280">
  <img alt="License" src="https://img.shields.io/badge/license-MIT-blue">
</p>

<p align="center">
  <a href="#-why-this-fork">Why this fork</a> ·
  <a href="#-speed">Speed</a> ·
  <a href="#-feature-tour">Features</a> ·
  <a href="#-supported-fm27-build">Supported build</a> ·
  <a href="#-quick-start">Quick start</a> ·
  <a href="#-data-privacy--safety">Data &amp; safety</a> ·
  <a href="#-troubleshooting">Troubleshooting</a> ·
  <a href="#-credits--lineage">Credits</a>
</p>

---

Press **New data** with FM27 running and the whole loaded database — every player, staff member and club — is exported read-only from the game's memory into a local JSON dump, and the viewer loads it automatically. Nothing is written to your game folder, no plugin or BepInEx is involved, no F9 hotkey is needed, and nothing leaves your PC: the local server only listens on `127.0.0.1:8765`.

On a 256,000-player / 67,000-staff save (390 MB dump) the export takes **about 7 seconds** end-to-end; the viewer then gives you instant search, filters, profiles, growth tracking, squad tools and exports.

> [!NOTE]
> **Credits first:** FMSuperScout was created by **[mavarobli](https://github.com/mavarobli/FMSuperScout)** and is a genuinely great piece of work. This repository is an FM27-first derivative that has gone its own way: no in-game plugin, a pinned FM27-only reader that now ships as open C# source, a rebuilt and much faster export path, and a large set of new scouting and quality-of-life features. If you play FM26, use a Mac, or prefer the original installer, go and use [the original project](https://github.com/mavarobli/FMSuperScout) — and consider [buying its author a coffee](https://ko-fi.com/fmsuperscout). Full credit and lineage details are at the [bottom](#-credits--lineage).

<!-- Screenshots: drop PNGs in docs/img/ (players table, profile, staff training ratings, analysis) and embed them here or below. -->

---

## 🧭 Why this fork

The original FMSuperScout proved that pulling the FM database into a local viewer beats clicking through menus. This fork keeps everything that made it good — growth tracking, intake radar, meta score, PA meta, player cards, roles, comparison, squad analysis, shortlist, saved presets, four languages — and then takes a different route.

**Own route / architecture**

| | Classic FMSuperScout (upstream) | This FM27 fork |
|---|---|---|
| **Game target** | FM26 + FM27, Windows + macOS | **FM27 only**, Windows x64, pinned to Steam App `4530370`, build `27314995` / `27.2.1+2536568` |
| **Reading the game** | Windows scanner / macOS module, F9 hotkey, installer | **Standalone external .NET 10 reader** (`dist\reader\`, source in `reader\`). No plugin, no BepInEx, no hotkey, no game-folder files. Click **New data** in the viewer while FM stays open |
| **Distribution** | `Setup.exe` installer / `.dmg`, Start-menu app, self-update | **Portable ZIP** — this repo *is* the app (bundled Node + .NET runtime, two launchers). No installer, no admin rights, no auto-update |
| **Build safety** | — | Hard build gate (Steam build **and** `game_plugin.dll` version), per-record layout self-check, array identity check, single-instance mutex and a documented [re-pin workflow](docs/fm27-build-coupling.md) |
| **Reader** | — | Source recovered and shipped in [`reader\`](reader/README.md), rebuilt with a 4 KB page-window cache: **91 s → 6–7 s** ([details](docs/reader-performance.md)) |
| **Updates** | Daily check + one-click installer | **Manual by design** (replace the folder). Automatic upstream updates are disabled because those installers target the FM26 plugin |

**New or rebuilt in this fork**

- **FM27 staff suite** — estimated **training star ratings** per FM27 training category (nine categories, attribute weighting, half-star thresholds), with *Dual role* and *Workload %* simulation inputs, sortable columns, a **Training** filter section and a breakdown in the staff profile. The staff attribute map was extended for FM27 (`Authority`, `Adaptability`, legacy GK keys dropped) and the staff UI regroups attributes. See [`docs/fm27-staff-attributes.md`](docs/fm27-staff-attributes.md).
- **Women's football** — scan the men's database, the women's database, or both (Settings → Database, applied on the next export), with a gender filter in the sidebar when scanning both.
- **Notes & tags** — private scouting notes (up to 4,000 characters) and tags (`buy`, `loan`, `watch`, `sell`, `doubt`, `no`) per player, stored in your browser, surviving new scans, with a notes column, a note filter, two CSV columns and JSON export/import.
- **Similar players** — from any profile, find the closest players by weighted attribute distance using the same FM27 positional weights as the meta score (pre-filtered on position group, age ±4 and PA ±25).
- **Best XI & squad analysis** — optimal XI per formation with bench, and a per-position-group depth / age / CA / succession analysis.
- **Contract & wage planner** — expiry buckets (≤ 6 months, 6–12 months, 1–2 years, 2+ years), wage bill, wages freed in the next 12 months, and one-click filters per bucket.
- **Clubs & divisions browser** — every club grouped by division, drill-down filtering, and shift-click multi-club selection.
- **Spread chart** — scatter up to 2,500 filtered players across selectable axes (CA, PA, age, value, meta, growth, interest); click a dot to open the profile.
- **Transfer report** — improvement targets and transfer candidates filtered by interest, price, attainability and quality/price.
- **Since the last reading** — squad risers/fallers and new arrivals compared with a chosen reference date.
- **Exports & backups** — CSV of the current view (visible columns, up to 50,000 rows), **Export to FM27** (writes the shortlist as an `.fmf` file into your FM27 shortlists folder — FM itself is never touched), and JSON backup/restore of shortlist + saved presets.
- **Table workflows** — click any club, nationality or position cell to filter on it; shift-click clubs to combine; configurable columns (order + visibility, remembered per tab); virtualised rendering for 300,000+ rows; scroll position remembered per tab; a *Recent* strip in the profile and keyboard shortcuts (`Space` shortlist, `C` compare, `↑`/`↓` browse).
- **Resilience & diagnostics** — stale-scan detection, incomplete-dump detection, tab-out-of-memory recovery message, version-mismatch banner, `?perf` overlay, and a *Report a problem* button prefilled with your environment and diagnostics.

## ⚡ Speed

The reader used to take ~91 s on a large save. It now finishes the same save in about **7 seconds** — the whole export, not just a phase.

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

How: one `ReadProcessMemory` per field was replaced by a per-thread 4 KB page-window cache and direct window reads; pointer caches collapse repeated name/nation/club lookups (940k name reads → 189k objects, 323k nation reads → 228, 259k club reads → 23k); attributes are stored as compact byte arrays instead of a dictionary per person; positions/names avoid per-row LINQ allocations; contract dates are cached; `status.json` writes are throttled. The full write-up, measurements and verification (old-vs-new dumps identical) are in **[`docs/reader-performance.md`](docs/reader-performance.md)**; `diagnostics.txt` reports phase timings plus a `Leesprofiel:` line for every scan.

> The viewer's JSON parse (~6 s for 390 MB) is now the larger half of a *New data* click. A compact/binary dump format and moving the history merge off the server's main thread are the next planned performance steps.

## ✨ Feature tour

### 🔎 Live database, on demand
- One click on **New data** exports every loaded player, staff member and club — **256k+ players and 67k+ staff** on a fully loaded save. The reload button re-reads the last dump.
- Data comes straight from FM's native player/staff/club arrays (no whole-process heap scan).
- FM stays open; the reader replaces `dump.json` only after a complete export, so the last good dump remains available if anything fails mid-scan.
- Scan feedback: progress bar, "scan appears stalled" warning when FM is closed/crashes mid-scan, "request not picked up" hint, and a version banner if a dump comes from a different game build.

### 🎛 Search, filters & presets
- Free-text search on name **and** club.
- **Positions** on a clickable pitch (plus *All* / *None*), with position cells in the table acting as filters.
- **Quality & age**: age range, CA, PA, Meta, PA Meta, wonderkids-only, plus an **attribute filter** (min/max on any attribute — hidden ones and personality included — for players and staff).
- **Development**: growth range since a reference period (since last dump, 6 months, a year, this season, since tracking began) and *only new players*.
- **Physical**: height, foot. **Financial**: max value, max asking price, max wage.
- **Origin & competition**: nationality, EU/EEA-only, type-to-search division picker.
- **Availability**: minimum interest, transfer status (for sale / for loan / either), contract (free, < 6 months, < 1 year), *My club* (with first team / reserves / youth chips), shortlist-only, note/tag filter.
- **Staff**: staff role filter and the **Training** section (category + minimum stars + dual-role/workload simulation).
- **Saved presets** keep the whole setup under a name; **active-filter chips** show (and remove) everything that is filtering the list; one click clears all filters.

### 🧑‍🎓 Player profile
- CA/PA, market value and asking price, wage (week/month/year, £/€/$), contract expiry and transfer status flags, club/competition, reputation, personality and hidden attributes.
- Full FM27 attribute grid and positions, height/foot, with the "unknown value" sentinel handled honestly.
- Best roles for the player's positions, **Meta** and **PA Meta** scores with tooltip breakdowns, projected attributes toward PA (physical growth stops at 23).
- Development chart from your own scan history, similar-players search, interest estimate, parent club / loan status, notes editor and a recent-profiles strip.
- Dock the profile at the right or use a popup (Settings → Player profile).

### 📈 Development over time
- **It remembers.** Every load stores a compact, delta-only snapshot in `history\<manager>.json` (per manager/career; only changed values are written; capped at 120 dates with old dates folded into a baseline; atomic writes).
- **Growth** column and filter: CA change since the chosen reference date — green for growth, red for decline, `new` for players who did not exist yet at that date.
- **Intake radar**: when the database grows by ≥ 200 players in one jump and most are 17 or younger, a banner reports the youth intake worldwide and highlights the best prospect.
- Growth is suppressed below CA 40 to avoid noise; players who only existed later are detected via first-seen index.

### 🏟 Squad, contracts & transfers (Analysis tab)
- **Squad analysis** per position group: numbers, average CA and age, and where there is no young successor.
- **Best XI**: pick a formation, get the optimal XI on a pitch plus a bench.
- **Contract & wage planner**: four expiry buckets with head-count and wage per bucket, wage bill, wages freed within 12 months, and *Filter* buttons that reproduce each bucket in the grid.
- **Since the previous reading**: squad risers/fallers and squad members first seen after the reference index.
- **Spread**: scatter plot of the filtered list with selectable axes and click-through to the profile.
- **Transfer report**: target list filtered by minimum interest, max price, attainability (listed / free / expiring) and quality-per-price.

### 🏘 Clubs & divisions
- Browse clubs grouped by division with squad counts, drill into a club's players, or shift-click to combine clubs into one filter set.

### 🧑‍🏫 Staff suite
- Staff tab with roles (job + jobId translated in your language) and FM27 staff attributes, including **Authority** and **Adaptability**.
- **Training star ratings** (estimate) for the nine FM27 training categories: a 0–100 raw score from weighted category attributes plus Motivation/Authority/Determination, 90+ = 5.0★, with optional **dual-role** (×0.75) and **Workload %** split simulation; sortable columns, filter section and profile breakdown. The dump has no star ratings — these are derived from attributes.
- Full method and weight tables: [`docs/fm27-staff-attributes.md`](docs/fm27-staff-attributes.md).

### ⭐ Shortlist, exports & backups
- Star players from the table or profile; the **Shortlist** tab shows only your picks.
- **Export to FM27** builds a real `.fmf` shortlist in `Documents\Sports Interactive\Football Manager 27\shortlists` (from an FM-saved byte template where available) — load it in FM via the shortlist screen. Game memory is never touched.
- CSV export of the shortlist, or of the **current view** (visible columns, up to 50,000 rows).
- **Backup / restore** (Settings) exports and imports shortlist IDs + saved presets as JSON; notes have their own JSON export/import.

### ⚖️ Compare
- Compare up to **3 players** in a side-by-side modal (attributes, CA/PA, value, wage, personality, positions) from the compare tray or with `C` on the selected profile.

### 📝 Notes & tags
- Tag players `buy`, `loan`, `watch`, `sell`, `doubt` or `no`, and write free-text notes (4,000 characters).
- Notes are stored by FM UID in your browser (never on the dump), survive new scans, keep a name/club snapshot so old notes stay readable, and show up as a dot before the name, an optional notes column, a sidebar filter and two CSV columns.

### 🖼 Shareable player cards
- One click saves a PNG card in FM's visual language: CA/PA, the attribute grid in FM colours, best roles and finances; wonderkids get a gold card. Saved to your Downloads folder.

### 🌍 Languages & settings
- **Nederlands, English, Français, Deutsch** for the whole UI.
- Currency £/€/$, wage per week/month/year, profile mode (side panel or popup).
- **Database**: men / women / both (applies from the next export).
- Toggles to **hide CA/PA, hidden stats and meta** if you consider them cheating (hidden filters are cleared and columns hidden consistently).

### ✨ Quality-of-life details
- Virtualised table that stays smooth at 300k+ rows; streaming dump parser with true progress; column order/visibility per tab.
- Click-to-filter cells, shift-click multi-club, active-filter chips, saved presets, recent profiles, scroll memory per tab.
- Keyboard: `Space` toggles shortlist on the selected player, `C` toggles compare, `↑`/`↓` browse, `Esc` closes dialogs.
- Empty-state walkthrough (3 steps), crash/OOM recovery message, incomplete-dump warning, build-mismatch banner, scan-stall detection.
- `?perf` URL flag shows load phases, filter duration and JS heap; **Report a problem** prefills the environment/telemetry head.

## 🎯 Supported FM27 build

This build is intentionally pinned to **one exact game version** — that is what makes the memory offsets trustworthy:

| | Value |
|---|---|
| Game | Football Manager 27 (Steam App ID **4530370**) |
| Steam build ID | **27314995** |
| `game_plugin.dll` product version | **27.2.1+2536568** |
| Reader | `1.5.0-fm27.2`, external .NET 10 x64 (`dist\reader\`) |
| Shipped reader DLL SHA256 | `4D01D68328ACF109044A8206587C41DCF180F42FCA8DFAB92BEFBD6A3D07AA39` |

Anything else is rejected with a clear message instead of producing quiet garbage. Each game patch moves the pinned arrays and vtables; the [re-pin workflow](docs/fm27-build-coupling.md) records how offsets are re-validated, and the [validation ledger](docs/fm27-validation.md) holds the dated evidence (including witness players and live walks). The reader also enforces per-record layout self-checks, re-reads the arrays after the scan to detect a save swap, runs single-instance, and uses read-only process access (`OpenProcess` 0x410).

## 🚀 Quick start

1. **Get the folder** — download the ZIP from [Releases](https://github.com/Friel37/FMSuperScout/releases) and extract it anywhere, or `git clone` this repo: the repository root *is* the portable app (Node and the .NET runtime are already in `dist\`).
2. **Start FM27** (the supported build above) and **load your save**.
3. **Start the app**:
   - `Start FMSuperScout.cmd` — opens `http://localhost:8765` in your normal browser and runs the server in a console window (close it to stop).
   - `Start FMSuperScout (app-venster).vbs` — starts the server hidden and opens a chromeless Edge app window; the server exits when that window closes.
4. Click **New data** in the viewer. While the export runs you get a progress bar; when it finishes the data loads by itself (≈ 7 s on a 256k-player save).

No admin rights, no installer, no BepInEx, no in-game hotkey; FM may stay open the whole time. Pause the simulation during **New data** — the scan is not an atomic snapshot (a swapped save is detected and aborted safely, but ticking simulation can shift a few values).

## 🧩 How it works

```
Start FMSuperScout.cmd / (app-venster).vbs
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

More detail: [`docs/architecture.md`](docs/architecture.md) (components, HTTP API, dump schema, viewer pipeline), [`reader/README.md`](reader/README.md) (reader layout & build), [`docs/reader-performance.md`](docs/reader-performance.md).

## 🔒 Data, privacy & safety

- **Read-only.** The reader opens `fm.exe` with query/read rights only and uses `ReadProcessMemory`. It never writes to game memory, never injects a DLL, never edits save files or the game folder.
- **Local-only server.** Binds `127.0.0.1:8765` only; every request must carry a localhost `Host` header and any non-local `Origin` is rejected (DNS-rebinding / cross-site protection).
- **Offline.** No accounts, no telemetry, no cloud; the app makes no outbound requests (links only open in your browser when you click them). Bundled fonts and scripts. Automatic updates are disabled for this build; to update, replace the folder (your data stays in `%LOCALAPPDATA%`).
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

Delete the `FM27` folder and the site data to remove everything. Notes are the only data a new scan cannot regenerate — export them first (Settings → Notes → Export).

## 📐 Accuracy — what is read vs. estimated

**Read straight from FM27 memory (reliable):** name (common/first/second), nationality, birth date (year + day-of-year), age, height, foot; **CA and PA**; all visible and hidden attributes and positions; wage, contract expiry and transfer-status flags (listed, loan-listed, not-for-sale, set-for-release); current club, competition and squad type (first/reserve/youth); club and world reputation; **FM's own transfer value** for most players (the `300000000` "unknown" sentinel is masked); personality attributes; staff CA/PA, attributes, role/job and contract data. "Ghost" newgens that FM keeps in memory before they exist in the world (no club **and** reputation `0xFFFF`) are filtered out of the viewer.

**Estimates (clearly labelled, not FM numbers):**

- **Market value fallback** for the minority of players without a stored value (log-linear reputation/age/contract model).
- **Asking price**, **wage rank**, **transfer interest** (reputation gap, affordability, availability, personality, age, FIFA Article 19) and **attainability**.
- **Potential attributes** projected toward PA (physical growth stops at 23), **role scores** for tactical roles, **Meta** / **PA Meta** (positional FM27 weighting), **training star ratings** for staff.
- **In-game date** is derived/estimated from the team schedule and season data — shown as approximate; growth, intake and contract maths inherit that approximation.

The value/interest/role/meta models stem from the FM26-era code and have **not** been fully recalibrated for FM27. Treat them as indicative; read values are shown exactly as stored. Method notes: [`docs/architecture.md`](docs/architecture.md) §7, [`docs/fm27-staff-attributes.md`](docs/fm27-staff-attributes.md).

## ⚠️ Known limits

- **FM27 only**, and only the pinned build above; a game patch needs a re-pin before this reader will run.
- **Windows x64 only.** No macOS build in this fork.
- **Not an atomic snapshot** — pause the simulation while clicking *New data*.
- **Estimated in-game date** and FM26-calibrated heuristics (see above).
- **Very large saves** can stress a browser tab's memory (the viewer detects a crashed load and shows a recovery message); closing FM after the export frees a lot of RAM for the viewer.
- **Manual updates** — automatic update checks/installs are disabled in this local FM27 build.
- The `tools\` and `test\` folders are not part of this portable build; everything that ships is documented in `docs\`.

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
| Need details | `reader.log`, `status.json`, `diagnostics.txt` in `%LOCALAPPDATA%\FMSuperScout\FM27`, or Settings → **Report a problem** (prefills environment + diagnostics head). |

The launcher re-opens the window if port `8765` is already in use; the standalone window stops its server automatically when closed, and the browser-mode server stops when you close its console window.

## 🗂 Repository layout

| Path | Contents |
|---|---|
| `app\` | Local web app: `server.js` (HTTP API, history store, `.fmf` export), `app.js` (entire viewer), `index.html`, `style.css`, `nations.js`, `fmf.js`, `reader-process.js`, logo, bundled DM Sans font |
| `reader\` | C# source of the FM27 reader (`.csproj`, `MemScan.cs`, `Dumper.cs`, `Fields.cs`, `Person.cs`, `JsonWriter.cs`, `ReaderHost.cs`) + [`README.md`](reader/README.md) |
| `dist\reader\` | Shipped self-contained .NET 10 reader (`FMSuperScout.Reader.exe` + runtime pack) |
| `dist\reader-*-backup\` | Rollback copies of previous reader DLLs (incl. the 2026-12-20 pre-performance DLL) |
| `dist\runtime\node.exe` | Bundled Node.js (v24) — no npm install needed |
| `docs\` | [Architecture](docs/architecture.md) · [Reader performance](docs/reader-performance.md) · [Build coupling / re-pin](docs/fm27-build-coupling.md) · [Validation ledger](docs/fm27-validation.md) · [Staff attributes & training ratings](docs/fm27-staff-attributes.md) · historical byte-patch records |
| `notices\` | Licenses for bundled Node.js and .NET |
| `LICENSE` | MIT license (original © 2026 mavarobli + this FM27 fork) |
| `Start FMSuperScout.cmd`, `Start FMSuperScout (app-venster).vbs` | The two launchers |
| `BUILD-INFO.json`, `package.json` | Build/version metadata (`1.5.0-fm27.2`) |

## 🛠 Build & run from source

- **Run the app:** `.\dist\runtime\node.exe app\server.js` (or `node app\server.js`) and open `http://localhost:8765`. Zero JavaScript dependencies; there is no transpiler or bundler.
- **Rebuild the reader** (only needed if you change the C# — e.g. re-pinning a new FM27 build): requires the .NET 10 SDK. `dotnet publish reader\FMSuperScout.Reader.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o <out>`, then copy `FMSuperScout.Reader.dll` into `dist\reader\`. Full instructions and verification steps: [`reader/README.md`](reader/README.md).
- **Validate a rebuild:** `dist\reader\FMSuperScout.Reader.exe probe` and a live `dump --data-dir %TEMP%\fmss-reader-test`; compare counts and records against the previous dump (see [`docs/reader-performance.md`](docs/reader-performance.md) for the diff method used).

## 🔭 What's next

- Faster viewer load: compact or binary dump format (the JSON parse for 390 MB currently takes ~6 s) and streaming/gzip delivery.
- Move the large history merge off the server's main thread so the UI and server stay responsive on huge careers.
- More FM27 calibration for the value/interest/role models and further re-pin automation.

## 🙏 Credits & lineage

- **FMSuperScout — original project:** [**mavarobli/FMSuperScout**](https://github.com/mavarobli/FMSuperScout), MIT License, Copyright (c) 2026 mavarobli. The concept, the viewer, the meta-score approach, PA meta, growth tracking, the intake radar, shareable player cards, the value/interest models and much more started there. This repository is a derivative that takes its own path for FM27 — if you want FM26 support, macOS, the installer or the original's update flow, use the original. ☕ [Support the original author](https://ko-fi.com/fmsuperscout).
- **Meta weighting sources** (inherited from the original): [FM-Arena attribute testing](https://fm-arena.com/table/26-player-attributes-testing) and [harvestgreen22's goalkeeper retest](https://fm-arena.com/thread/18816-fm24-i-re-tested-the-goalkeeper-s-attributes-using-newer-test-league/).
- **FM27 reader lineage:** `BUILD-INFO.json` records source revision `9b04e1e…` of `Laurentiu-Andronache/FMSuperScout`; the FM27 field-layout leads came from the local fm-editor FM27 layout documentation and were checked live against the Windows process. Re-pin evidence and byte-level history: [`docs/fm27-build-27314995-reader-binary-patch.md`](docs/fm27-build-27314995-reader-binary-patch.md), [`docs/fm27-build-27154886-reader-binary-patch.md`](docs/fm27-build-27154886-reader-binary-patch.md), [`docs/fm27-build-26797085-reader-binary-patch.md`](docs/fm27-build-26797085-reader-binary-patch.md).
- **Bundled software:** Node.js (see `notices\Node-LICENSE.txt`), .NET runtime (`notices\DotNet-LICENSE.txt`, `notices\DotNet-THIRD-PARTY-NOTICES.txt`), DM Sans font (`app\fonts\LICENSE`).
- **License:** MIT — see [`LICENSE`](LICENSE). It keeps the original copyright notice (© 2026 mavarobli) alongside this fork's; if you fork or redistribute, keep both.

## ⚖️ Disclaimer

Not affiliated with Sports Interactive or SEGA. Football Manager is a trademark of Sports Interactive. For personal, single-player use. This tool only reads memory; it does not modify your game, your save, or any game file. Use at your own risk and respect the game's terms of service.
