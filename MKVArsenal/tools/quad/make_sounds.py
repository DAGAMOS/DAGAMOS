"""Makes the engine sounds from scratch (no recordings). Run: python3 make_sounds.py ../../Module/ModuleSounds"""
import sys, wave
import numpy as np

RATE, OVERLAP, LENGTH = 22050, .25, 1.25     # must match EngineSound.cs: a new clip starts every LENGTH - OVERLAP seconds
rng = np.random.default_rng(11)


def save(name, x, peak):
    x = x / np.abs(x).max() * peak
    with wave.open(f"{sys.argv[1]}/{name}", "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(RATE)
        f.writeframes((x * 32767).astype("<i2").tobytes())


def smooth(x, n):  # removes high tones; bigger n = duller
    return np.convolve(x, np.ones(n) / n, "same")


def engine(fires, strain):
    """One cylinder firing `fires` times a second (an array, so it can change along the way)."""
    phase = np.cumsum(fires) / RATE
    x = np.zeros(len(fires))
    hits = np.flatnonzero(np.diff(np.floor(phase)) > 0)
    t = np.arange(int(RATE * .09)) / RATE
    for k, at in enumerate(hits):
        f = fires[at]
        fall = 26 + f * .9
        thump = np.sin(2 * np.pi * (62 + .55 * f) * t) * np.exp(-t * fall) * 1.2 + np.sin(2 * np.pi * (148 + .9 * f) * t + .6) * np.exp(-t * fall * 1.7) * .8
        bark = smooth(rng.normal(size=t.size), 5) * np.exp(-t * (70 + f)) * (.7 + strain)
        hit = (thump + bark) * (1 if k % 2 else .84) * rng.uniform(.9, 1.06)
        n = min(len(hit), len(x) - at)
        x[at:at + n] += hit[:n]
    whine = np.sin(2 * np.pi * np.cumsum(fires * 11.3) / RATE) * .05 * strain + np.sin(2 * np.pi * np.cumsum(fires * 7.0) / RATE) * .05
    rattle = smooth(rng.normal(size=len(x)), 3) * .05 * (.5 + strain)
    return np.tanh((x + whine + rattle) * .9)


n = int(RATE * LENGTH)
edge = int(RATE * OVERLAP)
fade = np.ones(n)
fade[:edge] = np.sin(np.linspace(0, np.pi / 2, edge)); fade[-edge:] = np.cos(np.linspace(0, np.pi / 2, edge))
for i in range(8):
    k = i / 7
    speed = 15 + 62 * k ** .9
    save(f"quad_engine_{i}.wav", engine(np.full(n, speed) * (1 + .012 * smooth(rng.normal(size=n), 2000) * 40), k) * fade, .42 + .40 * k)

# Starter motor, then the engine catches and settles.
t = np.arange(int(RATE * 1.3)) / RATE
crank = (np.sin(2 * np.pi * 210 * t) + .6 * np.sin(2 * np.pi * 421 * t) + smooth(rng.normal(size=t.size), 3)) * (.55 + .45 * np.sin(2 * np.pi * 11 * t)) * np.clip((.55 - t) / .04, 0, 1)
run = engine(np.interp(t, [0, .5, .7, 1.3], [9, 20, 42, 16]), .5) * np.clip((t - .48) / .05, 0, 1)
save("quad_start.wav", (crank * .22 + run) * np.clip((1.3 - t) / .25, 0, 1), .7)

# The wreck: a boom, then bits of metal coming down.
t = np.arange(int(RATE * 2.2)) / RATE
boom = smooth(rng.normal(size=t.size), 14) * np.exp(-t * 3.2) * 4 + np.sin(2 * np.pi * (48 * t + 30 * (1 - np.exp(-t * 9)) / 9)) * np.exp(-t * 4) * 1.6 + rng.normal(size=t.size) * np.exp(-t * 45)
for at in rng.uniform(.25, 1.7, 14):
    i = int(RATE * at); s = t[:int(RATE * .3)]
    f = rng.uniform(500, 2300)
    boom[i:i + s.size] += sum(np.sin(2 * np.pi * f * m * s) for m in (1, 1.47, 2.09)) * np.exp(-s * 22) * rng.uniform(.05, .22)
save("quad_wreck.wav", np.tanh(boom) * np.clip((2.2 - t) / .3, 0, 1), .95)
