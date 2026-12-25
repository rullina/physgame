"""The rope bridge and the old stone ruins."""

import math

from mathutils import Vector

from .core import FIBRE, METAL, STONE, WOOD, rgb, rot

TAU = math.tau


def bolt(a, at, normal, radius=0.045):
    if a.lod:
        return
    from .core import align

    turn = align((0, 0, 1), normal)
    a.lathe([(radius * 1.55, 0.0, "iron"), (radius * 1.5, 0.012, "iron"),
             (radius, 0.014, "steel"), (radius * 0.85, 0.045, "steel"), (0.0, 0.052, "steel")],
            centre=at, turn=turn, sides=8, channel=METAL, smooth=False)


def strap(a, centre, size, key):
    """An iron band around a square timber, with bolts on the two faces that show."""
    x, y, z = centre
    w, d, h = size
    a.box(centre, (w, d, h), "iron", channel=METAL, bevel=0.012, key=key, cuts=0, wear=1.7)
    for s in (-1, 1):
        bolt(a, (x, y + s * d / 2, z), (0, s, 0))


def rope(a, points, radius=0.035, key="rope"):
    a.tube(points, radius, "rope", sides=8, channel=FIBRE, strength=1.0, key=key)


def sag(p, q, drop, steps=14):
    p, q = Vector(p), Vector(q)
    return [p.lerp(q, i / steps) + Vector((0, 0, -drop * 4 * (i / steps) * (1 - i / steps)))
            for i in range(steps + 1)]


def bridge_gate(a):
    """The timber gateway from the World 01 reference: two posts on stone footings and a lintel."""
    for i, s in enumerate((-1, 1)):
        x = s * 1.35
        for j, (w, h, z) in enumerate(((0.92, 0.55, 0.27), (0.72, 0.3, 0.68))):
            a.box((x, 0, z), (w, w, h), "ruin" if j == 0 else "ruin_dark", channel=STONE,
                  bevel=0.07, jitter=0.02, key=f"foot{i}{j}", cuts=0.3)
        a.beam((x, 0, 0.8), (s * 1.2, 0, 4.35), 0.4, 0.4, "timber", key=f"post{i}", jitter=0.012,
               end="end_grain")
        for k, z in enumerate((1.05, 3.55)):
            px = x + (s * 1.2 - x) * (z - 0.8) / 3.55
            strap(a, (px, 0, z), (0.47, 0.47, 0.2), f"strap{i}{k}")
        a.beam((s * 1.22, 0, 3.05), (s * 0.55, 0, 3.92), 0.18, 0.2, "timber_dark", key=f"brace{i}")
        a.col_box((x * 0.98, 0, 2.2), (0.45, 0.45, 4.4))
        a.col_box((x, 0, 0.42), (0.92, 0.92, 0.84))
        # Anchor cable running back to the ground.
        rope(a, sag((s * 1.22, 0.2, 4.2), (s * 2.25, 3.0, 0.12), 0.18), 0.04, f"anchor{i}")
        a.box((s * 2.25, 3.0, 0.14), (0.4, 0.4, 0.28), "ruin_dark", channel=STONE, bevel=0.05,
              key=f"anchorblock{i}")
    a.box((0, 0, 4.15), (3.35, 0.46, 0.44), "timber", bevel=0.045, jitter=0.012, key="lintel",
          end="end_grain")
    a.box((0, 0, 4.47), (3.0, 0.56, 0.14), "timber_dark", bevel=0.03, key="cap")
    for s in (-1, 1):
        bolt(a, (s * 1.2, -0.23, 4.15), (0, -1, 0), 0.07)
        bolt(a, (s * 1.2, 0.23, 4.15), (0, 1, 0), 0.07)
    a.col_box((0, 0, 4.25), (3.35, 0.5, 0.6))


def bridge_span(a):
    """Four metres of deck, from y = 0 to y = 4, that sags between its ends."""
    r = a.rng("planks")

    def height(y):
        return -0.22 * 4 * (y / 4) * (1 - y / 4)

    count = 13
    for i in range(count):
        y = (i + 0.5) * 4 / count
        slope = math.degrees(math.atan(-0.22 * 4 * (1 - y / 2) / 4))
        width = 1.7 + r.uniform(-0.1, 0.12)
        a.box((r.uniform(-0.04, 0.04), y, height(y)), (width, 0.265, 0.085),
              "plank" if i % 4 else "pale", turn=rot(x=slope, z=r.uniform(-2.5, 2.5)),
              grain=(1, 0, 0), jitter=0.012, key=f"p{i}", end="end_grain", shade=0.16)
        a.col_box((0, y, height(y)), (1.75, 4 / count, 0.09), rot(x=slope))
        for s in (-1, 1):
            if a.lod == 0:
                bolt(a, (s * 0.66, y, height(y) + 0.043), (0, 0, 1), 0.02)
    for i, s in enumerate((-1, 1)):
        x = s * 0.8
        rope(a, [Vector((x * 0.95, p.y, p.z - 0.08)) for p in sag((0, 0, 0), (0, 4, 0), 0.22)],
             0.045, f"under{i}")
        rope(a, sag((x, 0, 1.0), (x, 4, 1.0), 0.3), 0.038, f"hand{i}")
        for k in range(1, 6):
            y = k * 4 / 6
            top = 1.0 - 0.3 * 4 * (y / 4) * (1 - y / 4)
            a.tube([(x * 0.98, y, height(y) - 0.08), (x, y, top)], 0.017, "rope", sides=5,
                   key=f"tie{i}{k}")
            if a.lod == 0:
                a.ball((x, y, top), 0.05, "rope", scale=(1, 1, 0.8), sides=8, rows=5,
                       channel=FIBRE)


def rope_post(a):
    a.beam((0, 0, 0), (0, 0, 1.25), 0.2, 0.2, "timber", key="post", jitter=0.012, end="end_grain")
    a.box((0, 0, 1.3), (0.26, 0.26, 0.1), "timber_dark", bevel=0.03, key="cap")
    for i in range(5):
        ring = [(math.cos(k * TAU / 12) * 0.14, math.sin(k * TAU / 12) * 0.14, 0.86 + i * 0.045)
                for k in range(12)]
        a.tube(ring, 0.026, "rope", sides=6, closed=True, key=f"wrap{i}")
    a.rock((0, 0, 0.04), (0.28, 0.28, 0.12), colour="rock", key="foot", facets=8)
    a.col_box((0, 0, 0.66), (0.22, 0.22, 1.33))


# ---- ruins -----------------------------------------------------------------------------

def stone_block(a, centre, size, key, turn=None, colour=None, moss=False):
    r = a.rng(key + "c")
    pick = colour or ("ruin" if r.random() < 0.68 else "ruin_dark")
    mossy = moss and r.random() < 0.8
    a.box(centre, size, pick, turn=turn, channel=STONE, strength=0.95, bevel=0.05, jitter=0.028,
          key=key, shade=0.13, cuts=0.2 if mossy else 0.3, wear=1.18, mossy=mossy)


def wall_run(a, length, rows, key, broken=True, moss=True):
    r = a.rng(key)
    bh, depth = 0.42, 0.62
    heights = []
    for i in range(int(length / 0.5) + 1):
        heights.append(rows if not broken else max(2, round(rows - r.uniform(0, 2.4)
                                                             - 2.2 * i / (length / 0.5))))
    for row in range(rows):
        x = -length / 2 - (0.35 if row % 2 else 0)
        n = 0
        while x < length / 2 - 0.1:
            w = r.uniform(0.6, 0.95)
            left, right = max(x, -length / 2), min(x + w, length / 2)
            x += w
            n += 1
            mid = (left + right) / 2
            column = min(len(heights) - 1, int((mid + length / 2) / 0.5))
            if right - left < 0.15 or row >= heights[column]:
                continue
            open_top = row + 1 >= heights[column]
            stone_block(a, (mid, r.uniform(-0.035, 0.035), bh * (row + 0.5)),
                        (right - left - 0.025, depth, bh - 0.02), f"{key}{row}.{n}",
                        turn=rot(z=r.uniform(-2, 2)), moss=moss and open_top)
    tallest = [max(heights[:len(heights) // 2]), max(heights[len(heights) // 2:])]
    for i, s in enumerate((-1, 1)):
        h = max(2, min(tallest[i], rows) - (1 if broken else 0)) * bh
        a.col_box((s * length / 4, 0, h / 2), (length / 2, depth, h))


def rubble(a, centre, radius, count, key):
    r = a.rng(key)
    cx, cy, cz = centre
    for i in range(count):
        ang, d = r.uniform(0, TAU), radius * math.sqrt(r.random())
        w = r.uniform(0.22, 0.6)
        turn = rot(r.uniform(-18, 18), r.uniform(-18, 18), r.uniform(0, 180))
        at = (cx + math.cos(ang) * d, cy + math.sin(ang) * d, cz + w * 0.18)
        if a.lod < 2 or i % 2 == 0:
            stone_block(a, at, (w, w * 0.7, w * 0.45), f"{key}{i}", turn=turn)


def ruin_wall(a):
    wall_run(a, 4.2, 7, "wall")
    rubble(a, (1.3, -0.85, 0), 0.8, 9, "rub")


def ruin_wall_low(a):
    wall_run(a, 3.2, 3, "low")


def ruin_arch(a):
    r = a.rng("arch")
    bh = 0.45
    for i, s in enumerate((-1, 1)):
        for row in range(6):
            w = 0.86 if row % 2 else 0.74
            stone_block(a, (s * 1.55, 0, bh * (row + 0.5)), (w, 0.72, bh - 0.02), f"pier{i}{row}")
        stone_block(a, (s * 1.55, 0, bh * 6 + 0.1), (1.0, 0.86, 0.2), f"cap{i}",
                    colour="ruin_dark", moss=True)
        a.col_box((s * 1.55, 0, 1.45), (0.86, 0.72, 2.9))
    spring, inner, outer = bh * 6 + 0.2, 1.17, 1.85
    voussoirs = 11
    for k in range(voussoirs):
        if k in (7, 8):
            continue  # the fallen stones
        ang = math.pi * (k + 0.5) / voussoirs
        rad = (inner + outer) / 2
        at = (-math.cos(ang) * rad, 0, spring + math.sin(ang) * rad)
        stone_block(a, at, (outer - inner, 0.68, rad * math.pi / voussoirs - 0.02), f"v{k}",
                    turn=rot(y=math.degrees(ang)), colour="ruin_dark" if k == 5 else None,
                    moss=k in (2, 6))
        a.col_box(at, (outer - inner, 0.68, rad * math.pi / voussoirs), rot(y=math.degrees(ang)))
    rubble(a, (1.1, -0.9, 0), 0.75, 6, "fallen")


def column(a, height, broken, key):
    r = a.rng(key)
    stone_block(a, (0, 0, 0.13), (0.96, 0.96, 0.26), key + "base", colour="ruin_dark")
    a.lathe([(0.43, 0.26, "ruin"), (0.45, 0.34, "ruin"), (0.36, 0.42, "ruin")], sides=20,
            strength=0.9)
    z, i = 0.42, 0
    while z < height - 0.05:
        h = min(0.62, height - z)
        rad = 0.345 - 0.012 * i
        # Fluted drum: alternating radius makes the shallow grooves.
        sides = 24 if a.lod == 0 else 8

        def ring(zz, k):
            ang = k * TAU / sides + i * 0.11
            rr = rad * (1.0 if k % 2 == 0 else 0.9) if a.lod == 0 else rad
            tilt = math.cos(ang) * 0.17 if broken and zz > height - 0.1 else 0
            return Vector((math.cos(ang) * rr, math.sin(ang) * rr, zz + tilt))

        tone = 1 + r.uniform(-0.09, 0.09)
        for k in range(sides):
            a.face([ring(z + 0.012, k), ring(z + 0.012, k + 1), ring(z + h, k + 1), ring(z + h, k)],
                   rgb("ruin", tone), STONE, 0.95, grain=(0, 0, 1))
        a.face([ring(z + h, k) for k in range(sides)], rgb("ruin_dark", tone * 1.2), STONE, 0.95)
        z += h
        i += 1
    if not broken:
        a.lathe([(0.3, height, "ruin"), (0.46, height + 0.16, "ruin")], sides=20)
        stone_block(a, (0, 0, height + 0.27), (1.02, 1.02, 0.22), key + "abacus", moss=True)
    a.col_cylinder((0, 0, height / 2), 0.38, height)
    a.col_box((0, 0, 0.13), (0.96, 0.96, 0.26))


def ruin_column(a):
    column(a, 3.2, False, "col")


def ruin_column_broken(a):
    column(a, 1.7, True, "broke")
    a.tube([(0.75, -0.55, 0.3), (1.95, -0.1, 0.3)], 0.31, "ruin", sides=14, channel=STONE,
           strength=0.95, smooth=False, key="drum", end="ruin_dark")
    a.col_capsule((0.9, -0.5, 0.3), (1.8, -0.16, 0.3), 0.3)
    rubble(a, (-0.8, 0.4, 0), 0.5, 5, "rub")


def ruin_stairs(a):
    r = a.rng("stairs")
    for step in range(6):
        y, z = step * 0.36, (step + 1) * 0.18
        x = -1.0
        n = 0
        while x < 0.99:
            w = min(r.uniform(0.55, 0.9), 1.0 - x)
            if 1.0 - (x + w) < 0.3:
                w = 1.0 - x
            stone_block(a, (x + w / 2, y + 0.18, z - 0.09), (w - 0.02, 0.4, 0.18),
                        f"s{step}.{n}")
            x += w
            n += 1
        a.col_box((0, y + 0.18, z / 2), (2.0, 0.36, z))
        for i, s in enumerate((-1, 1)):
            stone_block(a, (s * 1.14, y + 0.18, z * 0.5), (0.26, 0.36, z), f"cheek{step}.{i}",
                        colour="ruin_dark")


def ruin_floor(a):
    r = a.rng("floor")
    for i in range(5):
        for j in range(5):
            if (i, j) in ((4, 0), (4, 1), (0, 4)):
                continue
            stone_block(a, ((i - 2) * 0.8 + r.uniform(-0.04, 0.04),
                            (j - 2) * 0.8 + r.uniform(-0.04, 0.04), r.uniform(0.02, 0.05)),
                        (0.75, 0.75, 0.1), f"f{i}{j}",
                        turn=rot(r.uniform(-2, 2), r.uniform(-2, 2), r.uniform(-4, 4)))
    a.col_box((0, 0, 0.05), (3.9, 3.9, 0.1))


ASSETS = [
    ("BridgeGate", bridge_gate, "bridge", {}),
    ("BridgeSpan", bridge_span, "bridge", {"grounded": False}),
    ("RopePost", rope_post, "bridge", {}),
    ("RuinWall", ruin_wall, "ruins", {}),
    ("RuinWallLow", ruin_wall_low, "ruins", {}),
    ("RuinArch", ruin_arch, "ruins", {}),
    ("RuinColumn", ruin_column, "ruins", {}),
    ("RuinColumnBroken", ruin_column_broken, "ruins", {}),
    ("RuinStairs", ruin_stairs, "ruins", {}),
    ("RuinFloor", ruin_floor, "ruins", {}),
]
