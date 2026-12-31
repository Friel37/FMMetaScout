"""The whole save, in seven seconds. — FMMetaScout promo, built with cinetic-studio.

1920x1080, 60 fps, 40 s. Every frame is drawn from its time and frame number alone.
One rule runs through the film: the scout's lens opens the field, presses the
click, becomes the selection, and resolves into the logo's own lens.

    python film.py --still 3.8 ../work/still-3.8.png
    python film.py --sheet ../work/sheet.png 0.5,2.5,4,7,9.6,15,18,22.4,24,26.8,29.4,32.5,35.2,36.8,39.5
    python film.py --render ../work/picture.mp4
    python film.py --finish ../work/picture.mp4 ../out/fmmetascout-cinetic.mp4
"""

import argparse
import math
import os
import sys
from functools import lru_cache
from pathlib import Path

import numpy as np
import skia as sk

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
SKILL = Path(
    os.environ.get("CINETIC_SCRIPTS", Path.home() / ".agents/skills/cinetic-studio/scripts")
)
sys.path.insert(0, str(SKILL))
import graphic as g  # noqa: E402
import kinetic as kt  # noqa: E402
import lettering as lt  # noqa: E402
import stage  # noqa: E402

W, H, FPS, SECONDS = 1920, 1080, 60, 40
FRAMES = FPS * SECONDS

# Scout Command Center dark theme
BG = 0x0A0F15
CARD = 0x0F161F
CARD2 = 0x16212D
LINE = 0x233243
LIME = 0xC2F25C
LIMEHI = 0xD6FF7A
BLUE = 0x5CB8FF
TEXT = 0xEEF3F8
MUTE = 0x8AA0B6
INK = 0x0C1704

FONTS = {
    "s4": str(ROOT / "fonts/FiraSans-400.ttf"),
    "s5": str(ROOT / "fonts/FiraSans-500.ttf"),
    "s6": str(ROOT / "fonts/FiraSans-600.ttf"),
    "s7": str(ROOT / "fonts/FiraSans-700.ttf"),
    "c4": str(ROOT / "fonts/FiraCode-400.ttf"),
    "c6": str(ROOT / "fonts/FiraCode-600.ttf"),
}

# ============================================================ easing and maths


def clamp(x, a=0.0, b=1.0):
    return a if x < a else b if x > b else x


def ramp(t, a, b):
    if b <= a:
        return 1.0 if t >= b else 0.0
    return clamp((t - a) / (b - a))


def ease(p):
    p = clamp(p)
    return p * p * p * (p * (p * 6 - 15) + 10)


def mix(a, b, p):
    return a + (b - a) * p


def eio(t, a, b):
    return ease(ramp(t, a, b))


def eout(t, a, b):
    p = ramp(t, a, b)
    return 1 - (1 - p) ** 3


def ein(t, a, b):
    return ramp(t, a, b) ** 3


def spring(t, k=260.0, c=14.0):
    """Damped spring from 0 to 1. Negative time stays at 0."""
    if t <= 0:
        return 0.0
    w0 = math.sqrt(k)
    z = c / (2 * math.sqrt(k))
    if z < 1:
        wd = w0 * math.sqrt(1 - z * z)
        return 1 - math.exp(-z * w0 * t) * (
            math.cos(wd * t) + (z / math.sqrt(1 - z * z)) * math.sin(wd * t)
        )
    return 1 - math.exp(-w0 * t) * (1 + w0 * t)


def bez(p0, ctrl, p1, p):
    u = 1 - p
    return (
        u * u * p0[0] + 2 * u * p * ctrl[0] + p * p * p1[0],
        u * u * p0[1] + 2 * u * p * ctrl[1] + p * p * p1[1],
    )


def h(i, k):
    x = math.sin(i * 127.1 + k * 311.7) * 43758.5453
    return x - math.floor(x)


def argb(rgb, a=1.0):
    return (int(round(clamp(a) * 255)) << 24) | (rgb & 0xFFFFFF)


def lerp_rgb(c1, c2, p):
    p = clamp(p)
    r = round(mix((c1 >> 16) & 255, (c2 >> 16) & 255, p))
    gg = round(mix((c1 >> 8) & 255, (c2 >> 8) & 255, p))
    b = round(mix(c1 & 255, c2 & 255, p))
    return (r << 16) | (gg << 8) | b


def commas(n):
    return f"{int(round(n)):,}"


# ============================================================ type


@lru_cache(maxsize=None)
def shaped(fk, text, tracking):
    return lt.shape(FONTS[fk], text, tracking=tracking)


@lru_cache(maxsize=None)
def place(fk, text, size, x, y, align, center_ink, tracking):
    return shaped(fk, text, tracking).place(size, x, y, align=align, center_ink=center_ink)


def text_width(fk, text, size, tracking=0.0):
    return shaped(fk, text, tracking).width(size)


def draw_text(c, fk, text, size, x, y, color, alpha=1.0, align=0.5, center_ink=True,
              tracking=0.0, dx=0.0, dy=0.0, extra=0.0):
    a = clamp(alpha) * (1 - clamp(extra)) if extra else clamp(alpha)
    if a <= 0.004:
        return
    p = place(fk, text, size, x, y, align, center_ink, tracking)
    paint = sk.Paint(AntiAlias=True, Color=argb(color, a))
    if dx or dy:
        c.save()
        c.translate(dx, dy)
        c.drawPath(p.path, paint)
        c.restore()
    else:
        c.drawPath(p.path, paint)


@lru_cache(maxsize=None)
def phrase_of(fk, text, size, x, y, groups, tracking, align):
    run = place(fk, text, size, x, y, align, True, tracking)
    return kt.Phrase(run, list(groups))


def draw_phrase(c, ph, t, starts, b, color, start_color=MUTE, half=2.4, offset=(0.0, 18.0),
                lead=4.0, move=12.0, exit_dy=-16.0, fin=0.45):
    a = starts[0]
    if t < a or t > b:
        return
    ex = eio(t, b - fin, b)
    al = 1.0 - ex
    if al <= 0.004:
        return
    fr = tuple(s * FPS for s in starts)
    c.save()
    c.translate(0, exit_dy * ex)
    for grp in ph.read(t * FPS, fr, half=half, offset=offset, balance=True, lead=lead, move=move):
        grp.draw(c, argb(color, al), start_color=argb(start_color, al))
    c.restore()


def draw_line(c, fk, text, size, x, y, color, t, a, b, tracking=0.0, hold_end=False,
              fin=0.45, fout=0.45, align=0.5, center_ink=True):
    if t < a or (not hold_end and t > b):
        return
    pin = eout(t, a, a + fin)
    ex = 0.0 if hold_end else eio(t, b - fout, b)
    al = pin * (1 - ex)
    if al <= 0.004:
        return
    dy = 14.0 * (1 - pin) + (-16.0 * ex)
    draw_text(c, fk, text, size, x, y, color, al, align=align, center_ink=center_ink,
              tracking=tracking, dy=dy)


# ============================================================ geometry data

HERO = (1000.0, 600.0)
GX0 = 190.0
GRID0 = (GX0, 330.0)
COLS, GAP = 42, 18
NDOTS = 1050
PARTNER = 41
GRID_ST = (GX0 + PARTNER * GAP, 330.0)
CB_POS = (560.0, 600.0)
ST_POS = (1360.0, 600.0)

DOTS = []
for _i in range(1, NDOTS):
    _fx = 150 + h(_i, 1) * 1620
    _fy = 250 + h(_i, 2) * 670
    _dx, _dy = _fx - HERO[0], _fy - HERO[1]
    _r = math.hypot(_dx, _dy)
    if _r < 46:
        _fx, _fy = HERO[0] + _dx / (_r or 1) * 46, HERO[1] + _dy / (_r or 1) * 46
    DOTS.append(
        {
            "i": _i,
            "fx": _fx,
            "fy": _fy,
            "gx": GX0 + (_i % COLS) * GAP,
            "gy": 330.0 + (_i // COLS) * GAP,
            "d": h(_i, 3),
            "rank": h(_i, 4) * 0.995,
            "tw": h(_i, 5) * 6.283,
        }
    )

PARTNER_D = next(d for d in DOTS if d["i"] == PARTNER)

CHIPS = [("Position \u00b7 CB", 21.8), ("Age \u00b7 U21", 22.6), ("Wonderkids", 23.4)]
CHIP_CUTS = ((21.8, 0.70), (22.6, 0.95), (23.4, 0.993))
CHIP_H, CHIP_PAD, CHIP_GAP = 46.0, 26.0, 18.0
_chip_w = [text_width("c4", t_, 28) + 2 * CHIP_PAD for t_, _ in CHIPS]
_chip_total = sum(_chip_w) + CHIP_GAP * (len(CHIPS) - 1)
CHIP_X = []
_cx = 960 - _chip_total / 2
for _w in _chip_w:
    CHIP_X.append(_cx)
    _cx += _w + CHIP_GAP
CHIP_Y = 248.0

CB_W = [0.92, 0.86, 0.80, 0.42, 0.30, 0.24]
ST_W = [0.26, 0.34, 0.48, 0.90, 0.86, 0.80]

PITCH = {"x": 150.0, "y": 270.0, "w": 820.0, "h": 540.0}
SLOTS = [
    (0.07, 0.50),
    (0.25, 0.14), (0.25, 0.38), (0.25, 0.62), (0.25, 0.86),
    (0.50, 0.25), (0.50, 0.50), (0.50, 0.75),
    (0.78, 0.20), (0.78, 0.50), (0.78, 0.80),
]
SLOT_POS = [(PITCH["x"] + sx * PITCH["w"], PITCH["y"] + sy * PITCH["h"]) for sx, sy in SLOTS]
LINKS = [
    (0, 2), (0, 3), (1, 2), (2, 3), (3, 4), (1, 5), (2, 6), (3, 6), (4, 7),
    (5, 6), (6, 7), (5, 8), (6, 9), (7, 10), (8, 9), (9, 10),
]
TRAINING = [
    ("Attacking \u2013 Tactical", 4.5),
    ("Attacking \u2013 Technical", 4.0),
    ("Defending \u2013 Tactical", 3.5),
    ("Defending \u2013 Technical", 4.0),
    ("Possession \u2013 Tactical", 3.0),
    ("Possession \u2013 Technical", 3.5),
    ("Goalkeeping \u2013 Overall", 1.5),
    ("Fitness \u2013 Overall", 2.5),
    ("Set Pieces \u2013 Overall", 4.5),
]
STAR = sk.Path()
for _k, (_sx, _sy) in enumerate(
    [(0, -11), (3.2, -3.6), (11, -3.4), (5, 1.6), (6.9, 9.4), (0, 5),
     (-6.9, 9.4), (-5, 1.6), (-11, -3.4), (-3.2, -3.6)]
):
    (STAR.moveTo if _k == 0 else STAR.lineTo)(_sx, _sy)
STAR.close()

HIDDEN = [("Consistency", 0.84, LIME), ("Important matches", 0.76, LIME), ("Injury proneness", 0.18, BLUE)]

# end card lockup
TILE = 200.0
SC = TILE / 60.0
WM_SIZE = 112.0
WM_TRACK = -0.012
WM_W = text_width("s7", "FMMetaScout", WM_SIZE, WM_TRACK)
LOCK_W = TILE + 44.0 + WM_W
X0 = 960.0 - LOCK_W / 2
Y0 = 330.0
LENS_END = (X0 + 25.0 * SC, Y0 + 25.0 * SC)

WATCH_W = text_width("c4", "watch", 28) + 36.0
AVG_LABEL_W = text_width("c4", "Average XI Meta", 28)

# ============================================================ skia helpers

STROKE = sk.Paint.kStroke_Style
ROUND = sk.Paint.kRound_Cap
ROUNDJ = sk.Paint.kRound_Join


def stroke_paint(color, width, alpha=1.0, cap=ROUND, join=ROUNDJ, dash=None, phase=0.0):
    p = sk.Paint(AntiAlias=True, Color=argb(color, alpha), Style=STROKE, StrokeWidth=width,
                 StrokeCap=cap, StrokeJoin=join)
    if dash:
        p.setPathEffect(sk.DashPathEffect.Make(list(dash), phase))
    return p


def fill_paint(color, alpha=1.0):
    return sk.Paint(AntiAlias=True, Color=argb(color, alpha))


def draw_lens(c, x, y, r, color, alpha=1.0, ticks=0.0, dot=True, handle=True, rot=0.0):
    """The logo's scout lens: ring, data dot and handle, from the 60-unit tile."""
    if alpha <= 0.004 or r <= 0.05:
        return
    s = r / 12.5
    c.save()
    c.translate(x, y)
    c.rotate(rot)
    c.scale(s, s)
    c.drawCircle(0, 0, 12.5, stroke_paint(color, 4.6, alpha))
    if handle:
        c.save()
        c.translate(9.5, 8.5)
        c.rotate(45)
        c.drawRoundRect(sk.Rect.MakeXYWH(0, 0, 16, 6.4), 3.2, 3.2, fill_paint(color, alpha))
        c.restore()
    if dot:
        c.drawCircle(0, 0, 4.6, fill_paint(color, alpha))
    if ticks > 0.004:
        tp = stroke_paint(color, 1.7, alpha * clamp(ticks), cap=sk.Paint.kButt_Cap)
        for ang in (0, 90, 180, 270):
            c.save()
            c.rotate(ang)
            c.drawLine(16.4, 0, 19.8, 0, tp)
            c.restore()
    c.restore()


def draw_star(c, x, y, scale, track_alpha, fill_frac, alpha):
    c.save()
    c.translate(x, y)
    c.scale(scale, scale)
    c.drawPath(STAR, fill_paint(CARD2, alpha * track_alpha))
    if fill_frac > 0.004:
        c.save()
        c.clipRect(sk.Rect.MakeLTRB(-12.0, -12.0, -12.0 + 24.0 * clamp(fill_frac), 12.0), True)
        c.drawPath(STAR, fill_paint(LIME, alpha))
        c.restore()
    c.restore()


# ============================================================ beat 1 and 2: field


def camera(t):
    o = eio(t, 0.5, 4.0)
    z = math.exp(mix(math.log(7.0), 0.0, o))
    cx = mix(HERO[0], 960.0, o)
    cy = mix(HERO[1], 540.0, o)
    return z, cx, cy


def hero_screen(t):
    z, cx, cy = camera(t)
    return (960.0 + (HERO[0] - cx) * z, 540.0 + (HERO[1] - cy) * z)


def field_pitch_alpha(t):
    a = 0.55 * eio(t, 1.2, 3.0) * (1 - eio(t, 12.0, 12.5))
    a += 0.55 * eio(t, 20.4, 21.2) * (1 - eio(t, 28.1, 28.5))
    return a


def draw_field_pitch(c, t):
    a = field_pitch_alpha(t)
    if a <= 0.004:
        return
    p = stroke_paint(LINE, 2.0, a)
    c.drawRoundRect(sk.Rect.MakeXYWH(130, 230, 1660, 710), 6, 6, p)
    c.drawLine(960, 230, 960, 940, p)
    c.drawCircle(960, 585, 105, p)
    c.drawRect(sk.Rect.MakeXYWH(130, 375, 200, 420), p)
    c.drawRect(sk.Rect.MakeXYWH(1590, 375, 200, 420), p)


def beat4_alpha(t, d):
    f4 = eio(t, 20.35 + 0.7 * d["d"], 20.95 + 0.7 * d["d"])
    if f4 <= 0:
        return 0.0
    thin = 1.0
    for at, thr in CHIP_CUTS:
        if d["rank"] < thr:
            thin *= 1 - eio(t, at, at + 0.35)
    out = 1 - eio(t, 24.0, 24.25)
    tw = 0.72 + 0.22 * math.sin(6.283 * 0.35 * t + d["tw"])
    return f4 * thin * out * tw


def draw_dots(c, t):
    for d in DOTS:
        if d["i"] == PARTNER:
            a = beat4_alpha(t, d)
            if a > 0.004:
                c.drawCircle(d["fx"], d["fy"], 2.8, fill_paint(BLUE, a))
            continue
        tw = 0.72 + 0.22 * math.sin(6.283 * 0.35 * t + d["tw"])
        f_in = eio(t, 0.8 + 0.9 * d["d"], 1.5 + 0.9 * d["d"])
        stream = eio(t, 5.55 + 1.0 * d["d"], 6.25 + 1.0 * d["d"])
        gridfade = 1 - eio(t, 12.0, 12.45)
        a1 = f_in * (1 - stream) * tw
        a2 = stream * gridfade * (0.82 + 0.08 * math.sin(6.283 * 0.5 * t + d["tw"]))
        a4 = beat4_alpha(t, d)
        alpha = a1 + a2 + a4
        if alpha <= 0.004:
            continue
        if t >= 20.0:
            x, y, r = d["fx"], d["fy"], 2.8
        elif stream <= 0:
            x, y, r = d["fx"], d["fy"], 2.8
        elif stream >= 1:
            x, y, r = d["gx"], d["gy"], 3.2
        else:
            mx, my = (d["fx"] + d["gx"]) / 2, (d["fy"] + d["gy"]) / 2
            dx, dy = d["gx"] - d["fx"], d["gy"] - d["fy"]
            L = math.hypot(dx, dy) or 1.0
            bend = 0.16 * L * (1 if d["tw"] > 3.1416 else -1)
            ctrl = (mx - dy / L * bend, my + dx / L * bend)
            x, y = bez((d["fx"], d["fy"]), ctrl, (d["gx"], d["gy"]), stream)
            r = mix(2.8, 3.2, stream)
        c.drawCircle(x, y, r, fill_paint(BLUE, alpha))


def hero_pos(t):
    if t < 5.55:
        return HERO
    if t < 6.25:
        return bez(HERO, (560.0, 360.0), GRID0, eio(t, 5.55, 6.25))
    if t < 13.2:
        return GRID0
    if t < 14.4:
        return bez(GRID0, (320.0, 560.0), CB_POS, eio(t, 13.2, 14.4))
    if t < 20.0:
        return CB_POS
    if t < 21.2:
        return bez(CB_POS, (780.0, 470.0), HERO, eio(t, 20.0, 21.2))
    return HERO


def draw_hero(c, t):
    if t > 24.35:
        return
    x, y = hero_pos(t)
    a = 1 - eio(t, 24.15, 24.35)
    r = 5.6 + 1.0 * math.sin(6.283 * t / 1.5)
    if t >= 14.4:
        # landing ripple at the centre-back zone
        rp = ramp(t, 14.4, 15.05)
        if 0 < rp < 1:
            c.drawCircle(x, y, mix(8, 40, eout(t, 14.4, 15.05)),
                         stroke_paint(LIME, 2.5, 0.6 * (1 - rp) * a))
        c.drawCircle(x, y, r, fill_paint(LIMEHI, a))
        c.drawCircle(x, y, r * 1.9, fill_paint(LIME, 0.20 * a))
        c.drawCircle(x, y, r * 3.4, fill_paint(LIME, 0.09 * a))
    else:
        c.drawCircle(x, y, r * 3.4, fill_paint(LIME, 0.09 * a))
        c.drawCircle(x, y, r * 1.9, fill_paint(LIME, 0.20 * a))
        c.drawCircle(x, y, r, fill_paint(LIMEHI, a))


def partner_pos(t):
    d = PARTNER_D
    if t < 5.55:
        return (d["fx"], d["fy"])
    if t < 6.25 + 1.0 * d["d"]:
        stream = eio(t, 5.55 + 1.0 * d["d"], 6.25 + 1.0 * d["d"])
        mx, my = (d["fx"] + GRID_ST[0]) / 2, (d["fy"] + GRID_ST[1]) / 2
        dx, dy = GRID_ST[0] - d["fx"], GRID_ST[1] - d["fy"]
        L = math.hypot(dx, dy) or 1.0
        bend = 0.16 * L * (1 if d["tw"] > 3.1416 else -1)
        return bez((d["fx"], d["fy"]), (mx - dy / L * bend, my + dx / L * bend), GRID_ST, stream)
    if t < 13.3:
        return GRID_ST
    if t < 14.5:
        return bez(GRID_ST, (1120.0, 380.0), ST_POS, eio(t, 13.3, 14.5))
    return ST_POS


def draw_partner(c, t):
    d = PARTNER_D
    if t >= 20.4:
        return
    if t < 5.55 + 1.0 * d["d"]:
        f_in = eio(t, 0.8 + 0.9 * d["d"], 1.5 + 0.9 * d["d"])
        a = f_in * (0.72 + 0.22 * math.sin(6.283 * 0.35 * t + d["tw"]))
        r = 2.8
    else:
        stream = eio(t, 5.55 + 1.0 * d["d"], 6.25 + 1.0 * d["d"])
        a = stream * (1 - eio(t, 20.0, 20.4))
        r = mix(3.2, 7.0, eio(t, 13.3, 14.5))
    if a <= 0.004:
        return
    x, y = partner_pos(t)
    if t >= 14.4:
        rp = ramp(t, 14.5, 15.15)
        if 0 < rp < 1:
            c.drawCircle(x, y, mix(8, 36, eout(t, 14.5, 15.15)),
                         stroke_paint(BLUE, 2.5, 0.55 * (1 - rp) * a))
        c.drawCircle(x, y, r * 1.8, fill_paint(BLUE, 0.18 * a))
    c.drawCircle(x, y, r, fill_paint(BLUE if t > 6.3 else BLUE, a))


def draw_lens_layer(c, t):
    # the scout's lens: enters, glides, slows, locks, presses, pulses, leaves
    if t < 1.6 or t > 6.15:
        return
    target = hero_screen(min(t, 3.6)) if t < 3.6 else hero_screen(3.6)
    p = eio(t, 1.6, 3.6)
    x, y = bez((380.0, 900.0), (640.0, 200.0), target, p)
    press_in = eout(t, 5.15, 5.28)
    press_out = eio(t, 5.30, 5.52)
    s = 1 - 0.14 * press_in * (1 - press_out)
    r = 44.0 * s
    a = eout(t, 1.6, 2.0) * (1 - eio(t, 5.75, 6.15))
    ticks = eout(t, 3.6, 3.95)
    # lock pulse
    if t >= 3.55:
        lp = ramp(t, 3.55, 3.95)
        if 0 < lp < 1:
            c.drawCircle(x, y, mix(r, r * 1.5, eout(t, 3.55, 3.95)),
                         stroke_paint(LIME, 2.5, 0.55 * (1 - lp) * a))
    draw_lens(c, x, y, r, LIME, a, ticks=ticks)
    # press pulses
    for at in (5.28, 5.38):
        rp = ramp(t, at, at + 0.95)
        if 0 < rp < 1:
            c.drawCircle(HERO[0], HERO[1], mix(44, 1150, eout(t, at, at + 0.95)),
                         stroke_paint(LIME, mix(5.0, 1.2, rp), 0.85 * (1 - rp)))


# ============================================================ beat 2: export card


def draw_export_card(c, t):
    if t < 5.85 or t > 12.4:
        return
    a = eout(t, 5.9, 6.4) * (1 - eio(t, 11.85, 12.35))
    if a <= 0.004:
        return
    dx = mix(50.0, 0.0, eout(t, 5.9, 6.5))
    dy = mix(0.0, -30.0, eio(t, 11.85, 12.35))
    c.save()
    c.translate(dx, dy)
    # panel
    c.drawRoundRect(sk.Rect.MakeXYWH(1030, 290, 700, 500), 18, 18, fill_paint(CARD, a))
    c.drawRoundRect(sk.Rect.MakeXYWH(1030, 290, 700, 500), 18, 18, stroke_paint(LINE, 1.5, a))
    # progress ring
    p = eio(t, 6.0, 9.3)
    cx, cy, r = 1205.0, 540.0, 112.0
    c.drawCircle(cx, cy, r, stroke_paint(CARD2, 16.0, a))
    if p > 0.001:
        c.drawArc(sk.Rect.MakeLTRB(cx - r, cy - r, cx + r, cy + r), -90.0, 360.0 * p, False,
                  stroke_paint(LIME, 16.0, a))
    if t < 9.3:
        draw_text(c, "c6", f"{7.0 * p:.1f} s", 40, cx, cy - 2, TEXT, a)
    else:
        pop = 1 + 0.10 * math.sin(math.pi * ramp(t, 9.3, 9.55))
        c.save()
        c.translate(cx, cy)
        c.scale(pop, pop)
        c.translate(-cx, -cy)
        draw_text(c, "c6", "~7 seconds", 30, cx, cy - 2, LIME, a)
        c.restore()
    # counters
    px = 1360.0
    draw_text(c, "c4", "READING FM27", 28, px, 392, MUTE, a, align=0.0)
    draw_text(c, "c6", commas(256000 * p), 54, px, 452, TEXT, a, align=0.0)
    draw_text(c, "s4", "players", 30, px, 504, MUTE, a, align=0.0)
    draw_text(c, "c6", commas(67000 * p), 54, px, 582, TEXT, a, align=0.0)
    draw_text(c, "s4", "staff", 30, px, 634, MUTE, a, align=0.0)
    c.restore()


# ============================================================ beat 3: positional meta


def meta_zone(c, t, cx, label, weights, meta, pa, start, al):
    oz = eout(t, start, start + 0.45) * al
    if oz <= 0.004:
        return
    cy, r = 600.0, 108.0
    c.drawCircle(cx, cy, r, fill_paint(LIME, 0.06 * oz))
    c.drawCircle(cx, cy, r, stroke_paint(LIME, 3.0, 0.9 * oz, dash=(9.0, 9.0), phase=-(t * 22) % 18))
    tp = stroke_paint(LIME, 2.4, 0.9 * oz, cap=sk.Paint.kButt_Cap)
    for ang in (0, 90, 180, 270):
        c.save()
        c.translate(cx, cy)
        c.rotate(ang)
        c.drawLine(r + 9, 0, r + 20, 0, tp)
        c.restore()
    # weights
    draw_text(c, "c4", f"{label} weights", 28, cx - 150, 352, MUTE, oz, align=0.0)
    grow = eout(t, start + 0.25, start + 1.25)
    bp = fill_paint(BLUE, 0.92 * oz)
    for k, w_ in enumerate(weights):
        hh = w_ * 86 * grow
        if hh > 0.5:
            c.drawRoundRect(sk.Rect.MakeXYWH(cx - 84 + k * 30, 470 - hh, 18, hh), 3, 3, bp)
    # meta bars
    draw_text(c, "c4", "Meta", 28, cx - 150, 742, LIME, oz, align=0.0)
    draw_text(c, "c4", "PA Meta", 28, cx - 150, 806, BLUE, oz, align=0.0)
    for k, (val, col, d0) in enumerate(
        ((meta, LIME, 0.45), (pa, BLUE, 0.85))
    ):
        y = 770 + k * 64
        c.drawRoundRect(sk.Rect.MakeXYWH(cx - 150, y, 300, 14), 7, 7, fill_paint(CARD2, oz))
        fw = 300 * val * eout(t, start + d0, start + d0 + 1.3)
        if fw > 0.5:
            c.drawRoundRect(sk.Rect.MakeXYWH(cx - 150, y, fw, 14), 7, 7, fill_paint(col, oz))


def draw_meta(c, t):
    if t < 12.15 or t > 20.62:
        return
    fold = eio(t, 19.8, 20.6)
    rise = eout(t, 12.2, 13.2)
    base = eio(t, 12.2, 12.9) * (1 - fold)
    if base <= 0.004:
        return
    c.save()
    c.translate(0, 70.0 * (1 - rise))
    c.translate(960, 570)
    c.scale(1, max(1 - fold, 0.0001))
    c.translate(-960, -570)
    # pitch
    c.drawRoundRect(sk.Rect.MakeXYWH(190, 240, 1540, 660), 10, 10, fill_paint(CARD, 0.55 * base))
    lp = stroke_paint(LINE, 2.5, base)
    c.drawRoundRect(sk.Rect.MakeXYWH(190, 240, 1540, 660), 10, 10, lp)
    c.drawLine(960, 240, 960, 900, lp)
    c.drawCircle(960, 570, 95, lp)
    c.drawRect(sk.Rect.MakeXYWH(190, 390, 190, 360), lp)
    c.drawRect(sk.Rect.MakeXYWH(1540, 390, 190, 360), lp)
    meta_zone(c, t, CB_POS[0], "CB", CB_W, 0.78, 0.90, 14.05, base)
    meta_zone(c, t, ST_POS[0], "ST", ST_W, 0.72, 0.84, 14.20, base)
    c.restore()


# ============================================================ beat 4: chips and player card


def draw_chips(c, t):
    if t < 21.7 or t > 28.4:
        return
    ex = eio(t, 27.9, 28.35)
    for (text, at), w, x in zip(CHIPS, _chip_w, CHIP_X):
        if t < at:
            continue
        a = clamp(ramp(t, at, at + 0.2)) * (1 - ex)
        if a <= 0.004:
            continue
        s = mix(1.35, 1.0, clamp(spring(t - at, 300.0, 16.0))) * mix(1.0, 1.05, ex)
        c.save()
        c.translate(x + w / 2, CHIP_Y - 24.0 * ex)
        c.scale(s, s)
        c.translate(-(x + w / 2), -CHIP_Y)
        c.drawRoundRect(sk.Rect.MakeXYWH(x, CHIP_Y - CHIP_H / 2, w, CHIP_H), CHIP_H / 2, CHIP_H / 2,
                        fill_paint(CARD2, a))
        c.drawRoundRect(sk.Rect.MakeXYWH(x, CHIP_Y - CHIP_H / 2, w, CHIP_H), CHIP_H / 2, CHIP_H / 2,
                        stroke_paint(LIME, 2.0, a))
        draw_text(c, "c4", text, 28, x + w / 2, CHIP_Y - 1, TEXT, a)
        c.restore()


def draw_player_card(c, t):
    if t < 24.28 or t > 28.42:
        return
    ex = eio(t, 27.9, 28.4)
    a = ramp(t, 24.3, 24.55) * (1 - ex)
    if a <= 0.004:
        return
    s = clamp(spring(t - 24.3, 220.0, 14.0), 0.0, 1.3) * mix(1.0, 0.85, ex)
    if s <= 0.005:
        return
    c.save()
    c.translate(960, 580)
    c.scale(s, s)
    c.translate(-960, -580)
    # soft shadow + panel
    shp = sk.Paint(AntiAlias=True, Color=argb(0x000000, 0.5 * a))
    shp.setMaskFilter(sk.MaskFilter.MakeBlur(sk.kNormal_BlurStyle, 28))
    c.drawRoundRect(sk.Rect.MakeXYWH(580, 366, 760, 460), 20, 20, shp)
    c.drawRoundRect(sk.Rect.MakeXYWH(580, 350, 760, 460), 20, 20, fill_paint(CARD, a))
    c.drawRoundRect(sk.Rect.MakeXYWH(580, 350, 760, 460), 20, 20, stroke_paint(LINE, 1.5, a))
    # header
    c.drawCircle(627, 398, 9, fill_paint(LIMEHI, a))
    draw_text(c, "s6", "Centre-back \u00b7 19", 32, 648, 398, TEXT, a, align=0.0)
    # watch pill
    wp = eout(t, 26.4, 26.7)
    if wp > 0.004:
        ws = mix(1.4, 1.0, wp)
        c.save()
        c.translate(1304 - WATCH_W / 2, 398)
        c.scale(ws, ws)
        c.translate(-(1304 - WATCH_W / 2), -398)
        c.drawRoundRect(sk.Rect.MakeXYWH(1304 - WATCH_W, 377, WATCH_W, 42), 21, 21,
                        stroke_paint(LIME, 2.0, a * wp))
        draw_text(c, "c4", "watch", 28, 1304 - WATCH_W / 2, 397, LIME, a * wp)
        c.restore()
    # CA / PA
    cnt = eout(t, 24.7, 25.8)
    draw_text(c, "c4", "CA", 28, 616, 478, MUTE, a, align=0.0)
    draw_text(c, "c6", str(round(131 * cnt)), 64, 668, 482, TEXT, a, align=0.0)
    draw_text(c, "c4", "PA", 28, 884, 478, MUTE, a, align=0.0)
    draw_text(c, "c6", str(round(172 * cnt)), 64, 936, 482, LIME, a, align=0.0)
    # growth
    draw_text(c, "c4", "GROWTH", 26, 616, 566, MUTE, a, align=0.0)
    c.drawRoundRect(sk.Rect.MakeXYWH(616, 590, 320, 170), 10, 10, fill_paint(CARD2, a))
    cp = eio(t, 25.1, 26.5)
    if cp > 0.002:
        path = sk.Path()
        path.moveTo(632, 744)
        path.cubicTo(700, 736, 716, 700, 760, 668)
        path.cubicTo(804, 636, 846, 620, 920, 612)
        pm = sk.PathMeasure(path, False)
        Ln = pm.getLength()
        dst = sk.Path()
        if pm.getSegment(0, Ln * cp, dst, True):
            c.drawPath(dst, stroke_paint(LIME, 5.0, a))
        pos, _ = pm.getPosTan(Ln * cp)
        c.drawCircle(pos.x(), pos.y(), 6.5, fill_paint(LIMEHI, a))
    # hidden attributes
    draw_text(c, "c4", "HIDDEN", 26, 980, 566, MUTE, a, align=0.0)
    reveal = eout(t, 25.7, 26.6)
    for k, (name, val, col) in enumerate(HIDDEN):
        y = 600 + k * 56
        draw_text(c, "s4", name, 26, 980, y + 22, TEXT, a, align=0.0)
        c.drawRoundRect(sk.Rect.MakeXYWH(980, y + 42, 324, 10), 5, 5, fill_paint(CARD2, a))
        fw = 324 * val * reveal
        if fw > 0.5:
            c.drawRoundRect(sk.Rect.MakeXYWH(980, y + 42, fw, 10), 5, 5, fill_paint(col, a))
    c.restore()


# ============================================================ beat 5: the XI and the staff


def draw_squad(c, t):
    if t < 28.15 or t > 34.55:
        return
    enter = eout(t, 28.2, 28.7)
    ex = eio(t, 33.9, 34.5)
    a = enter * (1 - ex)
    if a <= 0.004:
        return
    c.save()
    c.translate(0, 40.0 * (1 - enter) + 24.0 * ex)
    # pitch
    px, py, pw, ph = PITCH["x"], PITCH["y"], PITCH["w"], PITCH["h"]
    c.drawRoundRect(sk.Rect.MakeXYWH(px, py, pw, ph), 10, 10, fill_paint(CARD, a))
    lp = stroke_paint(LINE, 2.5, a)
    c.drawRoundRect(sk.Rect.MakeXYWH(px, py, pw, ph), 10, 10, lp)
    c.drawLine(560, py, 560, py + ph, lp)
    c.drawCircle(560, 540, 65, lp)
    c.drawRect(sk.Rect.MakeXYWH(px, 390, 150, 300), lp)
    c.drawRect(sk.Rect.MakeXYWH(820, 390, 150, 300), lp)
    # passing links draw on
    for k, (ia, ib) in enumerate(LINKS):
        p = eio(t, 29.6 + k * 0.025, 30.3 + k * 0.025)
        if p <= 0.002:
            continue
        (ax, ay), (bx, by) = SLOT_POS[ia], SLOT_POS[ib]
        c.drawLine(ax, ay, mix(ax, bx, p), mix(ay, by, p), stroke_paint(LIME, 2.0, 0.45 * a))
    # players pop in
    for i, (sx, sy) in enumerate(SLOT_POS):
        sp = spring(t - (28.6 + i * 0.11), 260.0, 15.0)
        if sp <= 0.01:
            continue
        s = clamp(sp, 0.0, 1.3)
        c.save()
        c.translate(sx, sy)
        c.scale(s, s)
        c.drawCircle(0, 0, 26, fill_paint(LIME, 0.14 * a))
        c.drawCircle(0, 0, 14, fill_paint(LIMEHI if i == 2 else LIME, a))
        c.restore()
    # average XI meta
    draw_text(c, "c4", "Average XI Meta", 28, 150, 850, MUTE, a, align=0.0)
    draw_text(c, "c6", f"{14.91 * eout(t, 29.4, 31.2):.2f}", 44, 150 + AVG_LABEL_W + 18, 850, LIME, a,
              align=0.0)
    # staff panel
    c.drawRoundRect(sk.Rect.MakeXYWH(1080, 270, 700, 540), 14, 14, fill_paint(CARD, a))
    c.drawRoundRect(sk.Rect.MakeXYWH(1080, 270, 700, 540), 14, 14, stroke_paint(LINE, 1.5, a))
    for r, (name, val) in enumerate(TRAINING):
        y = 312 + r * 55
        draw_text(c, "s4", name, 26, 1112, y, TEXT, a, align=0.0)
        prog = ramp(t, 30.4 + r * 0.14, 31.4 + r * 0.14) * val
        for k in range(5):
            frac = clamp(prog - k)
            draw_star(c, 1520 + k * 46, y, 1.08, 1.0, frac, a)
    c.restore()


# ============================================================ beat 6: end card


def draw_tile(c, s):
    """The logo tile: gradient square, pitch markings. Drawn in tile units."""
    if s <= 0.005:
        return
    c.save()
    c.translate(LENS_END[0], LENS_END[1])
    c.scale(s, s)
    c.translate(-LENS_END[0], -LENS_END[1])
    c.save()
    c.translate(X0, Y0)
    c.scale(SC, SC)
    shader = sk.GradientShader.MakeLinear(
        [sk.Point(2, 2), sk.Point(64, 64)],
        [0xFFD6FF7A, 0xFFA6E84F, 0xFF2FBF8F],
        [0.0, 0.55, 1.0],
    )
    c.drawRoundRect(sk.Rect.MakeXYWH(2, 2, 60, 60), 16, 16,
                    sk.Paint(AntiAlias=True, Shader=shader))
    c.save()
    c.clipRRect(sk.RRect.MakeRectXY(sk.Rect.MakeXYWH(2, 2, 60, 60), 16, 16), True)
    lp = stroke_paint(INK, 1.5, 0.16, cap=sk.Paint.kButt_Cap)
    c.drawLine(2, 32, 62, 32, lp)
    c.drawCircle(32, 32, 10, lp)
    c.drawRect(sk.Rect.MakeXYWH(20, 2, 24, 12), lp)
    c.drawRect(sk.Rect.MakeXYWH(20, 50, 24, 12), lp)
    c.restore()
    c.restore()
    c.restore()


def draw_end(c, t):
    if t < 34.6:
        return
    # soft glow behind the lockup
    glow = eio(t, 35.3, 36.4) * (1 - eio(t, 38.6, 39.6))
    if glow > 0.004:
        sh = sk.GradientShader.MakeRadial(
            sk.Point(960, 440), 620, [argb(LIME, 0.10 * glow), argb(LIME, 0.0)]
        )
        c.drawRect(sk.Rect.MakeXYWH(0, 0, W, H), sk.Paint(Shader=sh))
    # lens arrives from below, slows into the logo's lens
    p = eio(t, 34.7, 35.6)
    x, y = bez((960.0, 1180.0), (960.0, 700.0), LENS_END, p)
    alpha = eout(t, 34.7, 35.0)
    tile_s = clamp(spring(t - 35.6, 200.0, 15.0), 0.0, 1.25)
    if t >= 35.6:
        x, y = LENS_END
        # ring pulse when the tile lands
        rp = ramp(t, 35.6, 36.35)
        if 0 < rp < 1:
            c.drawCircle(LENS_END[0], LENS_END[1], mix(60, 300, eout(t, 35.6, 36.35)),
                         stroke_paint(LIME, mix(4.0, 1.0, rp), 0.5 * (1 - rp)))
    draw_tile(c, tile_s)
    # the standalone lens becomes the tile's ink lens
    col = lerp_rgb(LIME, INK, ramp(t, 35.66, 35.98))
    lens_scale = tile_s if t >= 35.6 else 1.0
    draw_lens(c, x, y, 12.5 * SC * clamp(lens_scale, 0.0, 1.25), col, alpha)
    # wordmark
    wa = eout(t, 36.3, 37.0)
    if wa > 0.004:
        draw_text(c, "s7", "FMMetaScout", WM_SIZE, X0 + TILE + 44, 430, TEXT, wa, align=0.0,
                  dx=mix(-30.0, 0.0, wa), tracking=WM_TRACK)
    # link and licence
    draw_line(c, "c6", "github.com/Friel37/FMMetaScout", 42, 960, 652, LIME, t, 37.0, SECONDS,
              hold_end=True)
    draw_line(c, "s4", "Free \u00b7 MIT \u00b7 Windows x64", 34, 960, 720, MUTE, t, 37.4, SECONDS,
              hold_end=True)


# ============================================================ words


def draw_words(c, t):
    # beat 1: the question
    q = phrase_of("s5", "Who's the best centre-back in your save?", 72, 960, 150,
                  ("Who's the best", "centre-back in your save?"), -0.012, 0.5)
    if 1.2 <= t <= 5.45:
        draw_phrase(c, q, t, [1.25, 1.45], 5.45, TEXT, start_color=MUTE)
    # beat 2
    click = phrase_of("s5", "One click. FM27 stays open.", 72, 960, 150,
                      ("One click.", "FM27 stays open."), -0.012, 0.5)
    if 5.5 <= t <= 9.35:
        draw_phrase(c, click, t, [5.55, 6.85], 9.35, TEXT, start_color=MUTE)
    draw_line(c, "c6", "256,000 players \u00b7 67,000 staff \u00b7 ~7 seconds", 54, 960, 150, LIME,
              t, 9.15, 12.55)
    draw_line(c, "s4", "Local. Read-only. Your data stays on your PC.", 34, 960, 950, MUTE,
              t, 9.35, 12.75)
    # beat 3
    scored = phrase_of("s5", "Scored for the job, not one average.", 72, 960, 150,
                       ("Scored for the job,", "not one average."), -0.012, 0.5)
    if 12.45 <= t <= 16.75:
        draw_phrase(c, scored, t, [12.5, 13.35], 16.75, TEXT, start_color=MUTE)
    draw_line(c, "s5", "Positional Meta \u00b7 PA Meta", 72, 960, 150, LIME, t, 16.4, 20.35,
              tracking=-0.012)
    # beat 4
    draw_line(c, "s5", "Real CA/PA \u00b7 Hidden attributes \u00b7 Growth over time", 68, 960, 150,
              TEXT, t, 24.8, 28.35, tracking=-0.012)
    # beat 5
    draw_line(c, "s5", "Find the best XI", 54, 560, 180, TEXT, t, 28.6, 34.3, tracking=-0.01)
    draw_line(c, "s5", "Staff training stars", 54, 1430, 180, LIME, t, 30.3, 34.3, tracking=-0.01)


# ============================================================ scene

_surface = None


def scene(t, i):
    global _surface
    if _surface is None:
        _surface = sk.Surface(W, H)
    c = _surface.getCanvas()
    c.clear(argb(BG))

    # world: field lines and crowd, under the pulling camera
    z, cx, cy = camera(t)
    if t < 28.6:
        c.save()
        c.translate(W / 2, H / 2)
        c.scale(z, z)
        c.translate(-cx, -cy)
        draw_field_pitch(c, t)
        draw_dots(c, t)
        c.restore()

    # beat 3 pitch
    draw_meta(c, t)

    # the hero dot and its partner, above the pitch
    if t < 28.6:
        c.save()
        c.translate(W / 2, H / 2)
        c.scale(z, z)
        c.translate(-cx, -cy)
        draw_hero(c, t)
        draw_partner(c, t)
        c.restore()

    # lens, card, chips, squad, end card
    draw_lens_layer(c, t)
    draw_export_card(c, t)
    draw_chips(c, t)
    draw_player_card(c, t)
    draw_squad(c, t)
    draw_end(c, t)

    # words on top
    draw_words(c, t)

    return g.rgb(_surface.makeImageSnapshot())


# ============================================================ CLI


def sheet(times, out, cols=4, tw=480):
    from PIL import Image

    th = round(tw * H / W)
    rows = math.ceil(len(times) / cols)
    sheet_img = Image.new("RGB", (cols * (tw + 4), rows * (th + 4)), (40, 48, 60))
    for k, t in enumerate(times):
        frame = scene(t, int(round(t * FPS)))
        im = Image.fromarray(frame).resize((tw, th), Image.LANCZOS)
        sheet_img.paste(im, (2 + (k % cols) * (tw + 4), 2 + (k // cols) * (th + 4)))
    out.parent.mkdir(parents=True, exist_ok=True)
    sheet_img.save(out)
    print("sheet", out)


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--still", nargs=2, metavar=("T", "PNG"))
    ap.add_argument("--sheet", nargs="+", metavar="PNG T...")
    ap.add_argument("--proof", nargs=3, metavar=("MP4", "START", "STOP"))
    ap.add_argument("--render", metavar="MP4")
    ap.add_argument("--finish", nargs=2, metavar=("PICTURE", "OUT"))
    ap.add_argument("--samples", type=int, default=2)
    ap.add_argument("--crf", type=int, default=15)
    args = ap.parse_args()

    if args.still:
        t = float(args.still[0])
        frame = scene(t, int(round(t * FPS)))
        Path(args.still[1]).parent.mkdir(parents=True, exist_ok=True)
        sk.Image.fromarray(frame).save(args.still[1], sk.kPNG) if False else None
        from PIL import Image

        Image.fromarray(frame).save(args.still[1])
        print("still", args.still[1], "frame", round(t * FPS))
    elif args.sheet:
        out = Path(args.sheet[0])
        times = [float(x) for x in args.sheet[1:]]
        sheet(times, out)
    elif args.proof:
        out, a, b = args.proof
        stage.render(scene, out, SECONDS, fps=FPS, samples=args.samples, crf=args.crf,
                     start=int(a), stop=int(b))
        print("proof", out)
    elif args.render:
        stage.render(scene, args.render, SECONDS, fps=FPS, samples=args.samples, crf=args.crf)
        print("rendered", args.render)
    elif args.finish:
        picture, out = args.finish
        bed_path = ROOT / "work/score.wav"
        import wave

        with wave.open(str(bed_path), "rb") as w:
            raw = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float32) / 32768.0
        bed = raw.reshape(-1, w.getnchannels())
        res = stage.finish(picture, out, SECONDS, FPS, bed=bed, fade=0.6, lufs=-14.5)
        print("finished", out, res)
    else:
        ap.print_help()


if __name__ == "__main__":
    main()
