"""Building blocks for the quad bike model. X = right, Y = forward, Z = up, in meters."""
import numpy as np


def unit(v):
    v = np.asarray(v, float)
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


def curve(points, steps=6, closed=False):
    """Extra points in between, so a path that is given by a few points bends smoothly (Catmull-Rom)."""
    p = np.asarray(points, float)
    n = len(p)
    out = []
    for i in range(n if closed else n - 1):
        get = (lambda k: p[k % n]) if closed else (lambda k: p[min(max(k, 0), n - 1)])
        a, b, c, d = get(i - 1), get(i), get(i + 1), get(i + 2)
        for t in np.arange(steps) / steps:
            out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out if closed else out + [p[-1]])


class Part:
    """A bag of triangles of one kind (paint, rubber, ...)."""

    def __init__(self):
        self.tris = []

    def quad(self, a, b, c, d):
        self.tris += [(a, b, c), (a, c, d)]

    def grid(self, g, wrap=False):
        """A surface through rows of points. Seen from outside, rows go up and points go right."""
        rows, cols = g.shape[:2]
        for i in range(rows - 1):
            for j in range(cols if wrap else cols - 1):
                k = (j + 1) % cols
                self.quad(g[i, j], g[i, k], g[i + 1, k], g[i + 1, j])

    def outward(self, start):
        """Turns the newest triangles over if they face into the solid that they form."""
        t = np.array(self.tris[start:], float)
        t = t - t.reshape(-1, 3).mean(0)
        if np.einsum("ij,ij->", t[:, 0], np.cross(t[:, 1], t[:, 2])) < 0:
            self.tris[start:] = [(a, c, b) for a, b, c in self.tris[start:]]
        return self

    def fan(self, ring, flip=False):
        c = ring.mean(0)
        for i in range(len(ring)):
            a, b = ring[i], ring[(i + 1) % len(ring)]
            self.tris.append((c, b, a) if flip else (c, a, b))

    def loft(self, rings):
        """A solid through a list of rings."""
        g, start = np.array(rings), len(self.tris)
        self.grid(g, wrap=True)
        self.fan(g[0], flip=True)
        self.fan(g[-1])
        return self.outward(start)

    def tube(self, path, r, sides=8, closed=False):
        path = np.asarray(path, float)
        n = len(path)
        d = unit(np.roll(path, -1, 0) - np.roll(path, 1, 0)) if closed else unit(np.gradient(path, axis=0))
        side = unit(np.cross(d[0], [0, 0, 1] if abs(d[0][2]) < .9 else [1, 0, 0]))
        a = np.arange(sides) * 2 * np.pi / sides
        rings = []
        for i in range(n):
            side = unit(side - d[i] * (side @ d[i]))
            up = np.cross(d[i], side)
            rings.append(path[i] + r * (np.cos(a)[:, None] * side + np.sin(a)[:, None] * up))
        if closed:
            start = len(self.tris)
            self.grid(np.array(rings + rings[:1]), wrap=True)
            self.outward(start)
        else:
            self.loft(rings)
        return self

    def lathe(self, center, axis, profile, sides=24):
        """Turned on a lathe: pairs of (distance along the axis, radius), outside first then back through the inside."""
        axis = unit(axis)
        s = unit(np.cross(axis, [0, 0, 1] if abs(axis[2]) < .9 else [0, 1, 0]))
        u = np.cross(axis, s)
        a = np.arange(sides) * 2 * np.pi / sides
        ring = np.cos(a)[:, None] * s + np.sin(a)[:, None] * u
        start = len(self.tris)
        self.grid(np.array([np.asarray(center) + axis * z + ring * max(r, 1e-5) for z, r in profile]), wrap=True)
        return self.outward(start)

    def box(self, lo, hi, turn=None):
        lo, hi = np.minimum(lo, hi), np.maximum(lo, hi)
        ring = lambda z: np.array([(lo[0], lo[1], z), (hi[0], lo[1], z), (hi[0], hi[1], z), (lo[0], hi[1], z)], float)
        g = np.array([ring(lo[2]), ring(hi[2])])
        if turn is not None:
            g = turn(g)
        return self.loft(g)

    def sheet(self, g, thick):
        """A bent plate: the surface itself, a second one just under it, and the edges."""
        n = unit(np.cross(np.gradient(g, axis=1), np.gradient(g, axis=0)))
        b, start = g - n * thick, len(self.tris)
        self.grid(g)
        self.grid(b[:, ::-1])
        for outer, inner in ((g[0], b[0]), (g[:, -1], b[:, -1]), (g[-1][::-1], b[-1][::-1]), (g[::-1, 0], b[::-1, 0])):
            self.grid(np.array([inner, outer]))
        return self.outward(start)

    def mirror(self):
        """The same again on the other side."""
        self.tris += [tuple(np.array(p) * (-1, 1, 1) for p in (a, c, b)) for a, b, c in list(self.tris)]
        return self

    def add(self, other):
        self.tris += other.tris
        return self

    def array(self):
        t = np.array(self.tris, float).reshape(-1, 3, 3)
        area = np.linalg.norm(np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]), axis=1)
        return t[area > 1e-10]


def superellipse(y, cx, cz, half_w, half_h, power=3.0, n=20):
    """A rounded rectangle standing across the bike at y. Counter-clockwise seen from the front (looking back)."""
    a = np.arange(n) * 2 * np.pi / n
    c, s = np.cos(a), np.sin(a)
    f = lambda v: np.sign(v) * np.abs(v) ** (2 / power)
    return np.c_[cx - half_w * f(c), np.full(n, y), cz + half_h * f(s)]


def smooth_normals(t, crease):
    """Corners share their lighting direction with the neighbors that bend less than the crease angle."""
    face = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])
    flat = unit(face)
    keys = np.round(t.reshape(-1, 3) * 20000).astype(np.int64)
    _, where = np.unique(keys, axis=0, return_inverse=True)
    where = where.reshape(-1)
    order = np.argsort(where)
    groups = np.split(order, np.flatnonzero(np.diff(where[order])) + 1)
    out = np.zeros((len(t) * 3, 3))
    limit = np.cos(np.radians(crease))
    for g in groups:
        f = g // 3
        near = (flat[f] @ flat[f].T) >= limit
        out[g] = unit(near @ face[f])
    return out.reshape(-1, 3, 3)
