"""One shared texture atlas for the truck: UV charts, then colour, smoothness, height and baked
ambient occlusion painted per texel from 3D position. Deterministic; needs only numpy and mathutils.

TruckAtlas.png: RGB colour, A smoothness. TruckAtlas_Normal.png: OpenGL-style (+Y up) tangent normals.
"""

import math
import zlib

import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

SIZE = 2048
PAD = 3
UNTEXTURED = ("Truck_Glass", "Truck_Lamp", "Truck_BrakeLamp", "Truck_Amber")


# ---------------------------------------------------------------- UV charts

def charts(part):
    """Connected faces that face the same way, flattened onto that plane."""
    keys = []
    for face in part.faces:
        p = part.verts[face]
        n = np.cross(p, np.roll(p, -1, axis=0)).sum(axis=0)
        axis = int(np.argmax(np.abs(n)))
        keys.append((axis, bool(n[axis] > 0)))
    parent = list(range(len(part.faces)))

    def find(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i

    edges = {}
    for i, face in enumerate(part.faces):
        for a, b in zip(face, face[1:] + face[:1]):
            j = edges.setdefault((min(a, b), max(a, b), keys[i]), i)
            if j != i:
                parent[find(i)] = find(j)
    groups = {}
    for i in range(len(part.faces)):
        groups.setdefault(find(i), []).append(i)
    out = []
    todo = list(groups.values())
    while todo:
        members = todo.pop()
        axis, positive = keys[members[0]]
        a, b = [(2, 1), (0, 2), (0, 1)][axis]
        uv = {i: part.verts[part.faces[i]][:, [a, b]].copy() for i in members}
        stack = np.vstack(list(uv.values()))
        lo, hi = stack.min(axis=0), stack.max(axis=0)
        size = hi - lo
        used = sum(abs(np.dot(q[:, 0], np.roll(q[:, 1], -1)) - np.dot(q[:, 1], np.roll(q[:, 0], -1))) / 2
                   for q in uv.values())
        # Rings and arcs waste most of their box: halve them.
        if size[0] * size[1] > 0.06 and used < 0.45 * size[0] * size[1] and len(members) > 1:
            long = int(np.argmax(size))
            middle = lo[long] + size[long] / 2
            first = [i for i in members if uv[i][:, long].mean() < middle]
            if 0 < len(first) < len(members):
                todo += [first, [i for i in members if i not in set(first)]]
                continue
        for i in members:
            uv[i] -= lo
            if size[1] > size[0]:  # lie flat for packing (a rotation, not a mirror)
                uv[i] = np.stack((uv[i][:, 1], size[0] - uv[i][:, 0]), axis=1)
        # Spend texels where the player looks.
        weight = 1.0
        if axis == 1 and not positive and part.node == "Body" and part.kind != "snow":
            weight = 0.4
        elif part.kind in ("dark", "mat", "iron", "grille"):
            weight = 0.65
        out.append((max(size) * weight, min(size) * weight, part, uv, weight))
    return out


def pack(items, scale):
    x = y = shelf = 0
    places = []
    for w, h, *_ in items:
        cw, ch = int(math.ceil(w * scale)) + 2 * PAD + 1, int(math.ceil(h * scale)) + 2 * PAD + 1
        if x + cw > SIZE:
            x, y, shelf = 0, y + shelf, 0
        if cw > SIZE or y + ch > SIZE:
            return None
        places.append((x + PAD, y + PAD))
        x, shelf = x + cw, max(shelf, ch)
    return places


def unwrap(parts, shared=()):
    """Give every textured part per-face UVs. Returns texels per metre."""
    items = []
    for p in parts:
        p.uvs = [np.zeros((len(f), 2)) for f in p.faces]
        p.weights = [1.0] * len(p.faces)
        if p.mat not in UNTEXTURED and p.share is None:
            items += charts(p)
    items.sort(key=lambda c: (-round(c[1], 4), -round(c[0], 4)))
    lo, hi = 50.0, 2000.0
    for _ in range(30):
        mid = (lo + hi) / 2
        lo, hi = (mid, hi) if pack(items, mid) else (lo, mid)
    for (w, h, part, uv, weight), (px, py) in zip(items, pack(items, lo)):
        for i, q in uv.items():
            part.weights[i] = weight
            pixels = q * lo * weight + (px + 0.5, py + 0.5)
            part.uvs[i] = np.stack((pixels[:, 0] / SIZE, 1 - pixels[:, 1] / SIZE), axis=1)
    for p in parts:
        if p.share is not None:
            assert len(p.faces) == len(p.share.faces), "shared parts must match face for face"
            p.uvs = p.share.uvs
    print("charts", len(items), "chart area m2", round(sum(c[0] * c[1] for c in items), 1))
    return lo


# ---------------------------------------------------------------- rasteriser

def raster(parts):
    pos = np.zeros((SIZE, SIZE, 3), np.float32)
    nrm = np.zeros((SIZE, SIZE, 3), np.float32)
    owner = np.full((SIZE, SIZE), -1, np.int32)
    worn = np.zeros((SIZE, SIZE), np.float32)
    density = np.ones((SIZE, SIZE), np.float32)
    for index, part in enumerate(parts):
        if part.mat in UNTEXTURED or part.share is not None:
            continue
        for fi, face in enumerate(part.faces):
            uv = part.uvs[fi]
            px = np.stack((uv[:, 0] * SIZE, (1 - uv[:, 1]) * SIZE), axis=1) - 0.5
            P, N = part.verts[face], np.asarray(part.normals[fi])
            for k in range(1, len(face) - 1):
                tri = (0, k, k + 1)
                a, b, c = px[list(tri)]
                det = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
                if abs(det) < 1e-9:
                    continue
                x0, y0 = np.floor(np.minimum(np.minimum(a, b), c) - 1).astype(int)
                x1, y1 = np.ceil(np.maximum(np.maximum(a, b), c) + 1).astype(int)
                x0, y0, x1, y1 = max(x0, 0), max(y0, 0), min(x1, SIZE - 1), min(y1, SIZE - 1)
                xs, ys = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
                w1 = ((xs - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (ys - a[1])) / det
                w2 = ((b[0] - a[0]) * (ys - a[1]) - (xs - a[0]) * (b[1] - a[1])) / det
                w0 = 1 - w1 - w2
                # Cover texels up to about a pixel outside the edge, so seams never show gaps.
                edge = 1.2 / max(1.0, math.sqrt(abs(det)))
                inside = (w0 >= -edge) & (w1 >= -edge) & (w2 >= -edge)
                strict = (w0 >= -1e-6) & (w1 >= -1e-6) & (w2 >= -1e-6)
                take = strict | (inside & (owner[ys, xs] < 0))
                if not take.any():
                    continue
                yy, xx = ys[take], xs[take]
                w = np.stack((w0[take], w1[take], w2[take]), axis=1)
                pos[yy, xx] = w @ P[list(tri)]
                nrm[yy, xx] = w @ N[list(tri)]
                owner[yy, xx] = index
                worn[yy, xx] = 1.0 if part.wear[fi] else 0.0
                density[yy, xx] = part.weights[fi]
    return pos, nrm, owner, worn, density


def dilate(valid, layers, rounds):
    valid = valid.copy()
    for _ in range(rounds):
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            take = ~valid & np.roll(valid, (dy, dx), (0, 1))
            for a in layers:
                a[take] = np.roll(a, (dy, dx), (0, 1))[take]
            valid |= take
    return valid


# ---------------------------------------------------------------- noise

def _hash(i, j, k, seed):
    n = (i * 374761393 + j * 668265263 + k * 1440662683 + seed * 1274126177) & 0x7FFFFFFF
    n = ((n ^ (n >> 13)) * 1103515245) & 0x7FFFFFFF
    return ((n ^ (n >> 16)) & 0xFFFF).astype(np.float32) / 65535.0


def noise(p, seed=0):
    """Value noise in 0..1 for an (n, 3) array."""
    i = np.floor(p).astype(np.int64)
    f = (p - i).astype(np.float32)
    f = f * f * (3 - 2 * f)
    out = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = ((f[:, 0] if dx else 1 - f[:, 0]) * (f[:, 1] if dy else 1 - f[:, 1])
                     * (f[:, 2] if dz else 1 - f[:, 2]))
                out = out + w * _hash(i[:, 0] + dx, i[:, 1] + dy, i[:, 2] + dz, seed)
    return out


def fbm(p, seed=0, octaves=3):
    total, amp, norm = 0, 1.0, 0.0
    for o in range(octaves):
        total = total + noise(p * 2.03 ** o, seed + o * 17) * amp
        norm += amp
        amp *= 0.5
    return total / norm


def smooth(lo, hi, x):
    t = np.clip((x - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


def blend(a, b, t):
    return a + (np.asarray(b, np.float32) - a) * np.asarray(t, np.float32).reshape(-1, 1)


def fill(n, rgb):
    return np.tile(np.asarray(rgb, np.float32), (n, 1))


# ---------------------------------------------------------------- the surfaces
# Colours are sRGB 0..255. Each returns colour, smoothness and height in metres.

def body_paint(P, N, worn, base, light, grime_top, seed, chips=1.0):
    n = len(P)
    up = np.clip(N[:, 1], 0, 1)
    colour = fill(n, base)
    colour = blend(colour, light, smooth(0.45, 0.75, fbm(P * 2.2, seed)) * 0.55 + up * 0.25)
    colour *= (0.93 + 0.14 * fbm(P * 9, seed + 1))[:, None]
    # Rain streaks running down the upright panels.
    streak = smooth(0.58, 0.80, fbm(P * (26, 2.2, 26), seed + 2)) * (1 - np.abs(N[:, 1]))
    colour = blend(colour, np.asarray(base, np.float32) * 0.66, streak * 0.45)
    smoothness = np.full(n, 0.56, np.float32)
    height = fbm(P * 14, seed + 3) * 0.0006
    speck = fbm(P * 17, seed + 4, 4)
    broad = fbm(P * 3.4, seed + 5)
    edge = worn * smooth(0.48, 0.66, speck * 0.55 + broad * 0.6)
    colour = blend(colour, (238, 196, 172), worn * 0.20 * chips)
    chip = np.clip(edge * chips + smooth(0.745, 0.775, speck * 0.7 + broad * 0.45) * 0.8 * chips ** 2, 0, 1)
    ring = np.clip(worn * smooth(0.43, 0.55, speck * 0.55 + broad * 0.6) * chips, 0, 1)
    colour = blend(colour, (214, 176, 142), ring * (1 - chip) * 0.6)
    rust = blend(fill(n, (116, 58, 36)), (164, 94, 48), smooth(0.4, 0.7, noise(P * 40, seed + 6)))
    colour = colour + (rust - colour) * chip[:, None]
    smoothness = smoothness - chip * 0.34
    height = height - chip * 0.0018
    # Road grime and frozen spray low down.
    low = smooth(grime_top, grime_top - 0.55, P[:, 1])
    grime = low * smooth(0.36, 0.72, fbm(P * 6.5, seed + 7))
    colour = blend(colour, (126, 96, 82), grime * 0.55)
    frost = smooth(grime_top - 0.25, grime_top - 0.70, P[:, 1]) * smooth(0.68, 0.76, fbm(P * 24, seed + 8))
    colour = blend(colour, (226, 232, 242), frost * 0.55)
    smoothness = smoothness - grime * 0.3
    return colour, smoothness, height


def wood(P, N, worn, part, seed, dark):
    n = len(P)
    g = np.asarray(part.grain, np.float32)
    along = P @ g
    across = P - along[:, None] * g
    base = np.asarray((126, 74, 40) if dark else (190, 118, 52), np.float32)
    tone = 0.86 + 0.28 * ((seed >> 3) % 97) / 97
    warm = ((seed >> 11) % 89) / 89
    colour = fill(n, base * tone)
    colour = blend(colour, np.asarray((168, 82, 38), np.float32) * tone, warm * (0.3 if dark else 0.55))
    wobble = fbm(P * 3.0, seed % 1000)[:, None]
    q = across * 46 + wobble * 3.2 + g * (along * 2.4)[:, None]
    fine = fbm(q, seed % 977, 3)
    lines = smooth(0.54, 0.70, fine)
    colour = blend(colour, base * 0.55, lines * 0.62)
    colour = blend(colour, np.minimum(base * 1.32, 255), smooth(0.42, 0.26, fine) * 0.45)
    colour = blend(colour, base * 0.72, smooth(0.55, 0.8, fbm(across * 13 + g * (along * 1.3)[:, None], seed % 53)) * 0.5)
    # Weathering: sun-silvered patches, pale worn arrises.
    silver = smooth(0.55, 0.78, fbm(P * 4.3 + g * (along * -2.0)[:, None], seed % 331))
    colour = blend(colour, (170, 146, 124), silver * 0.38)
    colour = blend(colour, (228, 182, 124), worn * smooth(0.35, 0.65, fbm(P * 8, seed % 211)) * 0.65)
    ends = np.abs(N @ g) > 0.75
    if ends.any():
        r = np.linalg.norm(across[ends] - across[ends].mean(axis=0), axis=1)
        ring = 0.5 + 0.5 * np.sin(r * 420 + fbm(P[ends] * 20, seed % 71) * 7)
        colour[ends] = blend(fill(int(ends.sum()), base * 0.72), np.minimum(base * 1.15, 255), ring)
    height = -lines * 0.0016 + (fine - 0.5) * 0.0012
    smoothness = np.full(n, 0.24, np.float32) - lines * 0.08
    for nail in part.nails:
        d = np.linalg.norm(P - np.asarray(nail, np.float32), axis=1)
        stain = smooth(0.045, 0.012, d) * (N @ g < 0.5)
        colour = blend(colour, (84, 50, 34), stain * 0.45)
        head = smooth(0.0135, 0.0095, d)
        colour = blend(colour, (58, 52, 54), head)
        height = height + head * 0.003
        smoothness = smoothness + head * 0.25
    return colour, smoothness, height


def surface(part, P, N, worn, seed):
    kind, n = part.kind, len(P)
    s = seed % 100000
    if kind == "paint":
        return body_paint(P, N, worn, (200, 52, 38), (229, 84, 52), 1.55, 11)
    if kind == "cream":
        return body_paint(P, N, worn, (240, 213, 152), (251, 234, 188), 1.30, 23, 0.55)
    if kind == "rustpaint":
        return body_paint(P, N, worn, (44, 118, 122), (78, 150, 146), 1.05, 31, 1.3)
    if kind in ("wood", "wooddark"):
        return wood(P, N, worn, part, seed, kind == "wooddark")
    if kind in ("rubber", "flap"):
        colour = fill(n, (38, 37, 41))
        colour = blend(colour, (60, 57, 58), smooth(0.45, 0.72, fbm(P * 11, 41)))
        colour = blend(colour, (94, 88, 86), worn * 0.45)
        if kind == "rubber":
            r = np.hypot(P[:, 1], P[:, 2])
            colour = blend(colour, (78, 70, 66), smooth(0.40, 0.49, r) * smooth(0.45, 0.7, fbm(P * 17, 43)) * 0.6)
            frost = smooth(0.465, 0.485, r) * smooth(0.497, 0.488, r) * smooth(0.5, 0.68, fbm(P * 31, 47))
            colour = blend(colour, (196, 206, 224), frost * 0.7)
            ring = smooth(0.004, 0.0, np.abs(r - 0.422)) + smooth(0.004, 0.0, np.abs(r - 0.355))
            colour = blend(colour, (16, 16, 18), ring * 0.7)
            height = -ring * 0.004 + fbm(P * 60, 49) * 0.0008
        else:
            low = smooth(0.75, 0.42, P[:, 1])
            colour = blend(colour, (210, 216, 230), low * smooth(0.5, 0.68, fbm(P * 19, 51)) * 0.8)
            height = fbm(P * 45, 53) * 0.0008
        return colour, np.full(n, 0.20, np.float32), height
    if kind in ("rust", "rim"):
        a = fbm(P * 13, 61, 4)
        colour = fill(n, (128, 72, 46))
        colour = blend(colour, (170, 100, 54), smooth(0.48, 0.66, a))
        colour = blend(colour, (80, 48, 42), smooth(0.52, 0.32, a))
        colour = blend(colour, (206, 164, 130), worn * 0.4)
        smoothness = np.full(n, 0.28, np.float32)
        if kind == "rim":
            paint = smooth(0.52, 0.60, fbm(P * 8, 67, 4))
            colour = blend(colour, (150, 78, 52), paint * 0.35)
            colour = blend(colour, (178, 162, 148), paint * smooth(0.45, 0.65, noise(P * 24, 69)) * 0.45)
        return colour, smoothness, (noise(P * 70, 63) - 0.5) * 0.0018
    if kind in ("chrome", "hub", "mirror"):
        colour = fill(n, (188, 192, 199) if kind != "mirror" else (170, 200, 222))
        spot = smooth(0.57, 0.70, fbm(P * 19, 71, 4))
        if kind == "hub":
            colour = blend(colour, (168, 112, 74), smooth(0.42, 0.62, fbm(P * 12, 73)) * 0.85)
        elif kind == "chrome":
            colour = blend(colour, (150, 112, 86), spot * 0.55)
        colour = blend(colour, (232, 234, 238), worn * 0.4)
        smoothness = np.full(n, 0.90 if kind == "mirror" else 0.68, np.float32)
        if kind != "mirror":
            smoothness -= spot * 0.3
        return colour, smoothness, fbm(P * 30, 75) * 0.0004
    if kind in ("dark", "iron", "frame", "hole", "grille", "mat", "wheelrim"):
        base = {"dark": (46, 46, 54), "iron": (58, 55, 60), "frame": (40, 40, 46), "hole": (24, 20, 20),
                "grille": (26, 24, 26), "mat": (56, 50, 50), "wheelrim": (44, 34, 32)}[kind]
        colour = fill(n, base)
        colour *= (0.85 + 0.3 * fbm(P * 8, 81))[:, None]
        if kind not in ("hole", "grille"):
            colour = blend(colour, (124, 70, 42), smooth(0.60, 0.74, fbm(P * 11, 83, 4)) * (0.7 if kind != "frame" else 0.25))
            colour = blend(colour, (148, 146, 152), worn * smooth(0.45, 0.7, fbm(P * 15, 85)) * 0.6)
        height = fbm(P * 40, 87) * 0.0006
        if kind == "mat":
            height = height + (np.sin(P[:, 0] * 120) > 0.3) * 0.0015
        return colour, np.full(n, {"wheelrim": 0.45, "frame": 0.40, "mat": 0.2}.get(kind, 0.36), np.float32), height
    if kind == "leather":
        colour = fill(n, (28, 122, 126))
        colour = blend(colour, (60, 154, 150), smooth(0.45, 0.72, fbm(P * 7, 91)))
        colour = blend(colour, (170, 196, 176), worn * smooth(0.4, 0.7, fbm(P * 14, 93)) * 0.55)
        stitch = smooth(0.010, 0.003, np.abs(np.abs(np.abs(P[:, 0]) - 0.39) - 0.19))
        colour = blend(colour, (14, 74, 80), stitch * 0.7)
        return colour, np.full(n, 0.42, np.float32), fbm(P * 55, 95) * 0.0014 - stitch * 0.008
    if kind == "dial":
        return fill(n, (246, 236, 208)), np.full(n, 0.6, np.float32), np.zeros(n, np.float32)
    if kind == "snow":
        colour = fill(n, (243, 246, 252))
        colour = blend(colour, (214, 228, 250), smooth(0.42, 0.68, fbm(P * 4.5, 97)))
        under = smooth(0.2, -0.5, N[:, 1])
        colour = blend(colour, (184, 204, 240), under * 0.6)
        return colour, np.full(n, 0.30, np.float32), fbm(P * 16, 99, 4) * 0.012
    raise KeyError(kind)


# ---------------------------------------------------------------- ambient occlusion

def rays(count):
    golden = math.pi * (3 - math.sqrt(5))
    out = []
    for i in range(count):
        z = math.sqrt(1 - (i + 0.5) / count)
        s = math.sqrt(1 - z * z)
        out.append((math.cos(i * golden) * s, math.sin(i * golden) * s, z))
    return np.array(out)


def bvh(groups, ground=False):
    """groups: (part, offset) pairs placed where they sit on the truck."""
    verts, polys = [], []
    for part, offset, matrix in groups:
        start = len(verts)
        v = part.verts @ np.asarray(matrix).T if matrix is not None else part.verts
        verts.extend(Vector(q + offset) for q in v)
        polys.extend([start + i for i in f] for f in part.faces)
    if ground:
        start = len(verts)
        verts.extend(Vector(q) for q in ((-20, 0, -20), (20, 0, -20), (20, 0, 20), (-20, 0, 20)))
        polys.append([start, start + 1, start + 2, start + 3])
    return BVHTree.FromPolygons(verts, polys)


def occlusion(P, N, tree, reach=0.55, count=20):
    basis = rays(count)
    out = np.ones(len(P), np.float32)
    ref = np.where(np.abs(N[:, 1:2]) < 0.9, np.array((0.0, 1.0, 0.0)), np.array((1.0, 0.0, 0.0)))
    t = np.cross(ref, N)
    t /= np.linalg.norm(t, axis=1, keepdims=True)
    s = np.cross(N, t)
    cast = tree.ray_cast
    for i in range(len(P)):
        dirs = basis[:, 0:1] * t[i] + basis[:, 1:2] * s[i] + basis[:, 2:3] * N[i]
        start = Vector(P[i] + N[i] * 0.008)
        blocked = 0.0
        for d in dirs:
            hit = cast(start, Vector(d), reach)
            if hit[0] is not None:
                blocked += 1 - 0.55 * hit[3] / reach
        out[i] = 1 - blocked / count
    return out


# ---------------------------------------------------------------- the atlas

def paint(parts, offsets, matrices, scale):
    pos, nrm, owner, worn, density = raster(parts)
    valid = owner >= 0
    length = np.linalg.norm(nrm, axis=2, keepdims=True)
    nrm /= np.maximum(length, 1e-6)

    # Occlusion at half resolution, in the place each part occupies on the truck.
    half = slice(None, None, 2)
    hp, hn, ho, hv = pos[half, half].copy(), nrm[half, half], owner[half, half], valid[half, half]
    ao = np.ones(ho.shape, np.float32)
    body = [(p, offsets[p.node], matrices.get(p.node)) for p in parts if p.node != "Glass"]
    for p in parts:  # the left wheels and the second axle shade the chassis too
        if p.node == "Wheel_FR":
            body += [(p, offsets["Wheel_RR"], None),
                     (p, offsets["Wheel_FL"], np.diag((-1.0, 1.0, 1.0))),
                     (p, offsets["Wheel_RL"], np.diag((-1.0, 1.0, 1.0)))]
    trees = {
        "Body": bvh(body, ground=True),
        "Wheel_FR": bvh([(p, np.zeros(3), None) for p in parts if p.node == "Wheel_FR"]),
        "SteeringWheel": bvh([(p, np.zeros(3), None) for p in parts if p.node == "SteeringWheel"]),
    }
    node_of = np.array([p.node for p in parts])
    for node, tree in trees.items():
        ids = np.where(node_of == node)[0]
        mask = hv & np.isin(ho, ids)
        P, N = hp[mask].astype(np.float64), hn[mask].astype(np.float64)
        if node == "Body":
            ao[mask] = occlusion(P, N, tree)
        elif node == "Wheel_FR":
            ao[mask] = occlusion(P, N, tree, reach=0.25)
        else:
            ao[mask] = occlusion(P, N, tree, reach=0.12)
    dilate(hv, [ao], PAD)
    # Soften the ray noise without crossing into other charts.
    spread = dilate(hv, [], PAD)
    total, weight = np.zeros_like(ao), np.zeros_like(ao)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            w = np.roll(spread, (dy, dx), (0, 1)).astype(np.float32) * (2 - abs(dx)) * (2 - abs(dy))
            total += np.roll(ao, (dy, dx), (0, 1)) * w
            weight += w
    ao = total / np.maximum(weight, 1e-6)
    ao = np.repeat(np.repeat(ao, 2, axis=0), 2, axis=1)

    colour = np.zeros((SIZE, SIZE, 3), np.float32)
    smoothness = np.zeros((SIZE, SIZE), np.float32)
    height = np.zeros((SIZE, SIZE), np.float32)
    flat_owner = owner.ravel()
    order = np.argsort(flat_owner, kind="stable")
    ids, starts = np.unique(flat_owner[order], return_index=True)
    ends = list(starts[1:]) + [len(order)]
    for index, a, b in zip(ids, starts, ends):
        if index < 0:
            continue
        part = parts[index]
        idx = order[a:b]
        P, N = pos.reshape(-1, 3)[idx], nrm.reshape(-1, 3)[idx]
        seed = zlib.crc32(f"{part.kind}:{np.round(part.verts.mean(axis=0), 3).tolist()}".encode())
        c, s, h = surface(part, P, N, worn.ravel()[idx], seed)
        k = ao.ravel()[idx]
        strength = 0.35 if part.kind == "snow" else 0.72
        k = 1 - strength * (1 - k)
        linear = (np.clip(c, 0, 255) / 255) ** 2.2
        linear *= np.stack((k ** 1.15, k ** 1.05, k ** 0.92), axis=1)  # creases drift cool
        colour.reshape(-1, 3)[idx] = linear ** (1 / 2.2) * 255
        smoothness.ravel()[idx] = np.clip(s * (0.55 + 0.45 * k), 0, 1)
        height.ravel()[idx] = h

    dilate(valid, [colour, smoothness, height, density], PAD + 2)
    spread = dilate(valid, [], PAD + 2)
    colour[~spread] = (110, 90, 80)
    smoothness[~spread] = 0.3

    # Height to tangent-space normal. Image rows run down, tangent +Y runs up.
    texel = 1.0 / (scale * density)
    du = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) / (2 * texel)
    dv = (np.roll(height, 1, 0) - np.roll(height, -1, 0)) / (2 * texel)
    du[~spread], dv[~spread] = 0, 0
    du, dv = np.clip(du, -1.5, 1.5) * 0.8, np.clip(dv, -1.5, 1.5) * 0.8
    normal = np.stack((-du, -dv, np.ones_like(du)), axis=2)
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)

    rgba = np.dstack((np.clip(colour, 0, 255), smoothness * 255)).round().astype(np.uint8)
    normal = ((normal * 0.5 + 0.5) * 255).round().astype(np.uint8)
    return rgba, normal
