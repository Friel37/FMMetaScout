# FMMetaScout promo video (raea)

A **40-second, 1920×1080, 30 fps** promo for FMMetaScout, drawn entirely in code with
[raea](https://github.com/shinyobjectz/raea): shapes, type, camera and sound, with no captured UI, no real players
and no voice-over.

| File | What it is |
|---|---|
| `fmmetascout-promo.mp4` | the finished film (H.264 + AAC, ~18 MB) |
| `scene.tsx` | the whole film — every frame is drawn from its time alone |
| `brief.md` | the brief the film was made to |
| `logo.svg` | copy of `app/logo.svg`, used on the end card |
| `fira-sans-*.woff2`, `fira-code-*.woff2` | brand fonts from `app/fonts` (OFL; licences beside them) |

## The six beats

| Time | Beat | On screen |
|---|---|---|
| 0–5 s | Hook | one lime dot in the dark pulls back to a crowd of dots on faint pitch lines; the scout's lens locks on |
| 5–12 s | The pull | the lens presses; dots stream into a grid while the arc lands on **~7 seconds** and counters hit **256,000 players** / **67,000 staff** |
| 12–20 s | Positional Meta | CB and ST zones light up with different weight bars and **Meta** / **PA Meta** bars |
| 20–28 s | Find the signing | filter chips thin the field to one dot that becomes a player card with CA/PA, growth curve, hidden attributes and a **watch** tag |
| 28–34 s | The XI and the staff | eleven dots snap into a formation; staff stars fill across the nine training categories |
| 34–40 s | End card | the lens becomes the logo tile, wordmark, repo link and **Free · MIT · Windows x64** |

## Re-render

```console
raea check scene.tsx
raea render scene.tsx fmmetascout-promo-2.mp4
raea render scene.tsx look.png --at 0:05,0:15,0:32
```

Every timing and line of copy lives in `LINES` near the bottom of `scene.tsx`; the music is the
`score` `music(...)` block at the very bottom.

## Notes

- The crowd is 1,200 drawn dots standing in for 256,000 players; the on-screen counters land on
  the exact figures.
- The player card (CA 131 / PA 172, hidden-attribute bars) and the staff star ratings are
  illustrative, not a real person.
- The fonts are the variable Fira Code file from `app/fonts` instantiated at weights 400 and 600
  and named "Fira Code", because raea matches fonts by family name.
