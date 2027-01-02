"""Paints the textures and writes everything into one asset package that the game can load."""
import io
import struct
import uuid
import numpy as np
from PIL import Image
import tpaclib as tp
from shapes import smooth_normals_at, unit

SIZE = 1024          # texture width in pixels
TILE = 2.5           # how often a texture repeats per meter
NAME = "dagamos_juggernaut_"


def guid(name):
    return uuid.uuid5(uuid.NAMESPACE_URL, "https://github.com/DAGAMOS/DAGAMOS/juggernaut/" + name).bytes_le


# ---------------------------------------------------------------- textures

def noise(seed, roughness, low=1, high=9999, stretch=(1, 1)):
    """Random clouds that repeat without a seam. Higher roughness = bigger blobs."""
    f = np.hypot(np.fft.fftfreq(SIZE)[:, None] * SIZE * stretch[0], np.fft.fftfreq(SIZE)[None] * SIZE * stretch[1])
    wave = np.fft.fft2(np.random.default_rng(seed).normal(size=(SIZE, SIZE)))
    a = np.real(np.fft.ifft2(wave * np.where((f >= low) & (f <= high), 1 / np.maximum(f, 1) ** roughness, 0)))
    return (a - a.mean()) / a.std()


def scratches(seed, count):
    """Short thin lines, drawn so that they wrap around the edges."""
    from PIL import ImageDraw
    im = Image.new("L", (SIZE * 3, SIZE * 3))
    d, rng = ImageDraw.Draw(im), np.random.default_rng(seed)
    for _ in range(count):
        x, y, a, l, v = rng.random() * SIZE, rng.random() * SIZE, rng.normal(.5, .5), rng.gamma(2, 22), int(rng.integers(70, 230))
        for ox in range(3):
            for oy in range(3):
                p = (x + ox * SIZE, y + oy * SIZE)
                d.line([p, (p[0] + np.cos(a) * l, p[1] + np.sin(a) * l)], fill=v, width=1)
    return np.asarray(im)[SIZE:2 * SIZE, SIZE:2 * SIZE] / 255.0


def bumps(height, strength):
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n = unit(np.stack([-dx, -dy, np.ones_like(dx)], -1))
    return np.clip(n * 127.5 + 127.5, 0, 255).astype(np.uint8)


def paint(color, tone):
    return np.clip(np.array(color)[None, None] * tone[..., None], 0, 255)


def textures():
    """For each material: color, bumps, and shine (red = mirror-like, green = smooth, blue = open to the light)."""
    y, x = np.mgrid[0:SIZE, 0:SIZE]
    one = np.ones((SIZE, SIZE))
    shine = lambda r, g, b=one: np.clip(np.stack([r * one, g * one, b * one], -1), 0, 255).astype(np.uint8)
    out = {}
    # Painted armor: worn olive paint, small chips, scratches.
    cloud, fine, cut = noise(1, 1.6), noise(2, .6, 20), scratches(3, 120)
    chips = np.clip((noise(4, 1.1, 6) - 2.55) * 2.5, 0, 1)
    c = paint((106, 107, 74), 1 + .055 * cloud + .022 * fine + .20 * cut)
    c = c * (1 - .55 * chips[..., None]) + np.array((84, 82, 74)) * .55 * chips[..., None]
    out["plate"] = c, bumps(fine * .10 + cloud * .5 - cut * 1.2 - chips * 1.2, .5), shine(26 + 30 * chips + 10 * cut, 92 + 7 * cloud + 20 * cut, 255)
    # Cloth: ripstop weave with wrinkles.
    fold = noise(5, 2.2, 2, 40, (1, 1.9))
    fold = np.tanh(fold * .9)
    grid = ((x % 32 < 2) | (y % 32 < 2)).astype(float)
    thread = np.sin(x * np.pi / 2) * np.sin(y * np.pi / 2)
    out["cloth"] = paint((88, 84, 55), 1 + .10 * fold + .04 * noise(6, 1.3) + .03 * thread + .05 * grid), bumps(fold * 9 + grid * .35 + thread * .15, .42), shine(9, 46, 235 + 18 * fold)
    # Webbing, rubber and coated metal.
    rib = np.sin(y * np.pi / 4)
    out["dark"] = paint((46, 47, 45), 1 + .07 * noise(7, 1.4) + .05 * rib), bumps(rib * .35 + noise(8, .7, 12) * .12, .5), shine(24, 88 + 8 * noise(9, 1.5), 255)
    # Leather: a fine cracked grain.
    grain = -np.abs(noise(10, 1.0, 14, 120))
    out["boot"] = paint((86, 64, 46), 1 + .12 * noise(11, 1.5) + .07 * grain), bumps(grain * .9, .5), shine(18, 84 + 10 * grain, 250)
    # Visor: nearly clear, with faint streaks. The fourth channel is how solid it looks.
    streak = np.clip(noise(12, 1.5, 1, 60, (.3, 1.6)), 0, 3)
    edge = np.clip(1 - np.minimum(y, SIZE - 1 - y) / 90.0, 0, 1)
    clear = np.clip(34 + 7 * streak + 40 * edge, 0, 255)
    out["glass"] = np.dstack([paint((176, 190, 196), one), clear]), bumps(0 * one, 1), shine(150, 236, 255)
    return out


def mips(img, encode):
    """The picture at full, half, quarter ... size, each compressed the way graphics cards read it."""
    out, a = [], img.astype(np.float32)
    while True:
        out.append(encode(tp._blocks(np.rint(a))).tobytes())
        if a.shape[0] == 1:
            return b"".join(out)
        a = a.reshape(a.shape[0] // 2, 2, a.shape[1] // 2, 2, -1).mean((1, 3))


ENCODERS = {
    "DXT1": lambda x: tp.enc_bc1(x[:, :, :3]),
    "DXT5": lambda x: np.concatenate([tp.enc_bc4(x[:, :, 3]), tp.enc_bc1(x[:, :, :3])], 1),
    "BC5": lambda x: np.concatenate([tp.enc_bc4(x[:, :, 0]), tp.enc_bc4(x[:, :, 1])], 1),
}


# ---------------------------------------------------------------- package items

def item(kind, name, record, blobs, flag=0):
    entries = []
    for owner, data_type, data, version, squeeze in blobs:
        small = tp.lz4_compress(data) if squeeze else data
        packed = len(small) < len(data)
        stored = small if packed else data
        entries.append({"raw": len(data), "stored": len(stored), "data": stored,
                        "rest": owner + data_type + struct.pack("<QIB", tp.xxh64(data), version, packed)})
    return {"type": kind, "guid": guid(name + kind.hex()), "flag": flag, "name": name.encode(), "record": record,
            "hash": struct.pack("<Q", tp.xxh64(record)), "entries": entries, "deps": []}


def texture_item(name, img, fmt):
    pixels = mips(img, ENCODERS[fmt])
    me = guid(name + tp.TEX_TYPE.hex())
    record = tp.pack_tex_record({"path": "$BASE/Modules/JuggernautArmor/AssetSources/%s.png" % name, "source_hash": struct.pack("<Q", tp.xxh64(name.encode())),
                                 "import_flags": [], "w": SIZE, "h": SIZE, "mips": SIZE.bit_length(), "format": fmt,
                                 "flags": ["has_alpha"] if fmt == "DXT5" else [], "unk8": struct.pack("<Q", tp.xxh64(pixels, 0x41c64e6d))})
    return item(tp.TEX_TYPE, name, record, [(me, tp.TEX_PIXELS, pixels, 0, False)])


def material_item(name, like, slots):
    """A copy of one of the game's own materials with our textures, so the game already knows how to draw it."""
    r = dict(like, tex=sorted((slot, guid(t + tp.TEX_TYPE.hex())) for slot, t in slots.items()))
    return item(tp.MTL_TYPE, name, tp.pack_mtl(r)[:-16], [])


def tangents(P, N, uv, F):
    """Which way the texture runs across the surface at each point; bumps need it."""
    a, b, c = (P[F[:, k]] for k in range(3))
    t = np.c_[uv[:, 0], 1 - uv[:, 1]]
    d1, d2 = t[F[:, 1]] - t[F[:, 0]], t[F[:, 2]] - t[F[:, 0]]
    det = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]
    sign = np.sign(det)[:, None]
    along = ((b - a) * d2[:, 1:] - (c - a) * d1[:, 1:]) * sign
    across = ((c - a) * d1[:, :1] - (b - a) * d2[:, :1]) * sign
    T, B = np.zeros_like(P), np.zeros_like(P)
    for k in range(3):
        np.add.at(T, F[:, k], along)
        np.add.at(B, F[:, k], across)
    T -= N * np.einsum("ij,ij->i", T, N)[:, None]
    weak = np.linalg.norm(T, axis=1) < 1e-10
    other = np.cross(N, np.where(abs(N[:, :1]) < .9, [[1., 0, 0]], [[0, 1., 0]]))
    T = unit(np.where(weak[:, None], other, T))
    c = np.cross(N.astype(np.float32), T.astype(np.float32))
    return T, c * np.where(np.einsum("ij,ij->i", B, c) < 0, -1.0, 1.0)[:, None]


def submesh(name, material, parts):
    """Joins all parts of one material into one piece of model data."""
    P, N, UV, F, BO, WE, C, frames, at = [], [], [], [], [], [], [], None, 0
    moving = [p for p in parts if p.frames]
    for p in parts:
        corner = p.F.reshape(-1)
        key = np.c_[corner, np.rint(p.N.reshape(-1, 3) * 500)].astype(np.int64)
        _, first, back = np.unique(key, axis=0, return_index=True, return_inverse=True)
        v = corner[first]
        P.append(p.P[v]); N.append(p.N.reshape(-1, 3)[first]); BO.append(p.bones[v]); WE.append(p.weights[v]); C.append(p.light[v])
        UV.append(p.uv[v] if material == "glass" else p.uv[v] * TILE)
        F.append(back.reshape(-1, 3) + at)
        at += len(v)
        if p.frames:
            frames = [(t, q[v], smooth_normals_at(q, p.F)[v]) for t, q in p.frames]
    assert not moving or len(parts) == 1, "moving fingers need a submesh of their own"
    P, N, UV, F, BO, WE, C = (np.concatenate(a) for a in (P, N, UV, F, BO, WE, C))
    assert len(P) < 65536, name
    order = np.argsort(-WE, 1, kind="stable")
    BO, WE = np.take_along_axis(BO, order, 1), np.take_along_axis(WE, order, 1)
    BO = np.where(WE > 0, BO, BO[:, :1])
    T, B = tangents(P, N, UV, F)
    one = np.ones((len(P), 1))
    V = np.zeros(len(P), tp.VERT)
    V["pi"] = np.arange(len(P)); V["n"] = V["n2"] = np.c_[N, one]; V["t"] = np.c_[T, one]; V["b"] = np.c_[B, one]
    V["uv0"] = UV; V["c1"] = 0xffffffff
    g = np.rint(C * 255).astype(np.uint32)
    V["c0"] = 0xff000000 | g << 16 | g << 8 | g
    W = np.zeros(len(P), tp.WEIGHT)
    W["w"], W["b"] = WE, BO
    data = dict(P=np.c_[P, one].astype("<f4"), V=V, F=F.astype("<u4"), W=W,
                frames=[dict(time=t, P=np.c_[q, one], N=np.c_[n, one]) for t, q, n in frames or []])
    return dict(name=name, material=NAME + material, guid=guid(name + "submesh"), material_guid=guid(NAME + material + tp.MTL_TYPE.hex()),
                P=P, F=F, pi=V["pi"], W=W, nbones=len(np.unique(BO[WE > 0])), edit=tp.pack_edit(data), stream=tp.stream_blob(data, F))


def mesh_item(name, parts):
    groups = {}
    for p in parts:
        groups.setdefault((p.material, bool(p.frames)), []).append(p)
    subs = [submesh(name if i == 0 else "%s.%d" % (name, i), m, ps) for i, ((m, _), ps) in enumerate(sorted(groups.items(), key=lambda g: (g[0][0] == "glass", not g[0][1], g[0][0])))]
    me = guid(name + tp.META_TYPE.hex())
    blobs = [(s["guid"], tp.EDIT_DATA, s["edit"], 0, True) for s in subs] + [(me, tp.SUBMESH_NAMES, tp.names_blob(subs), 0, True)] \
        + [(s["guid"], tp.VERTEX_STREAM, s["stream"], 1, True) for s in subs]
    return item(tp.META_TYPE, name, tp.meta_record(guid(name + "source"), subs), blobs, 1)


def write(pieces, game, path):
    items = []
    for m, (color, normal, shine) in textures().items():
        items += [texture_item(NAME + m + "_d", color, "DXT5" if m == "glass" else "DXT1"), texture_item(NAME + m + "_n", normal, "BC5"), texture_item(NAME + m + "_s", shine, "DXT1")]
        like = game["costume_merchant_v4_layer" if m == "glass" else "imperial_lamellar_c"]
        items.append(material_item(NAME + m, like, {0: NAME + m + "_d", 2: NAME + m + "_n", 4: NAME + m + "_s"}))
    for name, parts in pieces.items():
        items.append(mesh_item(name, parts))
        if name.endswith("_body"):      # the game asks for this version when gloves are worn
            items.append(mesh_item(name + "_slim", parts))
    items.sort(key=lambda i: i["guid"])
    with open(path, "wb") as f:
        size = tp.write_package(f, guid("package"), items, lambda i, e: e["data"])
    print("wrote", path, size, "bytes,", len(items), "items")
