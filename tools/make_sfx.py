#!/usr/bin/env python3
"""Synthesises CritterAR's sound effects (original, procedurally generated; no samples).

Each sound is built from noise, oscillators and filters with envelopes, then written as
44.1 kHz 16-bit mono WAV. Re-run to regenerate; tweak the parameters to taste.

Usage: python3 tools/make_sfx.py [output_dir]
Default output: CritterAR-Unity/Assets/CritterAR/Audio
"""

import os
import sys

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt

SR = 44100
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(
    os.path.dirname(__file__), "..", "CritterAR-Unity", "Assets", "CritterAR", "Audio")
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)


def t(dur):
    return np.arange(int(dur * SR)) / SR


def noise(dur):
    return rng.uniform(-1, 1, int(dur * SR))


def lp(x, hz, order=4):
    return sosfilt(butter(order, hz, "low", fs=SR, output="sos"), x)


def hp(x, hz, order=2):
    return sosfilt(butter(order, hz, "high", fs=SR, output="sos"), x)


def bp(x, lo, hi, order=2):
    return sosfilt(butter(order, [lo, hi], "band", fs=SR, output="sos"), x)


def env(n, attack, decay_curve=4.0):
    """Fast attack then exponential-ish decay over n samples."""
    a = max(1, int(attack * SR))
    e = np.ones(n)
    e[:a] = np.linspace(0, 1, a)
    rest = n - a
    e[a:] = np.exp(-decay_curve * np.linspace(0, 1, rest))
    return e


def sweep(f0, f1, dur, shape="exp"):
    tt = t(dur)
    f = f0 * (f1 / f0) ** (tt / dur) if shape == "exp" else np.linspace(f0, f1, len(tt))
    return np.sin(2 * np.pi * np.cumsum(f) / SR)


def fade(x, ms=8):
    n = int(ms / 1000 * SR)
    x[:n] *= np.linspace(0, 1, n)
    x[-n:] *= np.linspace(1, 0, n)
    return x


def write(name, x, gain=0.9, fade_ms=8):
    x = fade(x, fade_ms)
    x = x / (np.max(np.abs(x)) + 1e-9) * gain  # normalise after fading so short clicks keep their level
    wavfile.write(os.path.join(OUT, name + ".wav"), SR, (x * 32767).astype(np.int16))


# ----------------------------------------------------------------------------- sounds

def rocket_launch():
    d = 0.9
    n = len(t(d))
    hiss = bp(noise(d), 900, 6000) * env(n, 0.02, 2.5)
    rumble = lp(noise(d), 180) * env(n, 0.01, 3.0) * 2.5
    ignite = sweep(140, 60, d) * env(n, 0.005, 7.0) * 0.8
    whoosh = lp(noise(d), 2500) * np.linspace(0.2, 1.0, n) * env(n, 0.05, 2.0)
    write("rocket_launch", hiss + rumble + ignite + whoosh * 0.6)


def explosion():
    d = 1.6
    n = len(t(d))
    crack = hp(noise(d), 2000) * env(n, 0.001, 30.0) * 0.8
    body = lp(noise(d), 900) * env(n, 0.004, 5.0) * 1.6
    boom = lp(noise(d), 120, 6) * env(n, 0.01, 3.0) * 4.0
    sub = sweep(70, 32, d) * env(n, 0.005, 4.0) * 1.2
    debris = bp(noise(d), 1500, 5000) * env(n, 0.2, 6.0) * (rng.uniform(0, 1, n) > 0.995) * 3
    write("explosion", crack + body + boom + sub + lp(debris, 4000))


def jump():
    d = 0.28
    n = len(t(d))
    tone = sweep(260, 620, d) * env(n, 0.005, 5.0)
    puff = bp(noise(d), 600, 3000) * env(n, 0.002, 12.0) * 0.4
    write("jump", tone + puff, 0.7)


def land():
    d = 0.35
    n = len(t(d))
    thud = lp(noise(d), 220, 6) * env(n, 0.002, 10.0) * 3
    knock = sweep(110, 55, d) * env(n, 0.002, 12.0)
    clank = bp(noise(d), 2500, 6000) * env(n, 0.001, 35.0) * 0.4
    write("land", thud + knock + clank, 0.8)


def bump():
    d = 0.3
    n = len(t(d))
    thump = sweep(160, 70, d) * env(n, 0.002, 9.0)
    body = lp(noise(d), 600) * env(n, 0.003, 14.0) * 1.5
    ring = np.sin(2 * np.pi * 820 * t(d)) * env(n, 0.001, 18.0) * 0.25
    write("bump", thump + body + ring, 0.85)


def pound():
    d = 1.0
    n = len(t(d))
    slam = lp(noise(d), 300, 6) * env(n, 0.001, 6.0) * 4
    sub = sweep(90, 30, d) * env(n, 0.002, 4.0) * 1.5
    rattle = bp(noise(d), 1800, 5000) * env(n, 0.002, 18.0) * 0.6
    write("pound", slam + sub + rattle)


def roll():
    d = 0.45
    n = len(t(d))
    shape = np.sin(np.linspace(0, np.pi, n)) ** 1.5
    whoosh = bp(noise(d), 400, 2500) * shape
    write("roll", whoosh, 0.6)


def shield_on():
    d = 0.6
    n = len(t(d))
    x = sum(sweep(f, f * 2, d) / (k + 1) for k, f in enumerate((330, 495, 660)))
    shimmer = bp(noise(d), 4000, 9000) * 0.15
    write("shield_on", (x + shimmer) * env(n, 0.05, 3.0), 0.55)


def shield_off():
    d = 0.35
    n = len(t(d))
    x = sweep(700, 250, d) * env(n, 0.005, 6.0)
    write("shield_off", x, 0.45)


def craft_board():
    d = 0.7
    n = len(t(d))
    servo = sweep(180, 520, d, "lin") * 0.6 + sweep(181.5, 524, d, "lin") * 0.6  # slight beating
    write("craft_board", servo * env(n, 0.03, 1.5) + lp(noise(d), 300) * 0.3 * env(n, 0.01, 3.0), 0.6)


def craft_land():
    d = 0.8
    n = len(t(d))
    servo = sweep(480, 160, d, "lin") * 0.6 + sweep(484, 161, d, "lin") * 0.6
    touch = lp(noise(d), 200, 6) * np.concatenate([np.zeros(int(n * 0.75)), env(n - int(n * 0.75), 0.002, 8.0)]) * 3
    write("craft_land", servo * env(n, 0.03, 1.2) + touch, 0.6)


def hover_loop():
    """Seamless 2 s loop: fan buzz + airy noise. Pitch is raised in-game with speed."""
    d = 2.0
    tt = t(d)
    base = 110.0  # whole number of cycles in 2 s -> seamless
    buzz = sum(np.sin(2 * np.pi * base * h * tt) / h for h in range(1, 7))
    am = 0.75 + 0.25 * np.sin(2 * np.pi * 15 * tt)  # 30 cycles in 2 s
    air = bp(noise(d), 500, 3500) * 0.5
    air = air * 0.5 + np.roll(air, len(air) // 2) * 0.5  # smooth the loop seam
    x = buzz * am * 0.5 + air
    x = x / (np.max(np.abs(x)) + 1e-9) * 0.5
    wavfile.write(os.path.join(OUT, "hover_loop.wav"), SR, (x * 32767).astype(np.int16))


def ui_click():
    d = 0.06
    n = len(t(d))
    x = np.sin(2 * np.pi * 1800 * t(d)) * env(n, 0.001, 25.0) + hp(noise(d), 4000) * env(n, 0.0005, 60.0) * 0.3
    write("ui_click", x, 0.45, fade_ms=1)


def placed():
    d = 0.9
    n = len(t(d))
    notes = (523.25, 659.25, 783.99)  # C5 E5 G5: a friendly "ta-da"
    x = np.zeros(n)
    for k, f in enumerate(notes):
        start = int(k * 0.09 * SR)
        seg = t(d - k * 0.09)
        e = env(len(seg), 0.005, 4.0)
        x[start:start + len(seg)] += (np.sin(2 * np.pi * f * seg) + 0.3 * np.sin(4 * np.pi * f * seg)) * e
    write("placed", x, 0.6)


if __name__ == "__main__":
    for fn in (rocket_launch, explosion, jump, land, bump, pound, roll, shield_on, shield_off,
               craft_board, craft_land, hover_loop, ui_click, placed):
        fn()
    print("Wrote sounds to", os.path.abspath(OUT))
