"""The gunboat itself, part by part, after the picture of the "ARMORED GUNBOAT - MK-V".
X = right, Y = forward, Z = up, in meters. The origin is the one of the game's fishing ship, whose
(hidden) deck, collision and floats we use: the water is at Z = -0.3 and the deck follows its deck."""
import os, sys
import numpy as np
from shapely.geometry import Polygon, box
import trimesh
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../QuadBike/tools"))
from geometry import Part, bent, curve, unit

WATER = -.30
TURRET = np.array((0, 4.45, 1.10))           # the turret turns around here
TRUNNION = np.array((0, .62, .62))          # from there: the guns tip up and down around here
GUN_X, MUZZLE = .31, 3.55                   # each barrel's distance from the middle, and its length from the trunnion
WHEEL = np.array((0, 1.33, 1.60))           # the steering wheel
KINDS = ["paint", "bottom", "rubber", "deck", "tread", "metal", "dark", "silver", "white", "glass", "bronze", "red", "teal", "writing", "inside", "lamp"]

DECK = np.array([(-9.6, .61), (-8, .57), (-7, .525), (-5.5, .418), (-4.5, .352), (-3, .332), (0, .315), (2.7, .364), (4.3, .428), (5.6, .461), (6.9, .58), (8, .67), (9, .76), (10.2, .84)])
deck_z = lambda y: np.interp(y, DECK[:, 0], DECK[:, 1])
# Along the boat: y, half width at the gunwale, its height, half width and height of the chine (the hard edge near the water), keel
HULL = np.array([(-9.35, 2.72, .86, 2.55, -.62, -.95), (-7, 2.90, .84, 2.68, -.68, -1.35), (-4, 3.00, .84, 2.76, -.72, -1.60), (-.6, 3.03, .85, 2.80, -.72, -1.66),
                 (.5, 3.03, 1.14, 2.80, -.72, -1.66), (2.5, 3.00, 1.16, 2.74, -.70, -1.66), (4.5, 2.84, 1.20, 2.50, -.62, -1.64), (6, 2.52, 1.25, 2.06, -.50, -1.58),
                 (7.2, 2.10, 1.31, 1.50, -.34, -1.48), (8.2, 1.56, 1.38, .90, -.12, -1.28), (9, 1.02, 1.45, .44, .14, -.86), (9.6, .55, 1.50, .16, .45, -.20), (10.05, .16, 1.54, .05, .85, .55)])


def station(y):
    return [np.interp(y, HULL[:, 0], HULL[:, i]) for i in range(1, 6)]


YS = np.unique(np.r_[np.linspace(-9.35, -.6, 15), np.linspace(-.6, .5, 5), np.linspace(.5, 10.05, 26)])


def side(y, t):
    """A point on the right side of the hull: t = 0 at the chine, 1 at the gunwale. The bow flares out."""
    w, top, cw, cz, _ = station(y)
    hollow = .10 * np.clip((y - 4) / 4, 0, 1) * np.sin(np.pi * t)
    return np.array((cw + (w - cw) * t - hollow, y, cz + (top - cz) * t))


def at_height(y, z):
    w, top, cw, cz, _ = station(y)
    return side(y, np.clip((z - cz) / (top - cz), 0, 1))


def both(half):
    """The same row of points on the left and on the right, from left to right, as one row."""
    return np.vstack([half[:0:-1] * (-1, 1, 1), half])


def plate(corners, holes=(), thick=.04, out=None, inner=None, edge=None):
    """A flat wall through four corners (bottom left, bottom right, top right, top left, seen from outside), with holes.
    Holes are polygons in meters, measured from the bottom left corner: along the bottom, and up."""
    a, b, c, d = np.asarray(corners, float)
    ex = unit(b - a); n = unit(np.cross(b - a, d - a)); ey = np.cross(n, ex)
    flat = lambda p: ((p - a) @ ex, (p - a) @ ey)
    shape = Polygon([flat(p) for p in (a, b, c, d)])
    for h in holes:
        shape = shape.difference(Polygon(h))
    # Four corners are rarely exactly flat. Bend the plate a little, so that it meets its neighbors without a gap.
    (bx, _), (cx, cy), (dx, dy) = flat(b), flat(c), flat(d)
    bend = ((c - a) @ n, (d - a) @ n)
    def lift(v, back=0.):
        low = np.clip(v[:, 1] / max(min(cy, dy), 1e-6), 0, 1)
        left, right = dx * low, bx + (cx - bx) * low
        u = np.clip((v[:, 0] - left) / np.maximum(right - left, 1e-6), 0, 1)
        return a + v[:, :1] * ex + v[:, 1:2] * ey + n * (low * (bend[0] * u + bend[1] * (1 - u)) - back)[:, None]
    for poly in getattr(shape, "geoms", [shape]):
        v, f = trimesh.creation.triangulate_polygon(poly, engine="earcut")
        front, back = lift(v)[f], lift(v, thick)[f]
        if (np.cross(front[:, 1] - front[:, 0], front[:, 2] - front[:, 0]) @ n).sum() < 0:
            front, back = front[:, ::-1], back[:, ::-1]
        out.tris += [tuple(t) for t in front]
        (inner or out).tris += [tuple(t[::-1]) for t in back]
        for ring in [poly.exterior, *poly.interiors]:
            r = np.array(ring.coords)[:-1]
            o, i = lift(r), lift(r, thick)
            turn = 1 if ring.is_ccw else -1
            hole = ring is not poly.exterior
            for k in range(len(r)):
                m = (k + 1) % len(r)
                q = (o[k], i[k], i[m], o[m])
                if (turn > 0) == hole:          # the exterior faces out, the edge of a hole faces into the hole
                    q = q[::-1]
                (edge if edge is not None and hole else out).quad(*q)
    return ex, ey, n, a


def rounded(x0, y0, x1, y1, r=.06):
    return list(box(x0 + r, y0 + r, x1 - r, y1 - r).buffer(r, quad_segs=3).exterior.coords)[:-1]


def frame_around(part, corners, hole, r=.022, back=-.006):
    """A rubber seal around a window."""
    a, b, _, d = np.asarray(corners, float)
    ex = unit(b - a); n = unit(np.cross(b - a, d - a)); ey = np.cross(n, ex)
    p = np.array([a + x * ex + y * ey - n * back for x, y in hole])
    part.tube(p, r, 5, closed=True)


def bolts(part, points, out, r=.018, h=.012):
    for p in points:
        part.lathe(p, out, [(0, r), (h * .7, r * .9), (h, r * .5), (h, 0)], 6)


def hull():
    P = {k: Part() for k in KINDS}
    paint, bottom, rubber, deck, tread, metal, dark, silver = (P[k] for k in ("paint", "bottom", "rubber", "deck", "tread", "metal", "dark", "silver"))
    # ----- Hull: green above, dark below the painted line -----
    line = lambda y: np.interp(y, [-9.35, 3, 7, 10.05], [-.14, -.12, -.06, .50])      # where the green ends
    up, low = [], []
    for y in YS:
        w, top, cw, cz, kz = station(y)
        z = max(line(y), cz + .02)
        up.append([at_height(y, zz) for zz in np.linspace(z, top, 6)])
        low.append([(0, y, kz), (cw * .5, y, kz + (cz - kz) * .46), (cw, y, cz), at_height(y, z)])
    up, low = np.array(up), np.array(low)
    for part, g in ((paint, up), (bottom, low)):
        start = len(part.tris)
        part.grid(g.transpose(1, 0, 2))
        t = np.array(part.tris[start:])                                # must face to the right
        if np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])[:, 0].sum() < 0:
            part.tris[start:] = [(a, c, b) for a, b, c in part.tris[start:]]
        part.mirror()
    ring = lambda g: np.vstack([g[::-1] * (-1, 1, 1), g])
    for part, g in ((paint, up[0]), (bottom, low[0][1:])):             # the flat stern
        r = ring(g)
        start = len(part.tris)
        part.fan(r)
        if np.cross(np.subtract(part.tris[start][1], part.tris[start][0]), np.subtract(part.tris[start][2], part.tris[start][0]))[1] > 0:
            part.tris[start:] = [(a, c, b) for a, b, c in part.tris[start:]]
    bottom.tris.append((low[0][1] * (-1, 1, 1), low[0][1], low[0][0]))
    # Bulwark: the inside of the low wall around the deck, and its top.
    half = lambda y, z, inset: np.array((max(at_height(y, z)[0] - inset, .02), y, z))
    inside = Part()
    inside.grid(np.array([[half(y, f(y), .07) for y in YS[:-1][::-1]] for f in (lambda y: deck_z(y) - .05, lambda y: station(y)[1] + .0)]))
    t = np.array(inside.tris)
    if np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])[:, 0].sum() > 0:
        inside.tris = [(a, c, b) for a, b, c in inside.tris]
    paint.add(inside.mirror())
    back = np.array([(-2.66, -9.28, .5), (2.66, -9.28, .5), (2.66, -9.28, .86), (-2.66, -9.28, .86)])
    paint.slab(back, (0, -.05, 0))
    # Deck plates with a raised pattern.
    rows = np.array([[(x * max(half(y, deck_z(y), .05)[0], .02), y, deck_z(y)) for x in np.linspace(-1, 1, 7)] for y in YS[:-1]])
    deck.grid(rows)
    for i, y in enumerate(np.arange(-9.1, 9.3, .21)):
        for j, x in enumerate(np.arange(-2.9, 2.95, .21)):
            edge = half(y, deck_z(y), .15)[0]
            if abs(x) > edge or (abs(x) < 1.72 and -2.9 < y < 2.7) or (abs(x) < .95 and 3.4 < y < 5.5) or (abs(x) < .62 and 6.15 < y < 7.35):
                continue
            s = 1 if (i + j) % 2 else -1
            z = deck_z(y) + .005
            a, b = np.array((.062, .062 * s, 0)), np.array((-.013 * s, .013, 0))
            c = np.array((x, y, z))
            q = [c - a, c - b, c + a, c + b]
            if np.cross(q[1] - q[0], q[2] - q[0])[2] < 0:
                q = q[::-1]
            tread.quad(*q)
    # ----- Rubber: the rail along the gunwale, thick around the bow, and a second one on the side -----
    def rail(ys, height, r, flat=1., out=.02):
        path = np.array([at_height(y, height(y)) + (out, 0, 0) for y in ys])
        d = unit(np.gradient(path, axis=0)); s = np.c_[d[:, 1], -d[:, 0], np.zeros(len(d))]; s = unit(s)
        a = np.arange(8) * 2 * np.pi / 8 + np.pi / 8
        return [p + np.cos(a)[:, None] * r * flat * n + np.sin(a)[:, None] * r * np.array((0, 0, 1.25)) for p, n in zip(path, s)]
    gun = lambda y: station(y)[1] - .02
    rubber.add(Part().loft(rail(YS[:-1], gun, .095)).mirror())
    rubber.add(Part().loft(rail(YS[YS > 7.0][:-1], lambda y: gun(y) - .05, .16, .8)).mirror())
    rubber.loft([np.array([(-w, y, z - .22), (w, y, z - .22), (w * 1.05, y, z + .08), (-w * 1.05, y, z + .08)]) for y, w, z in ((9.45, .55, 1.44), (9.95, .40, 1.47), (10.18, .24, 1.49))])
    ys2 = np.linspace(-9.2, 1.1, 14)
    low_rail = lambda y: np.interp(y, [-9.2, 1.1], [.34, .36])
    rubber.add(Part().loft(rail(ys2, low_rail, .065, .9)).mirror())
    # A cap of paint on top of the bulwark.
    cap = Part()
    cap.grid(np.array([[np.array((max(at_height(y, station(y)[1])[0] - d, .0), y, station(y)[1] + .012)) for y in YS[:-1]] for d in (.0, .11)]))
    if np.cross(np.subtract(cap.tris[0][1], cap.tris[0][0]), np.subtract(cap.tris[0][2], cap.tris[0][0]))[2] < 0:
        cap.tris = [(a, c, b) for a, b, c in cap.tris]
    paint.add(cap.mirror())
    # Welded seams: thin dark lines down the side, each with a row of rivets.
    for y in (-7.4, -4.9, -2.3, .9, 3.4, 5.9):
        for sx in (-1, 1):
            z0, z1 = line(y) + .03, station(y)[1] - .14
            g = np.array([[(at_height(yy, z) + (.004, 0, 0)) * (sx, 1, 1) for z in np.linspace(z0, z1, 5)] for yy in (y - .009, y + .009)])
            start = len(dark.tris)
            dark.grid(g)
            t = np.array(dark.tris[start:])
            if sx * np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])[:, 0].sum() < 0:
                dark.tris[start:] = [(a, c, b) for a, b, c in dark.tris[start:]]
            bolts(paint, [(at_height(yy, z) + (-.002, 0, 0)) * (sx, 1, 1) for yy in (y - .07, y + .07) for z in np.arange(z0 + .1, z1, .22)], (sx, 0, 0), .014, .010)
    # Towing eye under the bow, hawse pipes and exhausts at the stern.
    metal.tube([(0, 9.60 + .11 * np.sin(a), .02 + .11 * np.cos(a)) for a in np.linspace(0, 2 * np.pi, 11)[:-1]], .024, 6, closed=True)
    for sx in (-1, 1):
        dark.lathe(at_height(-8.5, .62) * (sx, 1, 1), (sx, 0, 0), [(-.01, .085), (.02, .085), (.02, .05), (.005, .045), (.005, 0)], 14)
        # Two dark exhausts with flaps, low on the stern.
        dark.add(Part().box((sx * 1.55, -9.39, -.05), (sx * 2.25, -9.33, .22)))
        metal.box((sx * 1.50, -9.42, .20), (sx * 2.30, -9.33, .26)); metal.box((sx * 1.50, -9.42, -.10), (sx * 2.30, -9.33, -.05))
        for k in range(4):
            metal.box((sx * (1.62 + .17 * k), -9.41, -.05), (sx * (1.66 + .17 * k), -9.36, .22))
    # The stern: a bar to step on, its braces, and a low gate.
    metal.tube(bent([(-2.5, -9.35, .42), (-2.5, -9.78, .42), (2.5, -9.78, .42), (2.5, -9.35, .42)], .15), .045, 8)
    for x in (-1.6, 0, 1.6):
        metal.tube([(x, -9.35, .05), (x, -9.78, .42)], .026, 6)
    dark.slab([(-.62, -9.358, .50), (-.60, -9.358, .50), (-.60, -9.358, .86), (-.62, -9.358, .86)], (0, -.004, 0)); dark.slab([(.60, -9.358, .50), (.62, -9.358, .50), (.62, -9.358, .86), (.60, -9.358, .86)], (0, -.004, 0))
    # ----- Propellers, shafts and rudders, under water -----
    for sx in (-1, 1):
        metal.tube([(sx * 1.05, -6.6, -1.20), (sx * 1.05, -9.62, -1.38)], .045, 8)
        metal.box((sx * 1.02, -9.15, -1.36), (sx * 1.08, -8.95, -.80))
        P["bronze"].lathe((sx * 1.05, -9.58, -1.38), (0, -1, 0), [(0, .07), (.14, .065), (.22, .03), (.23, 0)], 10)
        for k in range(4):
            a = k * np.pi / 2 + .3
            r, t = np.array((np.cos(a), 0, np.sin(a))), np.array((-np.sin(a), 0, np.cos(a)))
            c = np.array((sx * 1.05, -9.66, -1.38)); y = np.array((0, 1., 0))
            o = [c + r * .05 - t * .03 - y * .04, c + r * .22 - t * .13 - y * .07, c + r * .36 - t * .09 - y * .05, c + r * .39 + t * .03, c + r * .30 + t * .13 + y * .07, c + r * .05 + t * .03 + y * .04]
            P["bronze"].slab(o, np.cross(r, t) * .018)
        bottom.slab([(sx * 1.05 - .03, -9.85, -.62), (sx * 1.05 - .03, -10.30, -.64), (sx * 1.05 - .03, -10.24, -1.72), (sx * 1.05 - .03, -9.90, -1.66)], (.06, 0, 0))
        metal.tube([(sx * 1.05, -10.0, -.70), (sx * 1.05, -10.0, -.30)], .04, 8); metal.box((sx * 1.0, -10.06, -.36), (sx * 1.10, -9.33, -.28))

    # ----- Foredeck: hatch, bollards, chain stopper -----
    z = deck_z(6.75)
    paint.loft([np.array([(x * s, 6.75 + y * s, z + h + (y * .09)) for x, y in ((-.46, -.50), (.46, -.50), (.52, -.44), (.52, .44), (.46, .50), (-.46, .50), (-.52, .44), (-.52, -.44))]) for s, h in ((1.04, -.05), (1.04, .045), (1, .065))])
    bolts(metal, [(x, 6.75 + y, z + .063 + y * .09) for x in (-.40, .40) for y in (-.38, 0, .38)], (0, 0, 1), .025, .015)
    metal.tube(bent([(-.12, 6.45, z + .03), (-.12, 6.45, z + .10), (.12, 6.45, z + .10), (.12, 6.45, z + .03)], .03), .012, 6)
    def bollard(x, y, turn=0.):
        zb = deck_z(y)
        c, s = np.cos(turn), np.sin(turn)
        at = lambda u, v, w: (x + u * c - v * s, y + u * s + v * c, zb + w)
        dark.slab([at(-.07, -.20, 0), at(.07, -.20, 0), at(.07, .20, 0), at(-.07, .20, 0)], (0, 0, .03))
        for v in (-.11, .11):
            dark.lathe(at(0, v, .02), (0, 0, 1), [(0, .045), (.16, .042), (.17, .062), (.20, .062), (.21, .05), (.21, 0)], 10)
        dark.tube([at(0, -.22, .11), at(0, .22, .11)], .020, 6)
    for sx in (-1, 1):
        bollard(sx * 1.62, 6.05, sx * .25); bollard(sx * .62, 8.35, sx * .5); bollard(sx * 2.45, -8.5); bollard(sx * 2.52, -4.2)
    dark.box((-.16, 8.1, deck_z(8.4) - .03), (.16, 8.75, deck_z(8.4) + .10)); metal.tube([(0, 8.2, deck_z(8.3) + .13), (0, 9.3, 1.28)], .03, 6)
    metal.box((-.05, 7.45, deck_z(7.6)), (.05, 8.1, deck_z(7.8) + .06))

    # ----- Aft deck railing -----
    def rails(path, feet, top=1.62, mid=1.22):
        metal.tube(bent([(p[0], p[1], top) for p in path], .12), .026, 7)
        metal.tube([(p[0], p[1], mid) for p in path], .018, 6)
        for x, y in feet:
            metal.tube([(x, y, .80), (x, y, top)], .022, 6)
    for sx in (-1, 1):
        x = lambda y: sx * (station(y)[0] - .10)
        rails([(x(-5.1), -5.1), (x(-7), -7), (x(-8.6), -8.6)], [(x(y), y) for y in (-5.1, -6.3, -7.5, -8.6)])
        metal.tube([(x(-4.4), -4.4, .84), (x(-5.1), -5.1, 1.62)], .026, 7)
        metal.tube([(x(-4.75), -4.75, 1.22), (x(-5.1), -5.1, 1.22)], .018, 6)
        rails([(sx * 2.62, -9.10), (sx * 2.60, -9.27), (sx * 1.9, -9.27), (sx * .72, -9.27)], [(sx * 2.60, -9.25), (sx * 1.65, -9.27), (sx * .72, -9.27)])
    # Boxes and rope on the aft deck, out of the way.
    paint.box((-2.45, -7.9, deck_z(-7.4) - .05), (-1.75, -6.7, deck_z(-7.4) + .46)); dark.box((-2.47, -7.92, deck_z(-7.4) + .36), (-1.73, -6.68, deck_z(-7.4) + .385))
    for k in range(3):
        P["inside"].tube([(2.1 + (.30 - .03 * k) * np.cos(a), -7.4 + (.30 - .03 * k) * np.sin(a), deck_z(-7.4) + .035 + .06 * k) for a in np.linspace(0, 2 * np.pi, 19)[:-1]], .034, 6, closed=True)

    seats(P)
    cabin(P)
    return P


# The crew's seats on the aft deck: how far from the middle, and how far back each row is. Same numbers as in src/Seats.cs.
SEAT_X, SEAT_ROWS = 1.33, (-3.95, -4.80, -5.65, -6.50)


def seats(P):
    for y in SEAT_ROWS:
        z = deck_z(y)
        for sx in (-1, 1):
            x = sx * SEAT_X
            ring = lambda w, d, h, cy=0.: np.array([(x - w, y + cy - d, z + h), (x + w, y + cy - d, z + h), (x + w, y + cy + d, z + h), (x - w, y + cy + d, z + h)])
            P["metal"].loft([ring(.17, .15, -.03), ring(.17, .15, .02), ring(.07, .07, .05), ring(.07, .07, .20)])     # foot
            P["dark"].loft([ring(.24, .20, .19), ring(.25, .21, .22)])                                                 # pan
            P["rubber"].loft([ring(.24, .20, .22), ring(.255, .215, .245), ring(.25, .21, .285), ring(.20, .17, .30)])  # cushion
            lean = lambda w, h, t: np.array([(x - w, y - .29 - t - h * .12, z + h), (x + w, y - .29 - t - h * .12, z + h), (x + w, y - .21 - h * .12, z + h), (x - w, y - .21 - h * .12, z + h)])
            P["rubber"].loft([lean(.19, .30, -.02), lean(.235, .34, 0), lean(.235, .70, 0), lean(.18, .78, -.02)])      # back
            for side in (-1, 1):
                P["metal"].tube([(x + side * .21, y - .12, z + .21), (x + side * .21, y - .34, z + .22), (x + side * .21, y - .41, z + .62)], .018, 6)


# The cabin's outline at a few heights: half width of the front, y of the front, half width of the side, y where the side begins, y of the back
CABIN = {"deck": (.28, 1.15, 3.02, 1.95, 2.10, -3.05), "sill": (1.55, 1.10, 2.42, 1.86, 1.62, -3.02), "top": (2.42, .98, 1.92, 1.62, 1.18, -2.92), "roof": (2.88, .86, 1.52, 1.42, .86, -2.82)}


def corner(level, which, sx=1):
    z, fw, fy, sw, sy, by = CABIN[level]
    x, y = {"front": (fw, fy), "side": (sw, sy), "back": (sw, by)}[which]
    return np.array((sx * x, y, z))


def cabin(P):
    paint, inside, rubber, dark, metal = P["paint"], P["inside"], P["rubber"], P["dark"], P["metal"]
    wall = lambda c, holes=(): plate(c, holes, .05, paint, inside, rubber)
    def window(c, hole):
        wall(c, [hole]); frame_around(rubber, c, hole)
    # Front: armor below, two windows above.
    wall([corner("deck", "front"), corner("deck", "front", -1), corner("sill", "front", -1), corner("sill", "front")])
    c = [corner("sill", "front"), corner("sill", "front", -1), corner("top", "front", -1), corner("top", "front")]
    w, h = 2 * CABIN["sill"][1], np.linalg.norm(c[3] - c[0]) * .985
    holes = [rounded(.14, .14, w / 2 - .06, h - .16), rounded(w / 2 + .06, .14, w - .14, h - .16)]
    wall(c, holes)
    for hole in holes:
        frame_around(rubber, c, hole)
    for sx in (-1, 1):       # wipers
        P["dark"].tube([(sx * .55, 2.39, 1.66), (sx * .30, 2.19, 2.03)], .012, 5); P["dark"].tube([(sx * .36, 2.27, 1.86), (sx * .24, 2.13, 2.15)], .010, 5)
    wall([corner("top", "front"), corner("top", "front", -1), corner("roof", "front", -1), corner("roof", "front")])
    for sx in (-1, 1):
        order = lambda a, b, c_, d: [a, b, c_, d] if sx > 0 else [b, a, d, c_]
        k = lambda level, which: corner(level, which, sx)
        # The slanted corner pieces.
        wall(order(k("deck", "side"), k("deck", "front"), k("sill", "front"), k("sill", "side")))
        q = order(k("sill", "side"), k("sill", "front"), k("top", "front"), k("top", "side"))
        w = np.linalg.norm(q[1] - q[0]); ex = unit(q[1] - q[0]); n = unit(np.cross(q[1] - q[0], q[3] - q[0])); ey = np.cross(n, ex)
        top0, top1 = (q[3] - q[0]) @ ex, (q[2] - q[0]) @ ex; hh = (q[3] - q[0]) @ ey
        lean = lambda x, y: x + (top0 + (top1 - top0 - w) * x / w) * y / hh
        hole = [(lean(x, y), y) for x, y in rounded(.12, .13, w - .12, hh - .13)]
        window(q, hole)
        wall(order(k("top", "side"), k("top", "front"), k("roof", "front"), k("roof", "side")))
        # The sides. Forward is to the right on the right side... seen from outside, so "along" counts from the back there.
        low = order(k("deck", "back"), k("deck", "side"), k("sill", "side"), k("sill", "back"))
        mid = order(k("sill", "back"), k("sill", "side"), k("top", "side"), k("top", "back"))
        wall(low)
        long = np.linalg.norm(mid[1] - mid[0])
        at = lambda y0, y1: sorted((abs(y - (mid[0][1])) for y in (y0, y1)))
        a, b = at(.30, 1.28)
        window(mid, rounded(a, .13, b, .74))
        wall(order(k("top", "back"), k("top", "side"), k("roof", "side"), k("roof", "back")))
        door(P, sx)
        # A vent behind the door, and rivets along the edges.
        xs = lambda y, z: sx * (np.interp(z, [CABIN[l][0] for l in CABIN], [CABIN[l][3] for l in CABIN]))
        for i in range(6):
            z = 1.72 + .07 * i
            dark.add(Part().box((xs(0, z) - .01, -2.62, z), (xs(0, z) + sx * .016, -2.12, z + .035)))
        metal.tube(bent([(xs(0, 1.64) + sx * .015, -2.68, 1.66), (xs(0, 2.2) + sx * .015, -2.68, 2.18), (xs(0, 2.2) + sx * .015, -2.06, 2.18), (xs(0, 1.64) + sx * .015, -2.06, 1.66)], .03), .012, 5)
        bolts(paint, [(xs(0, z), y, z) for z in (.48, 1.47, 2.50) for y in np.arange(-2.8, 1.0, .38) if not (-1.95 < y < -.75)], (sx, 0, .1), .016, .012)
        # Handrail along the roof edge.
        metal.tube(bent([(sx * 1.38, -2.3, 2.88), (sx * 1.38, -2.3, 3.03), (sx * 1.38, .55, 3.03), (sx * 1.38, .55, 2.88)], .06), .018, 6)
        metal.tube([(sx * 1.38, -.9, 2.88), (sx * 1.38, -.9, 3.03)], .014, 5)
        dark.box((sx * .93, -2.9, 2.18), (sx * 1.05, -2.98, 2.42)); P["red"].lathe((sx * .99, -2.98, 2.30), (0, -1, 0), [(0, .045), (.05, .04), (.06, 0)], 10)
    # The back wall, with an open doorway and a vent.
    levels = ["deck", "sill", "top", "roof"]
    back = lambda l, sx: corner(l, "back", sx)
    for a, b in zip(levels, levels[1:]):
        c = [back(a, -1), back(a, 1), back(b, 1), back(b, -1)]
        w = 2 * CABIN[a][3]
        hole = {"deck": [(w / 2 - .46, -.2), (w / 2 + .46, -.2), (w / 2 + .46, 3), (w / 2 - .46, 3)], "sill": [(w / 2 - .46, -.2), (w / 2 + .46, -.2), (w / 2 + .46, .74), (w / 2 + .36, .84), (w / 2 - .36, .84), (w / 2 - .46, .74)]}.get(a)
        wall(c, [hole] if hole else [])
    edge = [(-.48, .30), (-.48, 2.30), (-.37, 2.41), (.37, 2.41), (.48, 2.30), (.48, .30)]
    by = lambda z: np.interp(z, [CABIN[l][0] for l in CABIN], [CABIN[l][5] for l in CABIN])
    metal.tube([(x, by(z) - .01, z) for x, z in edge], .030, 6)
    # That door stands open, folded back against the wall.
    paint.box((-1.42, -3.12, .42), (-.56, -3.07, 2.28)); rubber.box((-1.12, -3.13, 1.62), (-.86, -3.115, 1.98)); metal.tube(bent([(-.66, -3.12, 1.1), (-.66, -3.20, 1.1), (-.66, -3.20, 1.4), (-.66, -3.12, 1.4)], .03), .014, 6)
    for i in range(6):
        dark.box((.72, -3.03, 1.72 + .075 * i), (1.30, -3.005, 1.755 + .075 * i))
    # ----- Roof -----
    ring = lambda z, f: np.array([(x * f, y, z) for x, y in ((.86, 1.52), (-.86, 1.52), (-1.42, .86), (-1.42, -2.82), (1.42, -2.82), (1.42, .86))])
    brim = lambda z, out: np.array([(.90 + out, 1.56 + out, z), (-.90 - out, 1.56 + out, z), (-1.45 - out, .88 + out * .6, z), (-1.45 - out, -2.85 - out, z), (1.45 + out, -2.85 - out, z), (1.45 + out, .88 + out * .6, z)])
    paint.loft([brim(2.83, .0), brim(2.85, .05), brim(2.90, .05), brim(2.93, -.03)])
    inside.loft([ring(2.80, .97), ring(2.832, .97)])
    # Round hatch.
    paint.lathe((0, .35, 2.92), (0, 0, 1), [(0, .46), (.07, .46), (.09, .42), (.10, .30), (.12, 0)], 24)
    dark.tube([(.49 * np.cos(a), .35 + .49 * np.sin(a), 2.945) for a in np.linspace(0, 2 * np.pi, 25)[:-1]], .022, 6, closed=True)
    bolts(metal, [(.38 * np.cos(a), .35 + .38 * np.sin(a), 3.00) for a in np.linspace(0, 2 * np.pi, 9)[:-1]], (0, 0, 1), .018, .018)
    # Search lights: a big round one on the left (of the picture), a small square one on the right.
    metal.tube([(-.98, .95, 2.92), (-.98, .95, 3.12)], .03, 8); metal.tube([(-.98 + .21 * np.cos(a), .95, 3.32 + .21 * np.sin(a)) for a in np.linspace(-np.pi, 0, 9)], .018, 6)
    dark.lathe((-.98, .84, 3.32), (0, 1, 0), [(-.06, 0), (-.05, .09), (.03, .165), (.18, .175), (.20, .175), (.20, .15), (.17, .145), (.17, 0)], 18)
    P["teal"].lathe((-.98, 1.012, 3.32), (0, 1, 0), [(0, .148), (.015, .10), (.02, 0)], 18)
    metal.tube([(.95, .98, 2.92), (.95, .98, 3.05)], .025, 6); dark.box((.79, .93, 3.05), (1.11, 1.07, 3.25)); P["teal"].box((.82, 1.072, 3.08), (1.08, 1.08, 3.22))
    # Mast: a tapering box, a round radar, lights, the crossbar and the antennas.
    leg = lambda y, z, w, d: np.array([(-w, y - d, z), (w, y - d, z), (w, y + d, z), (-w, y + d, z)])
    paint.loft([leg(-1.62, 2.90, .17, .30), leg(-1.72, 3.05, .12, .22), leg(-1.90, 3.85, .075, .11), leg(-1.98, 4.45, .05, .06)])
    bolts(metal, [(x, y, 2.93) for x in (-.22, .22) for y in (-1.85, -1.62, -1.40)], (0, 0, 1), .022, .02)
    paint.slab([(-.26, -1.97, 2.92), (.26, -1.97, 2.92), (.26, -1.28, 2.92), (-.26, -1.28, 2.92)], (0, 0, .025))
    dark.box((-.13, -1.86, 3.55), (.13, -1.30, 3.60)); metal.tube([(0, -1.82, 3.30), (0, -1.36, 3.56)], .025, 6)
    P["white"].lathe((0, -1.38, 3.60), (0, 0, 1), [(0, .18), (.03, .29), (.15, .30), (.20, .27), (.235, .18), (.245, 0)], 24)
    dark.tube([(0, -1.98, 4.45), (0, -1.98, 4.95)], .028, 7); metal.tube([(-.48, -1.97, 4.35), (.48, -1.97, 4.35)], .018, 6)
    P["red"].lathe((.46, -1.97, 4.36), (0, 0, 1), [(0, .035), (.02, .05), (.13, .05), (.15, .03), (.15, 0)], 10); P["teal"].lathe((-.46, -1.97, 4.36), (0, 0, 1), [(0, .035), (.02, .05), (.13, .05), (.15, .03), (.15, 0)], 10)
    P["white"].lathe((0, -1.98, 4.95), (0, 0, 1), [(0, .04), (.10, .04), (.12, 0)], 10)
    for x, y, top in ((-1.22, -2.45, 5.55), (1.22, -2.45, 5.25), (.12, -2.0, 5.5)):
        z = 2.92 if abs(x) > 1 else 4.3
        dark.lathe((x, y, z), (0, 0, 1), [(0, .035), (.12, .03), (.14, 0)], 8); dark.tube([(x, y, z + .1), (x, y, top)], .009, 4)
    # ----- Inside: console with the wheel's post, a seat, gauges -----
    inside.loft([np.array([(-.95, y0, z), (.95, y0, z), (1.0, y1, z), (-1.0, y1, z)]) for z, y0, y1 in ((.28, 1.62, 2.3), (1.28, 1.56, 2.2), (1.46, 1.75, 2.15))])
    for x, r in ((-.62, .085), (-.40, .06), (.40, .06), (.62, .085)):
        P["silver"].lathe((x, 1.645, 1.37), (0, -.45, .9), [(0, r), (.02, r), (.02, r * .85), (.012, 0)], 14); P["white"].lathe((x, 1.640, 1.378), (0, -.45, .9), [(0, r * .84), (.004, 0)], 12)
    metal.tube([(0, 1.66, 1.36), (0, 1.36, 1.58)], .032, 8)
    for x in (.80, .88):
        metal.tube([(x, 1.62, 1.38), (x, 1.56, 1.56)], .012, 5); P["red" if x < .85 else "dark"].lathe((x, 1.56, 1.55), (0, -.3, 1), [(0, .02), (.03, .03), (.06, .02), (.06, 0)], 8)
    for sx in (-1, 1):
        rubber.box((sx * 1.15, -2.6, .68), (sx * 1.62, -1.0, .78)); inside.box((sx * 1.18, -2.58, .28), (sx * 1.60, -1.02, .68)); rubber.box((sx * 1.60, -2.6, .78), (sx * 1.66, -1.0, 1.25))


def door(P, sx):
    """The side door: closed, with a small window, hinges and a handle."""
    z, w = [CABIN[l][0] for l in CABIN], [CABIN[l][3] for l in CABIN]
    x = lambda h, out: sx * (np.interp(h, z, w) + out)
    def shape(y0, y1, z0, z1, r, out, thick, part):
        o = np.array(list(box(y0 + r, z0 + r, y1 - r, z1 - r).buffer(r, quad_segs=3).exterior.coords)[:-1])
        for lo, hi in ((z0, 1.55), (1.55, z1)):                         # the wall bends at the sill, so the door does too
            piece = Polygon(o).intersection(box(y0 - 1, lo, y1 + 1, hi))
            if piece.area < 1e-6:
                continue
            q = np.array(piece.exterior.coords)[:-1]
            part.loft([[(x(h, out - thick), y, h) for y, h in q], [(x(h, out), y, h) for y, h in q]])
    shape(-1.88, -.82, .40, 2.42, .14, .012, .02, P["rubber"]); shape(-1.82, -.88, .46, 2.36, .12, .040, .05, P["paint"])
    shape(-1.56, -1.14, 1.78, 2.16, .05, .052, .02, P["rubber"]); shape(-1.52, -1.18, 1.82, 2.12, .04, .056, .01, P["glass"])
    P["metal"].tube(bent([(x(1.2, .03), -1.70, 1.15), (x(1.2, .10), -1.70, 1.15), (x(1.45, .10), -1.70, 1.45), (x(1.45, .03), -1.70, 1.45)], .03), .016, 6)
    for h in (.75, 1.35, 2.05):
        P["metal"].box((x(h, .0), -.90, h - .06), (x(h, .062), -.76, h + .06))
    P["metal"].tube(bent([(x(.9, .0), -2.02, .85), (x(.9, .09), -2.02, .85), (x(2.0, .09), -2.02, 2.0), (x(2.0, .0), -2.02, 2.0)], .05), .016, 6)
    # The panel next to the door, with bolts.
    shape(-.62, -.02, .55, 1.40, .05, .014, .02, P["paint"])
    bolts(P["metal"], [(x(h, .012), y, h) for y in (-.56, -.08) for h in (.62, .98, 1.33)], (sx, 0, 0), .018, .012)


def pedestal(P):
    """What the turret stands on. It belongs to the hull, because it doesn't turn."""
    z0, z1 = deck_z(4.45) - .05 - TURRET[2], 0
    P["paint"].lathe(TURRET, (0, 0, 1), [(z0, 1.02), (z0 + .08, 1.02), (-.14, .98), (-.14, 0)], 32)
    P["dark"].lathe(TURRET, (0, 0, 1), [(-.16, 1.0), (-.15, 1.20), (-.06, 1.20), (-.05, 1.06), (-.005, 1.04), (-.005, 0)], 36)
    bolts(P["metal"], [TURRET + (1.13 * np.cos(a), 1.13 * np.sin(a), -.06) for a in np.linspace(0, 2 * np.pi, 25)[:-1]], (0, 0, 1), .032, .03)


def turret():
    """Everything that turns, around (0, 0, 0)."""
    P = {k: Part() for k in KINDS}
    paint, dark, metal = P["paint"], P["dark"], P["metal"]
    dark.lathe((0, 0, 0), (0, 0, 1), [(0, 0), (0, .96), (.07, .94), (.07, 0)], 32)
    # A faceted shell. Each ring: front half width, y of the front, full half width, y where the sides start and end, back half width, y of the back.
    def ring(z, fw, fy, w, ya, yb, bw, by):
        return np.array([(fw, fy, z), (-fw, fy, z), (-w, ya, z), (-w, yb, z), (-bw, by, z), (bw, by, z), (w, yb, z), (w, ya, z)])
    rings = [ring(.06, .62, .86, .98, .42, -.72, .60, -1.12), ring(.34, .66, 1.04, 1.10, .48, -.86, .66, -1.34), ring(.78, .60, .74, .98, .30, -.86, .58, -1.28), ring(1.12, .44, .12, .70, -.05, -.70, .44, -1.02)]
    # The front is open in two slots where the barrels come out, so it is built from flat plates.
    names = range(8)
    for k, (a, b) in enumerate(zip(rings, rings[1:])):
        for i in names:
            j = (i + 1) % 8
            c = [a[i], a[j], b[j], b[i]]
            holes = []
            if i == 0 and k in (0, 1, 2):
                w = np.linalg.norm(a[j] - a[i])
                for x in (-GUN_X, GUN_X):
                    lo = {0: .12, 1: -.2, 2: -.2}[k]; hi = {0: 9, 1: 9, 2: .34}[k]
                    holes.append([(w / 2 + x - .165, lo), (w / 2 + x + .165, lo), (w / 2 + x + .165, hi), (w / 2 + x - .165, hi)])
            plate(c, holes, .05, paint, dark, dark)
    top = rings[-1]
    c = top.mean(0) + (0, 0, .02)
    paint.tris += [(c, top[i], top[(i + 1) % 8]) if np.cross(top[i] - c, top[(i + 1) % 8] - c)[2] > 0 else (c, top[(i + 1) % 8], top[i]) for i in range(8)]
    dark.box((-.50, -.55, .15), (.50, .10, .92))                          # the dark inside behind the slots
    # Bolts along the edges, side boxes, sight slit, hatch and lifting eyes.
    for a, b in ((rings[1], rings[2]), (rings[2], rings[3])):
        for i in (1, 2, 3, 4, 5, 6, 7):
            j = (i + 1) % 8
            n = unit(np.cross(a[j] - a[i], b[i] - a[i]))
            inner = lambda u, v: (a[i] * (1 - u) + a[j] * u) * (1 - v) + (b[i] * (1 - u) + b[j] * u) * v
            bolts(metal, [inner(u, v) for u, v in ((.10, .12), (.5, .12), (.90, .12), (.10, .88), (.90, .88))], n, .017, .013)
    for sx in (-1, 1):
        dark.box((sx * 1.00, .02, .46), (sx * 1.085, .30, .66)); paint.box((sx * .96, .00, .44), (sx * 1.075, .32, .68))
        metal.tube(bent([(sx * .42, -.66, 1.11), (sx * .42, -.66, 1.20), (sx * .42, -.84, 1.20), (sx * .42, -.84, 1.07)], .03), .014, 6)
    paint.lathe((0, -.52, 1.11), (0, 0, 1), [(0, .30), (.05, .30), (.065, .27), (.07, 0)], 18)
    bolts(metal, [(.24 * np.cos(a), -.52 + .24 * np.sin(a), 1.172) for a in np.linspace(0, 2 * np.pi, 7)[:-1]], (0, 0, 1), .016, .012)
    return P


def gun():
    """One barrel, around the point where it tips. It points forward."""
    P = {k: Part() for k in KINDS}
    dark, metal = P["dark"], P["metal"]
    dark.lathe((0, 0, 0), (1, 0, 0), [(-.15, 0), (-.15, .22), (.15, .22), (.15, 0)], 20)
    dark.lathe((0, -.35, 0), (0, 1, 0), [(0, 0), (0, .12), (.55, .13), (.62, .125)] + [(.66 + .06 * k + d, .128 - .003 * k + r) for k in range(13) for d, r in ((0, .0), (.012, .022), (.036, .022), (.048, .0))] + [(1.50, .088), (1.50, 0)], 18)
    metal.lathe((0, 1.0, 0), (0, 1, 0), [(0, 0), (0, .080), (1.0, .072), (2.18, .064), (2.20, .088), (2.24, .094), (2.52, .094), (2.55, .088), (2.55, .050), (2.25, .046), (2.25, 0)], 18)
    metal.lathe((0, 2.05, 0), (0, 1, 0), [(0, .07), (.01, .088), (.10, .088), (.11, .07)], 16)
    return P


def wheel():
    """The steering wheel, around its middle. It faces the helmsman."""
    P = {k: Part() for k in KINDS}
    axis = unit((0, -.80, .60)); s = np.array((1., 0, 0)); u = np.cross(axis, s)
    P["rubber"].tube([.20 * (np.cos(a) * s + np.sin(a) * u) for a in np.linspace(0, 2 * np.pi, 25)[:-1]], .016, 7, closed=True)
    for a in (np.pi / 2, np.pi * 7 / 6, np.pi * 11 / 6):
        P["metal"].tube([axis * -.02, .20 * (np.cos(a) * s + np.sin(a) * u)], .011, 5)
    P["metal"].lathe(axis * -.04, axis, [(0, 0), (0, .035), (.05, .035), (.06, 0)], 12)
    return P


def whole_hull():
    P = hull()
    pedestal(P)
    return P


# Words on the hull: text, y of the middle, height of the middle, how tall the letters are.
LABEL = ("HVY-04", 6.35, .62, .44)
