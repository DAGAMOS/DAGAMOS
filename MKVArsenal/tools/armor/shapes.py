"""Building blocks for the armor: measuring the game's body, and making plates, bands and tubes that fit around it.

Directions: +X is the character's right, +Y is forward, +Z is up. Units are meters.
"""
import math
import numpy as np

# Bone numbers of the game's human skeleton. Left is at negative X.
PELVIS, L_THIGH, L_CALF, L_FOOT, L_TOE, R_THIGH, R_CALF, R_FOOT, R_TOE = range(9)
SPINE, SPINE1, SPINE2, NECK, HEAD = range(9, 14)
R_CLAVICLE, R_UPPERARM, R_UPPERARM2, R_FOREARM, R_FOREARM2, R_HAND, R_FINGER = range(21, 28)
MIRROR = [0, 5, 6, 7, 8, 1, 2, 3, 4, 9, 10, 11, 12, 13] + list(range(21, 28)) + list(range(14, 21))


def unit(v):
    v = np.asarray(v, float)
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)


class Part:
    """Some triangles of one material, with the bones that move them."""

    def __init__(self, material, points, faces, uv, bones, weights, frames=None, crease=38.0, name=""):
        self.material, self.P, self.F = material, np.asarray(points, float), np.asarray(faces, int)
        self.uv, self.crease, self.frames, self.name = np.asarray(uv, float), crease, frames, name
        n = len(self.P)
        self.bones = np.broadcast_to(np.asarray(bones, int), (n, 4)).copy()
        self.weights = np.broadcast_to(np.asarray(weights, float), (n, 4)).copy()

    def mirrored(self):
        p = Part(self.material, self.P * [-1, 1, 1], self.F[:, ::-1], self.uv, np.array(MIRROR)[self.bones], self.weights, None, self.crease, self.name)
        return p


def rig(**parts):
    """rig(SPINE2=0.7, SPINE1=0.3) -> four bone numbers and four weights."""
    items = sorted(((globals()[k], w) for k, w in parts.items()), key=lambda x: -x[1])
    total = sum(w for _, w in items)
    items += [(0, 0.0)] * (4 - len(items))
    return [b for b, _ in items], [w / total for _, w in items]


class Around:
    """The body's surface seen from a line through it: how far out the skin is at each angle and distance along.

    Angle 0 points to `front`; positive angles turn toward `side`."""

    ANGLES = 72

    def __init__(self, cloud, start, end, front, t0, t1, smooth=(2.0, 2.0), step=0.01, keep=None):
        self.o = np.asarray(start, float)
        self.d = unit(np.asarray(end, float) - self.o)
        self.front = unit(np.asarray(front, float) - self.d * np.dot(front, self.d))
        self.side = np.cross(self.d, self.front)
        if abs(self.side[0]) > 0.3 and self.side[0] < 0 or (abs(self.side[0]) <= 0.3 and self.side[1] < 0):
            self.side = -self.side
        self.t0, self.step = t0, step
        rows = int(round((t1 - t0) / step)) + 1
        q = cloud - self.o
        t = q @ self.d
        x, y = q @ self.front, q @ self.side
        r, a = np.hypot(x, y), np.arctan2(y, x)
        ok = (t > t0 - step) & (t < t1 + step)
        if keep is not None:
            ok &= r < keep
        i = np.clip(np.rint((t[ok] - t0) / step).astype(int), 0, rows - 1)
        j = np.rint(a[ok] / (2 * math.pi) * self.ANGLES).astype(int) % self.ANGLES
        R = np.full((rows, self.ANGLES), np.nan)
        np.fmax.at(R, (i, j), r[ok])
        for _ in range(60):   # fill cells no point fell into from their neighbors
            hole = np.isnan(R)
            if not hole.any():
                break
            near = [np.roll(R, 1, 1), np.roll(R, -1, 1), np.vstack([R[:1], R[:-1]]), np.vstack([R[1:], R[-1:]])]
            with np.errstate(all="ignore"):
                import warnings
                with warnings.catch_warnings():
                    warnings.simplefilter("ignore")
                    fill = np.nanmean(near, 0)
            R[hole] = fill[hole]
        self.R = _blur(_blur(R, smooth[0], 0), smooth[1], 1)

    def radius(self, angle, t):
        t = (np.asarray(t, float) - self.t0) / self.step
        t = np.clip(t, 0, len(self.R) - 1.001)
        a = (np.degrees(0) + np.asarray(angle, float)) / 360 * self.ANGLES % self.ANGLES
        i, j = np.floor(t).astype(int), np.floor(a).astype(int) % self.ANGLES
        u, v = t - i, a - np.floor(a)
        k = (j + 1) % self.ANGLES
        return (self.R[i, j] * (1 - v) + self.R[i, k] * v) * (1 - u) + (self.R[i + 1, j] * (1 - v) + self.R[i + 1, k] * v) * u

    def at(self, angle, t, out):
        angle, t = np.asarray(angle, float), np.asarray(t, float)
        r = self.radius(angle, t) + out
        a = np.radians(angle)
        return (self.o + self.d * t[..., None] + self.front * (np.cos(a) * r)[..., None] + self.side * (np.sin(a) * r)[..., None])

    def angle_of(self, sideways, t, out=0.04):
        """The angle where the surface is `sideways` meters away from the middle (front half only)."""
        a = np.linspace(-90, 90, 181)
        return float(np.interp(sideways, (self.radius(a, np.full(181, float(t))) + out) * np.sin(np.radians(a)), a))


def _blur(a, sigma, axis):
    if sigma <= 0:
        return a
    n = int(3 * sigma + 1)
    k = np.exp(-0.5 * (np.arange(-n, n + 1) / sigma) ** 2)
    k /= k.sum()
    pad = [(0, 0), (0, 0)]
    pad[axis] = (n, n)
    b = np.pad(a, pad, mode="wrap" if axis == 1 else "edge")
    return np.apply_along_axis(lambda v: np.convolve(v, k, mode="valid"), axis, b)


def _dense(outline, longest):
    """Adds points to a closed outline so that no edge is longer than `longest`."""
    out = []
    for p, q in zip(outline, np.roll(outline, -1, 0)):
        n = max(1, int(math.ceil(np.linalg.norm(q - p) / longest)))
        out += [p + (q - p) * i / n for i in range(n)]
    return np.array(out)


def rounded(outline, cut):
    """Cuts every corner of an outline off by `cut` meters."""
    outline, out = np.asarray(outline, float), []
    n = len(outline)
    for i in range(n):
        a, b, c = outline[i - 1], outline[i], outline[(i + 1) % n]
        la, lc = np.linalg.norm(a - b), np.linalg.norm(c - b)
        out += [b + (a - b) * min(cut / la, 0.45), b + (c - b) * min(cut / lc, 0.45)]
    return np.array(out)


def oval(width, height, n=20, power=2.4):
    a = np.linspace(0, 2 * math.pi, n, endpoint=False)
    c, s = np.cos(a), np.sin(a)
    return np.c_[np.sign(c) * abs(c) ** (2 / power) * width / 2, np.sign(s) * abs(s) ** (2 / power) * height / 2]


def plate(material, surface, outline, rigging, out=0.03, thick=0.014, bevel=0.008, bulge=None, longest=0.022, back=True, size=0.13, name=""):
    """An armor plate that follows `surface`. The outline is in flat meters: (sideways, along), with sideways measured
    along the surface from angle 0. `bulge(x, y)` adds height, for ridges and domes (x, y in flat meters)."""
    line = np.asarray(outline, float)
    if np.sum(line[:, 0] * np.roll(line[:, 1], -1) - line[:, 1] * np.roll(line[:, 0], -1)) < 0:
        line = line[::-1]
    line = _dense(line, longest)
    mid = (line.min(0) + line.max(0)) / 2
    arm = line - mid
    dist = np.linalg.norm(arm, axis=1)
    inner = np.clip(1 - bevel / dist, 0.3, 1)
    steps = max(2, int(math.ceil(dist.max() / (longest * 1.4))))
    flat = [line, line, mid + arm * inner[:, None]]
    high = [0.0, thick - bevel * 0.7, thick]
    for k in range(steps - 1, 0, -1):
        flat.append(mid + arm * (inner * k / steps)[:, None])
        high.append(thick)
    n, rings = len(line), len(flat)
    xy = np.vstack(flat + [mid[None]])
    h = np.r_[np.repeat(high, n), thick]
    b = bulge(xy[:, 0], xy[:, 1]) if bulge else np.zeros(len(xy))
    P = surface.at(np.degrees(xy[:, 0] / size), xy[:, 1], out + h + b)
    F = []
    for r in range(rings - 1):
        for i in range(n):
            j = (i + 1) % n
            a, c, d, e = r * n + i, r * n + j, (r + 1) * n + j, (r + 1) * n + i
            F += [(a, c, d), (a, d, e)] if np.linalg.norm(P[a] - P[d]) < np.linalg.norm(P[c] - P[e]) else [(a, c, e), (c, d, e)]
    last = (rings - 1) * n
    F += [(last + i, last + (i + 1) % n, rings * n) for i in range(n)]
    if back:   # the inside, so that you can't see through the plate from behind
        base = len(P)
        P = np.vstack([P, surface.at(np.degrees(line[:, 0] / size), line[:, 1], out + b[:n]), surface.at(np.degrees(mid[None, 0] / size), mid[None, 1], out + b[-1:])])
        xy = np.vstack([xy, line, mid[None]])
        F += [(base + (i + 1) % n, base + i, base + n) for i in range(n)]
    F = np.array(F)
    bones, weights = rigging
    part = Part(material, P, F, xy, bones, weights, crease=58, name=name)
    return _face_out(part, surface)


def _face_out(part, surface):
    """Turns all triangles over if they point into the body."""
    a, b, c = (part.P[part.F[:, k]] for k in range(3))
    n = np.cross(b - a, c - a)
    m = (a + b + c) / 3 - surface.o
    away = m - surface.d * (m @ surface.d)[:, None]
    # the front side has more area facing out than the back has facing in, because of the sides' slant
    front = slice(0, max(1, len(n) // 2))
    if np.einsum("ij,ij->", n[front], unit(away[front])) < 0:
        part.F = part.F[:, ::-1]
    return part


def band(material, surface, ts, outs, rigging, a0=0, a1=360, n=40, size=0.13, closed=True, name=""):
    """A tube (or part of one) around the body: for each step, the distance along and the distance out from the skin."""
    full = abs(a1 - a0) >= 359.9
    ang = np.linspace(a0, a1, n + 1)
    ts, outs = np.asarray(ts, float), np.asarray(outs, float)
    grid = np.array([surface.at(ang, np.full(n + 1, t), o if np.isscalar(o) else o) for t, o in zip(ts, outs)])
    if full:
        grid[:, -1] = grid[:, 0]
    along = np.r_[0, np.cumsum(np.hypot(np.diff(ts), np.diff(outs)))]
    uv = np.array([np.c_[np.radians(ang) * size, np.full(n + 1, v)] for v in along])
    part = Part(material, grid.reshape(-1, 3), _grid_faces(len(ts), n + 1), uv.reshape(-1, 2), *rigging, name=name)
    a, b, c = (part.P[part.F[:, k]] for k in range(3))
    m = (a + b + c) / 3 - surface.o
    turn = np.einsum("ij,ij->i", np.cross(b - a, c - a), m - surface.d * (m @ surface.d)[:, None])
    if turn.sum() < 0:
        part.F = part.F[:, ::-1]
    return part


def _grid_faces(rows, cols):
    F = []
    for r in range(rows - 1):
        for i in range(cols - 1):
            a, b, c, d = r * cols + i, r * cols + i + 1, (r + 1) * cols + i + 1, (r + 1) * cols + i
            F += [(a, b, c), (a, c, d)]
    return np.array(F)


def orient(part, center):
    """Makes the triangles face away from a point (or, per triangle, from the nearest of several points)."""
    center = np.atleast_2d(np.asarray(center, float))
    a, b, c = (part.P[part.F[:, k]] for k in range(3))
    m = (a + b + c) / 3
    near = center[np.argmin(((m[:, None] - center[None]) ** 2).sum(-1), 1)]
    if np.einsum("ij,ij->", np.cross(b - a, c - a), m - near) < 0:
        part.F = part.F[:, ::-1]
    return part


def box(material, center, x, y, z, half, rigging, bevel=0.004, name=""):
    """A box with cut edges. x, y, z are its directions, half its half sizes."""
    A = np.array([unit(x), unit(y), unit(z)])
    half = np.asarray(half, float)
    bevel = min(bevel, half.min() * 0.6)
    P, F, UV = [], [], []
    signs = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
    index = {}
    for ax in range(3):
        u, v = (ax + 1) % 3, (ax + 2) % 3
        for s in (-1, 1):
            for su, sv in signs:
                p = np.zeros(3)
                p[ax], p[u], p[v] = s * half[ax], su * (half[u] - bevel), sv * (half[v] - bevel)
                index[(ax, s, su, sv)] = len(P)
                P.append(p)
                UV.append((p[u], p[v]))
    quad = lambda a, b, c, d: F.extend([(a, b, c), (a, c, d)])
    for ax in range(3):
        for s in (-1, 1):
            quad(*[index[(ax, s, *q)] for q in signs])
    def corner(ax, sg):
        u, v = (ax + 1) % 3, (ax + 2) % 3
        return index[(ax, sg[ax], sg[u], sg[v])]
    for ax in range(3):       # the twelve cut edges
        u, v = (ax + 1) % 3, (ax + 2) % 3
        for su, sv in signs:
            lo, hi = [0, 0, 0], [0, 0, 0]
            lo[ax], hi[ax] = -1, 1
            lo[u] = hi[u] = su
            lo[v] = hi[v] = sv
            quad(corner(u, lo), corner(u, hi), corner(v, hi), corner(v, lo))
    for sx in (-1, 1):        # the eight cut corners
        for sy in (-1, 1):
            for sz in (-1, 1):
                F.append(tuple(corner(ax, (sx, sy, sz)) for ax in range(3)))
    P = np.array(P)
    F = np.array(F)
    a, b, c = (P[F[:, k]] for k in range(3))
    flip = np.einsum("ij,ij->i", np.cross(b - a, c - a), (a + b + c) / 3) < 0
    F[flip] = F[flip][:, ::-1]
    if np.linalg.det(A) < 0:
        F = F[:, ::-1]
    return Part(material, P @ A + np.asarray(center, float), F, UV, *rigging, name=name)


def disc(material, center, axis, radius, height, rigging, n=12, dome=0.35, rim=0.8, name=""):
    """A rivet or round cap: rises from `center` along `axis`."""
    axis = unit(axis)
    u = unit(np.cross(axis, [0, 0, 1] if abs(axis[2]) < 0.9 else [0, 1, 0]))
    v = np.cross(axis, u)
    a = np.linspace(0, 2 * math.pi, n, endpoint=False)
    ring = np.cos(a)[:, None] * u + np.sin(a)[:, None] * v
    rows = [(1.0, 0.0), (1.0, height * (1 - dome)), (rim, height)]
    P = np.vstack([center + ring * radius * r + axis * h for r, h in rows] + [(center + axis * height * (1 + dome * 0.4))[None]])
    F = []
    for r in range(2):
        for i in range(n):
            j = (i + 1) % n
            F += [(r * n + i, r * n + j, (r + 1) * n + j), (r * n + i, (r + 1) * n + j, (r + 1) * n + i)]
    F += [(2 * n + i, 2 * n + (i + 1) % n, 3 * n) for i in range(n)]
    uv = np.c_[(P - center) @ u, (P - center) @ v]
    return Part(material, P, F, uv, *rigging, name=name)


def sweep(material, path, up, half_wide, half_thick, rigging, closed=False, name=""):
    """A flat bar that follows a path. `up` is the direction of its width at each point."""
    path = np.asarray(path, float)
    up = np.broadcast_to(np.asarray(up, float), path.shape)
    n = len(path)
    way = np.roll(path, -1, 0) - np.roll(path, 1, 0) if closed else np.gradient(path, axis=0)
    way = unit(way)
    wide = unit(up - way * np.einsum("ij,ij->i", up, way)[:, None])
    out = np.cross(way, wide)
    hw, ht = np.broadcast_to(half_wide, n)[:, None], np.broadcast_to(half_thick, n)[:, None]
    cut = np.minimum(hw, ht) * 0.45
    ring = [(-1, -1, 0, 1), (-1, -1, 1, 0), (1, -1, 1, 0), (1, -1, 0, 1), (1, 1, 0, 1), (1, 1, 1, 0), (-1, 1, 1, 0), (-1, 1, 0, 1)]
    rows = [path + wide * a * (hw - cut * ca) + out * b * (ht - cut * cb) for a, b, ca, cb in ring]
    G = np.array(rows + rows[:1]).transpose(1, 0, 2)          # path, ring
    along = np.r_[0, np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))]
    around = np.r_[0, np.cumsum(np.linalg.norm(np.diff(G[0], axis=0), axis=1))]
    if closed:
        G = np.vstack([G, G[:1]])
        along = np.r_[along, along[-1] + np.linalg.norm(path[0] - path[-1])]
    uv = np.stack(np.meshgrid(along, around, indexing="ij"), -1).reshape(-1, 2)
    P, F = G.reshape(-1, 3), _grid_faces(len(G), 9)
    if not closed:            # end caps
        for row, turn in ((0, 1), (len(G) - 1, -1)):
            base = len(P)
            P = np.vstack([P, G[row][:8]])
            uv = np.vstack([uv, np.c_[G[row][:8] @ wide[row], G[row][:8] @ out[row]]])
            F = np.vstack([F, [(base, base + i, base + i + 1)[::turn] for i in range(1, 7)]])
    part = Part(material, P, F, uv, *rigging, name=name)
    a, b, c = (part.P[part.F[:, k]] for k in range(3))
    m = (a + b + c) / 3
    near = path[np.argmin(((m[:, None] - path[None]) ** 2).sum(-1), 1)]
    if np.einsum("ij,ij->", np.cross(b - a, c - a), m - near) < 0:
        part.F = part.F[:, ::-1]
    return part


def split(P, F, *extra):
    """Cuts every triangle into four. Extra arrays (one row per point) are averaged along."""
    mids, F2 = {}, []
    out = [list(P)] + [list(e) for e in extra]
    def mid(a, b):
        k = (min(a, b), max(a, b))
        if k not in mids:
            mids[k] = len(out[0])
            for o in out:
                o.append((np.asarray(o[a], float) + np.asarray(o[b], float)) / 2)
        return mids[k]
    for a, b, c in F:
        x, y, z = mid(a, b), mid(b, c), mid(c, a)
        F2 += [(a, x, z), (x, b, y), (z, y, c), (x, y, z)]
    return [np.array(out[0]), np.array(F2)] + [np.array(o) for o in out[1:]]


def clip(P, F, value, *extra):
    """Keeps the side where value >= 0, cutting through triangles for a clean edge."""
    P, value = np.asarray(P, float), np.asarray(value, float)
    out = [list(P)] + [list(np.asarray(e, float)) for e in extra]
    cuts, F2 = {}, []
    def cut(a, b):
        k = (min(a, b), max(a, b))
        if k not in cuts:
            t = value[k[0]] / (value[k[0]] - value[k[1]])
            cuts[k] = len(out[0])
            for o in out:
                o.append(np.asarray(o[k[0]]) * (1 - t) + np.asarray(o[k[1]]) * t)
        return cuts[k]
    for tri in F:
        keep = [value[i] >= 0 for i in tri]
        poly = []
        for i in range(3):
            a, b = tri[i], tri[(i + 1) % 3]
            if keep[i]:
                poly.append(a)
            if keep[i] != keep[(i + 1) % 3]:
                poly.append(cut(a, b))
        F2 += [(poly[0], poly[i], poly[i + 1]) for i in range(1, len(poly) - 1)]
    F2 = np.array(F2)
    used, new = np.unique(F2, return_inverse=True)
    return [np.array(out[0])[used], new.reshape(-1, 3)] + [np.array(o)[used] for o in out[1:]]


def smooth_normals_at(P, F):
    _, same = np.unique(np.rint(P * 20000).astype(np.int64), axis=0, return_inverse=True)
    same = same.reshape(-1)
    a, b, c = (P[F[:, k]] for k in range(3))
    n = np.cross(b - a, c - a)
    total = np.zeros((same.max() + 1, 3))
    for k in range(3):
        np.add.at(total, same[F[:, k]], n)
    return unit(total[same])


def corner_normals(P, F, crease):
    """A lighting direction for every corner of every triangle; edges sharper than `crease` degrees stay sharp."""
    a, b, c = (P[F[:, k]] for k in range(3))
    area = np.cross(b - a, c - a)
    face = unit(area)
    _, same = np.unique(np.rint(P * 20000).astype(np.int64), axis=0, return_inverse=True)
    same = same.reshape(-1)
    at = {}
    for i, tri in enumerate(same[F]):
        for v in tri:
            at.setdefault(v, []).append(i)
    N = np.zeros((len(F), 3, 3))
    limit = math.cos(math.radians(crease))
    for i, tri in enumerate(same[F]):
        for k in range(3):
            near = np.array(at[tri[k]])
            near = near[face[near] @ face[i] >= limit] if len(near) > 1 else near
            n = area[near].sum(0)
            l = np.linalg.norm(n)
            N[i, k] = n / l if l > 1e-14 else face[i]
    bad = np.linalg.norm(N, axis=2) < 0.5
    N[bad] = [0, 0, 1]
    return N
