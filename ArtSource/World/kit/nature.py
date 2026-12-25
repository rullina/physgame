"""Cliffs, rocks, trees and foliage."""

import math

from mathutils import Matrix, Vector, noise

from .core import FIBRE, STONE, WOOD, align, mix, mul, rgb, rot

TAU = math.tau


# ---- rocks and cliffs ------------------------------------------------------------------

def boulder(a, size, moss, colour="rock"):
    w, d, h = size
    a.rock((0, 0, h * 0.7), (w, d, h), colour=colour, moss=moss, flat_base=h * 0.7, facets=16)
    r = a.rng("chips")
    for i in range(5):
        ang, dist = r.uniform(0, TAU), r.uniform(0.85, 1.25)
        s = r.uniform(0.14, 0.3) * min(w, d)
        if a.lod < 2 or i < 2:
            a.rock((math.cos(ang) * w * dist, math.sin(ang) * d * dist, s * 0.4), (s, s, s * 0.7),
                   colour=colour, key=f"chip{i}", facets=9, flat_base=s * 0.4)
    a.col_hull(ellipsoid_points((0, 0, h * 0.7), (w * 0.88, d * 0.88, h * 0.9), floor=0.0))


def ellipsoid_points(centre, size, floor=None, rings=4, sides=10):
    pts = []
    for i in range(rings + 1):
        lat = math.pi * i / rings - math.pi / 2
        for k in range(sides):
            lon = k * TAU / sides
            p = Vector((math.cos(lat) * math.cos(lon) * size[0] + centre[0],
                        math.cos(lat) * math.sin(lon) * size[1] + centre[1],
                        math.sin(lat) * size[2] + centre[2]))
            if floor is not None:
                p.z = max(p.z, floor)
            pts.append(p)
    return pts


def rock_large(a):
    boulder(a, (1.7, 1.35, 1.15), 0.35)


def rock_medium(a):
    boulder(a, (0.85, 0.75, 0.6), 0.25)


def rock_small(a):
    boulder(a, (0.42, 0.36, 0.3), 0.15, "rock_warm")


def rock_slab(a):
    a.rock((0, 0, 0.22), (2.2, 1.6, 0.34), colour="rock_warm", moss=0.12, facets=12, flat_top=0.2,
           flat_base=0.22, rough=0.12)
    a.col_box((0, 0, 0.21), (3.6, 2.6, 0.42))


def rock_spire(a):
    z = 0.0
    r = a.rng("spire")
    for i, (w, h) in enumerate(((1.3, 1.5), (1.05, 1.35), (0.75, 1.2), (0.42, 0.9))):
        a.rock((r.uniform(-0.15, 0.15), r.uniform(-0.15, 0.15), z + h * 0.75), (w, w * 0.85, h),
               colour="cliff_light" if i % 2 else "cliff", strata=0.8, moss=0.2, key=f"s{i}",
               cube=True, cuts=7, turn=rot(z=r.uniform(0, 360)))
        a.col_box((0, 0, z + h * 0.75), (w * 1.45, w * 1.25, h * 1.45))
        z += h * 1.28


def cliff(a, width, height, depth, seed_key, turf=True):
    """A wall of fractured columns. The face looks toward -Y, the grassy top is walkable."""
    r = a.rng(seed_key)
    columns = max(2, round(width / 2.2))
    step = width / columns
    for i in range(columns):
        x = -width / 2 + step * (i + 0.5)
        top = height * r.uniform(0.82, 1.0)
        set_back = r.uniform(-0.45, 0.45)
        lower = top * r.uniform(0.34, 0.6)
        # Plinth, main shaft and a turfed cap, each a little further back than the last.
        a.rock((x + r.uniform(-0.3, 0.3), set_back - 0.55, lower * 0.45),
               (step * 0.66, depth * 0.34, lower * 0.62), colour="rock_dark", strata=0.7,
               moss=0.45, key=f"{seed_key}p{i}", cube=True, cuts=6, rough=0.12)
        split = top * r.uniform(0.45, 0.68)
        a.rock((x + r.uniform(-0.25, 0.25), set_back + 0.05, split * 0.5),
               (step * 0.69, depth * 0.43, split * 0.57),
               colour="cliff" if i % 3 else "cliff_light", strata=1.0, moss=0.35,
               key=f"{seed_key}m{i}", cube=True, cuts=7, rough=0.11, flat_top=split * 0.49,
               turn=rot(z=r.uniform(-11, 11)))
        upper = top - split
        a.rock((x + r.uniform(-0.2, 0.2), set_back + 0.35, split + upper * 0.46),
               (step * 0.66, depth * 0.4, upper * 0.58),
               colour="cliff_light" if i % 2 else "cliff", strata=1.0, moss=0.25,
               key=f"{seed_key}u{i}", cube=True, cuts=6, rough=0.11, flat_top=upper * 0.5,
               turn=rot(z=r.uniform(-11, 11)))
        if turf:
            a.rock((x, set_back + 0.25, top - 0.16), (step * 0.8, depth * 0.47, 0.46),
                   colour="cliff", turf=True, key=f"{seed_key}t{i}", cube=True, cuts=5,
                   flat_top=0.22, rough=0.1)
        # Loose ledge stones break up the silhouette.
        ledge = r.uniform(0.25, 0.75) * top
        a.rock((x + r.uniform(-0.6, 0.6), set_back - depth * 0.36, ledge),
               (r.uniform(0.35, 0.75), 0.45, r.uniform(0.22, 0.45)), colour="rock", moss=0.6,
               key=f"{seed_key}l{i}", facets=12)
        a.col_box((x, set_back + 0.2, top * 0.5), (step * 1.06, depth * 0.82, top))
    for i in range(int(width)):
        s = r.uniform(0.2, 0.55)
        x = r.uniform(-width / 2, width / 2)
        y = -depth * 0.55 - r.uniform(0.0, 0.9)
        if a.lod < 2 or s > 0.4:
            a.rock((x, y, s * 0.35), (s, s * 0.85, s * 0.7), colour="rock", moss=0.3,
                   key=f"{seed_key}s{i}", facets=9, flat_base=s * 0.35)
    if turf:
        for i in range(int(width * 3)):
            x, y = r.uniform(-width / 2, width / 2), r.uniform(-0.6, depth * 0.3)
            if a.lod == 0 or (a.lod == 1 and i % 3 == 0):
                blades(a, (x, y, height * 0.8), r.uniform(0.22, 0.4), 7, f"{seed_key}g{i}")


def cliff_wall(a):
    cliff(a, 9.0, 8.0, 3.4, "wall")


def cliff_tall(a):
    cliff(a, 6.0, 12.0, 3.6, "tall")


def cliff_ledge(a):
    cliff(a, 7.0, 3.2, 3.0, "ledge")


# ---- grass, ferns, flowers, bushes -----------------------------------------------------

def blades(a, at, height, count, key, colour="grass"):
    r = a.rng(key)
    at = Vector(at)
    if a.lod == 2:
        count = 3
    elif a.lod == 1:
        count = max(3, count // 2)
    for i in range(count):
        ang = r.uniform(0, TAU)
        d = Vector((math.cos(ang), math.sin(ang), 0))
        side = Vector((-d.y, d.x, 0))
        base = at + d * r.uniform(0, height * 0.35)
        h = height * r.uniform(0.6, 1.2)
        w = h * 0.075
        mid = base + d * h * 0.18 + Vector((0, 0, h * 0.68))
        tip = base + d * h * r.uniform(0.35, 0.75) + Vector((0, 0, h * r.uniform(0.85, 1.0)))
        tone = 1 + r.uniform(-0.15, 0.18)
        low, high = rgb(colour, tone * 0.62), rgb(colour, tone * 1.18)
        up = [Vector((0, 0, 1))] * 4
        a.face([base - side * w, base + side * w, mid + side * w * 0.7, mid - side * w * 0.7],
               [low, low, high, high], FIBRE, 0.25, up, ao=False)
        a.face([mid - side * w * 0.7, mid + side * w * 0.7, tip], [high, high, high], FIBRE, 0.25,
               up[:3], ao=False)


def grass_tuft(a):
    blades(a, (0, 0, 0), 0.34, 26, "tuft")


def grass_tall(a):
    blades(a, (0, 0, 0), 0.75, 34, "tall")
    r = a.rng("seeds")
    for i in range(7):
        p = Vector((r.uniform(-0.2, 0.2), r.uniform(-0.2, 0.2), r.uniform(0.65, 0.85)))
        if a.lod < 2:
            a.tube([(p.x * 0.3, p.y * 0.3, 0), p], 0.006, "grass", sides=4, caps=False,
                   key=f"st{i}", ao=False)
            a.ball(p + Vector((0, 0, 0.06)), 0.022, "rope", scale=(1, 1, 3), sides=6, rows=4)


def fern(a):
    r = a.rng("fern")
    fronds = 11
    for i in range(fronds):
        ang = i * TAU / fronds + r.uniform(-0.2, 0.2)
        d = Vector((math.cos(ang), math.sin(ang), 0))
        side = Vector((-d.y, d.x, 0))
        length = r.uniform(0.55, 0.85)
        lift = r.uniform(0.3, 0.55)
        tone = 1 + r.uniform(-0.12, 0.15)

        def spine(t):
            return d * (length * t) + Vector((0, 0, lift * math.sin(t * 2.2) * 0.95 + 0.02))

        steps = (9, 5, 3)[a.lod]
        if a.lod < 2:
            a.tube([spine(k / 6) for k in range(7)], [0.012 * (1 - k / 7) for k in range(7)],
                   "fern", sides=4, caps=False, key=f"r{i}", ao=False)
        for k in range(1, steps):
            t = k / steps
            p, q = spine(t), spine(min(1, t + 0.85 / steps))
            w = 0.17 * math.sin(t * math.pi * 0.92) * (9 / steps) ** 0.5 + 0.02
            c = mul(mix(rgb("fern", 0.65), rgb("leaf_light"), t * 0.9), tone)
            up = Vector((0, 0, 1))
            for s in (-1, 1):
                out = side * s * w
                a.face([p, p.lerp(q, 0.9) + out * 0.55, q + out + Vector((0, 0, -w * 0.18)), q], c,
                       FIBRE, 0.3, [(up + out * 2).normalized()] * 4, ao=False)
        a.face([spine(0.9) - side * 0.025, spine(1.06), spine(0.9) + side * 0.025],
               rgb("leaf_light", tone), FIBRE, 0.3, ao=False)


def leaf_cloud(a, centre, radii, count, leaf, colour, light, key, lumps=0.25):
    """Many small leaves on a lumpy shell, shaded by normals that point out of the clump."""
    r = a.rng(key)
    centre = Vector(centre)
    keep = (1, 4, 14)[a.lod]
    grow = (1.0, 1.85, 3.3)[a.lod]
    seed = Vector((r.uniform(0, 9), r.uniform(0, 9), r.uniform(0, 9)))
    for i in range(count):
        d = Vector((r.gauss(0, 1), r.gauss(0, 1), r.gauss(0, 1))).normalized()
        depth = r.uniform(0.78, 1.06) + lumps * noise.noise(d * 2.0 + seed)
        ang, tone = r.uniform(0, TAU), 1 + r.uniform(-0.14, 0.14)
        size = leaf * r.uniform(0.7, 1.25) * grow
        if i % keep:
            continue
        p = centre + Vector((d.x * radii[0], d.y * radii[1], d.z * radii[2])) * depth
        normal = Vector((d.x / radii[0], d.y / radii[1], d.z / radii[2])).normalized()
        u = normal.orthogonal().normalized()
        u = Matrix.Rotation(ang, 3, normal) @ u
        v = normal.cross(u)
        out = normal * size * 0.35
        height = max(0.0, min(1.0, d.z * 0.5 + 0.5))
        c = mix(rgb(colour), rgb(light), height ** 1.6 + (tone - 1) * 1.5)
        c = mul(c, tone * (0.62 + 0.45 * height))
        n = (normal + Vector((0, 0, 0.35))).normalized()
        a.face([p - u * size, p - v * size * 0.55, p + u * size + out, p + v * size * 0.55], c,
               FIBRE, 0.2, [n] * 4, ao=False)
    # Dark heart so gaps between leaves do not show sky.
    a.rock(centre, tuple(x * 0.66 for x in radii), colour=rgb_hex_name(colour), key=key + "core",
           facets=4, rough=0.3)


def rgb_hex_name(colour):
    return "pine_dark" if colour.startswith(("leaf", "fern", "pine")) else colour


def bush(a):
    for i, (x, y, z, s) in enumerate(((0, 0, 0.45, 0.55), (0.48, 0.1, 0.3, 0.36),
                                      (-0.42, -0.18, 0.32, 0.4), (-0.05, 0.42, 0.3, 0.34))):
        leaf_cloud(a, (x, y, z), (s, s, s * 0.85), int(520 * s), 0.085, "leaf", "leaf_light",
                   f"b{i}")
    r = a.rng("berries")
    for i in range(26):
        d = Vector((r.gauss(0, 1), r.gauss(0, 1), abs(r.gauss(0, 1)))).normalized()
        if a.lod == 0:
            a.ball(Vector((0, 0, 0.45)) + d * 0.57, 0.028, "red", sides=7, rows=4)


def flowers(a):
    r = a.rng("flowers")
    for i in range(13):
        base = Vector((r.uniform(-0.45, 0.45), r.uniform(-0.45, 0.45), 0))
        h = r.uniform(0.16, 0.36)
        colour = ("petal", "yellow", "purple")[i % 3 if i % 5 else 0]
        top = base + Vector((r.uniform(-0.05, 0.05), r.uniform(-0.05, 0.05), h))
        if a.lod == 2 and i % 3:
            continue
        a.tube([base, top], 0.008, "fern", sides=4, caps=False, key=f"f{i}", ao=False)
        petals = (7, 5, 4)[a.lod]
        for k in range(petals):
            ang = k * TAU / petals + i
            d = Vector((math.cos(ang), math.sin(ang), 0))
            s = Vector((-d.y, d.x, 0))
            a.face([top, top + d * 0.038 - s * 0.022, top + d * 0.072 + Vector((0, 0, 0.022)),
                    top + d * 0.038 + s * 0.022], rgb(colour), FIBRE, 0.15,
                   [Vector((0, 0, 1))] * 4, ao=False)
        a.ball(top + Vector((0, 0, 0.012)), 0.02, "gold", scale=(1, 1, 0.7), sides=7, rows=4)
    blades(a, (0, 0, 0), 0.2, 16, "under")


def mushrooms(a):
    r = a.rng("shrooms")
    for i, (x, y, h, s) in enumerate(((0, 0, 0.34, 0.17), (0.22, 0.08, 0.2, 0.11),
                                      (-0.14, 0.17, 0.14, 0.085), (0.08, -0.2, 0.1, 0.06))):
        lean = Vector((r.uniform(-0.05, 0.05), r.uniform(-0.05, 0.05), h))
        base = Vector((x, y, 0))
        a.tube([base, base + lean * 0.5, base + lean], [s * 0.34, s * 0.26, s * 0.22], "cream",
               sides=9, key=f"m{i}")
        a.lathe([(s * 0.25, -s * 0.16, "cream"), (s, -s * 0.1, "cream"), (s * 1.04, 0.0, "cap"),
                 (s * 0.72, s * 0.42, "cap"), (0.0, s * 0.62, "cap")], centre=base + lean,
                sides=16, channel=FIBRE, strength=0.3)
        for k in range(7):
            ang, t = r.uniform(0, TAU), r.uniform(0.25, 0.8)
            if a.lod == 0:
                a.ball(base + lean + Vector((math.cos(ang) * s * t, math.sin(ang) * s * t,
                                             s * (0.66 - 0.4 * t * t))), s * 0.09, "petal",
                       scale=(1, 1, 0.45), sides=6, rows=4)


# ---- trees and wood --------------------------------------------------------------------

def trunk(a, points, radii, key="trunk", roots=5, root_reach=2.4, root_rise=1.5):
    a.tube(points, radii, "bark", sides=14, channel=WOOD, strength=1.0, key=key, lumpy=0.28,
           end="end_grain")
    r = a.rng(key + "roots")
    base = Vector(points[0])
    for i in range(roots):
        ang = i * TAU / roots + r.uniform(-0.3, 0.3)
        d = Vector((math.cos(ang), math.sin(ang), 0))
        reach = radii[0] * root_reach * r.uniform(0.75, 1.15)
        if a.lod < 2:
            a.tube([base + d * radii[0] * 0.35 + Vector((0, 0, radii[0] * root_rise)),
                    base + d * radii[0] * 1.15 + Vector((0, 0, radii[0] * 0.35)),
                    base + d * reach + Vector((0, 0, -0.03))],
                   [radii[0] * 0.4, radii[0] * 0.24, radii[0] * 0.05], "bark", sides=8,
                   channel=WOOD, strength=1.0, key=f"{key}r{i}", lumpy=0.2)


def bough(a, origin, ang, length, width, droop, tone, key):
    """One pine bough: a saw-toothed spray that sags and lifts at the tip."""
    r = a.rng(key)
    d = Vector((math.cos(ang), math.sin(ang), 0))
    side = Vector((-d.y, d.x, 0))
    teeth = (6, 3, 1)[a.lod]
    jag = [r.uniform(0.82, 1.18) for _ in range(16)]

    def spine(t):
        sag = -droop * math.sin(t * math.pi * 0.72) + droop * 0.42 * t * t
        return origin + d * (length * t) + Vector((0, 0, sag * length))

    inner, mid, tip = rgb("pine_dark", tone * 0.85), rgb("pine", tone), rgb("pine_light", tone)
    for s in (-1, 1):
        prev_s, prev_e = spine(0.04), spine(0.06) + side * s * width * 0.12
        for i in range(1, teeth + 1):
            t = i / teeth
            w = width * (math.sin(math.pi * (0.16 + t * 0.8)) ** 0.8) * jag[i + (s > 0) * 8]
            sp = spine(t)
            notch = spine(t - 0.5 / teeth) + side * s * w * 0.55 + Vector((0, 0, -w * 0.2))
            point = spine(min(1.0, t + 0.04)) + side * s * w + Vector((0, 0, -w * 0.42))
            c0 = mix(inner, mid, t * 1.4)
            c1 = mix(mid, tip, (t - 0.35) * 1.3)
            up0 = Vector((0, 0, 1)) + d * 0.3 + side * s * 0.25
            up1 = Vector((0, 0, 1)) + d * 0.6 + side * s * 0.6
            n0, n1 = up0.normalized(), up1.normalized()
            a.face([prev_s, prev_e, notch, sp], [c0, c1, mix(c0, c1, 0.5), c0], FIBRE, 0.55,
                   [n0, n1, n1, n0], ao=False)
            a.face([sp, notch, point], [c0, c1, mix(c1, tip, 0.55)], FIBRE, 0.55, [n0, n1, n1],
                   ao=False)
            prev_s, prev_e = sp, point
    a.face([spine(0.93) - side * width * 0.14, spine(1.14), spine(0.93) + side * width * 0.14],
           tip, FIBRE, 0.5, ao=False)


def pine(a, height, key, spread=1.0):
    r = a.rng(key)
    lean = Vector((r.uniform(-0.12, 0.12), r.uniform(-0.12, 0.12), 0))
    base_r = height * 0.036
    points = [Vector((0, 0, 0)) + lean * (i / 7) ** 2 + Vector((0, 0, height * 0.94 * i / 7))
              for i in range(8)]
    trunk(a, points, [base_r * (1 - i / 7.6) for i in range(8)], key=key)
    tiers = int(8 + height * 0.85)
    first = 0.2
    for i in range(tiers):
        f = i / (tiers - 1)
        z = height * (first + (0.985 - first) * f ** 0.95)
        length = spread * height * 0.27 * (1 - f) ** 0.85 + height * 0.035
        count = 8 if f < 0.7 else 6
        spin = i * 0.83 + r.uniform(-0.2, 0.2)
        for k in range(count):
            ang = spin + k * TAU / count + r.uniform(-0.18, 0.18)
            ln = length * r.uniform(0.78, 1.12)
            tone = (1 + r.uniform(-0.12, 0.12)) * (0.82 + 0.3 * f)
            at = lean * (z / height) ** 2 + Vector((0, 0, z + r.uniform(-0.06, 0.06)))
            if a.lod == 2 and (k % 2 or (i % 2 and i < tiers - 1)):
                continue
            if a.lod == 1 and i % 4 == 3 and k % 2:
                continue
            wide = ln * (0.34 if a.lod < 2 else 1.15)
            bough(a, at, ang, ln, wide, 0.3 * (1 - f * 0.6), tone, f"{key}{i}.{k}")
    # Solid core so the tree never reads as see-through, and a pointed leader.
    for i in range(3):
        f = i / 3
        z = height * (first + 0.05 + 0.7 * f)
        rad = spread * height * (0.17 if a.lod == 2 else 0.1) * (1 - f) + 0.1
        a.lathe([(rad, z - 0.15, "pine_dark"), (rad * 0.12, z + height * 0.24, "pine_dark")],
                sides=12, channel=FIBRE, smooth=False)
    a.lathe([(height * 0.035, height * 0.9, "pine"), (0.0, height * 1.05, "pine_light")], sides=9,
            channel=FIBRE, smooth=False, centre=(lean.x, lean.y, 0))
    a.col_capsule((0, 0, base_r), (0, 0, height * 0.55), base_r * 1.15)


def pine_tall(a):
    pine(a, 9.5, "tall")


def pine_medium(a):
    pine(a, 6.4, "medium", 1.05)


def pine_young(a):
    pine(a, 3.2, "young", 1.15)


def broadleaf(a, leaf="leaf", light="leaf_light", key="oak"):
    r = a.rng(key)
    points = [(0, 0, 0), (0.08, 0.02, 0.9), (-0.04, 0.06, 1.8), (0.02, 0.02, 2.7),
              (0.14, -0.03, 3.5)]
    trunk(a, points, [0.34, 0.27, 0.23, 0.18, 0.1], key=key, roots=6)
    crowns = [((0.2, 0.0, 4.45), (1.5, 1.45, 1.05)), ((-1.35, 0.3, 3.75), (1.05, 1.0, 0.75)),
              ((1.45, -0.35, 3.65), (1.05, 1.05, 0.78)), ((0.35, 1.2, 3.9), (0.95, 0.9, 0.72)),
              ((-0.3, -1.15, 3.55), (0.9, 0.85, 0.66))]
    for i, (c, radii) in enumerate(crowns):
        if i:
            start = Vector((0.0, 0.03, 2.0 + i * 0.22))
            end = Vector(c) - Vector((0, 0, 0.25))
            bend = start.lerp(end, 0.55) + Vector((0, 0, 0.25))
            a.tube([start, start.lerp(bend, 0.5) + Vector((0, 0, 0.08)), bend, end],
                   [0.13, 0.11, 0.08, 0.04], "bark", sides=9, channel=WOOD, strength=1.0,
                   key=f"limb{i}", lumpy=0.2)
        leaf_cloud(a, c, radii, int(950 * radii[0]), 0.13, leaf, light, f"{key}c{i}", lumps=0.4)
    a.col_capsule((0, 0, 0.3), (0, 0, 3.0), 0.28)


def oak(a):
    broadleaf(a)


def autumn_tree(a):
    broadleaf(a, "autumn", "yellow", "autumn")


def dead_tree(a):
    r = a.rng("dead")
    trunk(a, [(0, 0, 0), (0.05, 0, 1.0), (-0.12, 0.05, 2.0), (-0.05, 0.1, 2.9), (0.16, 0.05, 3.6)],
          [0.3, 0.22, 0.18, 0.12, 0.05], key="dead", roots=6, root_reach=2.8)
    for i in range(6):
        ang = i * 2.4
        z = 1.5 + i * 0.36
        d = Vector((math.cos(ang), math.sin(ang), 0))
        start = Vector((-0.08, 0.05, z))
        mid = start + d * r.uniform(0.5, 0.8) + Vector((0, 0, r.uniform(0.1, 0.45)))
        end = mid + d * r.uniform(0.3, 0.7) + Vector((0, 0, r.uniform(-0.1, 0.55)))
        a.tube([start, mid, end], [0.085, 0.05, 0.012], "bark_dark", sides=7, channel=WOOD,
               strength=1.0, key=f"b{i}", lumpy=0.15)
        side = mid + Vector((-d.y, d.x, 0.8)) * r.uniform(0.2, 0.4)
        if a.lod < 2:
            a.tube([mid, side], [0.03, 0.006], "bark_dark", sides=5, channel=WOOD, key=f"t{i}")
    a.col_capsule((0, 0, 0.2), (0, 0, 3.0), 0.22)


def stump(a):
    trunk(a, [(0, 0, 0), (0, 0, 0.22), (0.01, 0, 0.55)], [0.46, 0.4, 0.37], key="stump", roots=7, root_rise=0.6, root_reach=1.9)
    for i in range(5):
        a.lathe([(0.31 - i * 0.063, 0.553 + i * 0.002, "end_grain"),
                 (0.29 - i * 0.063, 0.555 + i * 0.002, "timber")], sides=18, channel=WOOD)
    a.col_cylinder((0, 0, 0.28), 0.4, 0.56)


def log_fallen(a):
    pts = [(-1.7, 0, 0.3), (-0.6, 0.05, 0.32), (0.5, -0.03, 0.3), (1.7, 0.02, 0.28)]
    a.tube(pts, [0.33, 0.31, 0.29, 0.27], "bark", sides=16, channel=WOOD, strength=1.0,
           key="log", lumpy=0.22, end="end_grain")
    a.tube([(-0.2, 0, 0.45), (0.05, -0.12, 0.78), (0.1, -0.2, 0.9)], [0.11, 0.075, 0.06], "bark",
           sides=8, channel=WOOD, key="stub", lumpy=0.2, end="end_grain")
    r = a.rng("moss")
    for i in range(9):
        x = r.uniform(-1.4, 1.4)
        if a.lod < 2:
            a.rock((x, r.uniform(-0.08, 0.08), 0.57), (r.uniform(0.14, 0.3), 0.17, 0.07),
                   colour="moss", key=f"m{i}", facets=3)
    a.col_capsule((-1.45, 0, 0.3), (1.45, 0, 0.29), 0.3)


ASSETS = [
    ("CliffWall", cliff_wall, "cliffs", {}),
    ("CliffTall", cliff_tall, "cliffs", {}),
    ("CliffLedge", cliff_ledge, "cliffs", {}),
    ("RockSpire", rock_spire, "rocks", {}),
    ("RockLarge", rock_large, "rocks", {}),
    ("RockMedium", rock_medium, "rocks", {}),
    ("RockSmall", rock_small, "rocks", {"dynamic": True, "mass": 40}),
    ("RockSlab", rock_slab, "rocks", {}),
    ("PineTall", pine_tall, "trees", {}),
    ("PineMedium", pine_medium, "trees", {}),
    ("PineYoung", pine_young, "trees", {}),
    ("Oak", oak, "trees", {}),
    ("AutumnTree", autumn_tree, "trees", {}),
    ("DeadTree", dead_tree, "trees", {}),
    ("Stump", stump, "trees", {}),
    ("LogFallen", log_fallen, "trees", {}),
    ("Bush", bush, "foliage", {}),
    ("Fern", fern, "foliage", {}),
    ("GrassTuft", grass_tuft, "foliage", {}),
    ("GrassTall", grass_tall, "foliage", {}),
    ("Flowers", flowers, "foliage", {}),
    ("Mushrooms", mushrooms, "foliage", {}),
]
