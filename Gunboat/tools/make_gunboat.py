"""Builds the gunboat's model file and a preview, all from scratch.

    pip install numpy pillow trimesh embreex matplotlib shapely mapbox_earcut
    python3 make_gunboat.py ../Module/Model ../preview.png

Same file format as the quad bike's (see QuadBike/tools/make_quad.py), but it starts with "BOAT" and the groups are
0 hull, 1 turret, 2 one gun, 3 steering wheel. All groups but the hull are stored around their own turning point."""
import struct, sys
import numpy as np
import trimesh
from matplotlib.font_manager import FontProperties
from matplotlib.textpath import TextPath
from shapely.geometry import Polygon
import gunboat as G
from geometry import smooth_normals, unit
from make_quad import openness, weld

GROUPS = ("hull", "turret", "gun", "wheel")
LOOK = {"paint": ((104, 110, 84), 0, .2), "bottom": ((52, 54, 55), 0, .15), "rubber": ((38, 39, 38), 0, .1), "deck": ((96, 99, 99), 0, .15), "tread": ((122, 125, 125), 0, .3), "metal": ((98, 101, 101), .2, .35),
        "dark": ((56, 58, 58), 0, .25), "silver": ((150, 152, 152), .4, .5), "white": ((214, 214, 206), 0, .3), "glass": ((62, 84, 96), .2, .8), "bronze": ((168, 124, 62), .4, .5), "red": ((176, 30, 20), 0, .6),
        "teal": ((92, 170, 176), .1, .8), "writing": ((196, 199, 176), 0, .15), "inside": ((74, 78, 70), 0, .1), "lamp": ((225, 230, 233), 0, .8)}


def places(name):
    """Where the copies of a group are in the finished boat."""
    return {"hull": [np.zeros(3)], "turret": [G.TURRET], "gun": [G.TURRET + G.TRUNNION + (x, 0, 0) for x in (-G.GUN_X, G.GUN_X)], "wheel": [G.WHEEL]}[name]


def label():
    """HVY-04 on both sides of the bow, laid onto the hull."""
    words, y0, z0, size = G.LABEL
    shape = Polygon()
    for p in TextPath((0, 0), words, size=100, prop=FontProperties(family="DejaVu Sans", weight="bold")).to_polygons():
        if len(p) > 3:
            shape = shape.symmetric_difference(Polygon(p).buffer(0))
    a, b, c, d = shape.bounds
    k = size / (d - b)
    tris, normals = [], []
    for sx in (-1, 1):
        for poly in shape.geoms:
            v, f = trimesh.creation.triangulate_polygon(poly, engine="earcut")
            v, f = trimesh.remesh.subdivide_to_size(v, f, .12 / k)
            on = lambda u, h: G.at_height(y0 + sx * (u - (a + c) / 2) * k, z0 + (h - (b + d) / 2) * k) * (sx, 1, 1)
            p = np.array([on(*q) for q in v]); e = .01 / k
            n = np.array([np.cross(on(q[0] + e, q[1]) - on(q[0] - e, q[1]), on(q[0], q[1] + e) - on(q[0], q[1] - e)) for q in v])
            n = unit(n)
            n *= np.sign(n[:, :1] * sx)
            t, tn = (p + n * .008)[f], n[f]
            if sx * np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])[:, 0].sum() < 0:
                t, tn = t[:, ::-1], tn[:, ::-1]
            tris.append(t); normals.append(tn)
    return np.concatenate(tris), np.concatenate(normals)


def main(folder, preview):
    groups = dict(zip(GROUPS, (G.whole_hull(), G.turret(), G.gun(), G.wheel())))
    groups = {g: {k: p.array() for k, p in parts.items() if p.tris} for g, parts in groups.items()}
    whole = np.concatenate([t + at for g, parts in groups.items() for t in parts.values() for at in places(g)])
    scale = 1 / 3.                  # shadows in corners reach three times as far as on the small quad bike
    scene = trimesh.Trimesh(whole.reshape(-1, 3) * scale, np.arange(len(whole) * 3).reshape(-1, 3), process=False)
    pieces = []
    for g, name in enumerate(GROUPS):
        for kind, t in groups[name].items():
            n = smooth_normals(t, {"paint": 16, "inside": 16}.get(kind, 32))
            face = unit(np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]))
            flat = np.where(np.einsum("ijk,ik->ij", n, face)[..., None] > .2, n, face[:, None])
            inside = t * .86 + t.mean(1, keepdims=True) * .14
            light = openness(scene, (inside + places(name)[-1]).reshape(-1, 3) * scale, flat.reshape(-1, 3), 48)
            keys = np.round(np.c_[t.reshape(-1, 3), n.reshape(-1, 3)], 3)
            _, where = np.unique(keys, axis=0, return_inverse=True); where = where.reshape(-1)
            light = (np.bincount(where, light) / np.bincount(where))[where].reshape(-1, 3)
            light = np.round(.30 + .70 * np.clip(light * 1.15, 0, 1) ** .9, 2)
            pieces.append((g, G.KINDS.index(kind), *weld(t, n, light)))
    t, n = label()
    pieces.append((0, G.KINDS.index("writing"), *weld(t, n, np.ones(t.shape[:2]))))
    small = []
    for g, kind, corners, ids in pieces:
        for k in range(0, len(ids), 1500):
            used, new = np.unique(ids[k:k + 1500], return_inverse=True)
            small.append((g, kind, corners[used], new.reshape(-1, 3).astype("<i4")))
    with open(f"{folder}/gunboat.bin", "wb") as f:
        f.write(struct.pack("<4si", b"BOAT", len(small)))
        for g, kind, corners, ids in small:
            f.write(struct.pack("<4i", g, kind, len(corners), len(ids)) + corners.tobytes() + ids.tobytes())
    for g, name in enumerate(GROUPS):
        print(name, sum(p[0] == g for p in small), "pieces,", sum(len(p[2]) for p in small if p[0] == g), "corners,", sum(len(p[3]) for p in small if p[0] == g), "triangles")
    if preview:
        draw(small, preview)


def draw(pieces, path, small=False):
    from PIL import Image
    import preview as p
    P, N, C = [], [], []
    for g, kind, corners, ids in pieces:
        c = corners[ids].astype(float)
        rgb, metal, gloss = LOOK[G.KINDS[kind]]
        look = np.concatenate([np.broadcast_to((np.array(rgb) / 255) ** 2.2, c[..., :3].shape), c[..., 8:], np.full(c[..., 8:].shape, metal), np.full(c[..., 8:].shape, gloss)], -1)
        for at in places(GROUPS[g]):
            P.append(c[..., :3] + at); N.append(c[..., 3:6]); C.append(look)
    P, N, C = (np.concatenate(x) for x in (P, N, C))
    # Smaller numbers, because the painter thinks of a quad bike on the ground.
    P = (P + (0, 0, 1.7)) * .12
    mesh = trimesh.Trimesh(P.reshape(-1, 3), np.arange(len(P) * 3).reshape(-1, 3), process=False)
    s = lambda v: (np.array(v, float) + (0, 0, 1.7)) * .12
    go = lambda eye, at, w, h, wide, **k: p.view(P, N, C, mesh, s(eye), s(at), w, h, wide * .12, **k)
    top = go((-17, 20, 11), (0, .6, .9), 1400, 800, 17.5)
    row = np.hstack([go((-60, 0, 1.7), (0, 0, 1.7), 760, 330, 21.5, ortho=True), go((0, 60, 1.7), (0, 0, 1.7), 320, 330, 9.1, ortho=True), go((0, -60, 1.7), (0, 0, 1.7), 320, 330, 9.1, ortho=True)])
    back = go((13, -19, 10), (0, -1.2, .7), 1400, 700, 16.5)
    Image.fromarray(np.vstack([top, row, back])).save(path)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else None)
