"""Draws the finished model file's contents, so the look can be checked without the game."""
import numpy as np
import trimesh
from PIL import Image
from geometry import unit
import quad

# Roughly how each kind looks in the game: color, how metallic, how shiny.
LOOK = {"paint": ((104, 114, 72), 0, .25), "rubber": ((42, 42, 41), 0, .1), "rim": ((150, 149, 130), .4, .5), "metal": ((82, 85, 88), .3, .45), "plastic": ((56, 57, 58), 0, .2),
        "seat": ((40, 40, 41), 0, .25), "silver": ((126, 129, 130), .5, .55), "lamp": ((225, 230, 233), .1, .8), "red": ((176, 30, 20), 0, .7), "orange": ((220, 108, 24), 0, .7),
        "black": ((15, 15, 15), 0, .1), "writing": ((214, 216, 200), 0, .2)}


def scene_of(pieces, group=None):
    P, N, C = [], [], []
    for g, kind, corners, ids in pieces:
        c = corners[ids].astype(float)
        p, n, light = c[..., :3], c[..., 3:6], c[..., 8:]
        rgb, metal, gloss = LOOK[quad.KINDS[kind]]
        look = np.concatenate([np.broadcast_to((np.array(rgb) / 255) ** 2.2, p.shape), light, np.full(light.shape, metal), np.full(light.shape, gloss)], -1)
        if group is not None:
            if g == group:
                P.append(p); N.append(n); C.append(look)
        elif g == 2:
            for sx in (-1, 1):
                for sy in (-1, 1):
                    turn = np.array((sx, sx, 1))
                    P.append(p * turn + (sx * quad.TRACK, sy * quad.AXLE, quad.WHEEL_R)); N.append(n * turn); C.append(look)
        elif g < 2:
            P.append(p + (quad.PIVOT if g == 1 else 0)); N.append(n); C.append(look)
    return np.concatenate(P), np.concatenate(N), np.concatenate(C)


def view(P, N, C, mesh, eye, target, width, height, wide, ortho=False):
    S = 2
    W, H = width * S, height * S
    eye, target = np.array(eye, float), np.array(target, float)
    f = unit(target - eye); r = unit(np.cross(f, (0, 0, 1))); u = np.cross(r, f)
    x, y = np.meshgrid((np.arange(W) + .5) / W - .5, (.5 - (np.arange(H) + .5) / H) * H / W)
    offset = (x[..., None] * r + y[..., None] * u).reshape(-1, 3) * wide
    far = np.linalg.norm(target - eye)
    start = eye + offset if ortho else np.tile(eye, (W * H, 1))
    way = np.tile(f, (W * H, 1)) if ortho else unit(f * far + offset)
    hit = mesh.ray.intersects_first(start, way)
    img = np.full((W * H, 3), 236.)
    sun = unit(np.array((.55, .6, 1.1)) if not ortho else (-f * .8 + np.array((.3, .2, 1))))
    # ground shadow
    down = way[:, 2] < -1e-3
    if not ortho:
        g = start + way * (-start[:, 2:] / np.where(down, way[:, 2], -1)[:, None])
        near = down & (hit < 0) & (np.abs(g[:, 0]) < 2) & (np.abs(g[:, 1]) < 2.5)
        dark = mesh.ray.intersects_any(g[near] + (0, 0, .002), np.tile(sun, (near.sum(), 1)))
        img[np.flatnonzero(near)[dark]] = 196
    i = np.flatnonzero(hit >= 0)
    h = hit[i]; a, b, c = P[h, 0], P[h, 1], P[h, 2]
    n = np.cross(b - a, c - a); k = np.einsum("ij,ij->i", a - start[i], n) / np.einsum("ij,ij->i", way[i], n)
    p = start[i] + way[i] * k[:, None]
    nn = (n * n).sum(1)
    w0 = np.einsum("ij,ij->i", np.cross(c - b, p - b), n) / nn; w1 = np.einsum("ij,ij->i", np.cross(a - c, p - c), n) / nn
    w = np.stack([w0, w1, 1 - w0 - w1], -1)[..., None]
    normal, look = unit((N[h] * w).sum(1)), (C[h] * w).sum(1)
    base, light, metal, gloss = look[:, :3] * (.35 + .65 * look[:, 3:4]), look[:, 3], look[:, 4], look[:, 5]
    lit = np.clip(normal @ sun, 0, 1)
    lit[lit > 0] *= ~mesh.ray.intersects_any(p[lit > 0] + normal[lit > 0] * .004, np.tile(sun, ((lit > 0).sum(), 1)))
    bounce = way[i] - 2 * np.einsum("ij,ij->i", way[i], normal)[:, None] * normal
    spec = np.clip(bounce @ sun, 0, 1) ** (4 + 120 * gloss ** 2) * gloss * (lit > 0)
    sky = .45 + .35 * bounce[:, 2]
    fresnel = .04 + .25 * (1 - np.clip(-np.einsum("ij,ij->i", way[i], normal), 0, 1)) ** 4
    amb = .42 + .30 * normal[:, 2]
    out = base * (amb[:, None] + 1.35 * lit[:, None]) * (1 - .4 * metal[:, None]) + ((fresnel + metal * .25) * sky * gloss * light + .35 * spec)[:, None]
    img[i] = np.clip(out, 0, 1) ** (1 / 2.2) * 255
    return img.reshape(height, S, width, S, 3).mean((1, 3)).astype(np.uint8)


def sheet(pieces, path):
    P, N, C = scene_of(pieces)
    mesh = trimesh.Trimesh(P.reshape(-1, 3), np.arange(len(P) * 3).reshape(-1, 3), process=False)
    go = lambda *a, **k: view(P, N, C, mesh, *a, **k)
    top = go((2.3, 4.4, 2.1), (0, .05, .48), 1200, 800, 2.75)
    row = np.hstack([go((9, 0, .6), (0, 0, .6), 500, 330, 2.6, ortho=True), go((0, 9, .6), (0, 0, .6), 340, 330, 1.45, ortho=True), go((0, -9, .6), (0, 0, .6), 360, 330, 1.5, ortho=True)])
    back = go((-2.3, -3.3, 2.3), (0, -.1, .45), 1200, 720, 2.9)
    Image.fromarray(np.vstack([top, row, back])).save(path)
