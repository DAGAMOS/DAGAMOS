"""Builds the juggernaut armor's 3D models and textures from the installed game:
    python make_armor.py <the game's Modules folder> <folder for the result> [--preview-only]"""
import os
import sys
import numpy as np
import game_files
import suit
from shapes import corner_normals, unit


def shadows(pieces):
    """Darkens corners where two parts meet: each point looks for other surfaces in front of it."""
    spots, ways = [], []
    for part in pieces:
        if part.material == "glass":
            continue
        a, b, c = (part.P[part.F[:, k]] for k in range(3))
        spots.append((a + b + c) / 3)
        ways.append(np.linalg.norm(np.cross(b - a, c - a), axis=1) / 2)
    spots, area = np.vstack(spots), np.concatenate(ways)
    reach = .07
    cell = {}
    for i, k in enumerate(map(tuple, np.floor(spots / reach).astype(int))):
        cell.setdefault(k, []).append(i)
    around = [(x, y, z) for x in (-1, 0, 1) for y in (-1, 0, 1) for z in (-1, 0, 1)]
    for part in pieces:
        N = corner_normals(part.P, part.F, part.crease)
        part.N = N
        mean = np.zeros_like(part.P)
        for k in range(3):
            np.add.at(mean, part.F[:, k], N[:, k])
        mean = unit(mean)
        light = np.ones(len(part.P))
        for key in set(map(tuple, np.floor(part.P / reach).astype(int))):
            near = [i for s in around for i in cell.get((key[0] + s[0], key[1] + s[1], key[2] + s[2]), ())]
            if not near:
                continue
            near = np.array(near)
            mine = np.nonzero((np.floor(part.P / reach).astype(int) == key).all(1))[0]
            d = spots[near][None] - part.P[mine][:, None]
            l = np.linalg.norm(d, axis=2) + 1e-6
            facing = np.clip(np.einsum("ijk,ik->ij", d, mean[mine]) / l - .15, 0, 1)
            cover = (facing * area[near][None] / (l ** 2 + .0006) * (l < reach)).sum(1)
            light[mine] = np.exp(-.55 * cover)
        part.light = np.clip(light, .35, 1)


def bend(part):
    """Arms down and one leg raised, to see whether the plates still sit right."""
    def turn(about, axis, degrees):
        a = np.radians(degrees)
        x, y, z = unit(np.array(axis, float))
        K = np.array([[0, -z, y], [z, 0, -x], [-y, x, 0]])
        R = np.eye(3) + np.sin(a) * K + (1 - np.cos(a)) * K @ K
        M = np.eye(4)
        M[:3, :3], M[:3, 3] = R, about - R @ about
        return M
    M = np.array([np.eye(4)] * 28)
    for side, first in ((1, 21), (-1, 14)):
        J = {k: np.array(v) * [side, 1, 1] for k, v in suit.JOINTS.items()}
        collar = turn(np.array([.047 * side, -.014, 1.414]), (0, 1, 0), 8 * side)
        upper = collar @ turn(J[22], (0, 1, 0), 42 * side)
        fore = upper @ turn(J[24], (side * .55, 0, .83), 35 * side)
        M[first], M[first + 1:first + 3], M[first + 3:first + 7] = collar, upper, fore
    hip = turn(np.array(suit.JOINTS[5]), (1, 0, 0), 62)
    M[5], M[6:9] = hip, hip @ turn(np.array(suit.JOINTS[6]), (1, 0, 0), -75)
    P = np.c_[part.P, np.ones(len(part.P))]
    return np.einsum("nk,nkij,nj->ni", part.weights, M[part.bones], P)[:, :3]


def main():
    modules, out = sys.argv[1], sys.argv[2]
    os.makedirs(out, exist_ok=True)
    game = game_files.body(modules)
    a, b, c = (game["body"]["P"][game["body"]["F"][:, k]] for k in range(3))
    facing = np.einsum("ij,ij->i", np.cross(b - a, c - a), game["body"]["N"][game["body"]["F"][:, 0]])
    assert (facing > 0).mean() > .9
    print("the game's triangles face out:", round(float((facing > 0).mean()), 3))
    shape = suit.Body(game)
    pieces = {name: make(shape) for name, make in suit.PIECES.items()}
    everything = [p for parts in pieces.values() for p in parts]
    shadows(everything)
    for name, parts in pieces.items():
        print(name, sum(len(p.F) for p in parts), "triangles")
    drawn = [(p.material, p.P[p.F], p.N, p.light[p.F]) for p in everything]
    head = game["head"]
    drawn.append(("skin", head["P"][head["F"]], head["N"][head["F"]], np.ones(head["F"].shape)))
    store = np.empty(len(drawn), object)
    for i, d in enumerate(drawn):
        store[i] = d
    np.savez(os.path.join(out, "pieces.npz"), parts=store)
    if "--preview-only" in sys.argv:
        store = np.empty(len(everything), object)
        for i, p in enumerate(everything):
            moved = bend(p)
            store[i] = (p.material, moved[p.F], corner_normals(moved, p.F, p.crease), p.light[p.F])
        np.savez(os.path.join(out, "posed.npz"), parts=store)
    if "--preview-only" not in sys.argv:
        import pack
        pack.write(pieces, game, os.path.join(out, "juggernaut_armor.tpac"))


if __name__ == "__main__":
    main()
