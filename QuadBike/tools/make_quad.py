"""Builds the quad bike's model file, its two pictures and a preview, all from scratch.

    pip install numpy pillow trimesh embreex
    python3 make_quad.py ../Module/Model ../preview.png

Model file (quad.bin, little endian): "QUAD", number of pieces; then per piece:
  group (0 body, 1 steering, 2 wheel), kind, number of corners, number of triangles,
  corners as 8 floats (position, normal, texture spot), triangles as 3 corner numbers."""
import struct, sys
import numpy as np
import trimesh
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from geometry import smooth_normals, unit
import quad
from quad import KINDS

SIZE = 1024
STRIP = 64                                   # each kind has a strip this high: dark (hidden corners) at the bottom, lit at the top
DECAL_TOP = STRIP * len(KINDS)               # the writing lives below the strips
rng = np.random.default_rng(4)

# Color, how metallic, how smooth, how grainy
LOOK = {"paint": ((92, 101, 62), 10, 120, .012), "rubber": ((34, 34, 33), 0, 45, .04), "rim": ((150, 149, 130), 60, 130, .02),
        "metal": ((54, 56, 57), 70, 125, .06), "plastic": ((43, 44, 44), 0, 75, .07), "seat": ((30, 30, 31), 0, 95, .03),
        "silver": ((126, 129, 130), 150, 150, .03), "lamp": ((222, 228, 230), 40, 225, .02), "red": ((176, 30, 20), 10, 210, .03),
        "orange": ((214, 104, 22), 10, 210, .03), "black": ((12, 12, 12), 0, 60, .05)}
FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"


def pictures():
    color, shine = np.zeros((SIZE, SIZE, 3)), np.zeros((SIZE, SIZE, 3))
    for i, kind in enumerate(KINDS):
        rgb, metal, smooth, grain = LOOK[kind]
        noise = np.interp(np.arange(SIZE), np.arange(0, SIZE + 8, 8), rng.normal(size=SIZE // 8 + 1)) * .6 + rng.normal(size=SIZE) * .4
        light = np.clip((np.arange(STRIP) - 6) / (STRIP - 13), 0, 1)
        box = slice(i * STRIP, (i + 1) * STRIP)
        color[box] = np.array(rgb) * (.22 + .78 * light[:, None, None]) * (1 + grain * noise[None, :, None])
        shine[box] = np.stack(np.broadcast_arrays(metal, smooth * (1 + grain * noise[None]), 90 + 165 * light[:, None]), -1)
    color[DECAL_TOP:], shine[DECAL_TOP:] = LOOK["paint"][0], (LOOK["paint"][1], LOOK["paint"][2], 255)
    img = Image.fromarray(np.clip(color, 0, 255).astype(np.uint8))
    draw = ImageDraw.Draw(img)
    spots, y = {}, DECAL_TOP + 8
    white, font = (214, 216, 200), lambda s: ImageFont.truetype(FONT, s)
    def place(name, x, y, w, h):
        spots[name] = (x / SIZE, y / SIZE, (x + w) / SIZE, (y + h) / SIZE)
    draw.text((20, y + 2), "ATV-M4", font=font(92), fill=white)
    draw.text((24, y + 104), "MILITARY UTILITY", font=font(38), fill=white)
    place("name", 12, y, 430, 156)
    draw.text((470, y + 8), "TIE-DOWN POINT", font=font(48), fill=white)
    place("tie", 460, y, 460, 72)
    draw.text((470, y + 84), "UNIT 04 · 4x4", font=font(40), fill=white)
    draw.text((470, y + 130), "MAX LOAD 120 KG", font=font(30), fill=white)
    place("unit", 460, y + 78, 300, 92)
    x = 800
    draw.rectangle((x, y + 82, x + 99, y + 231), fill=(208, 205, 192))
    draw.rectangle((x, y + 82, x + 99, y + 116), fill=(205, 96, 28))
    draw.text((x + 9, y + 88), "WARNING", font=font(17), fill=(25, 25, 25))
    for k in range(9):
        draw.line((x + 9, y + 128 + 11 * k, x + 90 - 13 * (k * 5 % 4), y + 128 + 11 * k), fill=(70, 70, 66), width=4)
    place("label", x, y + 82, 100, 150)
    shine = Image.fromarray(np.clip(shine, 0, 255).astype(np.uint8))
    return mirrored(img), mirrored(shine), {k: (a, b / 2, c, d / 2) for k, (a, b, c, d) in spots.items()}


def mirrored(img):
    """The same picture again below, upside down. Whichever way up the game reads pictures, a spot lands on the same color."""
    a = np.asarray(img)
    return Image.fromarray(np.vstack([a, a[::-1]]))


def assembled(groups):
    """Everything in one scene, as it stands on the ground. Used for shadows, decals and the preview."""
    out = [(t, "body", k) for k, t in groups["body"].items()] + [(t + quad.PIVOT * 0, "steer", k) for k, t in groups["steer"].items()]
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


def spot(kind, points, light):
    """Where on the picture a corner gets its color."""
    u = (points @ (.31, .22, .17) + .55) % 1000
    v = (KINDS.index(kind) * STRIP + 6.5 + (STRIP - 13) * np.clip(light, 0, 1)) / (2 * SIZE)
    return np.stack([np.clip(u, .01, .99), v], -1)


def decals(scene, spots):
    """Lays the writing onto the bodywork: a small grid of points, each pushed sideways until it meets the paint."""
    tris, normals, uvs = [], [], []
    for name, side, (y, z), width, tilt in quad.DECALS:
        u0, v0, u1, v1 = spots[name]
        high = width * 2 * (v1 - v0) / (u1 - u0)
        sx = 1 if side == "right" else -1
        s, t = np.meshgrid(np.linspace(0, 1, 13), np.linspace(0, 1, 7))
        a = np.radians(tilt)
        across, up = (s - .5) * width, (.5 - t) * high
        # Seen from the right, forward is on the right. Seen from the left it is on the left.
        ax, uz = across * np.cos(a) - up * np.sin(a), across * np.sin(a) + up * np.cos(a)
        p = np.stack([np.full(s.shape, 1.5 * sx), y + sx * ax, z + uz], -1)
        where, ray, face = scene.ray.intersects_location(p.reshape(-1, 3), np.tile((-sx, 0, 0), (s.size, 1)), multiple_hits=False)
        depth, n = np.full(s.size, np.nan), np.zeros((s.size, 3))
        depth[ray], n[ray] = where[:, 0], scene.face_normals[face]
        p = p.reshape(-1, 3); p[:, 0] = depth
        p = (p + n * .0022).reshape(s.shape + (3,))
        uv = np.stack([u0 + s * (u1 - u0), v0 + t * (v1 - v0)], -1)
        n = unit(n).reshape(p.shape)
        lost = 0
        for i in range(6):
            for j in range(12):
                c = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
                xs = [p[k][0] for k in c]
                if np.isnan(xs).any() or max(xs) - min(xs) > .045:
                    lost += 1
                    continue
                for tri in ((c[0], c[1], c[2]), (c[0], c[2], c[3])):
                    tris.append([p[k] for k in tri]); normals.append([n[k] for k in tri]); uvs.append([uv[k] for k in tri])
        print(f"  writing '{name}' on the {side}: {72 - lost} of 72 squares on the paint")
    return np.array(tris), np.array(normals), np.array(uvs)


def weld(tris, normals, uvs):
    rows = np.c_[tris.reshape(-1, 3), normals.reshape(-1, 3), uvs.reshape(-1, 2)].astype(np.float32)
    corners, ids = np.unique(np.round(rows, 5), axis=0, return_inverse=True)
    return corners.astype("<f4"), ids.reshape(-1, 3).astype("<i4")


def main(folder, preview):
    groups = {"body": quad.body(), "steer": quad.steering(), "wheel": quad.wheel()}
    groups = {g: {k: p.array() for k, p in parts.items() if p.tris} for g, parts in groups.items()}
    color, shine, spots = pictures()
    color.save(f"{folder}/quad_color.png"); shine.save(f"{folder}/quad_shine.png")
    whole = np.concatenate([t for t, _, _ in assembled(groups)])
    scene = trimesh.Trimesh(whole.reshape(-1, 3), np.arange(len(whole) * 3).reshape(-1, 3), process=False)
    pieces, place = [], {"body": np.zeros(3), "steer": np.zeros(3), "wheel": np.array((quad.TRACK, quad.AXLE, quad.WHEEL_R))}
    for g, name in enumerate(("body", "steer", "wheel")):
        for kind, t in groups[name].items():
            n = smooth_normals(t, 38 if kind != "rubber" else 32)
            face = unit(np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]))
            flat = np.where(np.einsum("ijk,ik->ij", n, face)[..., None] > .2, n, face[:, None])
            # Look a little inside each triangle, so a corner that touches another part isn't all black.
            inside = t * .86 + t.mean(1, keepdims=True) * .14
            light = openness(scene, (inside + place[name]).reshape(-1, 3), flat.reshape(-1, 3)).reshape(-1, 3)
            keys = np.round(np.c_[t.reshape(-1, 3), n.reshape(-1, 3)], 3)
            _, where = np.unique(keys, axis=0, return_inverse=True); where = where.reshape(-1)
            light = (np.bincount(where, light.reshape(-1)) / np.bincount(where))[where].reshape(-1, 3)
            uv = spot(kind, t, np.clip(light * 1.15, 0, 1) ** .9)
            if name == "steer":
                t = t - quad.PIVOT
            pieces.append((g, KINDS.index(kind), *weld(t, n, uv)))
    paint = np.concatenate([groups["body"][k] for k in groups["body"]])
    t, n, uv = decals(trimesh.Trimesh(paint.reshape(-1, 3), np.arange(len(paint) * 3).reshape(-1, 3), process=False), spots)
    pieces.append((0, len(KINDS), *weld(t, n, uv)))          # one kind more than the list: writing
    with open(f"{folder}/quad.bin", "wb") as f:
        f.write(struct.pack("<4si", b"QUAD", len(pieces)))
        for g, kind, corners, ids in pieces:
            f.write(struct.pack("<4i", g, kind, len(corners), len(ids)) + corners.tobytes() + ids.tobytes())
    total = lambda g: (sum(len(p[2]) for p in pieces if p[0] == g), sum(len(p[3]) for p in pieces if p[0] == g))
    print("corners and triangles: body %s, steering %s, each wheel %s" % (total(0), total(1), total(2)))
    if preview:
        import preview as p
        p.sheet(pieces, color, shine, preview)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else None)
