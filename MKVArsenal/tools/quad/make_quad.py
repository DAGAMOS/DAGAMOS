"""Builds the quad bike's model file and a preview, all from scratch.

    pip install numpy pillow trimesh embreex matplotlib shapely mapbox_earcut
    python3 make_quad.py ../../Module/Model ../../previews/quadbike.png

Model file (quad.bin, little endian): "QUAD", number of pieces; then per piece:
  group (0 body, 1 steering, 2 wheel, 3 armor plates), kind, number of corners, number of triangles,
  corners as 9 floats (position, normal, texture spot, how much light gets there), triangles as 3 corner numbers."""
import struct, sys
import numpy as np
import trimesh
from matplotlib.font_manager import FontProperties
from matplotlib.textpath import TextPath
from shapely.geometry import Polygon, box
from geometry import smooth_normals, unit
import quad
from quad import KINDS

GROUPS = ("body", "steer", "wheel", "plates")


def writing():
    """The stickers as flat shapes: {name: [(kind, polygon, layer)]}, measured in any unit; the width is set later."""
    def text(words, x, y, size):
        shape = Polygon()
        for p in TextPath((x, y), words, size=size, prop=FontProperties(family="DejaVu Sans", weight="bold")).to_polygons():
            if len(p) > 3:
                shape = shape.symmetric_difference(Polygon(p).buffer(0))      # the holes in A and O
        return shape
    label = [("writing", box(0, 0, 100, 150), 0), ("orange", box(0, 116, 100, 150), 1)]
    label += [("black", box(10, 102 - 11 * k, 90 - 13 * (k * 5 % 4), 106 - 11 * k), 1) for k in range(9)]
    return {"name": [("writing", text("ATV-M4", 0, 46, 92), 0), ("writing", text("MILITARY UTILITY", 2, 0, 37), 0)],
            "tie": [("writing", text("TIE-DOWN POINT", 0, 0, 48), 0)],
            "unit": [("writing", text("UNIT 04 - 4x4", 0, 40, 40), 0), ("writing", text("MAX LOAD 120 KG", 0, 0, 30), 0)],
            "label": label}


def assembled(groups):
    """Everything in one scene, as it stands on the ground. Used for shadows, decals and the preview."""
    out = [(t, "body", k) for k, t in groups["body"].items()] + [(t, "steer", k) for k, t in groups["steer"].items()]
    for sx in (-1, 1):
        for sy in (-1, 1):
            for k, t in groups["wheel"].items():
                t = t * (sx, sx, 1) if sx < 0 else t          # the left wheels are turned around
                out.append((t + (sx * quad.TRACK, sy * quad.AXLE, quad.WHEEL_R), "wheel", k))
    return out


def openness(scene, points, normals, rays=72):
    """How much sky each point sees (0 to 1): deep corners get darker."""
    z = (np.arange(rays) + .5) / rays
    a = np.arange(rays) * 2.39996
    d = np.c_[np.sqrt(1 - z * z) * np.cos(a), np.sqrt(1 - z * z) * np.sin(a), z]
    helper = np.where(np.abs(normals[:, 2:]) < .9, [[0, 0, 1.]], [[1., 0, 0]])
    s = unit(np.cross(helper, normals)); t = np.cross(normals, s)
    way = d[None, :, :1] * s[:, None] + d[None, :, 1:2] * t[:, None] + d[None, :, 2:] * normals[:, None]
    start = np.repeat((points + normals * .004)[:, None], rays, 1).reshape(-1, 3)
    hit = scene.ray.intersects_first(start, way.reshape(-1, 3))
    distance = np.full(len(hit), 9.)
    good = hit >= 0
    tri = scene.triangles[hit[good]]
    n = scene.face_normals[hit[good]]
    w = way.reshape(-1, 3)[good]
    distance[good] = np.einsum("ij,ij->i", tri[:, 0] - start[good], n) / np.where(np.abs(x := np.einsum("ij,ij->i", w, n)) < 1e-6, 1e-6, x)
    free = np.clip(distance / .45, 0, 1).reshape(-1, rays)    # something far away hardly darkens
    free = np.where(way[..., 2] < -.25, free * .45 + .15, free) # the ground below is darker than the sky
    return (free * z).sum(1) / z.sum()


def spot(points, normals):
    """Where on the game's metal picture a corner lies: looked at from the side that the surface faces most, half a meter per picture."""
    side = np.abs(normals).argmax(-1)
    pick = np.array([(1, 2), (0, 2), (0, 1)])[side]
    return np.take_along_axis(points, pick, -1) * 2


def decals(scene):
    """Lays the stickers onto the paint: each corner is pushed sideways until it meets the bodywork."""
    shapes, out = writing(), []
    for name, side, (y, z), width, tilt in quad.DECALS:
        sx = 1 if side == "right" else -1
        x0, y0, x1, y1 = shapes[name][0][1].bounds
        for _, p, _ in shapes[name]:
            b = p.bounds
            x0, y0, x1, y1 = min(x0, b[0]), min(y0, b[1]), max(x1, b[2]), max(y1, b[3])
        scale, a, lost, total = width / (x1 - x0), np.radians(tilt), 0, 0
        for kind, shape, layer in shapes[name]:
            for poly in getattr(shape, "geoms", [shape]):
                v, f = trimesh.creation.triangulate_polygon(poly, engine="earcut")
                v, f = trimesh.remesh.subdivide_to_size(v, f, .012 / scale)
                across, up = (v[:, 0] - (x0 + x1) / 2) * scale, (v[:, 1] - (y0 + y1) / 2) * scale
                # Seen from the right, forward is on the right... of the picture when sx is 1, on the left otherwise.
                ahead, high = across * np.cos(a) - up * np.sin(a), across * np.sin(a) + up * np.cos(a)
                p = np.c_[np.full(len(v), 1.5 * sx), y + sx * ahead, z + high]
                where, ray, face = scene.ray.intersects_location(p, np.tile((-sx, 0, 0), (len(p), 1)), multiple_hits=False)
                depth, n = np.full(len(p), np.nan), np.zeros((len(p), 3))
                depth[ray], n[ray] = where[:, 0], scene.face_normals[face]
                p[:, 0] = depth
                p += n * (.0016 + .0009 * layer)
                t, tn = p[f], n[f]
                if sx * np.nansum(np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])[:, 0]) < 0:
                    t, tn = t[:, ::-1], tn[:, ::-1]
                good = np.isfinite(t).all((1, 2)) & (np.ptp(t[..., 0], axis=1) < .02)
                lost, total = lost + (~good).sum(), total + len(t)
                out.append((kind, t[good], unit(tn[good])))
        print(f"  sticker '{name}' on the {side}: {total - lost} of {total} triangles on the paint")
    return out


def weld(tris, normals, light):
    rows = np.c_[tris.reshape(-1, 3), normals.reshape(-1, 3), spot(tris, normals).reshape(-1, 2), light.reshape(-1)].astype(np.float32)
    corners, ids = np.unique(np.round(rows, 4), axis=0, return_inverse=True)
    corners[:, 3:6] = unit(corners[:, 3:6])
    ids = ids.reshape(-1, 3)
    ids = ids[(ids[:, 0] != ids[:, 1]) & (ids[:, 1] != ids[:, 2]) & (ids[:, 0] != ids[:, 2])]
    # Rounding can turn a hair-thin triangle inside out. Nobody would see it, so leave it out.
    c = corners[ids]
    ids = ids[(np.cross(c[:, 1, :3] - c[:, 0, :3], c[:, 2, :3] - c[:, 0, :3]) * c[:, :, 3:6].sum(1)).sum(1) > 0]
    return corners.astype("<f4"), ids.astype("<i4")


def main(folder, preview):
    groups = dict(zip(GROUPS, (quad.body(), quad.steering(), quad.wheel(), quad.plates())))
    groups = {g: {k: p.array() for k, p in parts.items() if p.tris} for g, parts in groups.items()}
    whole = np.concatenate([t for t, _, _ in assembled(groups)])
    scene = trimesh.Trimesh(whole.reshape(-1, 3), np.arange(len(whole) * 3).reshape(-1, 3), process=False)
    pieces, place = [], {"wheel": np.array((quad.TRACK, quad.AXLE, quad.WHEEL_R)), "plates": np.array((0, 0, 50.))}
    for g, name in enumerate(GROUPS):
        for kind, t in groups[name].items():
            n = smooth_normals(t, {"paint": 24, "rubber": 32}.get(kind, 38))
            face = unit(np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]))
            flat = np.where(np.einsum("ijk,ik->ij", n, face)[..., None] > .2, n, face[:, None])
            # Look a little inside each triangle, so a corner that touches another part isn't all black.
            inside = t * .86 + t.mean(1, keepdims=True) * .14
            light = openness(scene, (inside + place.get(name, 0)).reshape(-1, 3), flat.reshape(-1, 3)).reshape(-1, 3)
            keys = np.round(np.c_[t.reshape(-1, 3), n.reshape(-1, 3)], 3)
            _, where = np.unique(keys, axis=0, return_inverse=True); where = where.reshape(-1)
            light = (np.bincount(where, light.reshape(-1)) / np.bincount(where))[where].reshape(-1, 3)
            light = np.round(.30 + .70 * np.clip(light * 1.15, 0, 1) ** .9, 2)
            pieces.append((g, KINDS.index(kind), *weld(t - (quad.PIVOT if name == "steer" else 0), n, light)))
    paint = groups["body"]["paint"]
    stickers = {}
    for kind, t, n in decals(trimesh.Trimesh(paint.reshape(-1, 3), np.arange(len(paint) * 3).reshape(-1, 3), process=False)):
        stickers.setdefault(kind, []).append((t, n))
    for kind, parts in stickers.items():
        t, n = (np.concatenate([p[i] for p in parts]) for i in (0, 1))
        pieces.append((0, KINDS.index(kind), *weld(t, n, np.ones(t.shape[:2]))))
    # The game needs far longer for one big piece than for a few small ones, so cut the big ones up.
    small = []
    for g, kind, corners, ids in pieces:
        for k in range(0, len(ids), 1500):
            used, new = np.unique(ids[k:k + 1500], return_inverse=True)
            small.append((g, kind, corners[used], new.reshape(-1, 3).astype("<i4")))
    print(len(pieces), "pieces cut into", len(small))
    pieces = small
    with open(f"{folder}/quad.bin", "wb") as f:
        f.write(struct.pack("<4si", b"QUAD", len(pieces)))
        for g, kind, corners, ids in pieces:
            f.write(struct.pack("<4i", g, kind, len(corners), len(ids)) + corners.tobytes() + ids.tobytes())
    for g, name in enumerate(GROUPS):
        print(name, sum(len(p[2]) for p in pieces if p[0] == g), "corners,", sum(len(p[3]) for p in pieces if p[0] == g), "triangles")
    if preview:
        import preview as p
        p.sheet(pieces, preview)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else None)
