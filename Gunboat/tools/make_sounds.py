"""Makes the boat's sounds from scratch (no recordings). Run: python3 make_sounds.py ../Module/ModuleSounds"""
import sys, wave
import numpy as np

RATE, OVERLAP, LENGTH, STEPS = 22050, .25, 1.75, 5     # must match EngineSound.cs: a new clip starts every LENGTH - OVERLAP seconds
rng = np.random.default_rng(4)


def save(name, x, peak):
    x = x / np.abs(x).max() * peak
    with wave.open(f"{sys.argv[1]}/gunboat_{name}.wav", "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(RATE)
        f.writeframes((x * 32767).astype("<i2").tobytes())


smooth = lambda x, n: np.convolve(x, np.ones(n) / n, "same")      # removes high tones; bigger n = duller
n, edge = int(RATE * LENGTH), int(RATE * OVERLAP)
fade = np.ones(n)
fade[:edge] = np.sin(np.linspace(0, np.pi / 2, edge)); fade[-edge:] = np.cos(np.linspace(0, np.pi / 2, edge))
for i in range(STEPS):
    k = i / (STEPS - 1)
    out = np.zeros(n)
    for rate in (26 + 50 * k, (26 + 50 * k) * 1.013):            # two diesels, never quite in step
        phase = np.cumsum(np.full(n, rate) * (1 + .3 * smooth(rng.normal(size=n), 2500))) / RATE
        t = np.arange(int(RATE * .11)) / RATE
        for j, at in enumerate(np.flatnonzero(np.diff(np.floor(phase)) > 0)):
            thump = np.sin(2 * np.pi * (48 + .3 * rate) * t) * np.exp(-t * 32) * 1.4 + np.sin(2 * np.pi * (104 + .6 * rate) * t) * np.exp(-t * 48) * .8
            hit = (thump + smooth(rng.normal(size=t.size), 7) * np.exp(-t * 90) * (.6 + k)) * (1, .86, .94, .82)[j % 4]
            m = min(len(hit), n - at); out[at:at + m] += hit[:m]
    t = np.arange(n) / RATE
    out += np.sin(2 * np.pi * (300 + 520 * k) * t) * .05 * k                 # the turbo's whistle
    wash = smooth(rng.normal(size=n), 9)
    out += wash / np.abs(wash).max() * (.10 + .55 * k)                       # water rushing by
    save(f"engine_{i}", np.tanh(out * .8) * fade, .45 + .35 * k)

t = np.arange(int(RATE * 2.4)) / RATE
crack = rng.normal(size=t.size) * np.exp(-t * 60) * 1.6
boom = np.sin(2 * np.pi * (42 * t + 60 * (1 - np.exp(-t * 16)) / 16)) * np.exp(-t * 6) * 2.2
roll = smooth(rng.normal(size=t.size), 30) * np.exp(-t * 2.0) * 3.5 * np.clip(t / .03, 0, 1)
save("shot", np.tanh(crack + boom + roll) * np.clip((2.4 - t) / .5, 0, 1), .95)
boom = np.sin(2 * np.pi * (36 * t + 30 * (1 - np.exp(-t * 9)) / 9)) * np.exp(-t * 4.5) * 1.8
blast = smooth(rng.normal(size=t.size), 12) * np.exp(-t * 3.6) * 3.5
for at in rng.uniform(.15, 1.5, 16):                                         # splinters coming down
    i = int(RATE * at); s = t[:int(RATE * .08)]
    blast[i:i + s.size] += smooth(rng.normal(size=s.size), 4) * np.exp(-s * 70) * rng.uniform(.3, 1)
save("blast", np.tanh(boom + blast) * np.clip((2.4 - t) / .5, 0, 1), .92)
