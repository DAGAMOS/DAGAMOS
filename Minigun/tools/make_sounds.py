"""Makes the three minigun sounds from scratch (no recordings). Run: python3 make_sounds.py <output folder>"""
import sys, wave
import numpy as np

RATE = 44100
rng = np.random.default_rng(7)

def save(name, x, peak=0.9):
    x = x / np.abs(x).max() * peak
    with wave.open(f"{sys.argv[1]}/{name}", "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(RATE)
        f.writeframes((x * 32767).astype("<i2").tobytes())

def smooth(x, n):  # removes high tones; bigger n = duller
    return np.convolve(x, np.ones(n) / n, "same")

def shot(length=0.22):
    t = np.arange(int(RATE * length)) / RATE
    noise = rng.normal(size=t.size)
    crack = noise * np.exp(-t * 130)
    body = smooth(noise, 12) * np.exp(-t * 32) * 2.2
    thump = np.sin(2 * np.pi * (70 * t + 60 * (1 - np.exp(-t * 40)) / 40)) * np.exp(-t * 28) * 1.3
    return (crack + body + thump) * rng.uniform(0.85, 1.0)

def whir(f0, f1, length, fade):
    t = np.arange(int(RATE * length)) / RATE
    k = t / length
    phase = 2 * np.pi * np.cumsum(f0 + (f1 - f0) * np.sqrt(k)) / RATE
    tone = np.sin(phase) + 0.5 * np.sin(2 * phase) + 0.25 * np.sin(5.02 * phase)
    hiss = smooth(rng.normal(size=t.size), 6) * 0.6
    edge = np.minimum(1, np.minimum(t / 0.03, (length - t) / 0.08))
    return (tone + hiss) * edge * fade(k)

# 0.2 seconds of shooting at 25 a second, plus the tail of the last shot. Played every 0.2 s it is one long roar.
burst = np.zeros(int(RATE * 0.42))
for i in range(5):
    s = shot(); at = int(RATE * 0.04 * i)
    burst[at:at + s.size] += s
save("minigun_burst.wav", np.tanh(burst * 0.5))
save("minigun_spin_up.wav", whir(60, 340, 0.6, lambda k: 0.3 + 0.7 * k), 0.45)
save("minigun_spin_down.wav", whir(340, 50, 1.0, lambda k: (1 - k) ** 1.2), 0.45)
