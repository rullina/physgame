"""Loose things that physics can push, stack, roll and break out of formation."""

import math

from mathutils import Vector

from .core import FIBRE, METAL, STONE, WOOD, align, rot
from .structures import bolt, rope

TAU = math.tau


def crate(a, size, key):
    """Boards in a frame with diagonal braces and iron corners. Origin at the base centre."""
    s = size
    h = s / 2
    frame, board = s * 0.13, s * 0.07
    mid = Vector((0, 0, h))
    a.box(mid, (s * 0.86, s * 0.86, s * 0.86), "timber_dark", key="core", cuts=0, bevel=0)
    faces = [rot(), rot(x=90), rot(x=-90), rot(x=180), rot(y=90), rot(y=-90)]
    for f, turn in enumerate(faces):
        def place(x, y, z, m=turn):
            return mid + m @ Vector((x, y, z))

        inner = s - frame * 2
        for k in range(4):
            x = -inner / 2 + inner * (k + 0.5) / 4
            a.box(place(x, 0, h - board * 0.9), (inner / 4 - 0.008, inner, board), "plank",
                  turn=turn, grain=(0, 1, 0), key=f"{key}b{f}{k}", shade=0.14, cuts=0)
        if f != 3:
            a.box(place(0, 0, h - board * 0.25), (frame * 0.85, inner * 1.3, board * 0.7), "pale",
                  turn=turn @ rot(z=45 if f % 2 else -45), grain=(0, 1, 0), key=f"{key}d{f}",
                  cuts=0)
        for k, sgn in enumerate((-1, 1)):
            # Frame rails: x-direction rails run the full width, y-direction rails butt into them.
            a.box(place(0, sgn * (h - frame / 2), h - frame / 4), (s - 0.006, frame, frame / 2), "timber",
                  turn=turn, grain=(1, 0, 0), key=f"{key}fx{f}{k}", cuts=0)
            a.box(place(sgn * (h - frame / 2), 0, h - frame / 4), (frame, inner, frame / 2),
                  "timber", turn=turn, grain=(0, 1, 0), key=f"{key}fy{f}{k}", cuts=0)
        if a.lod == 0 and f in (1, 2, 4, 5):
            for sx in (-1, 1):
                for sy in (-1, 1):
                    bolt(a, place(sx * (h - frame / 2), sy * (h - frame / 2), h), turn @ Vector((0, 0, 1)),
                         s * 0.022)
    a.col_box(mid, (s, s, s))


def crate_small(a):
    crate(a, 0.6, "s")


def crate_large(a):
    crate(a, 1.0, "l")


def barrel(a):
    rows = []
    for i in range(9):
        t = i / 8
        z = 1.0 * t
        rows.append((0.3 + 0.085 * math.sin(math.pi * t), z, "timber"))
    staves = 18

    def stave(u, z, base):
        return ("timber", "plank", "timber", "timber_dark")[int(u * staves) % 4]

    a.lathe(rows, sides=36 if a.lod == 0 else 24, channel=WOOD, strength=0.9, colour_at=stave,
            smooth=a.lod > 0)
    for i, (z, rad) in enumerate(((0.07, 0.325), (0.27, 0.372), (0.73, 0.372), (0.93, 0.325))):
        a.lathe([(rad, z - 0.038, "iron"), (rad + 0.016, z - 0.028, "iron"),
                 (rad + 0.016, z + 0.028, "iron"), (rad, z + 0.038, "iron")], sides=36,
                channel=METAL, smooth=False)
        for k in range(3):
            t = k * TAU / 3 + i
            bolt(a, (math.cos(t) * (rad + 0.016), math.sin(t) * (rad + 0.016), z),
                 (math.cos(t), math.sin(t), 0), 0.014)
    for z, s in ((0.015, -1), (0.955, 1)):
        a.lathe([(0.29, z, "pale"), (0.0, z, "pale")] if s > 0 else
                [(0.0, z, "timber"), (0.29, z, "timber")], sides=28, channel=WOOD, smooth=False)
        a.lathe([(0.3, 0.5 + s * 0.5, "timber_dark"), (0.265, 0.5 + s * 0.5, "timber_dark"),
                 (0.27, z, "timber_dark")], sides=28, channel=WOOD, smooth=False)
    a.col_cylinder((0, 0, 0.5), 0.38, 1.0, sides=14)


def ball(a):
    """The elastic ball from the design notes, roughly belly-high on the explorer."""
    radius = 0.38

    def panel(u, z, base):
        band = abs(z) / radius
        if band < 0.16:
            return "cream"
        if band > 0.86:
            return "gold"
        return "red" if int(u * 6) % 2 else "teal"

    profile = []
    rows = (24, 14, 8)[a.lod]
    for i in range(rows + 1):
        t = math.pi * i / rows - math.pi / 2
        profile.append((math.cos(t) * radius if 0 < i < rows else 0.0, math.sin(t) * radius, "red"))
    a.lathe(profile, centre=(0, 0, radius), sides=36, channel=FIBRE, strength=0.15,
            colour_at=panel)
    a.col_sphere((0, 0, radius), radius)


def sack(a):
    rows = [(0.0, 0.0, "sack"), (0.27, 0.015, "sack"), (0.33, 0.14, "sack"), (0.3, 0.34, "sack"),
            (0.21, 0.52, "sack"), (0.085, 0.62, "sack"), (0.075, 0.66, "sack"),
            (0.14, 0.75, "sack"), (0.0, 0.73, "sack")]
    a.lathe(rows, sides=18, turn=rot() , channel=FIBRE, strength=1.0)
    for i, z in enumerate((0.615, 0.645)):
        ring = [(math.cos(k * TAU / 14) * 0.095, math.sin(k * TAU / 14) * 0.095, z)
                for k in range(14)]
        a.tube(ring, 0.018, "rope", sides=6, closed=True, key=f"tie{i}")
    a.col_capsule((0, 0, 0.3), (0, 0, 0.42), 0.29)


def plank(a):
    a.box((0, 0, 0.05), (2.4, 0.3, 0.1), "plank", grain=(1, 0, 0), jitter=0.01, key="plank",
          end="end_grain")
    for x in (-1.05, 1.05):
        for y in (-0.08, 0.08):
            bolt(a, (x, y, 0.1), (0, 0, 1), 0.018)
    a.col_box((0, 0, 0.05), (2.4, 0.3, 0.1))


def beam(a):
    a.box((0, 0, 0.13), (3.0, 0.26, 0.26), "timber", grain=(1, 0, 0), jitter=0.01, key="beam",
          end="end_grain")
    for x in (-1.3, 1.3):
        a.box((x, 0, 0.13), (0.14, 0.285, 0.285), "iron", channel=METAL, key=f"band{x}", wear=1.7)
    a.col_box((0, 0, 0.13), (3.0, 0.27, 0.27))


def log_round(a):
    a.tube([(-0.7, 0, 0.2), (0, 0.01, 0.2), (0.7, 0, 0.2)], 0.2, "bark", sides=16, channel=WOOD,
           strength=1.0, lumpy=0.12, key="log", end="end_grain")
    a.col_capsule((-0.5, 0, 0.2), (0.5, 0, 0.2), 0.2)


def stone_weight(a):
    """A counterweight stone in an iron band with a lifting ring."""
    a.rock((0, 0, 0.26), (0.34, 0.34, 0.3), colour="rock_dark", key="stone", facets=10,
           flat_base=0.26, flat_top=0.22)
    ring = [(math.cos(k * TAU / 20) * 0.33, math.sin(k * TAU / 20) * 0.33, 0.27)
            for k in range(20)]
    a.tube(ring, 0.035, "iron", sides=8, closed=True, channel=METAL, key="band")
    loop = [(math.cos(k * TAU / 14) * 0.11, 0, 0.57 + math.sin(k * TAU / 14) * 0.11)
            for k in range(14)]
    a.tube(loop, 0.025, "iron", sides=8, closed=True, channel=METAL, key="eye")
    a.col_cylinder((0, 0, 0.26), 0.32, 0.52)


def cart_wheel(a):
    turn = rot(x=90)
    centre = Vector((0, 0, 0.55))
    for k in range(16):
        t, t2 = k * TAU / 16, (k + 1) * TAU / 16
        p = centre + Vector((math.cos(t), 0, math.sin(t))) * 0.48
        q = centre + Vector((math.cos(t2), 0, math.sin(t2))) * 0.48
        a.beam(p, q, 0.11, 0.1, "timber", key=f"rim{k}", cuts=0)
    ring = [centre + Vector((math.cos(k * TAU / 32), 0, math.sin(k * TAU / 32))) * 0.54
            for k in range(32)]
    a.tube(ring, 0.022, "iron", sides=8, closed=True, channel=METAL, key="tyre")
    for k in range(8):
        d = Vector((math.cos(k * TAU / 8), 0, math.sin(k * TAU / 8)))
        a.tube([centre + d * 0.08, centre + d * 0.46], [0.045, 0.032], "pale", sides=8,
               channel=WOOD, key=f"spoke{k}")
    a.lathe([(0.0, -0.11, "iron"), (0.07, -0.11, "iron"), (0.13, -0.07, "timber_dark"),
             (0.13, 0.07, "timber_dark"), (0.07, 0.11, "iron"), (0.0, 0.11, "iron")],
            centre=centre, turn=turn, sides=16, channel=WOOD, smooth=False)
    a.col_cylinder(centre, 0.55, 0.12, turn, sides=18)


def rope_coil(a):
    pts = []
    for i in range(121):
        t = i / 20
        ang = t * TAU
        rad = 0.34 - 0.012 * t + 0.014 * math.sin(ang * 3)
        pts.append((math.cos(ang) * rad, math.sin(ang) * rad, 0.04 + t * 0.022))
    a.tube(pts, 0.038, "rope", sides=8, key="coil", strength=1.0)
    rope(a, [pts[-1], (0.38, -0.12, 0.09), (0.45, -0.25, 0.04), (0.53, -0.34, 0.038), (0.66, -0.34, 0.038),
             (0.75, -0.27, 0.038)], 0.038, "tail")
    a.col_cylinder((0, 0, 0.09), 0.37, 0.18)


def lantern(a):
    a.beam((0, 0, 0), (0, 0, 2.3), 0.16, 0.16, "timber_dark", key="post", jitter=0.008)
    a.beam((0, 0, 2.18), (0.62, 0, 2.18), 0.09, 0.1, "timber_dark", key="arm")
    a.beam((0, 0, 1.78), (0.4, 0, 2.16), 0.06, 0.07, "timber", key="brace")
    a.tube([(0.55, 0, 2.14), (0.55, 0, 2.02)], 0.012, "iron", sides=6, channel=METAL, key="chain")
    a.lathe([(0.13, 1.93, "iron"), (0.15, 1.95, "iron"), (0.0, 2.04, "iron")], centre=(0.55, 0, 0),
            sides=8, channel=METAL, smooth=False)
    a.lathe([(0.085, 1.66, "glow"), (0.105, 1.79, "glow"), (0.085, 1.93, "glow")],
            centre=(0.55, 0, 0), sides=8, channel=METAL, smooth=False)
    a.lathe([(0.0, 1.6, "iron"), (0.11, 1.62, "iron"), (0.12, 1.67, "iron")], centre=(0.55, 0, 0),
            sides=8, channel=METAL, smooth=False)
    for k in range(4):
        t = k * TAU / 4 + TAU / 8
        d = Vector((math.cos(t), math.sin(t), 0)) * 0.108
        a.tube([Vector((0.55, 0, 1.66)) + d, Vector((0.55, 0, 1.93)) + d], 0.011, "iron", sides=5,
               channel=METAL, key=f"bar{k}")
    a.rock((0, 0, 0.05), (0.24, 0.24, 0.12), colour="rock", key="foot", facets=8)
    a.col_box((0, 0, 1.15), (0.17, 0.17, 2.3))


def signpost(a):
    a.beam((0, 0, 0), (0.02, 0, 1.8), 0.14, 0.14, "timber", key="post", jitter=0.01,
           end="end_grain")
    for i, (z, s, yaw) in enumerate(((1.58, 1, -8), (1.24, -1, 12))):
        turn = rot(z=yaw)
        a.box(turn @ Vector((s * 0.22, -0.09, z)), (0.72, 0.05, 0.24), "pale", turn=turn,
              grain=(1, 0, 0), jitter=0.012, key=f"board{i}")
        tip = [turn @ Vector((s * 0.58, y, z + dz)) for y, dz in
               ((-0.115, -0.12), (-0.115, 0.12), (-0.065, -0.12), (-0.065, 0.12))]
        point = [turn @ Vector((s * 0.74, y, z)) for y in (-0.115, -0.065)]
        from .core import rgb
        c = rgb("pale")
        a.face([tip[0], point[0], tip[1]] if s > 0 else [tip[1], point[0], tip[0]], c, WOOD, 0.75)
        a.face([tip[2], tip[3], point[1]] if s > 0 else [point[1], tip[3], tip[2]], c, WOOD, 0.75)
        a.face([tip[1], point[0], point[1], tip[3]], c, WOOD, 0.75)
        a.face([tip[0], tip[2], point[1], point[0]], c, WOOD, 0.75)
        bolt(a, turn @ Vector((0, -0.115, z)), turn @ Vector((0, -1, 0)), 0.022)
    a.rock((0, 0, 0.05), (0.2, 0.2, 0.1), colour="rock", key="foot", facets=8)
    a.col_box((0, 0, 0.9), (0.15, 0.15, 1.8))


ASSETS = [
    ("CrateSmall", crate_small, "props", {"dynamic": True, "mass": 12}),
    ("CrateLarge", crate_large, "props", {"dynamic": True, "mass": 40}),
    ("Barrel", barrel, "props", {"dynamic": True, "mass": 35}),
    ("ElasticBall", ball, "props", {"dynamic": True, "mass": 6}),
    ("Sack", sack, "props", {"dynamic": True, "mass": 20}),
    ("Plank", plank, "props", {"dynamic": True, "mass": 9}),
    ("Beam", beam, "props", {"dynamic": True, "mass": 45}),
    ("LogRound", log_round, "props", {"dynamic": True, "mass": 60}),
    ("StoneWeight", stone_weight, "props", {"dynamic": True, "mass": 80}),
    ("CartWheel", cart_wheel, "props", {"dynamic": True, "mass": 18}),
    ("RopeCoil", rope_coil, "props", {"dynamic": True, "mass": 5}),
    ("Lantern", lantern, "props", {}),
    ("Signpost", signpost, "props", {}),
]
