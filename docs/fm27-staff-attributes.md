# FM27 staff attributes — mapping, corrections and reader patch

Scope: `FMSuperScout.Reader.dll` 1.5.0-fm27.2 (pinned to Steam build 27314995 /
27.2.1+2536568), the `staffAttrs` block in `dump.json`, and the staff profile in
`app/app.js`.

## 1. Where the staff attributes live

Staff objects sit in the pointer array at `game_plugin.dll + 0x58D9710`; the UID is at
`staffObject + 0x100 + 0x0C`. The non-player attribute block starts at
`staffObject + 0x10` (`Fields.NPLO_ATTRS`). Per slot the reader reads one byte:

- **scaled** slots are stored x5 (`0..100`) and decoded as
  `clamp(floor(raw / 5 + 0.5), 0, 20)` (`Dumper.Attr`);
- **raw** slots are stored directly `1..20` (`Dumper.ClampAttr`).

The reader's `Fields.StaffAttrs` table was inherited from the FM26.3 field map and only
contained 22 slots; anything outside it was skipped (e.g. Authority).

## 2. Live verification (read-only process probe)

Method: `OpenProcess(PROCESS_VM_READ | PROCESS_QUERY_INFORMATION)` + `ReadProcessMemory`
against running `fm.exe` (pid 40468, `game_plugin.dll` base `0x24B09300000`), identity
checked via vtables (`base+0x4F49E38` / `base+0x4F49EA8`), name, CA/PA and jobId. Three
witness staff cross-checked against FMRTE 27.2.1-build18 JSON exports:

| Staff | UID | CA/PA |
|---|---|---|
| Rafel Pol | 43081230 | 185 / 185 |
| James Marwood | 29006897 | 141 / 141 |
| Pep Guardiola | 1120 | 185 / 200 |

### Corrections found with the three witnesses

- **Authority = slot 4**, raw 1-20: Rafel 11, James 16, Pep 15.
- **Adaptability (FM27 staff profile) is NOT in the attribute block.** FM27 shows the
  personality byte at `person + 0x70` (`PERO_ADAPTABILITY`, same as players):
  Rafel 15, James 13, Pep 20. The FM27 screenshot shows Rafel's Adaptability as
  "Very Good", matching 15. The earlier attempt to use slot 11 was wrong: slot 11 is
  FMRTE `ChairmanAttributes.Resources` (Rafel 2, James 1, Pep 1).
- **Legacy goalkeeper keys are not FM27 attributes.** FMRTE's FM27 JSON has no
  GK Handling / GK Distribution; slot 27 is the single FM27 **Goalkeeping** attribute
  (Rafel 10, James 1, Pep 2). The old keys at slots 41/42 were dropped from the
  reader output.
- Slot 30 (`Man-management`) is FM27 **People Management** (20 / 15 / 19).
- Slot 44 (`Data_analyse`) matches FMRTE Scouting `JudgingPlayerData` (4 / 4 / 5).
- FMRTE's `StaffMentalAttributes.Adaptability` (2 / 1 / 2) does not match any byte in
  the 52-slot block; it is not used by the viewer (the displayed Adaptability is the
  personality byte above).

## 3. FM27 staff-profile set (viewer grouping)

The profile now renders the same sections as the in-game screen:

- **Coaching Attributes** (9): Attacking, Defending, Fitness, Goalkeeping, Possession,
  Set Pieces, Tactical, Technical, Working With Youngsters
- **Mental Attributes** (5): Adaptability, Authority, Determination, Motivating,
  People Management
- **Knowledge** (5): Judging Player Ability, Judging Player Potential,
  Judging Staff Ability, Negotiating, Tactical Knowledge
- **Medical** (3): Data Analysis, Physiotherapy, Sports Science

All 22 emitted keys are covered; unknown future keys fall back to a "Staff attributes"
group. Sections sort alphabetically by translated label.

## 4. Verified key map (Rafel / James / Pep)

    12 Working With Youngsters (raw)   3 / 18 / 16
    13 Determination (scaled)         20 / 7 / 17
    27 Goalkeeping                     10 / 1 / 2
    28 Judging Player Ability          17 / 14 / 18
    29 Judging Player Potential        17 / 15 / 17
    30 People Management               20 / 15 / 19
    31 Motivating                      20 / 15 / 10
    32 Physiotherapy                    4 / 3 / 2
    33 Tactical Knowledge              17 / 13 / 18
    34 Attacking                       11 / 12 / 19
    35 Defending                       12 / 11 / 15
    36 Fitness                         20 / 10 / 13
    37 Possession                      14 / 16 / 15
    38 Technical                       12 / 13 / 18
    39 Tactical                        15 / 13 / 18
    44 Judging Player Data (Data Analysis label) 4 / 4 / 5
    47 Sports Science                   3 / 2 / 3
    49 Negotiating                     13 / 9 / 15
    50 Judging Staff Ability            9 / 13 / 14
    51 Set Pieces                      10 / 5 / 14
     4 Authority (raw)                 11 / 16 / 15
    p70 Adaptability (raw)             15 / 13 / 20

Every value above equals the FMRTE JSON field for all three staff (22/22 each).

Other slots present in the same block (not emitted by the reader; mapped for reference,
Rafel / James / Pep):

    0 Tactical Attacking 13/10/15      19 Depth 7/2/6
    1 Chairman Business 15/6/10        20 Flamboyancy 6/14/1
    3 Directness 10/12/5               21 Flexibility 13/19/19
    5 Free Roles 14/1/11               22 Hardness of Training 4/9/13
    6 Chairman Interference 12/10/6    23 Squad Rotation 13/14/16
    7 Marking 5/2/11                   24 Tempo 8/18/8
    8 Off Side 10/17/2                 25 Width 11/19/14
    9 or 40 Dirtiness Allowance / Patience (same triple 15/13/10)
    10 Pressing 14/13/19               26 Coaching "Player" 15/6/12
    11 Chairman Resources 2/1/1        43 Versatility 13/10/6
    14 Buying Players 13/9/13          45 Judging Team Data 6/7/12
    15 Mind Games 15/5/16              46 Presenting Data 6/7/1
    16 Sitting Back 7/5/5              48 unidentified 7/11/16
    17 Use of Playmaker 13/4/18        2 unidentified 9/4/8
    18 Use of Substitutions 8/8/3      41, 42 legacy GK slots (dropped; no FM27 field)

Personality bytes at `person + 0x70..0x77` match FMRTE `PersonalityAttributes`
(Adaptability, Ambition, Loyalty, Pressure, Professionalism, Sportsmanship,
Temperament, Controversy) for all three staff.

## 5. Reader / viewer changes in this build

- `reader/Fields.cs`: remove the two legacy GK keys from `StaffAttrs`; add
  `("Authority", 0x04)` (raw).
- `reader/Dumper.cs` (`ReadStaff`): raw path applies to `Jeugd` and `Authority`
  (`ClampAttr(m.U8(...))`); after the loop assign
  `e.StaffAttrs["Adaptability"] = ClampAttr(m.U8(person + Fields.PERO_ADAPTABILITY));`
- `app/app.js`: `Adaptability` label kept; `KV_reflexen` -> "Goalkeeping",
  `Man-management` -> "People Management"; staff profile grouped into Coaching /
  Mental / Knowledge / Medical sections (`STAFF_ATTR_GROUPS`).
- Source-level diff: `docs/fm27-staff-attrs-reader.patch`; binary IL patch script:
  `docs/fm27-staff-attrs-reader-ilpatch.ps1` (Mono.Cecil 0.11.6).

### Binary patch record

| Artefact | SHA256 |
|---|---|
| `dist\reader\FMSuperScout.Reader.dll` — corrected IL patch | `1C03FB2F537FEDAA1640F47731DD1BDD9B13CE03899BF65D578E7B814904AD46` |
| `dist\reader-fm27.2.1-backup\FMSuperScout.Reader.dll` — untouched original | `2FB392E8ED9A84C7B391784781F818B5CB946AEC4FE0689195D6CBF76A6028A5` |

Roll back with
`Copy-Item dist\reader-fm27.2.1-backup\FMSuperScout.Reader.dll dist\reader\ -Force`.

Verification of the corrected build: `probe` reports `supported: true` (build 27314995);
fresh dump = 256,218 players / 67,182 staff, `dump.json` 390,107,536 bytes; all 67,183
`staffAttrs` objects carry Authority + Adaptability; `KV_distributie` / `KV_vangen`
occur 0 times; all 22 attributes equal the FMRTE JSON for Rafel Pol, James Marwood and
Pep Guardiola (including Adaptability 15 / 13 / 20 and Authority 11 / 16 / 15).

## 6. Training star ratings (computed in the viewer)

The dump contains **no** training star ratings. `app/app.js` derives them from the staff
attributes (`TRAINING_CATEGORIES`, `trainingParts`, `trainingRatings`); the table below is the
single editable place to change the weights.

| Training category | Attribute weights (sum 3) |
|---|---|
| Attacking – Tactical | `Aanvallen` 2.0 + `Tactisch` 1.0 |
| Attacking – Technical | `Aanvallen` 2.0 + `Technisch` 1.0 |
| Defending – Tactical | `Verdedigen` 2.0 + `Tactisch` 1.0 |
| Defending – Technical | `Verdedigen` 2.0 + `Technisch` 1.0 |
| Possession – Tactical | `Tactisch` 2.0 + `Balbezit` 1.0 |
| Possession – Technical | `Technisch` 2.0 + `Balbezit` 1.0 |
| Goalkeeping – Overall | `KV_reflexen` 3.0 |
| Fitness – Overall | `Fitheid` 3.0 |
| Set Pieces – Overall | `Standaardsituaties` 2.0 + `Tactische_kennis` 1.0 |

(Table order = the in-game order, which is also the default staff-table column order.)

Note the asymmetry: Attacking/Defending weight their own attribute 2× and the
Tactical/Technical aspect 1×, while **Possession weights Tactical/Technical 2× and `Balbezit` 1×**.
Set Pieces uses `Tactische_kennis` (Tactical Knowledge) as its 1.0-weight partner.

Validated by solving the weights against in-game stars of 15 staff (66 observations, 0
mismatches): Darío Silva, Javi Suárez (both full 9 categories), Borja López, Jesús Solana,
Santi Aragón, Roberto Carlos, Miguel Ángel Lobo, Jud Harban, George Britton, Akeel Piggon
(Attacking + Set Pieces), and Jack Powell, André Castro, Mario Cecchi, Nuno Santos, Julio Tous
(Possession, Defending–Tactical, Fitness). Defending–Technical is inferred from the
Tactical↔Technical pairing symmetry (matches both full-profile witnesses).

Formula (integer raw score 0–100, truncated at each step):

1. `coaching = trunc(Σ weight × attr)` (max 60)
2. `DDM = trunc(40 × (Motiveren + Authority + Vastberadenheid) / 60)` (max 40)
3. `raw = min(100, coaching + DDM)`; if **Dual role** is checked: `raw = trunc(raw × 0.75)`
4. `effective = raw − floor((floor(raw / 2) × (100 − timePct)) / 100)` (timePct 0–100; 100 = unchanged)
5. Stars: 90–100 = 5.0★ · 80–89 = 4.5★ · 70–79 = 4.0★ · 60–69 = 3.5★ · 50–59 = 3.0★ ·
   40–49 = 2.5★ · 30–39 = 2.0★ · 20–29 = 1.5★ · 10–19 = 1.0★ · 1–9 = 0.5★ · 0 = no stars (`–`)

Cross-checks from the validated witnesses:

- **Darío Silva** (Aanvallen 5, Verdedigen 4, Balbezit 5, Standaardsituaties 4, Tactisch 4, Technisch 4,
  Jeugd 6, Tactische_kennis 8, Motiveren/Authority/Vastberadenheid 2/8/14 → DDM 16): coaching sums
  14 / 14 / 12 / 12 / 13 / 13 / 3 / 12 / 16 → raw 30 / 30 / 28 / 28 / 29 / 29 / 19 / 28 / 32 →
  2.0★ / 2.0★ / 1.5★ / 1.5★ / 1.5★ / 1.5★ / 1.0★ / 1.5★ / 2.0★ (matches in-game).
- **Javi Suárez** (DDM 30): 59 / 57 / 61 / 59 / 62 / 58 / 33 / 42 / 55 → 3.0★ / 3.0★ / 3.5★ / 3.0★ /
  3.5★ / 3.0★ / 2.0★ / 2.5★ / 3.0★ (matches in-game, all 9 categories).

The dump stores the staff attributes; the viewer applies this FM27 formula to produce the same
star ratings shown in-game. Dual role and workload have no dump field; they are simulation
controls in the staff sidebar *Training* section and the staff profile box, persisted as
`fmss27_tr_dual` / `fmss27_tr_time` in localStorage.

The staff table's *Staff list* dropdown (`f-stafflist`) switches the columns after PA between the
nine star columns above (default, `train`) and the raw attribute groups of `STAFF_ATTR_GROUPS`:
Coaching + Mental (`coach`), Knowledge + Mental (`knowledge`) and Medical + Mental (`medical`).
The choice is persisted as `fmss27_stafflist`; each list keeps its own column order, hidden set
and widths.
