"""Draws the armor without the game: python preview.py <pieces.npz> <picture.png>"""
import sys
import numpy as np
from PIL import Image

COLORS = {"plate": (.44, .44, .30), "cloth": (.34, .33, .21), "dark": (.20, .205, .20), "boot": (.33, .25, .18), "glass": (.75, .82, .85), "skin": (.75, .55, .45)}


def draw(parts, eye, center, width, height, scale):
    S = 2
    W, H, s = width * S, height * S, scale * S
    d = np.array(eye, float)
    d /= np.linalg.norm(d)
    right = np.cross([0, 0, 1.], d)
    right /= np.linalg.norm(right)
    R = np.array([right, np.cross(d, right), d])
    sun = np.array([-.45, .75, .6]) / np.linalg.norm([.45, .75, .6])
    img, depth = np.full((H, W, 3), .90), np.full((H, W), -1e9)
    for glass in (False, True):
        for material, P, N, C in parts:
            if (material == "glass") != glass:
                continue
            base = np.array(COLORS[material])
            Q = (P - center) @ R.T
            X, Y, Z = Q[..., 0] * s + W / 2, -Q[..., 1] * s + H / 2, Q[..., 2]
            den = (Y[:, 1] - Y[:, 2]) * (X[:, 0] - X[:, 2]) + (X[:, 2] - X[:, 1]) * (Y[:, 0] - Y[:, 2])
            for i in np.nonzero(den < -1e-9)[0]:          # faces turned to the viewer
                x0, x1 = max(int(X[i].min()), 0), min(int(X[i].max()) + 2, W)
                y0, y1 = max(int(Y[i].min()), 0), min(int(Y[i].max()) + 2, H)
                if x1 <= x0 or y1 <= y0:
                    continue
                gx, gy = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5)
                u = ((Y[i, 1] - Y[i, 2]) * (gx - X[i, 2]) + (X[i, 2] - X[i, 1]) * (gy - Y[i, 2])) / den[i]
                v = ((Y[i, 2] - Y[i, 0]) * (gx - X[i, 2]) + (X[i, 0] - X[i, 2]) * (gy - Y[i, 2])) / den[i]
                w = 1 - u - v
                z = u * Z[i, 0] + v * Z[i, 1] + w * Z[i, 2]
                cell = (slice(y0, y1), slice(x0, x1))
                m = (u >= -1e-4) & (v >= -1e-4) & (w >= -1e-4) & (z > depth[cell])
                if not m.any():
                    continue
                k = np.stack([u[m], v[m], w[m]], 1)
                n = k @ N[i]
                n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-9
                ao = k @ C[i]
                light = (.35 + .25 * n[:, 2] + .75 * np.clip(n @ sun, 0, 1)) * ao
                h = (sun + d) / np.linalg.norm(sun + d)
                shine = np.clip(n @ h, 0, 1) ** 30 * (.18 if material in ("plate", "dark") else .6 if glass else .02)
                col = base * light[:, None] * 1.25 + shine[:, None]
                if glass:
                    img[cell][m] = img[cell][m] * .72 + col * .28
                else:
                    img[cell][m] = col
                    depth[cell][m] = z[m]
    return (np.clip(img, 0, 1).reshape(height, S, width, S, 3).mean((1, 3)) * 255).astype(np.uint8)


if __name__ == "__main__":
    z = np.load(sys.argv[1], allow_pickle=True)
    parts = list(z["parts"])
    mid = np.array([0, 0, .92])
    views = [draw(parts, e, mid, 620, 860, 440) for e in ((.55, 1, .15), (0, 1, .03), (1, 0.001, .03), (0, -1, .03))]
    top = np.hstack(views[:2])
    low = np.hstack(views[2:])
    head = np.array([0, .03, 1.60])
    close = np.hstack([draw(parts, e, head, 620, 560, 1250) for e in ((.6, 1, .12), (0, 1, 0))])
    Image.fromarray(np.vstack([top, low, close])).save(sys.argv[2])
