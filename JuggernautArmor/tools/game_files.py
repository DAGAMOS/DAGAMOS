"""Finds the body models in the installed game. Nothing from the game is kept in this repository."""
import os
import struct
import numpy as np
import tpaclib as tp


def read_items(path, names):
    """The named items of a .tpac package, with their data unpacked."""
    with open(path, "rb") as f:
        head = f.read(0x24)
        package = tp.parse_package(head + f.read(struct.unpack_from("<Q", head, 0x1c)[0]))
        for item in package["items"]:
            if item["name"].decode("utf8", "replace") in names:
                blobs = []
                for e in item["entries"]:
                    f.seek(e["off"])
                    d = f.read(e["stored"])
                    blobs.append((e["rest"][:16], e["rest"][16:32], tp.lz4_decompress(d, e["raw"]) if e["stored"] < e["raw"] else d))
                yield item, blobs


def body(modules):
    """The male body, feet, hands and head, in their most detailed version."""
    want = {"body_male_a": "body", "feet_male_a": "feet", "hands_male_a": "hands", "head_male_a": "head"}
    materials = {"imperial_lamellar_c", "costume_merchant_v4_layer"}
    out = {}
    path = os.path.join(modules, "Native", "AssetPackages", "core_game.tpac")
    for item, blobs in read_items(path, set(want) | materials):
        name = item["name"].decode()
        if item["type"] == tp.MTL_TYPE and name in materials:
            out[name] = tp.parse_mtl(item["record"] + bytes(8), 0)[0]
        if item["type"] != tp.META_TYPE or name not in want:
            continue
        best = None
        for _, kind, data in blobs:
            if kind == tp.EDIT_DATA:
                e = tp.parse_edit(data)
                if best is None or len(e["P"]) > len(best["P"]):
                    best = e
        V, pi = best["V"], best["V"]["pi"].astype(int)
        # Our meshes give every corner its own point, so that the texture position is stored with it.
        out[want[name]] = dict(P=best["P"][pi, :3].astype(float), F=best["F"].astype(int), uv=V["uv0"].astype(float), N=V["n"][:, :3],
                               bones=best["W"]["b"][pi].astype(int), weights=best["W"]["w"][pi].astype(float),
                               frames=[(f["time"], f["P"][pi, :3].astype(float)) for f in best["frames"]])
    return out
