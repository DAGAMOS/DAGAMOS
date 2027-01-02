"""Reads and writes Bannerlord asset packages (.tpac).

Taken from https://github.com/theartur2000/bannerlord-editor-free-sdk (only the parts this mod needs).

MIT License

Copyright (c) 2026 theartur2000

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
"""
import struct
import numpy as np

def _str(b, o):
    n = struct.unpack_from("<i", b, o)[0]
    if not 0 <= n < 512: raise ValueError("string length %d at %d" % (n, o))
    return bytes(b[o + 4:o + 4 + n]), o + 4 + n

MTL_TYPE = bytes.fromhex("9313b01d0269194f83bab37a39830717")

TEX_TYPE = bytes.fromhex("cbcb74c91c5ff6499a322b5b6c92c2e8")

def xxh64(data, seed=0):
    P1, P2, P3, P4, P5 = 11400714785074694791, 14029467366897019727, 1609587929392839161, 9650029242287828579, 2870177450012600261
    M = 0xFFFFFFFFFFFFFFFF
    rotl = lambda x, r: ((x << r) | (x >> (64 - r))) & M
    rnd = lambda acc, v: (rotl((acc + v * P2) & M, 31) * P1) & M
    n = len(data); i = 0
    if n >= 32:
        v = [(seed + P1 + P2) & M, (seed + P2) & M, seed & M, (seed - P1) & M]
        while i + 32 <= n:
            for k in range(4): v[k] = rnd(v[k], struct.unpack_from("<Q", data, i + 8 * k)[0])
            i += 32
        h = (rotl(v[0], 1) + rotl(v[1], 7) + rotl(v[2], 12) + rotl(v[3], 18)) & M
        for k in range(4): h = ((h ^ rnd(0, v[k])) * P1 + P4) & M
    else:
        h = (seed + P5) & M
    h = (h + n) & M
    while i + 8 <= n:
        h = (rotl(h ^ rnd(0, struct.unpack_from("<Q", data, i)[0]), 27) * P1 + P4) & M; i += 8
    if i + 4 <= n:
        h = (rotl(h ^ (struct.unpack_from("<I", data, i)[0] * P1 & M), 23) * P2 + P3) & M; i += 4
    while i < n:
        h = (rotl(h ^ (data[i] * P5 & M), 11) * P1) & M; i += 1
    h ^= h >> 33; h = h * P2 & M; h ^= h >> 29; h = h * P3 & M; h ^= h >> 32
    return h

def _list(b, o):
    n = struct.unpack_from("<i", b, o)[0]; o += 4
    if not 0 <= n < 64: raise ValueError("list count %d at %d" % (n, o))
    out = []
    for _ in range(n):
        s, o = _str(b, o); out.append(s.decode())
    return out, o

def parse_mtl(b, o):
    """Material record at o (its length field). Returns fields and the end offset (start of the xxh64)."""
    L = struct.unpack_from("<I", b, o)[0]
    r = {"head": bytes(b[o + 4:o + 36])}; q = o + 36
    r["mflags"], q = _list(b, q)
    r["u0"] = bytes(b[q:q + 4]); q += 4
    r["vlayout"], q = _list(b, q)
    s, q = _str(b, q); r["blend"] = s.decode()
    r["shader"] = bytes(b[q:q + 16]); q += 16
    n = struct.unpack_from("<i", b, q)[0]; q += 4; r["tex"] = []
    for _ in range(n):
        r["tex"].append((struct.unpack_from("<i", b, q)[0], bytes(b[q + 4:q + 20]))); q += 20
    r["alpha_ref"] = struct.unpack_from("<f", b, q)[0]; q += 4
    r["sflags"], q = _list(b, q)
    r["params"] = bytes(b[q:q + 112]); q += 112
    if q != o + 8 + L: raise ValueError("material layout differs (%d != %d)" % (q - o - 8, L))
    r["hash_ok"] = struct.unpack_from("<Q", b, q)[0] == xxh64(bytes(b[o:q]))
    return r, q

def pack_mtl(r):
    S = lambda x: struct.pack("<i", len(x)) + x.encode()
    Lst = lambda l: struct.pack("<i", len(l)) + b"".join(S(x) for x in l)
    rec = bytearray(4) + r["head"] + Lst(r["mflags"]) + r["u0"] + Lst(r["vlayout"]) + S(r["blend"]) + r["shader"] \
        + struct.pack("<i", len(r["tex"])) + b"".join(struct.pack("<i", s) + g for s, g in r["tex"]) \
        + struct.pack("<f", r["alpha_ref"]) + Lst(r["sflags"]) + r["params"]
    struct.pack_into("<I", rec, 0, len(rec) - 8)
    return bytes(rec) + struct.pack("<Q", xxh64(bytes(rec))) + bytes(8)

TEX_PIXELS = bytes.fromhex("2c4eee70e4792d4b8d54d53ecd2a559c")

def _S(s):
    s = s.encode() if isinstance(s, str) else s
    return struct.pack("<i", len(s)) + s

def _L(l): return struct.pack("<i", len(l)) + b"".join(_S(x) for x in l)

def lz4_compress(src):
    """LZ4 block, greedy like LZ4_compress_default (byte-identical to the editor's on 327 of 332 small blobs)."""
    n = len(src); out = bytearray(); table = {}; anchor = i = 0
    def emit(lit, mlen, off):
        L = len(lit); out.append(min(L, 15) << 4 | (min(mlen - 4, 15) if mlen else 0))
        if L >= 15:
            r = L - 15
            while r >= 255: out.append(255); r -= 255
            out.append(r)
        out.extend(lit)
        if mlen:
            out.extend(struct.pack("<H", off))
            if mlen - 4 >= 15:
                r = mlen - 19
                while r >= 255: out.append(255); r -= 255
                out.append(r)
    if n >= 13:
        while i <= n - 12:   # no match starts in the last 12 bytes, the last 5 stay literals
            k = src[i:i + 4]; j = table.get(k); table[k] = i
            if j is None or i - j > 65535: i += 1; continue
            s = i
            while s > anchor and j > 0 and src[s - 1] == src[j - 1]: s -= 1; j -= 1
            e = i + 4; jj = j + (e - s)
            while e < n - 5 and src[e] == src[jj]: e += 1; jj += 1
            emit(src[anchor:s], e - s, s - j)
            anchor = i = e
            table[src[i - 2:i + 2]] = i - 2
    emit(src[anchor:], 0, 0)
    return bytes(out)

def lz4_decompress(src, raw_size):
    """LZ4 block decoder (the format is by Yann Collet; this is a small pure-Python implementation)."""
    dst = bytearray(raw_size); s = 0; o = 0; n = len(src)
    while s < n:
        tok = src[s]; s += 1
        L = tok >> 4
        if L == 15:
            while True:
                b = src[s]; s += 1; L += b
                if b != 255: break
        dst[o:o + L] = src[s:s + L]; s += L; o += L
        if s >= n: break
        off = src[s] | (src[s + 1] << 8); s += 2
        M = tok & 15
        if M == 15:
            while True:
                b = src[s]; s += 1; M += b
                if b != 255: break
        M += 4; p = o - off
        if off >= M: dst[o:o + M] = dst[p:p + M]
        else:
            for k in range(M): dst[o + k] = dst[p + k]
        o += M
    return bytes(dst[:o])

def parse_tex_record(b, R):
    """Texture record fields at R (its length field), in a module or a Native editor package. Returns (fields, end).
    Some Native records differ from the editor's in three places, all kept as they are (keys head, pre, tail): a guid and a u32 after
    the version (zeros in the editor's), 5 bytes before the import flags (a flag byte and a u32, zeros in the editor's), and after the
    group name a flag byte, a count and that many (type guid, resource guid) pairs (the editor's: five zeros)."""
    r = {}
    L = struct.unpack_from("<I", b, R)[0]; E = R + 8 + L
    if b[R + 4:R + 12] != bytes(4) + struct.pack("<I", 3): raise ValueError("texture record head differs")
    r["head"] = bytes(b[R + 12:R + 32])
    path, q = _str(b, R + 32); r["path"] = path.decode()
    r["source_hash"] = b[q:q + 8]; q += 8
    r["pre"] = bytes(b[q:q + 5])
    r["import_flags"], q = _list(b, q + 5)
    if b[q:q + 5] != bytes.fromhex("0200000002"): raise ValueError("texture field at +%d" % (q - R))
    r["w"], r["h"], r["depth"], r["mips"], r["faces"] = struct.unpack_from("<IIIBH", b, q + 5); q += 20
    s, q = _str(b, q); r["format"] = s.decode()
    if b[q:q + 4] != bytes(4): raise ValueError("texture field at +%d" % (q - R))
    r["flags"], q = _list(b, q + 4)
    s, q = _str(b, q); r["group"] = s.decode()
    n = struct.unpack_from("<I", b, q + 1)[0]
    if n > 64: raise ValueError("texture field at +%d" % (q - R))
    r["tail"] = bytes(b[q:q + 5 + 32 * n]); q += 5 + 32 * n
    r["unk8"] = b[q:q + 8]; r["vec"] = struct.unpack_from("<8f", b, q + 8); r["vec_raw"] = bytes(b[q + 8:q + 40]); q += 40   # raw: a few hold signalling NaNs
    if q != E: raise ValueError("texture layout differs (%d != %d)" % (q - R, E - R))
    return r, E

def _vec_bytes(r):
    v = r.get("vec", (0, 0, 0, 1, 0, 0, 0, 1)); raw = r.get("vec_raw")
    if raw is not None and all(x == y or (x != x and y != y) for x, y in zip(struct.unpack("<8f", raw), v)): return raw   # unchanged: keep NaN payloads
    return struct.pack("<8f", *v)

def pack_tex_record(r):
    rec = bytearray(4) + bytes(4) + struct.pack("<I", 3) + r.get("head", bytes(20)) + _S(r["path"]) + r["source_hash"] + r.get("pre", bytes(5)) \
        + _L(r["import_flags"]) + bytes.fromhex("0200000002") \
        + struct.pack("<IIIBH", r["w"], r["h"], r.get("depth", 1), r["mips"], r.get("faces", 1)) + _S(r["format"]) \
        + bytes(4) + _L(r["flags"]) + _S(r.get("group", "none")) + r.get("tail", bytes(5)) + r["unk8"] \
        + _vec_bytes(r)
    struct.pack_into("<I", rec, 0, len(rec) - 8)
    return bytes(rec)

def _blocks(img):
    """(h, w, c) uint8 -> (n, 16, c) float32 4x4 blocks in row order, edges padded by replication."""
    import numpy as np
    h, w, c = img.shape; H, W = (h + 3) // 4 * 4, (w + 3) // 4 * 4
    if (H, W) != (h, w): img = np.pad(img, ((0, H - h), (0, W - w), (0, 0)), mode="edge")
    return img.reshape(H // 4, 4, W // 4, 4, c).transpose(0, 2, 1, 3, 4).reshape(-1, 16, c).astype(np.float32)

def _axis(x):
    """Principal axis of each block's colours, power iteration started at the farthest point from the mean."""
    import numpy as np
    d = x - x.mean(1, keepdims=True)
    cov = np.einsum("nki,nkj->nij", d, d)
    v = np.take_along_axis(d, (d ** 2).sum(2).argmax(1)[:, None, None], 1)[:, 0] + 1e-3
    for _ in range(8):
        v = np.einsum("nij,nj->ni", cov, v); v /= np.maximum(np.linalg.norm(v, axis=1, keepdims=True), 1e-12)
    return v

def _nearest(x, pal):
    return ((x[:, :, None, :] - pal[:, None, :, :]) ** 2).sum(-1).argmin(2)

def _to565(c):
    import numpy as np
    c = np.clip(c, 0, 255)
    return (np.rint(c[:, 0] * 31 / 255).astype(np.uint32) << 11) | (np.rint(c[:, 1] * 63 / 255).astype(np.uint32) << 5) \
        | np.rint(c[:, 2] * 31 / 255).astype(np.uint32)

def _bc1_fit(x, c0, c1):
    import numpy as np
    sw = c0 < c1; c0, c1 = np.where(sw, c1, c0), np.where(sw, c0, c1)   # four-colour mode needs c0 > c1
    rgb = lambda c: np.stack([(c >> 11 & 31) * 255 // 31, (c >> 5 & 63) * 255 // 63, (c & 31) * 255 // 31], -1).astype(np.float32)
    a, b = rgb(c0), rgb(c1)
    pal = np.stack([a, b, (2 * a + b) // 3, (a + 2 * b) // 3], 1)
    idx = _nearest(x, pal); idx[c0 == c1] = 0
    return c0, c1, idx, ((x - np.take_along_axis(pal, idx[..., None], 1)) ** 2).sum((1, 2))

def enc_bc1(x):
    """(n, 16, 3) -> (n, 8) uint8: range fit on the principal axis, then two least-squares endpoint refits."""
    import numpy as np
    n = len(x); m = x.mean(1); v = _axis(x)
    t = np.einsum("nki,ni->nk", x - m[:, None], v)
    c0, c1, idx, err = _bc1_fit(x, _to565(m + v * t.max(1)[:, None]), _to565(m + v * t.min(1)[:, None]))
    W = np.array([0, 1, 1 / 3, 2 / 3], np.float32)
    for _ in range(2):
        w = W[idx]; u = 1 - w
        A, B, C = (u * u).sum(1), (u * w).sum(1), (w * w).sum(1)
        det = A * C - B * B; ok = np.abs(det) > 1e-6; det = np.where(ok, det, 1)
        X, Y = (u[..., None] * x).sum(1), (w[..., None] * x).sum(1)
        a = (C[:, None] * X - B[:, None] * Y) / det[:, None]; b = (A[:, None] * Y - B[:, None] * X) / det[:, None]
        n0, n1, nidx, nerr = _bc1_fit(x, _to565(a), _to565(b))
        bt = ok & (nerr < err)
        c0, c1 = np.where(bt, n0, c0), np.where(bt, n1, c1); idx = np.where(bt[:, None], nidx, idx); err = np.where(bt, nerr, err)
    bits = (idx.astype(np.uint32) << (2 * np.arange(16, dtype=np.uint32))).sum(1, dtype=np.uint64).astype(np.uint32)
    out = np.zeros((n, 8), np.uint8)
    out[:, 0], out[:, 1], out[:, 2], out[:, 3] = c0 & 255, c0 >> 8, c1 & 255, c1 >> 8
    out[:, 4:8] = bits.astype("<u4").view(np.uint8).reshape(n, 4)
    return out

def enc_bc4(x):
    """(n, 16) one channel -> (n, 8) uint8, eight-value mode (a0 = max > a1 = min)."""
    import numpy as np
    n = len(x); a0 = np.rint(x.max(1)).astype(np.int32); a1 = np.rint(x.min(1)).astype(np.int32)
    w = np.array([0, 7, 1, 2, 3, 4, 5, 6])   # weight of a1 for index 0..7
    pal = ((7 - w[None]) * a0[:, None] + w[None] * a1[:, None]) // 7
    pal[:, 0], pal[:, 1] = a0, a1
    idx = np.abs(x[:, :, None] - pal[:, None, :]).argmin(2).astype(np.uint64); idx[a0 == a1] = 0
    bits = (idx << (3 * np.arange(16, dtype=np.uint64))).sum(1, dtype=np.uint64)
    out = np.zeros((n, 8), np.uint8); out[:, 0] = a0; out[:, 1] = a1
    for j in range(6): out[:, 2 + j] = (bits >> np.uint64(8 * j)) & np.uint64(255)
    return out

META_TYPE = bytes.fromhex("978b8fa07c19ea4bb95b53846cae834e")

EDIT_DATA = bytes.fromhex("5f98413dd224c14f82e46a6e0da3f4e2")

VERTEX_STREAM = bytes.fromhex("97f81dbb4f587047abf2663fe449f247")

SUBMESH_NAMES = bytes.fromhex("f6304064428a864cb9359b9daa9391c2")

SUB_HEAD = bytes.fromhex("00020000") + bytes(16)

SUB_PARAMS = bytes.fromhex("00000000" "0000803f" "00000000" "0000803f" "0000803f" "0000803f" "0000803f" "3333733f"
                           "0000803f" "0000003f" "0000003f" "0000803f" "78000000" "0000" "000080bf" "0000803f")

VERT = np.dtype([("pi", "<u4"), ("n", "<f4", 4), ("t", "<f4", 4), ("b", "<f4", 4), ("n2", "<f4", 4), ("uv0", "<f4", 2),
                 ("uv1", "<f4", 2), ("c0", "<u4"), ("c1", "<u4")])

WEIGHT = np.dtype([("w", "<f4", 4), ("b", "u1", 4)])

def pack_edit(E):
    """Re-pack parsed edit data (parse_edit) as is, morph frames included."""
    fr = E.get("frames") or []; U = E.get("U"); masks = E.get("masks")
    out = struct.pack("<I", len(E["P"])) + np.asarray(E["P"], "<f4").tobytes() + struct.pack("<I", 0 if U is None else len(U)) + (b"" if U is None else np.asarray(U, "<f4").tobytes())
    out += struct.pack("<I", len(E["V"])) + E["V"].tobytes() + struct.pack("<I", len(E["F"])) + np.asarray(E["F"], "<u4").tobytes() + struct.pack("<I", len(fr))
    out += b"".join(struct.pack("<f", f["time"]) for f in fr)
    for f in fr: out += struct.pack("<I", len(f["P"])) + np.asarray(f["P"], "<f4").tobytes() + struct.pack("<I", len(f["N"])) + np.asarray(f["N"], "<f4").tobytes()
    out += struct.pack("<I", len(E["W"])) + E["W"].tobytes()
    return out + struct.pack("<I", 0 if masks is None else len(masks)) + (b"" if masks is None else np.asarray(masks, "<i4").tobytes())

def parse_edit(d):
    """Edit data: positions P (n, 4), unused vec4 list U (empty in every game mesh), vertices V, triangles F, morph frames (a list of
    dict(time (float: the key time, 0 for the basis, 1.0 for the first morph target ...), P (absolute positions, 4), N (normals, 4)): the keys of a face, one per morph target, or the single vertex key of a cloth mesh),
    skin weights W, face smoothing masks (empty in every game mesh). Raises when the bytes do not fit the layout."""
    n = struct.unpack_from("<I", d, 0)[0]; P = np.frombuffer(d, "<f4", 4 * n, 4).reshape(n, 4); o = 4 + 16 * n
    nu, = struct.unpack_from("<I", d, o); o += 4; U = np.frombuffer(d, "<f4", 4 * nu, o).reshape(nu, 4); o += 16 * nu
    m, = struct.unpack_from("<I", d, o); o += 4
    V = np.frombuffer(d, VERT, m, o); o += VERT.itemsize * m
    k = struct.unpack_from("<I", d, o)[0]; F = np.frombuffer(d, "<u4", 3 * k, o + 4).reshape(k, 3); o += 4 + 12 * k
    nf, = struct.unpack_from("<I", d, o); o += 4; times = struct.unpack_from("<%df" % nf, d, o); o += 4 * nf; frames = []
    for t in times:
        a, = struct.unpack_from("<I", d, o); fp = np.frombuffer(d, "<f4", 4 * a, o + 4).reshape(a, 4); o += 4 + 16 * a
        b, = struct.unpack_from("<I", d, o); fn = np.frombuffer(d, "<f4", 4 * b, o + 4).reshape(b, 4); o += 4 + 16 * b
        frames.append(dict(time=t, P=fp, N=fn))
    w, = struct.unpack_from("<I", d, o); o += 4
    W = np.frombuffer(d, WEIGHT, w, o); o += WEIGHT.itemsize * w
    z2 = struct.unpack_from("<I", d, o)[0]; o += 4; masks = np.frombuffer(d, "<i4", z2, o); o += 4 * z2
    if o != len(d): raise ValueError("edit data layout differs")
    return dict(P=P, V=V, F=F, W=W, U=U, frames=frames, masks=masks)

def _pack_n(v, xbits, sign=None):
    v = np.asarray(v, np.float32); h = np.float32(.5)
    x = np.floor((v[:, 0] * h + h) * np.float32((1 << xbits) - 1)).astype(np.uint32)
    y = np.floor((v[:, 1] * h + h) * np.float32(2047)).astype(np.uint32); z = np.floor((v[:, 2] * h + h) * np.float32(1023)).astype(np.uint32)
    out = (x << 21) | (y << 10) | z
    if sign is not None: out |= (sign.astype(np.uint32) << 31)
    return out.astype("<u4")

def _qtangent(n, t, b, hand):
    out = np.zeros((len(n), 4), np.float32); f = np.float32
    for i in range(len(n)):
        m = np.stack([n[i], t[i], b[i] * f(hand[i])], 1).astype(np.float32)
        tr = m[0, 0] + m[1, 1] + m[2, 2]
        if tr > 0:
            s = np.sqrt(tr + f(1)) * f(2); q = [(m[2, 1] - m[1, 2]) / s, (m[0, 2] - m[2, 0]) / s, (m[1, 0] - m[0, 1]) / s, s / f(4)]
        else:
            k = int(np.argmax([m[0, 0], m[1, 1], m[2, 2]]))
            if k == 0: s = np.sqrt(f(1) + m[0, 0] - m[1, 1] - m[2, 2]) * f(2); q = [s / f(4), (m[0, 1] + m[1, 0]) / s, (m[0, 2] + m[2, 0]) / s, (m[2, 1] - m[1, 2]) / s]
            elif k == 1: s = np.sqrt(f(1) + m[1, 1] - m[0, 0] - m[2, 2]) * f(2); q = [(m[0, 1] + m[1, 0]) / s, s / f(4), (m[1, 2] + m[2, 1]) / s, (m[0, 2] - m[2, 0]) / s]
            else: s = np.sqrt(f(1) + m[2, 2] - m[0, 0] - m[1, 1]) * f(2); q = [(m[0, 2] + m[2, 0]) / s, (m[1, 2] + m[2, 1]) / s, s / f(4), (m[1, 0] - m[0, 1]) / s]
        q = np.array(q, np.float32); q /= np.sqrt(np.dot(q, q))
        if q[3] < 0: q = -q
        if q[3] < f(1 / 32767): q[3] = f(1 / 32767)
        out[i] = -q if hand[i] > 0 else q
    return np.trunc(out * np.float32(32767)).astype("<i2")

def stream_blob(E, tris=None):
    """Vertex stream from edit data: u32 index count, u16 indices, then 14 attribute streams behind a table of
    (offset, size) pairs (offsets from the table start, table = 28 u64): 0 colour, 1 second colour, 2 uv0 (u, 1-v),
    3 uv1, 4 and 5 position f32x3, 6 normal f32x3, 7 tangent f32x3 + handedness, 8 weights u8x3 + 0, 9 bones u8x4,
    10 normal 11:11:10, 11 position half4, 12 tangent 10:11:10 + handedness bit, 13 QTangent i16x4."""
    V = E["V"]; P = E["P"]; nv = len(V)
    if tris is None: tris = forsyth(E["F"], nv)
    n, t, b = V["n"][:, :3], V["t"][:, :3], V["b"][:, :3]
    d = np.einsum("ij,ij->i", np.cross(n.astype(np.float64), t), b)
    hand = np.where(d > 0, 1.0, -1.0); neg = d < 0
    W = np.zeros((nv, 4), np.uint8); Bn = np.zeros((nv, 4), np.uint8)
    if len(E["W"]):
        w = E["W"]["w"][V["pi"]].astype(np.float32); W = np.trunc(w * np.float32(255)).astype(np.uint8); W[:, 3] = 0
        Bn = E["W"]["b"][V["pi"]]
    pos = P[V["pi"]]
    S = [V["c0"].astype("<u4").tobytes(), V["c1"].astype("<u4").tobytes(),
         np.c_[V["uv0"][:, 0], 1 - V["uv0"][:, 1]].astype("<f4").tobytes(), np.c_[V["uv1"][:, 0], 1 - V["uv1"][:, 1]].astype("<f4").tobytes(),
         pos[:, :3].astype("<f4").tobytes(), pos[:, :3].astype("<f4").tobytes(), n.astype("<f4").tobytes(),
         np.c_[t, hand].astype("<f4").tobytes(), W.tobytes(), np.ascontiguousarray(Bn).tobytes(), _pack_n(n, 11),
         pos[:, :4].astype("<f2").tobytes(), _pack_n(t, 10, neg), _qtangent(n, t, b, np.where(d < 0, -1, 1)).tobytes()]
    S = [s if isinstance(s, bytes) else s.tobytes() for s in S]
    idx = np.asarray(tris, "<u2").reshape(-1)
    table = []; off = 0xe0
    for s in S: table += [off, len(s)]; off += len(s)
    return struct.pack("<I", len(idx)) + idx.tobytes() + struct.pack("<28Q", *table) + b"".join(S)

def parse_stream(v):
    nidx = struct.unpack_from("<I", v, 0)[0]; o = 4 + 2 * nidx; t = struct.unpack_from("<28Q", v, o)
    return np.frombuffer(v, "<u2", nidx, 4).reshape(-1, 3), [v[o + t[2 * i]:o + t[2 * i] + t[2 * i + 1]] for i in range(14)]

def meta_record(src_guid, subs):
    out = bytearray(4) + struct.pack("<II", 0, 1) + src_guid + struct.pack("<f", 3.4028234663852886e38) + bytes(28) \
        + struct.pack("<II", len(subs), 1)
    for i, s in enumerate(subs):
        P = s["P"]; mn, mx = P.min(0).astype(np.float32), P.max(0).astype(np.float32)
        c = (mn + mx) * np.float32(0.5); r = np.sqrt(np.sum((mx - c) ** 2, dtype=np.float32), dtype=np.float32)   # float32 as the editor
        flags = s.get("flags") or []          # "uses_cloth_simulation" on a submesh simulated in place (a flag, a banner)
        out += SUB_HEAD + bytes.fromhex("0002000000") + s["guid"] + _S(s["name"]) + struct.pack("<II", 0, len(flags)) \
            + b"".join(_S(f) for f in flags) + s["material_guid"] \
            + struct.pack("<8f", *[1.0] * 8) + bytes(36) \
            + struct.pack("<5I", len(P), len(s["F"]), len(s["pi"]), len(s["W"]) if s["W"] is not None else 0, 0) \
            + struct.pack("<4f", *mn, 1) + struct.pack("<4f", *mx, 1) + struct.pack("<4f", *c, 1) + struct.pack("<f", r) \
            + struct.pack("<I", s.get("nbones", 28) if s["W"] is not None else 0) \
            + (bytes(4) + s["clothing"] if s.get("clothing") else SUB_PARAMS + b"\0") \
            + (struct.pack("<I", 1) if i + 1 < len(subs) else struct.pack("<I", 0) + bytes(16) + b"\x01\x01")
    # the next submesh's 00 02 00 00 + 16 zero follows the u32 1 (written at the top of the loop)
    struct.pack_into("<I", out, 0, len(out) - 8)
    return bytes(out)

def names_blob(subs):
    return struct.pack("<I", len(subs)) + b"".join(_S(s["name"]) + _S(s["material"]) for s in subs)

def _s(b, o):
    n = struct.unpack_from("<i", b, o)[0]
    if not 0 <= n < 1 << 16: raise ValueError("string length %d at %d" % (n, o))
    return bytes(b[o + 4:o + 4 + n]), o + 4 + n

def parse_package(b, size=None):
    """Metadata of a package (b = at least header + metadata). Items keep every field as bytes; entries keep their
    offset. Raises on anything the engine reader would not accept."""
    if b[:4] != b"TPAC": raise ValueError("not a package")
    ver, = struct.unpack_from("<I", b, 4)
    if ver >= 3: raise ValueError("version %d" % ver)
    n, = struct.unpack_from("<I", b, 0x18); meta, = struct.unpack_from("<Q", b, 0x1c)
    o = 0x24; items = []
    for _ in range(n):
        it = {"type": bytes(b[o:o + 16]), "guid": bytes(b[o + 16:o + 32])}; o += 32
        it["flag"] = struct.unpack_from("<I", b, o)[0] if ver > 1 else None
        if ver > 1: o += 4
        it["name"], o = _s(b, o)
        L, = struct.unpack_from("<Q", b, o); it["record"] = bytes(b[o:o + 8 + L]); o += 8 + L
        it["hash"] = bytes(b[o:o + 8]); o += 8
        k, = struct.unpack_from("<I", b, o); o += 4; it["entries"] = []
        for _ in range(k):
            off, raw, st = struct.unpack_from("<QQQ", b, o)
            it["entries"].append({"off": off, "raw": raw, "stored": st, "rest": bytes(b[o + 24:o + 69])}); o += 69
        k, = struct.unpack_from("<I", b, o); o += 4
        it["deps"] = [bytes(b[o + 48 * i:o + 48 * i + 48]) for i in range(k)]; o += 48 * k
        items.append(it)
    if o != 0x24 + meta: raise ValueError("metadata ends at %d, header says %d" % (o, 0x24 + meta))
    if size is not None:
        for it in items:
            for e in it["entries"]:
                if e["off"] < 0x24 + meta or e["off"] + e["stored"] > size: raise ValueError("entry outside the file")
    return {"version": ver, "guid": bytes(b[8:24]), "items": items, "meta": meta}

def item_meta_size(it, ver=2):
    return 32 + (4 if ver > 1 else 0) + 4 + len(it["name"]) + len(it["record"]) + 8 + 4 + 69 * len(it["entries"]) + 4 + 48 * len(it["deps"])

def write_package(out, pkg_guid, items, read_blob, ver=2):
    """Write a package to the binary file object `out` (Native layout: items in the given order, blobs contiguous in
    item/entry order). read_blob(item, entry) returns the entry's stored bytes. Returns the number of bytes written."""
    meta = sum(item_meta_size(it, ver) for it in items)
    head = b"TPAC" + struct.pack("<I", ver) + bytes(pkg_guid) + struct.pack("<IQ", len(items), meta)
    md = bytearray(); pos = 0x24 + meta
    for it in items:
        md += it["type"] + it["guid"] + (struct.pack("<I", it["flag"]) if ver > 1 else b"")
        md += struct.pack("<i", len(it["name"])) + it["name"] + it["record"] + it["hash"] + struct.pack("<I", len(it["entries"]))
        for e in it["entries"]:
            md += struct.pack("<QQQ", pos, e["raw"], e["stored"]) + e["rest"]; pos += e["stored"]
        md += struct.pack("<I", len(it["deps"])) + b"".join(it["deps"])
    assert len(md) == meta
    out.write(head); out.write(md); n = 0x24 + meta
    for it in items:
        for e in it["entries"]:
            d = read_blob(it, e)
            if len(d) != e["stored"]: raise ValueError("blob size")
            out.write(d); n += len(d)
    return n