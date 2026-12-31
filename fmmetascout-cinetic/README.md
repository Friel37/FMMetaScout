# FMMetaScout promo — cinetic-studio

A **40-second, 1920×1080, 60 fps** promo for FMMetaScout, directed and rendered with the
cinetic-studio 3.1 toolkit (MIT, © 2026 Leonxlnx): picture in Python + Skia, shaped type
with HarfBuzz, sound synthesized in NumPy, H.264/AAC muxed through the toolkit's `stage.py`. Everything
is drawn in code from each frame's time and frame number. No captured UI, no real players, no voice-over.

| File | What it is |
|---|---|
| `out/fmmetascout-cinetic.mp4` | the finished film (H.264 High, yuv420p, Rec.709, stereo AAC 48 kHz) |
| `src/film.py` | the whole picture: camera, crowd, lens, cards, type, end card |
| `src/score.py` | the score, synthesized in code (pad, pulse, scanner ticks, chimes, reverb) |
| `fonts/` | Fira Sans 400/500/600/700 and Fira Code 400/600, converted from `app/fonts` woff2 (OFL) |
| `assets/logo.svg` | copy of `app/logo.svg`; the end-card tile and lens are redrawn from its geometry |

The copy GitHub Pages serves is [`docs/video/fmmetascout-promo.mp4`](../docs/video/fmmetascout-promo.mp4), byte-identical to `out/fmmetascout-cinetic.mp4`. `work/` holds only intermediates and proofs and is ignored by git.

## The idea: one lens

A single lime scout's lens runs through the film — the same ring, data dot and handle as the logo.

1. It **locks** on one breathing dot in a crowd of players.
2. It **presses** like a button; the crowd streams into an ordered grid while the arc lands on `~7 seconds`.
3. The selected dot **lands in the centre-back zone** and becomes the two score bars.
4. The lens **narrows** the field with filter chips until one dot becomes a player card.
5. Eleven dots **snap into a formation** beside the staff training stars.
6. The lens **becomes the logo's own lens** as the tile pops in behind it.

| Time | Beat | On screen |
|---|---|---|
| 0–5 s | Hook | one lime dot breathing in the dark; camera pulls 7× back to the field; lens glides, slows, locks; "Who's the best centre-back in your save?" |
| 5–12 s | The pull | the lens presses, a ring pulses out, dots stream into a 42×25 grid; the arc counts to `~7 seconds` while counters race to `256,000 players` / `67,000 staff`; "One click. FM27 stays open." then "Local. Read-only. Your data stays on your PC." |
| 12–20 s | Positional Meta | grid fades, pitch rises; CB and ST dots land in dashed zones; weight bars, `Meta` / `PA Meta` bars; "Scored for the job, not one average." then "Positional Meta · PA Meta" |
| 20–28 s | Find the signing | pitch folds back to the field; chips `Position · CB`, `Age · U21`, `Wonderkids` thin the crowd; the last dot becomes a player card (CA/PA count, growth curve draws, hidden attributes reveal, `watch` tag); "Real CA/PA · Hidden attributes · Growth over time" |
| 28–34 s | The XI and the staff | formation dots pop in, passing links draw on, `Average XI Meta 14.91` counts; staff stars fill across the nine FM27 training categories; "Find the best XI" and "Staff training stars" |
| 34–40 s | End card | the lens rises from below, the tile pops in behind it, the lens ink-colours into the logo; wordmark, `github.com/Friel37/FMMetaScout`, `Free · MIT · Windows x64`; final frame holds ~1.6 s |

## Rebuild

Needs Python 3.10+, NumPy, SciPy, `skia-python`, `uharfbuzz`, Pillow and FFmpeg on the path. The
scripts come from the cinetic-studio skill; point `CINETIC_SCRIPTS` at its `scripts` folder
(default `~/.agents/skills/cinetic-studio/scripts`).

```console
python src/score.py work/score.wav
python src/film.py --render work/picture.mp4 --samples 2 --crf 15
python src/film.py --finish work/picture.mp4 out/fmmetascout-cinetic.mp4
python src/film.py --sheet work/sheet.png 0.5 2.5 4.0 7.0 15.0 26.8 32.5 39.5
```

Every timing lives in the functions in `src/film.py` (beat starts are plain seconds); the score's
clocks are at the top of `build()` in `src/score.py`.

## Material and limits

- The crowd is 1,050 drawn dots standing in for 256,000 players; the on-screen counters land on the
  exact figures (`256,000 players`, `67,000 staff`, `~7 seconds`), which are the README's numbers.
- The player card (CA 131 / PA 172, "Centre-back · 19", hidden-attribute bars) and the staff star
  ratings are illustrative example content, not a real person. `Average XI Meta 14.91` matches the
  earlier Remotion promo and is illustrative too.
- Staff category names and their order follow `docs/fm27-staff-attributes.md`.
- The fonts are the Fira Sans weights and the variable Fira Code file from `app/fonts`, converted
  to static TTF; the OFL licences are in `app/fonts`.
- The score is synthesized, not a licensed track: a low pulsing pad, a sub pulse at 120 bpm, scanner
  ticks on the count-up, filter-chip ticks, a rising arpeggio at Best XI, and bells resolving on the
  end card. It was measured (LUFS / true peak), not auditioned by ear.
