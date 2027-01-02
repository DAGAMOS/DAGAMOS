"""Draws the wheel emblem and packs it the way the game wants its banner icons. Needs numpy and Pillow.
    python3 make_logo.py <the Module folder> [preview.png]
Writes AssetPackages/minigun_logo.tpac: one sheet for banners and shields, and one small picture for the banner editor's list."""
import os
import struct
import sys
import uuid
import numpy as np
from PIL import Image, ImageFilter
import tpaclib as tp


def emblem(size, reach):
    """1 = filled. Distances are in units where the emblem's outer edge is 284 from the middle; it fills `reach` of the picture."""
    S = 4  # draw four times too big, then shrink, for smooth edges
    n = size * S
    y, x = (np.mgrid[0:n, 0:n] + .5 - n / 2) * (284 / (n / 2 * reach))
    y = -y
    r = np.hypot(x, y)

    def turned(degrees):  # the same spot measured along and across a line in that direction
        a = np.radians(degrees)
        return x * np.cos(a) + y * np.sin(a), y * np.cos(a) - x * np.sin(a)

    def disc(degrees, at, radius):
        along, across = turned(degrees)
        return np.hypot(along - at, across) < radius

    on = (r > 184) & (r < 268)                      # the big ring
    for k in range(8):                              # windows in it, each with three slanted bars
        u, v = turned(22.5 + 45 * k)
        on &= ~((u > 0) & (r > 213) & (r < 251) & (abs(v) < 47))
        slant = v - (u - 232) * .7
        for bar in (-25, 0, 25):
            on |= (u > 0) & (r > 218) & (r < 246) & (abs(slant - bar) < 8) & (abs(v) < 43)
    for k in range(8):                              # eight lugs, each with a bolt hole
        u, v = turned(45 * k)
        on |= (u > 200) & (u < 284) & (abs(v) < 37 + np.clip((284 - u) * .25, 0, 6))
    for k in range(8):
        on &= ~disc(45 * k, 247, 14)
    on |= np.all([turned(60 * k)[0] < 135 for k in range(6)], 0)  # the six-sided hub
    for k in range(6):                              # six barrels
        on &= ~disc(30 + 60 * k, 129, 45)
        on |= disc(30 + 60 * k, 129, 38)
        on &= ~disc(30 + 60 * k, 129, 25)
    on &= ~((r > 66) & (r < 72)) & (r >= 26)        # the middle
    for k in range(6):
        on &= ~disc(30 + 60 * k, 48, 10)
    return on.reshape(size, S, size, S).mean((1, 3))


def banner_sheet():
    """A sheet has room for 4 x 4 icons; ours is the first. Red = outline, green = fill, alpha = both together."""
    fill = emblem(512, .88)
    grown = Image.fromarray((fill * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(.7))
    cell = np.stack([1 - fill, fill, 0 * fill, np.maximum(np.asarray(grown) / 255, fill)], -1)
    sheet = np.zeros((2048, 2048, 4))
    sheet[:512, :512] = cell
    return np.rint(sheet * 255).astype(np.uint8)


def list_picture():
    """White on see-through, like the game's own."""
    a = np.rint(emblem(256, .88) * 255).astype(np.uint8)
    return np.dstack([np.full_like(a, 255)] * 3 + [a])


def guid(name):
    return uuid.uuid5(uuid.NAMESPACE_URL, "https://github.com/DAGAMOS/DAGAMOS/minigun/" + name).bytes_le


def item(kind, name, record, pixels=None):
    entries = []
    if pixels is not None:
        entries.append({"raw": len(pixels), "stored": len(pixels), "data": pixels,
                        "rest": guid(name) + tp.TEX_PIXELS + struct.pack("<QIB", tp.xxh64(pixels), 0, 0)})
    return {"type": kind, "guid": guid(name), "flag": 0, "name": name.encode(), "record": record,
            "hash": struct.pack("<Q", tp.xxh64(record)), "entries": entries, "deps": []}


def texture(name, img):
    pixels = img.tobytes()
    return item(tp.TEX_TYPE, name, tp.pack_tex_record({
        "path": "$BASE/Modules/Minigun/AssetSources/%s.png" % name, "source_hash": struct.pack("<Q", tp.xxh64(name.encode())),
        "import_flags": ["dont_degrade"], "w": img.shape[1], "h": img.shape[0], "mips": 1, "format": "R8G8B8A8_UNORM",
        "flags": ["has_alpha"], "unk8": struct.pack("<Q", tp.xxh64(pixels[:4096], 1))}), pixels)


def material(name, texture_name):
    """The same settings as the game's own banner icon materials (custom_banner_icons_01)."""
    numbers = [1, .65, 1, 1] + [0] * 8 + [1] * 8 + [0, 0, 1, 1, 0, .5, 1, 1]
    return item(tp.MTL_TYPE, name, tp.pack_mtl({
        "head": bytes(24) + struct.pack("<II", 2, 0), "mflags": ["two_sided"], "u0": bytes(4), "vlayout": [], "blend": "modulate",
        "shader": bytes.fromhex("31fd6eb92771ec468648b28d23ece108"), "tex": [(0, guid(texture_name))], "alpha_ref": .5,
        "sflags": ["alpha_test"], "params": struct.pack("<28f", *numbers)})[:-16])


if __name__ == "__main__":
    sheet, small = banner_sheet(), list_picture()
    folder = os.path.join(sys.argv[1], "AssetPackages")
    os.makedirs(folder, exist_ok=True)
    items = [texture("dagamos_logo_sheet", sheet), texture("ui_dagamos_logo_1", small), material("dagamos_logo_icons", "dagamos_logo_sheet")]
    with open(os.path.join(folder, "minigun_logo.tpac"), "wb") as f:
        print("wrote", tp.write_package(f, guid("package"), items, lambda i, e: e["data"]), "bytes")
    if len(sys.argv) > 2:  # how it looks on a banner: plain, with an outline, and in the editor's list
        fill, both = sheet[:512, :512, 1:2] / 255, sheet[:512, :512, 3:] / 255
        olive, white, dark = np.array([86, 92, 58]), np.array([236, 236, 230]), np.array([24, 24, 22])
        plain = olive * (1 - fill) + white * fill
        outlined = olive * (1 - both) + (dark * (1 - fill) + white * fill) * both
        Image.fromarray(np.hstack([plain, outlined]).astype(np.uint8)).save(sys.argv[2])
