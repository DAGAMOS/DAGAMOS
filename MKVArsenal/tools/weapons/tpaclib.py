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

MTL_TYPE = bytes.fromhex("9313b01d0269194f83bab37a39830717")
TEX_TYPE = bytes.fromhex("cbcb74c91c5ff6499a322b5b6c92c2e8")
TEX_PIXELS = bytes.fromhex("2c4eee70e4792d4b8d54d53ecd2a559c")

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


def pack_mtl(r):
    S = lambda x: struct.pack("<i", len(x)) + x.encode()
    Lst = lambda l: struct.pack("<i", len(l)) + b"".join(S(x) for x in l)
    rec = bytearray(4) + r["head"] + Lst(r["mflags"]) + r["u0"] + Lst(r["vlayout"]) + S(r["blend"]) + r["shader"] \
        + struct.pack("<i", len(r["tex"])) + b"".join(struct.pack("<i", s) + g for s, g in r["tex"]) \
        + struct.pack("<f", r["alpha_ref"]) + Lst(r["sflags"]) + r["params"]
    struct.pack_into("<I", rec, 0, len(rec) - 8)
    return bytes(rec) + struct.pack("<Q", xxh64(bytes(rec))) + bytes(8)


def _S(s):
    s = s.encode() if isinstance(s, str) else s
    return struct.pack("<i", len(s)) + s

def _L(l): return struct.pack("<i", len(l)) + b"".join(_S(x) for x in l)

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
