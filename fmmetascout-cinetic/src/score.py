"""Original score for "The whole save, in seven seconds." — synthesized in code (NumPy).

A low pulsing pad, a soft scanner tick on the count-up, a lift at Best XI and a
resolve on the end card. Stereo, 48 kHz, exactly 40 s. No samples, no voice.

    python score.py ../work/score.wav
"""

import sys
import wave
from pathlib import Path

import numpy as np
from scipy.signal import butter, fftconvolve, sosfilt

RATE = 48000
SECONDS = 40
N = RATE * SECONDS
rng = np.random.default_rng(20261231)

TICKS = 2290  # main grid, 60 fps


def hz(note: float) -> float:
    return 440.0 * 2 ** ((note - 69) / 12)


def env(tau, attack, release, total):
    """Smooth rise, slow release, zero outside [0, total]."""
    a = np.clip(tau / max(attack, 1e-6), 0, 1)
    r = np.clip((total - tau) / max(release, 1e-6), 0, 1)
    return (a * a * (3 - 2 * a)) * (r * r * (3 - 2 * r))


class Bus:
    def __init__(self):
        self.l = np.zeros(N, dtype=np.float64)
        self.r = np.zeros(N, dtype=np.float64)

    def add(self, t0, mono, gain=1.0, pan=0.0):
        i = int(round(t0 * RATE))
        if i >= N:
            return
        m = min(len(mono), N - i)
        if m <= 0:
            return
        a = np.cos((pan + 1) * np.pi / 4)
        b = np.sin((pan + 1) * np.pi / 4)
        self.l[i : i + m] += mono[:m] * gain * a * 1.4142
        self.r[i : i + m] += mono[:m] * gain * b * 1.4142

    def stereo(self):
        return np.stack([self.l, self.r], axis=1)


def reverb(stereo, decay=0.55, length=2.4, mix=0.3):
    out = stereo.copy()
    n = int(length * RATE)
    tau = np.arange(n) / RATE
    for ch in range(2):
        ir = rng.standard_normal(n) * np.exp(-tau / decay)
        sos = butter(2, 5200, "low", fs=RATE, output="sos")
        ir = sosfilt(sos, ir)
        ir[: int(0.012 * RATE)] = 0
        ir /= np.sqrt(np.sum(ir**2)) + 1e-12
        wet = fftconvolve(stereo[:, ch], ir)[: len(stereo)]
        out[:, ch] += mix * wet
    return out


def pad(notes, t0, dur, gain=0.11, brightness=1.0):
    """Warm detuned pad; slower attack, long tail."""
    bus = Bus()
    total = dur + 2.4
    tau = np.arange(int(total * RATE)) / RATE
    e = env(tau, 1.5, 2.4, total)
    lfo = 1 + 0.10 * np.sin(2 * np.pi * 0.11 * tau + t0)
    for n in notes:
        f = hz(n)
        for det, pan in ((-0.0016, -0.45), (0.0016, 0.45)):
            ph = rng.uniform(0, 2 * np.pi)
            sig = (
                np.sin(2 * np.pi * f * (1 + det) * tau + ph)
                + 0.30 * brightness * np.sin(2 * np.pi * 2 * f * (1 + det) * tau + ph * 1.7)
                + 0.10 * brightness * np.sin(2 * np.pi * 3 * f * (1 + det) * tau + ph * 0.6)
            )
            bus.add(t0, sig * e * lfo, gain / (1 + 0.5 * len(notes)) * 0.7, pan)
    return bus


def bell(freq, dur=0.9, gain=0.12, bright=0.35, pan=0.0):
    tau = np.arange(int(dur * RATE)) / RATE
    e = np.exp(-tau / (dur * 0.28)) * np.clip(tau / 0.004, 0, 1)
    sig = (
        np.sin(2 * np.pi * freq * tau)
        + bright * np.sin(2 * np.pi * 2.01 * freq * tau) * np.exp(-tau / (dur * 0.15))
        + bright * 0.5 * np.sin(2 * np.pi * 3.02 * freq * tau) * np.exp(-tau / (dur * 0.08))
    )
    return sig * e * gain, pan


def tick(freq, dur=0.09, gain=0.16, pan=0.0):
    tau = np.arange(int(dur * RATE)) / RATE
    e = np.exp(-tau / 0.018) * np.clip(tau / 0.0015, 0, 1)
    sig = np.sin(2 * np.pi * freq * tau) + 0.35 * np.sin(2 * np.pi * 2 * freq * tau)
    return sig * e * gain, pan


def thump(f0, f1, dur=0.42, gain=0.55, pan=0.0):
    tau = np.arange(int(dur * RATE)) / RATE
    f = f1 + (f0 - f1) * np.exp(-tau / 0.045)
    ph = 2 * np.pi * np.cumsum(f) / RATE
    e = np.exp(-tau / (dur * 0.26)) * np.clip(tau / 0.003, 0, 1)
    click = rng.standard_normal(len(tau)) * np.exp(-tau / 0.004) * 0.25
    return (np.sin(ph) + click) * e * gain, pan


def hat(gain=0.05):
    dur = 0.08
    tau = np.arange(int(dur * RATE)) / RATE
    noise = rng.standard_normal(len(tau))
    noise = np.diff(noise, prepend=0.0)
    e = np.exp(-tau / 0.018) * np.clip(tau / 0.001, 0, 1)
    return noise * e * gain * 0.45, 0.0


def sweep_noise(t0, dur, gain=0.08, f_start=300, f_end=2400):
    """Soft air sweep for the camera pull-back and the lens landing."""
    n = int(dur * RATE)
    tau = np.arange(n) / RATE
    noise = rng.standard_normal(n)
    out = np.zeros(n)
    # crude band sweep with a few crossfaded filters
    bands = 12
    for b in range(bands):
        f = f_start * (f_end / f_start) ** (b / (bands - 1))
        sos = butter(2, [f * 0.7, min(f * 1.4, RATE * 0.45)], "band", fs=RATE, output="sos")
        filt = sosfilt(sos, noise)
        center = b / (bands - 1)
        w = np.exp(-((tau / dur - center) / 0.14) ** 2)
        out += filt * w
    e = np.sin(np.pi * tau / dur) ** 2
    return out * e * gain


def build():
    pad_bus = Bus()
    dry_bus = Bus()

    # --- chords: Am, Fmaj7, C, G, lift on F, resolve on C
    chords = [
        (0.0, 8.0, [45, 52, 60], 1.0),
        (8.0, 8.0, [41, 48, 57, 64], 1.0),
        (16.0, 8.0, [48, 55, 64], 1.05),
        (24.0, 4.0, [43, 50, 59], 1.1),
        (28.0, 6.0, [41, 48, 57, 60, 64, 67, 72], 1.5),  # lift at Best XI
        (34.0, 5.0, [36, 48, 55, 64, 67, 72], 1.3),  # resolve
    ]
    for t0, dur, notes, g in chords:
        b = pad(notes, t0, dur, gain=0.10 * g, brightness=1.0 + 0.5 * (g - 1.0))
        pad_bus.l += b.l
        pad_bus.r += b.r

    # --- sub pulse, 120 bpm, from the click to the XI
    pulse_times = np.arange(4.75, 34.0, 0.5)
    for k, tc in enumerate(pulse_times):
        strong = 1.0 if k % 2 == 0 else 0.72
        sig, pan = thump(96, 44, dur=0.36, gain=0.30 * strong)
        dry_bus.add(tc, sig, 1.0, pan)
        if tc > 6:
            h, _ = hat(0.05)
            dry_bus.add(tc + 0.25, h, 1.0, 0.15 if k % 2 else -0.15)

    # --- press at 5.22: the lens button
    sig, pan = thump(150, 46, dur=0.55, gain=0.65)
    dry_bus.add(5.22, sig, 1.0, pan)

    # --- scanner ticks: 6.0 .. 9.375 while the counters race
    for k in range(28):
        tc = 6.0 + k * 0.125
        prog = k / 27
        f = 1568 * (1 + 0.62 * prog)
        sig, pan = tick(f, gain=0.085 + 0.05 * prog, pan=0.25 if k % 2 else -0.25)
        dry_bus.add(tc, sig, 1.0, pan)
    # lock ticks on the hero dot
    for tc, f in ((3.58, 1760), (3.66, 2637)):
        sig, pan = tick(f, gain=0.12)
        dry_bus.add(tc, sig, 1.0, pan)
    # filter chips
    for tc, f in ((21.8, 1568), (22.6, 1976), (23.4, 2637)):
        sig, pan = tick(f, gain=0.11)
        dry_bus.add(tc, sig, 1.0, pan)

    # --- card pop
    sig, pan = thump(180, 70, dur=0.3, gain=0.32)
    dry_bus.add(24.3, sig, 1.0, pan)
    sig, pan = tick(2093, gain=0.07)
    dry_bus.add(24.34, sig, 1.0, pan)

    # --- bells
    def beam(freq, tc, dur=1.4, gain=0.10, pan=0.0):
        sig, p = bell(freq, dur=dur, gain=gain, pan=pan)
        pad_bus.add(tc, sig, 1.0, p)

    beam(hz(69), 3.62, 1.2, 0.06)  # lock
    beam(hz(76), 14.4, 1.2, 0.055, -0.3)  # CB lands
    beam(hz(79), 14.55, 1.2, 0.055, 0.3)  # ST lands
    beam(hz(84), 16.4, 1.6, 0.05)  # Positional Meta line
    beam(hz(72), 28.4, 1.2, 0.07, -0.25)  # Best XI lift
    # rising arpeggio across the XI and staff
    arp = [72, 76, 79, 84]
    for k, tc in enumerate(np.arange(28.4, 34.0, 0.25)):
        sig, p = bell(hz(arp[k % 4]), dur=0.6, gain=0.075, bright=0.5, pan=-0.4 if k % 2 else 0.4)
        pad_bus.add(tc, sig, 1.0, p)
    # end card: lens arrives, logo lands, link resolves
    beam(hz(79), 34.75, 1.4, 0.05, -0.2)
    beam(hz(84), 35.6, 2.6, 0.11, 0.0)
    beam(hz(72), 35.6, 2.8, 0.10, 0.0)
    beam(hz(60), 35.6, 3.0, 0.08, 0.0)
    beam(hz(88), 37.0, 1.6, 0.045, 0.2)
    beam(hz(84), 37.4, 1.6, 0.04, -0.2)

    # --- air sweeps: camera pull-back and end-card lens arrival
    dry_bus.add(0.5, sweep_noise(0.5, 3.0, gain=0.035, f_start=250, f_end=1400), 1.0, -0.1)
    dry_bus.add(34.7, sweep_noise(34.7, 0.9, gain=0.045, f_start=400, f_end=2600), 1.0, 0.1)

    wet = reverb(pad_bus.stereo(), mix=0.34)
    mix = wet + dry_bus.stereo()
    # soft safety ceiling so the mix bus never clips before loudnorm
    peak = np.max(np.abs(mix))
    print(f"pre-loudnorm peak {peak:.3f}, rms {np.sqrt(np.mean(mix**2)):.4f}")
    if peak > 0.98:
        mix *= 0.98 / peak
    return mix.astype(np.float32)


def write_wav(path, stereo):
    pcm = np.clip(stereo, -1, 1)
    pcm = (pcm * 32767).astype("<i2")
    with wave.open(str(path), "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(pcm.tobytes())


if __name__ == "__main__":
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("../work/score.wav")
    out.parent.mkdir(parents=True, exist_ok=True)
    write_wav(out, build())
    print("wrote", out)
