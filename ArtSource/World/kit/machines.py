"""Wooden machines. Moving parts are separate children that turn about their own origin."""

import math

from mathutils import Vector

from .core import FIBRE, METAL, STONE, WOOD, align, rot
from .structures import bolt, rope, sag, strap

TAU = math.tau
ALONG_X = rot(y=90)


def disc(a, centre, radius, width, colour, *, turn=ALONG_X, channel=WOOD, sides=24, bevel=0.02,
         face=None):
    h = width / 2
    b = min(bevel, h * 0.5)
    face = face or colour
    a.lathe([(0.0, -h, face), (radius - b, -h, face), (radius, -h + b, colour),
             (radius, h - b, colour), (radius - b, h, face), (0.0, h, face)], centre=centre,
            turn=turn, sides=sides, channel=channel, smooth=False)


def hoop(a, centre, radius, thick, turn=ALONG_X, colour="iron", key="hoop", sides=28):
    centre = Vector(centre)
    pts = [centre + turn @ Vector((math.cos(k * TAU / sides) * radius,
                                   math.sin(k * TAU / sides) * radius, 0)) for k in range(sides)]
    a.tube(pts, thick, colour, sides=8, closed=True, channel=METAL, key=key, smooth=False)


def winch(a):
    """Painted cable winch from the World 01 reference. The drum and crank turn about X."""
    for i, y in enumerate((-0.42, 0.42)):
        a.box((0, y, 0.11), (1.7, 0.26, 0.22), "timber_dark", jitter=0.008, key=f"skid{i}",
              end="end_grain", grain=(1, 0, 0))
        for k, x in enumerate((-0.7, 0.7)):
            bolt(a, (x, y, 0.22), (0, 0, 1), 0.04)
    a.box((0, 0, 0.27), (1.45, 1.08, 0.1), "timber", key="bed", grain=(1, 0, 0), end="end_grain")
    axle = 0.93
    for i, x in enumerate((-0.6, 0.6)):
        for j, y in enumerate((-0.38, 0.38)):
            a.beam((x, y, 0.32), (x, y * 0.12, axle + 0.02), 0.13, 0.11, "gold", key=f"leg{i}{j}",
                   channel=METAL, strength=0.8, wear=1.35)
        a.box((x, 0, 0.36), (0.15, 0.95, 0.08), "gold", channel=METAL, key=f"foot{i}", wear=1.35)
        disc(a, (x, 0, axle), 0.14, 0.16, "gold", channel=METAL, sides=16)
        disc(a, (x + (0.085 if x > 0 else -0.085), 0, axle), 0.07, 0.04, "iron", channel=METAL,
             sides=10)
        for k, y in enumerate((-0.36, 0.36)):
            bolt(a, (x, y, 0.4), (0, 0, 1), 0.035)
    a.col_box((0, 0, 0.16), (1.7, 1.1, 0.32))
    for x in (-0.6, 0.6):
        a.col_box((x, 0, 0.66), (0.16, 0.6, 0.68))

    a.use("Drum", (0, 0, axle))
    disc(a, (0, 0, axle), 0.075, 1.2, "steel", channel=METAL, sides=10)
    for i, x in enumerate((-0.45, 0.45)):
        disc(a, (x, 0, axle), 0.42, 0.09, "gold", channel=METAL, sides=28)
        if a.lod == 0:
            hoop(a, (x * 1.11, 0, axle), 0.32, 0.018, colour="iron", key=f"rim{i}")
            for k in range(6):
                t = k * TAU / 6
                bolt(a, (x * 1.11, math.cos(t) * 0.24, axle + math.sin(t) * 0.24),
                     (math.copysign(1, x), 0, 0), 0.025)
    disc(a, (0, 0, axle), 0.22, 0.82, "iron", channel=METAL, sides=20)
    if a.lod < 2:
        turns = 17
        for i in range(turns):
            x = -0.37 + i * 0.74 / (turns - 1)
            hoop(a, (x, 0, axle), 0.245 + (i % 3) * 0.006, 0.026, colour="steel", key=f"c{i}",
                 sides=18)
    else:
        disc(a, (0, 0, axle), 0.26, 0.78, "steel", channel=METAL)
    a.col_cylinder((0, 0, axle), 0.42, 1.0, ALONG_X)

    a.use("Crank", (0.74, 0, axle))
    a.box((0.76, 0, axle + 0.17), (0.07, 0.11, 0.46), "gold", channel=METAL, key="arm", wear=1.35)
    disc(a, (0.76, 0, axle), 0.1, 0.1, "iron", channel=METAL, sides=12)
    a.tube([(0.79, 0, axle + 0.36), (0.92, 0, axle + 0.36)], 0.03, "steel", sides=8,
           channel=METAL, key="pin")
    a.tube([(0.9, 0, axle + 0.36), (1.14, 0, axle + 0.36)], 0.055, "iron", sides=12,
           channel=METAL, key="grip")
    a.col_capsule((0.9, 0, axle + 0.36), (1.12, 0, axle + 0.36), 0.055)


def water_wheel(a):
    hub = 2.15
    for i, x in enumerate((-0.78, 0.78)):
        for j, s in enumerate((-1, 1)):
            a.beam((x, s * 1.35, 0.0), (x, s * 0.1, hub + 0.05), 0.24, 0.24, "timber",
                   key=f"leg{i}{j}", jitter=0.01, end="end_grain")
        a.beam((x, -0.85, 0.75), (x, 0.85, 0.75), 0.15, 0.18, "timber_dark", key=f"tie{i}")
        a.box((x, 0, hub), (0.34, 0.5, 0.3), "timber_dark", key=f"bearing{i}")
        strap(a, (x, 0, hub + 0.17), (0.38, 0.3, 0.07), f"bs{i}")
        for j, s in enumerate((-1, 1)):
            a.box((x, s * 1.35, 0.1), (0.46, 0.46, 0.2), "ruin_dark", channel=STONE, key=f"f{i}{j}")
        a.col_box((x, 0, 1.05), (0.3, 1.5, 2.1))

    a.use("Wheel", (0, 0, hub))
    disc(a, (0, 0, hub), 0.11, 2.0, "iron", channel=METAL, sides=12)
    disc(a, (0, 0, hub), 0.34, 0.8, "timber_dark", sides=16, bevel=0.05)
    spokes, radius = 12, 1.75
    for side, x in enumerate((-0.42, 0.42)):
        for k in range(spokes):
            t = k * TAU / spokes
            d = Vector((0, math.cos(t), math.sin(t)))
            a.beam(Vector((x, 0, hub)) + d * 0.22, Vector((x, 0, hub)) + d * (radius - 0.05), 0.1,
                   0.12, "timber", key=f"spoke{side}{k}", cuts=0)
            t2 = (k + 1) * TAU / spokes
            d2 = Vector((0, math.cos(t2), math.sin(t2)))
            for ri, rad in enumerate((radius, radius * 0.7)):
                a.beam(Vector((x, 0, hub)) + d * rad, Vector((x, 0, hub)) + d2 * rad, 0.1,
                       0.16 if ri == 0 else 0.09, "timber_dark" if ri == 0 else "timber",
                       key=f"rim{side}{k}{ri}", cuts=0)
            bolt(a, Vector((x * 1.14, 0, hub)) + d * radius, (math.copysign(1, x), 0, 0), 0.04)
    for k in range(spokes * 2):
        t = (k + 0.5) * TAU / (spokes * 2)
        d = Vector((0, math.cos(t), math.sin(t)))
        at = Vector((0, 0, hub)) + d * (radius + 0.14)
        a.box(at, (1.08, 0.07, 0.4), "plank", turn=align((0, 0, 1), d), grain=(1, 0, 0),
              key=f"paddle{k}", shade=0.15, end="end_grain")
    a.col_cylinder((0, 0, hub), radius + 0.3, 1.05, ALONG_X, sides=20)


def seesaw(a):
    """A lever on a log fulcrum. The plank pivots about X."""
    for i, x in enumerate((-0.5, 0.5)):
        for j, s in enumerate((-1, 1)):
            a.beam((x, s * 0.55, 0), (x, 0, 0.62), 0.16, 0.16, "timber", key=f"a{i}{j}",
                   end="end_grain")
        a.box((x, 0, 0.11), (0.18, 1.3, 0.14), "timber_dark", key=f"base{i}")
    disc(a, (0, 0, 0.6), 0.1, 1.3, "iron", channel=METAL, sides=14)
    a.col_box((0, 0, 0.3), (1.15, 0.9, 0.6))
    a.use("Plank", (0, 0, 0.73))
    for i, x in enumerate((-0.27, 0.0, 0.27)):
        a.box((x, 0, 0.75), (0.26, 4.4, 0.09), "plank" if i != 1 else "pale", grain=(0, 1, 0),
              jitter=0.008, key=f"p{i}", end="end_grain", shade=0.12)
    for i, y in enumerate((-2.0, -0.28, 0.28, 2.0)):
        a.box((0, y, 0.685), (0.86, 0.13, 0.06), "timber_dark", key=f"cleat{i}", grain=(1, 0, 0))
        for x in (-0.27, 0.0, 0.27):
            bolt(a, (x, y, 0.795), (0, 0, 1), 0.025)
    for i, y in enumerate((-2.17, 2.17)):
        a.box((0, y, 0.76), (0.86, 0.09, 0.14), "red", channel=METAL, key=f"end{i}", wear=1.35)
    a.col_box((0, 0, 0.75), (0.82, 4.4, 0.1))


def crane(a):
    """A timber jib crane. The boom swings about the mast; the hook hangs from its tip."""
    for i, (x, y) in enumerate(((1, 0), (0, 1))):
        a.box((0, 0, 0.14 + i * 0.01), (2.6 if x else 0.3, 2.6 if y else 0.3, 0.26),
              "timber_dark", key=f"cross{i}", end="end_grain", grain=(x, y, 0))
    for k in range(4):
        d = Vector((math.cos(k * TAU / 4), math.sin(k * TAU / 4), 0))
        a.beam(d * 1.1 + Vector((0, 0, 0.25)), d * 0.14 + Vector((0, 0, 1.45)), 0.16, 0.16,
               "timber", key=f"brace{k}")
        a.rock(d * 1.1 + Vector((0, 0, 0.42)), (0.28, 0.28, 0.2), colour="rock", key=f"w{k}")
    a.beam((0, 0, 0.2), (0, 0, 3.6), 0.34, 0.34, "timber", key="mast", jitter=0.008,
           end="end_grain")
    for i, z in enumerate((1.5, 3.1)):
        strap(a, (0, 0, z), (0.4, 0.4, 0.16), f"s{i}")
    a.col_box((0, 0, 1.8), (0.36, 0.36, 3.6))
    a.col_box((0, 0, 0.14), (2.6, 0.3, 0.28))
    a.col_box((0, 0, 0.14), (0.3, 2.6, 0.28))

    a.use("Boom", (0, 0, 3.6))
    disc(a, (0, 0, 3.66), 0.24, 0.14, "iron", turn=rot(), channel=METAL, sides=16)
    a.beam((0, 0.9, 3.55), (0, -2.9, 4.55), 0.24, 0.26, "timber", key="jib", jitter=0.008,
           end="end_grain")
    a.beam((0, 0, 3.7), (0, 0, 5.1), 0.18, 0.18, "timber", key="king")
    a.beam((0, 0.05, 4.0), (0, -1.5, 4.12), 0.12, 0.12, "timber_dark", key="strut")
    rope(a, [(0, 0, 5.08), (0, -2.75, 4.62)], 0.022, "stay1")
    rope(a, [(0, 0, 5.08), (0, 0.85, 3.75)], 0.022, "stay2")
    a.box((0, 0.85, 3.25), (0.62, 0.5, 0.45), "timber_dark", key="weight")
    for i, x in enumerate((-0.18, 0.18)):
        a.box((x, 0.85, 3.25), (0.07, 0.54, 0.49), "iron", channel=METAL, key=f"ws{i}", cuts=0)
    disc(a, (0, -2.82, 4.38), 0.2, 0.09, "gold", channel=METAL, sides=18)
    disc(a, (0, -2.82, 4.38), 0.06, 0.16, "iron", channel=METAL, sides=10)
    rope(a, [(0, -3.02, 4.36), (0, -3.02, 2.05)], 0.022, "fall")
    rope(a, sag((0, -2.66, 4.34), (0, -0.2, 3.85), 0.08), 0.022, "back")
    a.box((0, -3.02, 1.96), (0.2, 0.14, 0.22), "gold", channel=METAL, key="block", wear=1.3)
    hook = [(0, -3.02 + 0.11 * math.sin(t), 1.72 - 0.11 * math.cos(t))
            for t in [i * 0.42 - 0.2 for i in range(13)]]
    a.tube([(0, -3.02, 1.86)] + [(p[0], p[1] - 0.0, p[2]) for p in reversed(hook)], 0.028, "iron",
           sides=8, channel=METAL, key="hook")
    a.col_box((0, -1.0, 4.04), (0.26, 3.9, 0.28), rot(x=-14.7))


def trebuchet(a):
    """A catapult sized for the explorer. The arm turns about X; the counterweight hangs from it."""
    pivot = 3.0
    for i, x in enumerate((-0.95, 0.95)):
        a.box((x, 0, 0.17), (0.3, 4.6, 0.3), "timber_dark", key=f"skid{i}", grain=(0, 1, 0),
              jitter=0.01, end="end_grain")
        for j, y in enumerate((-1.35, 1.35)):
            a.beam((x, y, 0.28), (x, y * 0.06, pivot + 0.12), 0.24, 0.24, "timber", key=f"l{i}{j}",
                   jitter=0.008, end="end_grain")
        a.beam((x, -0.86, 1.35), (x, 0.86, 1.35), 0.16, 0.2, "timber_dark", key=f"tie{i}")
        a.beam((x, 0, 0.3), (x, 0, pivot), 0.18, 0.18, "timber", key=f"mid{i}")
        a.box((x, 0, pivot + 0.12), (0.36, 0.5, 0.34), "timber_dark", key=f"cap{i}")
        strap(a, (x, 0, pivot + 0.3), (0.4, 0.34, 0.07), f"cs{i}")
        for k, y in enumerate((-2.05, 2.05)):
            a.box((x, y, 0.36), (0.36, 0.22, 0.12), "iron", channel=METAL, key=f"shoe{i}{k}")
            bolt(a, (x, y, 0.42), (0, 0, 1), 0.05)
        a.col_box((x, 0, 0.17), (0.3, 4.6, 0.32))
        a.col_box((x, 0, 1.7), (0.3, 0.7, 2.9))
    for i, y in enumerate((-1.7, 1.7)):
        a.box((0, y, 0.2), (2.2, 0.24, 0.22), "timber", key=f"cross{i}", grain=(1, 0, 0))
    disc(a, (0, 0, pivot + 0.1), 0.11, 2.35, "iron", channel=METAL, sides=14)
    # The red landing pad where the arm rests.
    a.box((0, 2.55, 0.14), (1.1, 0.9, 0.24), "timber_dark", key="rest", grain=(1, 0, 0))
    a.box((0, 2.55, 0.31), (0.9, 0.7, 0.1), "red", channel=FIBRE, key="pad", bevel=0.04)
    a.col_box((0, 2.55, 0.18), (1.1, 0.9, 0.36))

    a.use("Arm", (0, 0, pivot + 0.1))
    low, high = Vector((0, 2.75, 0.62)), Vector((0, -1.2, pivot + 1.15))
    d = (high - low).normalized()
    a.beam(low, high, 0.26, 0.3, "timber", key="arm", jitter=0.008, end="end_grain")
    for i, t in enumerate((0.1, 0.33, 0.56, 0.9)):
        p = low.lerp(high, t)
        a.box(p, (0.32, 0.36, 0.14), "iron", turn=align((0, 0, 1), d), channel=METAL,
              key=f"band{i}", wear=1.7)
    # Bucket seat.
    seat = low + Vector((0, 0.12, 0))
    a.box(seat + Vector((0, 0, -0.04)), (0.92, 0.8, 0.09), "plank", key="seat", grain=(1, 0, 0))
    for i, s in enumerate((-1, 1)):
        a.box(seat + Vector((s * 0.45, 0, 0.14)), (0.07, 0.8, 0.3), "timber", key=f"side{i}",
              grain=(0, 1, 0))
    a.box(seat + Vector((0, 0.37, 0.14)), (0.92, 0.07, 0.3), "timber", key="back", grain=(1, 0, 0))
    a.col_box(seat + Vector((0, 0, -0.04)), (0.92, 0.8, 0.1))
    a.col_box((low + high) / 2, (0.26, 0.3, (high - low).length), align((0, 0, 1), d))

    a.use("Counterweight", tuple(high))
    for i, x in enumerate((-0.42, 0.42)):
        a.beam(high + Vector((x * 0.55, 0, 0)), high + Vector((x, 0, -0.95)), 0.1, 0.1,
               "timber_dark", key=f"h{i}")
    box = high + Vector((0, 0, -1.45))
    for k in range(4):
        z = -0.36 + k * 0.24
        a.box(box + Vector((0, 0, z)), (1.15, 0.95, 0.225), "plank" if k % 2 else "timber",
              key=f"crate{k}", grain=(1, 0, 0), shade=0.14, jitter=0.01)
    for i, x in enumerate((-0.52, 0.52)):
        for j, y in enumerate((-0.43, 0.43)):
            a.box(box + Vector((x, y, -0.0)), (0.13, 0.13, 1.02), "iron", channel=METAL,
                  key=f"corner{i}{j}", cuts=0)
            bolt(a, box + Vector((x, y * 1.16, 0.3)), (0, math.copysign(1, y), 0), 0.04)
    for i in range(7):
        r = a.rng(f"load{i}")
        a.rock(box + Vector((r.uniform(-0.38, 0.38), r.uniform(-0.28, 0.28), 0.5)),
               (0.22, 0.2, 0.17), colour="rock", key=f"load{i}", facets=9)
    a.tube([high + Vector((-0.34, 0, 0)), high + Vector((0.34, 0, 0))], 0.07, "iron", sides=10,
           channel=METAL, key="hinge")
    a.col_box(box, (1.15, 0.95, 1.0))


ASSETS = [
    ("Winch", winch, "machines", {}),
    ("WaterWheel", water_wheel, "machines", {}),
    ("Seesaw", seesaw, "machines", {}),
    ("Crane", crane, "machines", {}),
    ("Trebuchet", trebuchet, "machines", {}),
]
