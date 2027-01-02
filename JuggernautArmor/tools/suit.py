"""The design of the juggernaut suit: every plate, strap and rivet, placed around the game's own body."""
import math
import numpy as np
from shapes import *
from shapes import Around, Part

PLATE, CLOTH, DARK, BOOT, GLASS = "plate", "cloth", "dark", "boot", "glass"


def samples(mesh, count=60000, seed=1):
    """Random points all over a mesh, with the bones that move them."""
    P, F = mesh["P"], mesh["F"]
    a, b, c = (P[F[:, k]] for k in range(3))
    area = np.linalg.norm(np.cross(b - a, c - a), axis=1)
    rng = np.random.default_rng(seed)
    f = rng.choice(len(F), count, p=area / area.sum())
    u, v = rng.random((2, count))
    flip = u + v > 1
    u[flip], v[flip] = 1 - u[flip], 1 - v[flip]
    pts = a[f] * (1 - u - v)[:, None] + b[f] * u[:, None] + c[f] * v[:, None]
    near = F[f, np.argmax([1 - u - v, u, v], 0)]
    full = np.zeros((count, 28))
    for k in range(4):
        np.add.at(full, (np.arange(count), mesh["bones"][near, k]), mesh["weights"][near, k])
    return pts, full


def ease(t):
    """0 to 1 with a soft start and end."""
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


class Body:
    """The shapes that everything is measured from."""

    def __init__(self, game):
        body, feet, hands = game["body"], game["feet"], game["hands"]
        pts, w = samples(body)
        fp, fw = samples(feet, 30000)
        pts, w = np.vstack([pts, fp]), np.vstack([w, fw])
        arm = w[:, R_UPPERARM:R_FINGER + 1].sum(1) + w[:, 15:21].sum(1)
        leg = w[:, [R_THIGH, R_CALF, R_FOOT, R_TOE]].sum(1)
        right = pts[:, 0] > 0
        J = JOINTS
        torso = pts[arm < 0.5]
        torso = np.vstack([torso, torso * [-1, 1, 1]])
        self.torso = Around(torso[torso[:, 2] > 0.84], (0, .015, 0), (0, .015, 1), (0, 1, 0), 0.86, 1.47, (3, 1.5))
        self.yoke = Around(torso[torso[:, 2] > 1.2], (0, .0, 1.27), (1, .0, 1.27), (0, 1, 0), 0.05, 0.19, (1.5, 1.5))
        self.neck = Around(torso[torso[:, 2] > 1.40], (0, -.005, 0), (0, .03, 1.0), (0, 1, 0), 1.44, 1.52, (2, 2), keep=.12)
        self.upper = Around(pts[right & (arm > .5)], J[R_UPPERARM], J[R_FOREARM], OUTSIDE, 0.0, 0.30, (2.5, 2))
        self.fore = Around(pts[right & (arm > .5)], J[R_FOREARM], J[R_HAND], OUTSIDE, -0.03, 0.24, (2, 2))
        self.thigh = Around(pts[right & (leg > .4)], J[R_THIGH], J[R_CALF], (1, .25, 0), 0.03, 0.44, (2.5, 2))
        knee0 = np.array(J[R_CALF]) + [0, 0, .12]
        self.knee = Around(pts[right], knee0, np.array(J[R_CALF]) - [0, .01, .12], (.05, 1, 0), 0.0, 0.24, (3, 2), keep=.16)
        self.shin = Around(pts[right], J[R_CALF], J[R_FOOT], (.08, 1, 0), -0.02, 0.40, (2, 2), keep=.14)
        low = fp[(fp[:, 0] > 0) & (fp[:, 2] < .115)]
        heel, toe = low[low[:, 1] < -.10].mean(0), low[low[:, 1] > .15].mean(0)
        self.last = Around(low, (heel[0], low[:, 1].min(), .045), (toe[0], low[:, 1].max(), .034), (0, 0, 1), 0.0, 0.29, (2.5, 3), keep=.095)
        self.game = game


JOINTS = {R_THIGH: (.100, .020, .914), R_CALF: (.132, -.007, .497), R_FOOT: (.164, -.056, .092), R_UPPERARM: (.186, -.014, 1.414),
          R_FOREARM: (.427, -.024, 1.255), R_HAND: (.650, -.009, 1.107)}
OUTSIDE = (.55, 0, .83)   # away from the body, for an arm held out to the side


def weave(P, scale=1.0):
    """Cloth folds: smooth ripples that run mostly across the limbs."""
    rng = np.random.default_rng(7)
    h = np.zeros(len(P))
    for _ in range(14):
        k = rng.normal(size=3) * [26, 26, 48]
        h += np.sin(P @ k + rng.random() * 6.3)
    return h / 5 * scale


def cloth_from(mesh, loosen, folds, material=CLOTH, keep=None, uv_scale=2.0, times=1, name=""):
    """Clothing: the game's own body surface, moved outward and wrinkled. It keeps the body's bone weights,
    so it bends exactly like the skin below it."""
    P, F, uv, bones, weights = mesh["P"], mesh["F"], mesh["uv"], mesh["bones"], mesh["weights"]
    full = np.zeros((len(P), 28))
    for k in range(4):
        np.add.at(full, (np.arange(len(P)), bones[:, k]), weights[:, k])
    for _ in range(times):
        P, F, uv, full = split(P, F, uv, full)
    if keep is not None:
        P, F, uv, full = clip(P, F, keep(P), uv, full)
    N = smooth_normals_at(P, F)
    P2 = P + N * (loosen(P) + weave(P, folds))[:, None]
    top = np.argsort(-full, 1)[:, :4]
    w = np.take_along_axis(full, top, 1)
    w /= w.sum(1, keepdims=True)
    return Part(material, P2, F, uv * uv_scale, np.where(w > 0, top, 0), w, crease=75, name=name)


def both(parts):
    return parts + [p.mirrored() for p in parts]


def rivets(surface, spots, rigging, out, radius=0.0055, size=0.13, material=PLATE, bulge=None):
    made = []
    for x, y in spots:
        a = math.degrees(x / size)
        h = bulge(np.array([x]), np.array([y]))[0] if bulge else 0
        p, q = surface.at(a, np.array(y), out + h), surface.at(a, np.array(y), out + h + .02)
        made.append(disc(material, p - unit(q - p) * .001, q - p, radius, radius * .75, rigging, n=8))
    return made


# ------------------------------------------------------------------ body armor

def body_armor(b):
    T, parts = b.torso, []
    chest, belly, hips = rig(SPINE2=.7, SPINE1=.3), rig(SPINE1=.65, SPINE=.35), rig(PELVIS=1)

    def loosen(P):
        legs = np.clip((.80 - P[:, 2]) / .15, 0, 1) * np.clip((P[:, 2] - .36) / .08, .35, 1)
        arms = np.clip((abs(P[:, 0]) - .22) / .08, 0, 1) * np.clip((.60 - abs(P[:, 0])) / .1, .2, 1)
        return .009 + .018 * legs + .016 * arms
    parts.append(cloth_from(b.game["body"], loosen, .0085, keep=lambda P: np.minimum(1.50 - P[:, 2], .598 - abs(P[:, 0])), name="fatigues"))

    # The padded vest under the plates.
    parts.append(band(CLOTH, T, [.995, 1.01, 1.08, 1.20, 1.32, 1.375, 1.385], [.012, .030, .034, .034, .030, .022, .006], rig(SPINE2=.4, SPINE1=.45, SPINE=.15), n=56, name="vest"))

    # Chest plate: a flat middle with slanted sides, like the facets in the drawing.
    def facets(x, y):
        slope = ease((abs(x) - .060) / .085)
        return .016 - .020 * slope + .006 * ease((y - 1.21) / .07) - .012 * ease((y - 1.32) / .07)
    up = [(-.125, 1.225), (-.080, 1.205), (.080, 1.205), (.125, 1.225), (.158, 1.285), (.148, 1.335), (.095, 1.392), (-.095, 1.392), (-.148, 1.335), (-.158, 1.285)]
    parts.append(plate(PLATE, T, up, chest, .036, .018, .010, facets, name="chest"))
    parts += rivets(T, [(s * x, y) for s in (-1, 1) for x, y in ((.132, 1.240), (.138, 1.322), (.088, 1.376))], chest, .054, bulge=facets)
    # Two rows of belly plates.
    flat = lambda x, y: .010 - .016 * ease((abs(x) - .05) / .09)
    for y0, y1, w0, w1, r in ((1.118, 1.198, .118, .128, rig(SPINE1=.8, SPINE2=.2)), (1.035, 1.112, .112, .118, belly)):
        parts.append(plate(PLATE, T, [(-w0 + .025, y0), (w0 - .025, y0), (w0, y0 + .025), (w1, y1 - .018), (w1 - .03, y1), (-w1 + .03, y1), (-w1, y1 - .018), (-w0, y0 + .025)],
                           r, .036, .017, .008, flat, longest=.014, name="belly"))
        parts += rivets(T, [(s * (w0 - .020), (y0 + y1) / 2) for s in (-1, 1)], r, .053, bulge=flat)
    # Side plates.
    side = []
    for y0, y1, r in ((1.120, 1.215, rig(SPINE1=.8, SPINE2=.2)), (1.035, 1.112, belly)):
        side.append(plate(PLATE, T, rounded([(.140, y0), (.262, y0), (.262, y1), (.140, y1)], .014), r, .036, .014, .007, name="side"))
        side += rivets(T, [(.156, y1 - .016), (.246, y1 - .016), (.156, y0 + .016), (.246, y0 + .016)], r, .050, .0045)
    parts += both(side)
    # Back plate, and a lower one under it.
    back = Turned(T, 180)
    def spine_ridge(x, y):
        return .012 - .016 * ease((abs(x) - .06) / .09)
    parts.append(plate(PLATE, back, [(-.105, 1.135), (.105, 1.135), (.140, 1.170), (.158, 1.285), (.140, 1.345), (.090, 1.400), (-.090, 1.400), (-.140, 1.345), (-.158, 1.285), (-.140, 1.170)],
                       chest, .036, .018, .010, spine_ridge, name="back"))
    parts += rivets(back, [(s * x, y) for s in (-1, 1) for x, y in ((.100, 1.155), (.140, 1.285), (.085, 1.382))], chest, .054, bulge=spine_ridge)
    parts.append(plate(PLATE, back, rounded([(-.120, 1.035), (.120, 1.035), (.128, 1.126), (-.128, 1.126)], .018), belly, .036, .015, .008, name="lower back"))

    # Shoulder straps with buckles.
    Y = b.yoke
    strap = []
    for lo, hi, out in ((24, 150, .024),):
        a = np.linspace(lo, hi, 24)
        path = Y.at(a, np.full(24, .122), np.full(24, out) - .008 * np.sin(np.radians(a)) ** 4)
        up_ = np.tile([1., 0, 0], (24, 1))
        strap.append(sweep(CLOTH, path, up_, .026, .008, rig(SPINE2=.75, R_CLAVICLE=.25), name="strap"))
        strap.append(sweep(DARK, path[3:8] + unit(path[3:8] - Y.o - [.122, 0, 0]) * .008, up_[3:8], .020, .005, rig(SPINE2=.75, R_CLAVICLE=.25), name="strap webbing"))
        for i in (4, 9):
            d = unit(path[i + 1] - path[i - 1])
            n = np.cross([1., 0, 0], d)
            n = n if n @ (path[i] - Y.o - [.122, 0, 0]) > 0 else -n
            strap.append(box(DARK, path[i] + n * .012, [1, 0, 0], d, n, (.028, .009, .007), rig(SPINE2=.75, R_CLAVICLE=.25), name="buckle"))
    parts += both(strap)

    # Tall collar. It opens a little at the front, under the chin.
    a = np.linspace(0, 360, 49)
    dip = np.cos(np.radians(a))
    rows = []
    for z, rx, ry, y0 in ((1.385, .125, .118, .0), (1.400, .142, .136, .0), (1.465, .146, .142, .008), (1.548, .140, .144, .018), (1.564, .133, .137, .020), (1.558, .124, .128, .020), (1.455, .112, .110, .010)):
        high = z - (.030 * np.clip(dip, 0, 1) ** 2 if z > 1.5 else 0) + (.006 * np.clip(-dip, 0, 1) if z > 1.5 else 0)
        rows.append(np.c_[np.sin(np.radians(a)) * rx, y0 + np.cos(np.radians(a)) * ry, high * np.ones(49)])
    G = np.array(rows)
    G[:, -1] = G[:, 0]
    along = np.r_[0, np.cumsum(np.linalg.norm(np.diff(G[:, 12], axis=0), axis=1))]
    uv = np.stack([np.tile(np.radians(a) * .13, (len(rows), 1)), np.tile(along[:, None], (1, 49))], -1)
    from shapes import _grid_faces
    collar = Part(PLATE, G.reshape(-1, 3), _grid_faces(len(rows), 49), uv.reshape(-1, 2), *rig(SPINE2=.75, NECK=.25), crease=80, name="collar")
    outside = collar.F[:len(collar.F) * 3 // 6]
    a_, b_, c_ = (collar.P[outside[:, k]] for k in range(3))
    if np.einsum("ij,ij->", np.cross(b_ - a_, c_ - a_), (a_ + b_ + c_) / 3 * [1, 1, 0]) < 0:
        collar.F = collar.F[:, ::-1]
    parts.append(collar)
    for s in (-1, 1):
        for ang in (28, 75, 130):
            p = np.array([math.sin(math.radians(ang)) * .143 * s, .004 + math.cos(math.radians(ang)) * .136, 1.428])
            parts.append(disc(PLATE, p, [p[0], p[1], 0], .006, .005, rig(SPINE2=.75, NECK=.25), n=8))

    # Belt.
    belt = rig(PELVIS=.8, SPINE=.2)
    parts.append(band(DARK, T, [.945, .948, 1.000, 1.003], [.006, .040, .040, .006], belt, n=56, name="belt"))
    parts.append(band(PLATE, T, [.953, .956, .992, .995], [.038, .046, .046, .038], belt, a0=22, a1=338, n=52, name="belt cover"))
    front = T.at(0, np.array(.974), .046)
    parts.append(box(DARK, front, [1, 0, 0], [0, 0, 1], [0, 1, 0], (.036, .024, .009), belt, name="buckle"))
    parts.append(box(DARK, front + [0, .009, 0], [1, 0, 0], [0, 0, 1], [0, 1, 0], (.016, .014, .005), belt, name="buckle"))
    for s in (-1, 1):
        parts.append(box(DARK, T.at(s * 24, np.array(.974), .048), T.at(s * 30, np.array(.974), 0) - T.at(s * 18, np.array(.974), 0), [0, 0, 1],
                         T.at(s * 24, np.array(.974), .1) - T.at(s * 24, np.array(.974), 0), (.008, .025, .006), belt, name="belt loop"))

    # Groin plate in front, seat plate at the back.
    H = Hanging(T)
    swell = lambda x, y: .012 * (1 - np.clip(abs(x) / .11, 0, 1) ** 2)
    parts.append(plate(PLATE, H, rounded([(-.050, .735), (.050, .735), (.104, .840), (.112, .938), (-.112, .938), (-.104, .840)], .016), rig(PELVIS=.84, R_THIGH=.08, L_THIGH=.08), .034, .015, .008, swell, name="groin"))
    parts += rivets(H, [(-.090, .918), (.090, .918), (-.078, .840), (.078, .840)], rig(PELVIS=.84, R_THIGH=.08, L_THIGH=.08), .049, bulge=swell)
    parts.append(plate(PLATE, Turned(H, 180), rounded([(-.085, .800), (.085, .800), (.118, .860), (.122, .938), (-.122, .938), (-.118, .860)], .016), hips, .026, .014, .008, name="seat"))

    # Thighs: an outer plate, straps, and the knee pad.
    leg, th = [], rig(R_THIGH=.86, PELVIS=.14)
    leg.append(plate(PLATE, b.thigh, rounded([(-.085, .045), (.080, .045), (.092, .18), (.075, .305), (-.060, .305), (-.092, .18)], .022), th, .036, .015, .008,
                     lambda x, y: .010 * (1 - np.clip(abs(x) / .09, 0, 1) ** 2), name="thigh"))
    leg += rivets(b.thigh, [(-.062, .075), (.060, .075), (-.055, .280), (.060, .280)], th, .051 + .004, size=.13)
    for t in (.215, .262):
        leg.append(band(DARK, b.thigh, [t - .014, t - .012, t + .012, t + .014], [.014, .037, .037, .014], rig(R_THIGH=1), n=28, name="thigh strap"))
        p, q = b.thigh.at(62, np.array(t), .039), b.thigh.at(62, np.array(t), .06)
        e = b.thigh.at(72, np.array(t), .03) - b.thigh.at(52, np.array(t), .03)
        leg.append(box(DARK, p, e, b.thigh.d, q - p, (.020, .016, .007), rig(R_THIGH=1), name="buckle"))
    kn = rig(R_THIGH=.5, R_CALF=.5)
    dome = lambda x, y: .020 * np.clip(1 - (x / .07) ** 2 - ((y - .115) / .085) ** 2, 0, 1) ** .7
    leg.append(plate(CLOTH, b.knee, oval(.158, .190, 24) + [0, .115], kn, .012, .018, .008, size=.085, name="knee padding"))
    leg.append(plate(DARK, b.knee, oval(.124, .150, 24) + [0, .115], kn, .028, .014, .007, dome, size=.085, name="knee pad"))
    leg += rivets(b.knee, [(-.040, .070), (.040, .070), (-.040, .160), (.040, .160)], kn, .042, .005, size=.085, material=PLATE, bulge=dome)
    leg.append(band(CLOTH, b.shin, [.045, .055, .085, .125, .140], [.006, .019, .025, .020, .004], rig(R_CALF=1), n=28, name="trouser gather"))
    parts += both(leg)
    return parts


class Turned:
    """The same surface, with angle 0 somewhere else."""

    def __init__(self, surface, by):
        self.s, self.by, self.o, self.d = surface, by, surface.o, surface.d

    def at(self, angle, t, out):
        return self.s.at(np.asarray(angle, float) + self.by, t, out)


class Hanging(Turned):
    """The torso surface, continued straight down below the hips."""

    def __init__(self, surface):
        super().__init__(surface, 0)

    def at(self, angle, t, out):
        t = np.asarray(t, float)
        p = self.s.at(angle, np.maximum(t, .90), out)
        p[..., 2] = t
        return p


# ------------------------------------------------------------------ shoulders

class Pauldron(Turned):
    """The upper arm's surface, closing over the top of the shoulder like a dome."""

    def __init__(self, surface):
        super().__init__(surface, 0)

    def at(self, angle, t, out):
        t = np.asarray(t, float)
        base = np.maximum(t, .055)
        r = self.s.radius(angle, base) * .5 + .072 * .5 + out
        over = np.clip((.055 - t) / (.055 + .100), 0, .98)
        r = r * np.sqrt(1 - over ** 2)
        a = np.radians(np.asarray(angle, float))
        s = self.s
        return s.o + s.d * t[..., None] + s.front * (np.cos(a) * r)[..., None] + s.side * (np.sin(a) * r)[..., None]


def shoulders(b):
    S, parts = Pauldron(b.upper), []
    r = rig(R_UPPERARM=.62, R_CLAVICLE=.38)
    arch = lambda x, y: .006 * (1 - np.clip(abs(x) / .12, 0, 1) ** 2)
    parts.append(plate(CLOTH, S, rounded([(-.150, -.075), (.150, -.075), (.175, .05), (.150, .212), (-.150, .212), (-.175, .06)], .03), r, .024, .014, .007, name="shoulder padding"))
    parts.append(plate(PLATE, S, rounded([(-.115, -.085), (.115, -.085), (.150, .02), (.145, .125), (.110, .200), (-.110, .200), (-.145, .125), (-.150, .03)], .018), r, .038, .017, .009, arch, name="shoulder plate"))
    parts += rivets(S, [(-.110, .030), (.110, .030), (-.090, .175), (.090, .175)], r, .055, .006, bulge=arch)
    parts.append(plate(CLOTH, S, rounded([(-.036, .050), (.036, .050), (.036, .105), (-.036, .105)], .005), r, .0545, .004, .002, arch, name="patch"))
    # The strap that holds it, around the arm.
    parts.append(band(DARK, b.upper, [.222, .224, .250, .252], [.012, .035, .035, .012], rig(R_UPPERARM2=.7, R_UPPERARM=.3), n=26, name="arm strap"))
    return both(parts)


# ------------------------------------------------------------------ gloves and forearms

def gloves(b):
    hands, parts = b.game["hands"], []
    frames = hands["frames"]
    P, F = hands["P"], hands["F"]
    N = smooth_normals_at(P, F)
    grow = np.full(len(P), .0035) + .004 * np.clip((.70 - abs(P[:, 0])) / .04, 0, 1)
    glove = Part(BOOT, P + N * grow[:, None], F, hands["uv"] * .8, hands["bones"], hands["weights"], crease=70, name="gloves")
    glove.frames = [(t, p + smooth_normals_at(p, F) * grow[:, None]) for t, p in frames]
    parts.append(glove)
    side, r = [], rig(R_FOREARM2=.85, R_FOREARM=.15)
    A = b.fore
    ridge = lambda x, y: .012 - .016 * np.clip((abs(x) - .018) / .04, 0, 1)
    side.append(plate(PLATE, A, rounded([(-.050, .035), (.050, .035), (.068, .075), (.056, .215), (.034, .236), (-.034, .236), (-.056, .215), (-.068, .075)], .010), r, .024, .014, .007, ridge, size=.06, name="forearm plate"))
    side += rivets(A, [(-.036, .060), (.036, .060), (-.034, .205), (.034, .205)], r, .038, .005, size=.06, bulge=ridge)
    for t in (.085, .175):
        side.append(band(DARK, A, [t - .013, t - .011, t + .011, t + .013], [.010, .021, .021, .010], r, n=24, name="forearm strap"))
    side.append(band(CLOTH, A, [.205, .208, .238, .241], [.004, .014, .012, .002], rig(R_FOREARM2=.7, R_HAND=.3), n=24, name="cuff"))
    # Elbow pad, on the outside of the bend (behind the arm).
    E_ = Turned(A, 90 if A.side[1] < 0 else -90)
    bump = lambda x, y: .012 * np.clip(1 - (x / .05) ** 2 - ((y + .005) / .05) ** 2, 0, 1)
    side.append(plate(DARK, E_, oval(.088, .096, 20) + [0, -.005], rig(R_FOREARM=.6, R_UPPERARM2=.4), .022, .012, .006, bump, size=.06, name="elbow pad"))
    # Knuckle plate on the back of the hand.
    h = np.array(JOINTS[R_HAND])
    way = unit(np.array([.735, -.010, 1.050]) - h)
    up_ = unit(np.array(OUTSIDE) - way * (np.array(OUTSIDE) @ way))
    side.append(box(DARK, h + way * .052 + up_ * .025, way, np.cross(up_, way), up_, (.030, .027, .006), rig(R_HAND=1), .005, name="hand plate"))
    return parts + both(side)


# ------------------------------------------------------------------ boots and shins

def boots(b):
    parts = []
    shaft = cloth_from(b.game["feet"], lambda P: .012 + .010 * np.clip((P[:, 2] - .12) / .08, 0, 1), .002, BOOT, keep=lambda P: np.minimum(.246 - P[:, 2], P[:, 2] - .070), uv_scale=.8, name="boot shaft")
    parts.append(shaft)
    parts.append(cloth_from(b.game["feet"], lambda P: .016 + 0 * P[:, 2], .010, keep=lambda P: P[:, 2] - .225, name="trouser legs"))
    side, r = [], rig(R_CALF=1)
    # The shoe: a smooth tube from heel to toe instead of bare-foot shapes.
    L = b.last
    ts = np.array([-.012, -.010, .0, .02, .05, .09, .13, .17, .21, .245, .270, .288, .296])
    swell = np.array([-.060, -.030, -.004, .008, .012, .012, .012, .013, .015, .014, .004, -.014, -.060])
    swell = np.maximum(swell, .002 - L.radius(np.zeros(len(ts)), ts))
    shoe = band(BOOT, L, ts, swell, rig(R_FOOT=1), n=32, size=.05, name="shoe")
    shoe.P[:, 2] = np.maximum(shoe.P[:, 2], .004)
    fore = np.clip((shoe.P[:, 1] - .03) / .05, 0, 1)
    shoe.bones[:] = [R_FOOT, R_TOE, 0, 0]
    shoe.weights[:] = np.c_[1 - fore, fore, 0 * fore, 0 * fore]
    shoe.crease = 80
    side.append(shoe)
    # Sole.
    fp = b.game["feet"]["P"]
    fp = fp[(fp[:, 0] > 0) & (fp[:, 2] < .05)]
    outline = hull(fp[:, :2])
    c = outline.mean(0)
    outline = _dense_line(c + (outline - c) * 1.0 + unit(outline - c) * .013, .03)
    n = len(outline)
    heel = np.clip((.02 - outline[:, 1]) / .06, 0, 1)
    rows = [np.c_[outline, np.full(n, .030)], np.c_[c + (outline - c) * 1.035, np.full(n, .024)], np.c_[c + (outline - c) * 1.03, np.full(n, -.006)]]
    G = np.array(rows)
    P = np.vstack([G.reshape(-1, 3), [[*c, -.006], [*c, .030]]])
    F = []
    for k in range(2):
        for i in range(n):
            j = (i + 1) % n
            F += [(k * n + i, k * n + j, (k + 1) * n + j), (k * n + i, (k + 1) * n + j, (k + 1) * n + i)]
    F += [(2 * n + i, 2 * n + (i + 1) % n, 3 * n) for i in range(n)] + [((i + 1) % n, i, 3 * n + 1) for i in range(n)]
    sole = Part(DARK, P, F, P[:, :2] + P[:, 2:], *rig(R_FOOT=1), name="sole")
    front = np.clip((P[:, 1] - .03) / .05, 0, 1)
    sole.bones[:] = [R_FOOT, R_TOE, 0, 0]
    sole.weights[:] = np.c_[1 - front, front, 0 * front, 0 * front]
    side.append(orient(sole, [*c, .012]))
    # Shin guard with a sharp middle ridge.
    S = b.shin
    ridge = lambda x, y: .016 - .020 * np.clip(abs(x) / .060, 0, 1)
    side.append(plate(PLATE, S, [(-.050, .075), (.050, .075), (.078, .120), (.066, .285), (.046, .325), (-.046, .325), (-.066, .285), (-.078, .120)], r, .026, .015, .008, ridge, size=.07, name="shin plate"))
    side += rivets(S, [(-.052, .125), (.052, .125), (-.044, .285), (.044, .285)], r, .041, .005, size=.07, bulge=ridge)
    for t in (.135, .255):
        side.append(band(DARK, S, [t - .014, t - .012, t + .012, t + .014], [.012, .024, .024, .012], r, n=26, name="shin strap"))
    # Laces and a cuff at the top of the boot.
    side.append(band(BOOT, S, [.222, .226, .250, .254], [.006, .022, .022, .006], rig(R_CALF=.9, R_FOOT=.1), n=26, name="boot cuff"))
    for t in (.345, .368):
        p, q = S.at(0, np.array(t), .016), S.at(0, np.array(t), .05)
        side.append(box(DARK, p, np.cross(q - p, S.d), S.d, q - p, (.022, .0035, .005), rig(R_CALF=.6, R_FOOT=.4), .002, name="lace"))
    for t in (.105, .128, .151, .174):
        p, q = L.at(0, np.array(t), .012), L.at(0, np.array(t), .05)
        side.append(box(DARK, p, np.cross(q - p, L.d), L.d, q - p, (.020, .0035, .005), rig(R_FOOT=1), .002, name="lace"))
    return parts + both(side)


def hull(p):
    p = sorted(map(tuple, p))
    def half(q):
        h = []
        for x in q:
            while len(h) > 1 and (h[-1][0] - h[-2][0]) * (x[1] - h[-2][1]) - (h[-1][1] - h[-2][1]) * (x[0] - h[-2][0]) <= 0:
                h.pop()
            h.append(x)
        return h[:-1]
    return np.array(half(p) + half(p[::-1]))


def _dense_line(line, longest):
    from shapes import _dense
    return _dense(line, longest)


# ------------------------------------------------------------------ helmet

class Dome:
    """The helmet's shell: an egg shape around the head. Angle 0 is the front; `t` is the angle up from the middle."""
    C, RX, RY, RZ = np.array([0, .034, 1.690]), .122, .148, .150

    o, d = C, np.array([0, 0, 1.])

    def at(self, angle, t, out):
        a, e = np.radians(np.asarray(angle, float)), np.radians(np.asarray(t, float))
        out = np.asarray(out, float)
        return np.stack([np.sin(a) * np.cos(e) * (self.RX + out), np.cos(a) * np.cos(e) * (self.RY + out), np.sin(e) * (self.RZ + out)], -1) + self.C


def helmet(b):
    from shapes import _grid_faces
    D, r, parts = Dome(), rig(HEAD=1), []
    n = 64
    a = np.linspace(0, 360, n + 1)
    c = np.cos(np.radians(a))
    # The lower edge: above the brow in front, lower over the ears, lowest at the back.
    edge = np.interp(np.minimum(a, 360 - a), [0, 48, 72, 92, 118, 140, 180], [20, 20, 8, -6, -12, -30, -34])
    rows, lift = [], [(0, -.010), (0, .002), (2, .006), (7, .006), (9, .001)]
    for up, out in lift:
        rows.append(D.at(a, edge + up, out))
    for k in range(1, 10):
        rows.append(D.at(a, edge + 9 + (89.5 - edge - 9) * k / 9, 0))
    G = np.array(rows)
    G[:, -1] = G[:, 0]
    along = np.cumsum(np.r_[0, np.linalg.norm(np.diff(G[:, n // 4], axis=0), axis=1)])
    uv = np.stack([np.tile(np.radians(a) * .13, (len(rows), 1)), np.tile(along[:, None], (1, n + 1))], -1)
    shell = Part(PLATE, G.reshape(-1, 3), _grid_faces(len(rows), n + 1), uv.reshape(-1, 2), *r, crease=50, name="shell")
    parts.append(orient(shell, D.C))
    inner = np.array([D.at(a, edge, -.010), D.at(a, edge + 12, -.012), D.at(a, np.full(n + 1, 60.), -.012), D.at(a, np.full(n + 1, 89.), -.012)])
    lining = orient(Part(DARK, inner.reshape(-1, 3), _grid_faces(4, n + 1), np.zeros(((n + 1) * 4, 2)), *r, name="lining"), D.C)
    lining.F = lining.F[:, ::-1]
    parts.append(lining)

    # Balaclava: the lower face and the neck, leaving the eyes free.
    head = b.game["head"]
    def eyes(P):
        gap = ((P[:, 0]) / .070) ** 2 + ((P[:, 2] - 1.690) / .024) ** 2 - 1
        return np.where(P[:, 1] > .05, gap, 1.0)
    parts.append(cloth_from(head, lambda P: .007 + .004 * np.clip((1.62 - P[:, 2]) / .05, 0, 1), .002, DARK, keep=eyes, uv_scale=.5, times=1, name="balaclava"))

    # Ear cups, side rails and their bolts.
    side = []
    side.append(disc(PLATE, np.array([.108, .018, 1.655]), [1, .05, -.05], .049, .040, r, 20, .5, .80, name="ear cup"))
    side.append(disc(DARK, np.array([.146, .019, 1.653]), [1, .05, -.05], .030, .006, r, 20, .4, .85, name="ear cup"))
    ang = np.linspace(58, 128, 14)
    rail = D.at(ang, np.linspace(24, 14, 14), .007)
    side.append(sweep(PLATE, rail, [0, 0, 1], .010, .006, r, name="rail"))
    for i in range(2, 13, 2):
        q = D.at(ang[i], np.linspace(24, 14, 14)[i], .030) - rail[i]
        side.append(box(DARK, rail[i] + unit(q) * .006, np.cross(q, [0, 0, 1]), [0, 0, 1], q, (.004, .008, .003), r, .001, name="rail slot"))
    side.append(sweep(DARK, D.at(np.linspace(36, 60, 6), np.linspace(36, 30, 6), .004), [0, 0, 1], .011, .004, r, name="side pad"))
    parts += both(side)

    # Night vision mount on the forehead.
    p, q = D.at(0, np.array(47.), .006), D.at(0, np.array(47.), .03)
    nrm = unit(q - p)
    tall = unit(np.cross([1, 0, 0], nrm))
    parts.append(box(DARK, p, [1, 0, 0], tall, nrm, (.029, .035, .007), r, .005, name="mount"))
    parts.append(box(PLATE, p + nrm * .008, [1, 0, 0], tall, nrm, (.019, .022, .006), r, .004, name="mount"))
    parts.append(box(DARK, p + nrm * .014, [1, 0, 0], tall, nrm, (.009, .012, .004), r, .003, name="mount"))
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(disc(PLATE, p + nrm * .006 + np.array([sx * .023, 0, 0]) + tall * sy * .028, nrm, .0035, .003, r, 6))

    # Visor: a thick frame around curved ballistic glass.
    def face(angle, z, out=0.0):
        s, co = np.sin(np.radians(angle)), np.cos(np.radians(angle))
        k = (abs(s) ** 3.2 + abs(co) ** 3.2) ** (-1 / 3.2)       # a circle with corners
        return np.stack([s * k * (.128 + out), .040 + co * k * (.168 + out), z * np.ones_like(s)], -1)
    va = np.linspace(-82, 82, 37)
    top, low = 1.758, 1.588
    zl = low + .018 * (1 - np.cos(np.radians(va))) ** 1.2
    parts.append(sweep(DARK, face(va, top), [0, 0, 1], .013, .009, r, name="visor frame"))
    parts.append(sweep(DARK, face(va, zl), [0, 0, 1], .011, .008, r, name="visor frame"))
    for s in (-1, 1):
        zs = np.linspace(zl[0], top, 6)
        parts.append(sweep(DARK, face(np.full(6, s * 82.), zs), face(s * 90., 0.) - face(s * 74., 0.), .012, .008, r, name="visor frame"))
        hinge = face(s * 84., top - .020, .010)
        parts.append(disc(DARK, hinge, [s, 0, 0], .019, .012, r, 14, name="hinge"))
        parts.append(disc(PLATE, hinge + [s * .011, 0, 0], [s, 0, 0], .009, .005, r, 6, name="hinge"))
        for x in (20, 48):
            e = face(s * float(x), top, .008)
            parts.append(disc(PLATE, e, face(s * float(x), top, .05) - e, .0045, .004, r, 8))
    zz = np.linspace(0, 1, 5)
    for turn, off in ((1, .002), (-1, -.002)):
        G = np.array([face(va, zl + (top - zl) * k, off) for k in zz])
        uv = np.stack([np.tile(np.linspace(0, 1, 37), (5, 1)), np.tile(zz[:, None], (1, 37))], -1)
        g = orient(Part(GLASS, G.reshape(-1, 3), _grid_faces(5, 37), uv.reshape(-1, 2), *r, crease=60, name="glass"), D.C)
        if turn < 0:
            continue
        parts.append(g)
    return parts


PIECES = {"dagamos_juggernaut_helmet": helmet, "dagamos_juggernaut_shoulders": shoulders, "dagamos_juggernaut_body": body_armor,
          "dagamos_juggernaut_gloves": gloves, "dagamos_juggernaut_boots": boots}
