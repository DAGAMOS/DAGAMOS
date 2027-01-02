"""Draws the gun and the drum with fake metal reflections. Needs numpy and Pillow.
Run `dotnet run <folder>` in tests/ first, then: python3 preview.py <folder> <picture.png>
Add the word "breaching" at the end to draw the hammer and the shield, "weapons" for the sidearms, "banner" for the banner."""
import sys
import numpy as np
from PIL import Image

def load(name):
    a = np.array([[float(v) for v in l.split()] for l in open(f"{sys.argv[1]}/{name}.txt")]).reshape(-1, 3, 8)
    c = a[:, 0, 3].astype(np.int64)
    rgb = np.stack([(c >> 16) & 255, (c >> 8) & 255, c & 255], 1) / 255.0
    return a[:, :, :3], a[:, :, 4:7], rgb, a[:, 0, 7]

def sample_logo():  # stands in for your clan's logo: a gold tower with a pennant on blue, in the middle third like the game's
    from PIL import ImageDraw
    img = Image.new("RGB", (768, 768), (38, 58, 110)); d = ImageDraw.Draw(img)
    for box in ((310, 400, 458, 500), (335, 300, 433, 400), (325, 285, 345, 310), (374, 285, 394, 310), (423, 285, 443, 310)):
        d.rectangle(box, fill=(214, 176, 72))
    d.rectangle((366, 440, 402, 500), fill=(38, 58, 110)); d.line((384, 285, 384, 262), fill=(214, 176, 72), width=5)
    d.polygon([(386, 260), (430, 268), (386, 280)], fill=(214, 176, 72))
    return np.asarray(img) / 255.0

def load_banner():
    lines = [l.split() for l in open(f"{sys.argv[1]}/banner.txt")]
    T, N, C, R = [], [], [], []
    logo, k = sample_logo(), 5
    for i in range(0, len(lines), 3):
        a = np.array([[float(v) for v in l] for l in lines[i:i + 3]]); c = int(a[0, 3])
        if a.shape[1] == 8:
            T.append(a[:, :3]); N.append(a[:, 4:7]); R.append(a[0, 7]); C.append([(c >> 16 & 255) / 255, (c >> 8 & 255) / 255, (c & 255) / 255]); continue
        for p in range(k):  # cut it into small triangles and color each from the picture
            for q in range(k - p):
                for w in ([(p, q), (p + 1, q), (p, q + 1)], [(p + 1, q), (p + 1, q + 1), (p, q + 1)])[:2 if p + q < k - 1 else 1]:
                    b = np.array([[1 - (x + y) / k, x / k, y / k] for x, y in w]) @ a
                    u, v = b[:, 8].mean(), b[:, 9].mean()
                    T.append(b[:, :3]); N.append(b[:, 4:7]); R.append(2); C.append(logo[int((1 - v) * 767), int(u * 767)])
    return np.array(T), np.array(N), np.array(C), np.array(R)

def surroundings(r, blur):  # what a polished surface sees: dim ground, bright horizon, blue-gray sky, a lamp
    up = r[:, 1]
    sky = 0.50 + 0.30 * np.exp(-((up - 0.15) / (0.22 + blur)) ** 2) - 0.10 * np.clip(up, 0, 1)
    v = np.where(up > -0.05, sky, 0.16 + 0.12 * np.exp(-((up + 0.05) / 0.2) ** 2))
    lamp = np.clip(r @ (np.array([0.45, 0.75, 0.48]) / np.linalg.norm([0.45, 0.75, 0.48])), 0, 1)
    return v + (1.6 * lamp ** 40 if blur < 0.2 else 0.25 * lamp ** 6)

def draw(model, eye, up, width, height, scale, center, studio=False):
    S = 2
    W, H, scale = width * S, height * S, scale * S
    d = np.array(eye, float); d /= np.linalg.norm(d)
    s = np.cross(up, d); s /= np.linalg.norm(s)
    R = np.array([s, np.cross(d, s), d])
    img = np.ones((H, W, 3)) * 0.93; depth = np.full((H, W), -1e9)
    T, N, C, rough = model
    for t, n, c, ro in zip((T - center) @ R.T, N, C, rough):
        q = t[:, :2] * [scale, -scale] + [W / 2, H / 2]
        lo = np.maximum(np.floor(q.min(0)).astype(int), 0); hi = np.minimum(np.ceil(q.max(0)).astype(int) + 1, [W, H])
        (a, b, e) = q; den = (b[1] - e[1]) * (a[0] - e[0]) + (e[0] - b[0]) * (a[1] - e[1])
        if (hi <= lo).any() or abs(den) < 1e-9 or np.cross(t[1] - t[0], t[2] - t[0])[2] <= 0:
            continue
        X, Y = np.meshgrid(np.arange(lo[0], hi[0]) + .5, np.arange(lo[1], hi[1]) + .5)
        u = ((b[1] - e[1]) * (X - e[0]) + (e[0] - b[0]) * (Y - e[1])) / den
        v = ((e[1] - a[1]) * (X - e[0]) + (a[0] - e[0]) * (Y - e[1])) / den
        w = 1 - u - v; z = u * t[0, 2] + v * t[1, 2] + w * t[2, 2]
        box = (slice(lo[1], hi[1]), slice(lo[0], hi[0]))
        m = (u >= -1e-6) & (v >= -1e-6) & (w >= -1e-6) & (z > depth[box])
        if not m.any():
            continue
        nn = u[m][:, None] * n[0] + v[m][:, None] * n[1] + w[m][:, None] * n[2]
        nn /= np.linalg.norm(nn, axis=1, keepdims=True)
        seen = 2 * (nn @ d)[:, None] * nn - d
        if studio:  # hold the lamp above the camera, however the thing is turned
            seen = seen @ R.T @ np.array([[1, 0, 0], [0, .80, -.60], [0, .60, .80]]).T + [0, .25, 0]
            seen[:, 1] = np.clip(seen @ [0, .5, .9], -1, 1)
        if ro == 2:  # cloth: no reflections, just brighter where it faces the lamp
            light, strength = 0.35 + 0.75 * np.clip((nn @ R.T) @ [-.35, .45, .82], 0, 1), 1.1
        else:
            light, strength = surroundings(seen, 0.4 if ro else 0.05), 0.8 if ro else 1.35
        depth[box][m] = z[m]; img[box][m] = np.clip(c * light[:, None] * strength, 0, 1)
    return (img.reshape(height, S, width, S, 3).mean((1, 3)) * 255).astype(np.uint8)

if len(sys.argv) > 3 and sys.argv[3] == "weapons":  # the sword, knife, tomahawk and pistol
    def pic(*a): return draw(*a, studio=True)
    def row(*pictures): return np.hstack(pictures)
    up, side = [1, 0, 0], [0, -1, 0]
    sword, sheath, knife, ksheath, hawk, pistol, pouch = (load(n) for n in ("sword", "sword_sheathed", "knife", "knife_sheathed", "tomahawk", "pistol", "pouch"))
    m = np.array([0, 0, .44])
    a = row(pic(sword, side, up, 800, 200, 650, m), pic(sheath, side, up, 800, 200, 650, m))
    m = np.array([0, 0, .11])
    b = row(pic(knife, side, up, 560, 220, 1250, m), pic(ksheath, side, up, 560, 220, 1250, m), pic(hawk, [-.3, -1, .2], up, 480, 220, 1050, np.array([0, 0, .08])))
    m = np.array([0, .03, .06])
    c = row(pic(pistol, [1, 0, 0], [0, 1, 0], 520, 440, 1750, m), pic(pistol, [-1, .35, .8], [0, 1, 0], 520, 440, 1750, m), pic(hawk, side, [0, 0, 1], 260, 440, 950, np.array([0, 0, .08])), pic(pouch, [.5, 1, .5], [0, 0, 1], 300, 440, 1700, np.array([0, 0, 0])))
    Image.fromarray(np.vstack([a, b, c])).save(sys.argv[2])
    sys.exit()
if len(sys.argv) > 3 and sys.argv[3] == "banner":
    banner = load_banner()
    def pic(*a): return draw(banner, *a, studio=True)
    up = [0, 0, 1]
    a = pic([0, 1, 0], up, 480, 900, 200, np.array([0, 0, 2.18]))
    b = pic([-.6, 1, .1], up, 420, 900, 200, np.array([0, 0, 2.18]))
    c = pic([0, -1, 0], up, 420, 900, 200, np.array([0, 0, 2.18]))
    d = np.vstack([pic([.5, 1, .25], up, 640, 520, 620, np.array([0, 0, 4.03])), np.hstack([pic([.5, 1, .2], up, 320, 380, 330, np.array([0, 0, 2.87])), pic([.5, 1, .2], up, 320, 380, 1100, np.array([0, 0, .16]))])])
    Image.fromarray(np.hstack([a, b, c, d])).save(sys.argv[2])
    sys.exit()
if len(sys.argv) > 3:  # the breaching gear instead
    hammer, shield = load("hammer"), load("shield")
    h, c = np.array([.03, 0, .2]), np.array([.088, .183, .12])
    a = draw(hammer, [-.75, -.75, .35], [-.35, 0, 1], 560, 560, 480, h)
    b = draw(hammer, [0, -1, 0], [0, 0, 1], 260, 560, 480, h)
    front = draw(shield, [-.45, -.1, 1], [0, -1, 0], 430, 560, 400, c)
    flat = draw(shield, [0, 0, 1], [0, -1, 0], 350, 560, 400, c)
    back = draw(shield, [-.5, -.15, -1], [0, -1, 0], 430, 560, 400, c)
    Image.fromarray(np.hstack([a, b, front, flat, back])).save(sys.argv[2])
    sys.exit()
gun, drum = load("gun"), load("ammo")
top = draw(gun, [1, .35, .75], [0, 1, 0], 1200, 560, 1000, np.array([0, .03, .48]))
side = draw(gun, [1, 0, 0], [0, 1, 0], 560, 330, 480, np.array([0, .03, .48]))
grip = draw(gun, [1, .12, -.25], [0, 1, 0], 380, 330, 1150, np.array([0, .02, .04]))
spare = draw(drum, [1, .5, .8], [0, 0, 1], 260, 330, 900, np.array([0, 0, .01]))
Image.fromarray(np.vstack([top, np.hstack([side, grip, spare])])).save(sys.argv[2])
