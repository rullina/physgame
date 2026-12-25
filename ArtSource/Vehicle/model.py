"""The truck itself. Unity coordinates, metres: +X right, +Y up, +Z forward, ground at y = 0.

The layout numbers at the top are a contract with the driving code. Do not change them.
"""

import math
import random

from mathutils import Matrix, Vector

from meshkit import Builder, euler, grow, rect, rounded, thicken

WHEEL_R = 0.52
TRACK = 0.88
AXLE = 1.35
TRAVEL = 0.20
BED_TOP, BED_Z0, BED_Z1, BED_HALF, SLAT_TOP = 1.10, -2.15, -0.40, 0.85, 1.65
FRONT_ARCH, REAR_ARCH = 0.575, 0.548  # fender underside radius about (axle z, WHEEL_R + TRAVEL)

WHEELS = {
    "Wheel_FL": (-TRACK, WHEEL_R, AXLE),
    "Wheel_FR": (TRACK, WHEEL_R, AXLE),
    "Wheel_RL": (-TRACK, WHEEL_R, -AXLE),
    "Wheel_RR": (TRACK, WHEEL_R, -AXLE),
}
STEERING_PIVOT = (-0.42, 1.63, 0.50)
STEERING_TILT = 40.0  # degrees about X; the node's local Z is the column axis


def arc(zc, yc, r, a0, a1, steps):
    out = []
    for i in range(steps + 1):
        a = math.radians(a0 + (a1 - a0) * i / steps)
        out.append((zc + r * math.cos(a), yc + r * math.sin(a)))
    return out


# ---------------------------------------------------------------- chassis

def chassis(b):
    b.use("Truck_DarkMetal", "dark")
    for s in (-1, 1):
        x = 0.36 * s
        b.box((x - 0.045, 0.66, -2.14), (x + 0.045, 0.82, 2.04), bevel=0.014)
        b.box((x - 0.04, 0.82, -2.10), (x + 0.04, 1.04, -0.40), bevel=0.012)  # bed bearers
        b.box((x - 0.04, 0.82, -0.28), (x + 0.04, 0.96, 0.75), bevel=0.012)
    for z in (-2.05, -0.95, -0.05, 0.80, 1.93):
        b.box((-0.34, 0.69, z - 0.05), (0.34, 0.79, z + 0.05), bevel=0.012)
    for z in (-2.08, -0.52):
        b.box((-0.86, 0.975, z - 0.035), (0.86, 1.04, z + 0.035), bevel=0.01)
    for z in (-AXLE, AXLE):
        b.cylinder((-0.72, WHEEL_R, z), (0.72, WHEEL_R, z), 0.062, sides=12)
        for s in (-1, 1):
            x = 0.36 * s
            for i, half in enumerate((0.50, 0.40, 0.29)):
                y = 0.655 - i * 0.022
                path = [(z - half, y + 0.012), (z - half * 0.6, y - 0.020), (z, y - 0.034),
                        (z + half * 0.6, y - 0.020), (z + half, y + 0.012)]
                b.prism(thicken(path, 0.009), x - 0.038, x + 0.038, bevel=0.003, segments=1)
            b.box((x - 0.052, 0.50, z - 0.045), (x + 0.052, 0.66, z + 0.045), bevel=0.01, segments=1)
            b.box((0.62 * s - 0.04, 0.47, z - 0.075), (0.62 * s + 0.04, 0.57, z + 0.075), bevel=0.02)
    b.lathe([(-0.17, 0), (-0.15, 0.09), (-0.08, 0.15), (0.0, 0.165), (0.08, 0.15), (0.15, 0.09), (0.17, 0)],
            centre=(0, WHEEL_R, -AXLE), axis=(1, 0, 0), sides=14, smooth=60)
    b.cylinder((0, WHEEL_R + 0.03, -AXLE + 0.1), (0, 0.66, 0.25), 0.038, sides=10)
    b.box((-0.19, 0.54, 0.18), (0.19, 0.80, 0.72), bevel=0.06)  # gearbox
    b.box((-0.23, 0.56, 1.18), (0.23, 0.95, 1.72), bevel=0.07)  # engine sump

    # Fuel tank under the right door, with straps and a cap.
    b.use("Truck_Rust", "rustpaint")
    b.lathe([(0, 0), (0.012, 0.14), (0.05, 0.158), (0.64, 0.158), (0.678, 0.14), (0.69, 0)],
            centre=(0.62, 0.77, -0.24), axis=(0, 0, 1), sides=16, smooth=50)
    b.use("Truck_Chrome", "chrome")
    for z in (-0.10, 0.31):
        b.lathe([(0, 0.155), (0, 0.168), (0.04, 0.168), (0.04, 0.155)], centre=(0.62, 0.77, z), axis=(0, 0, 1),
                sides=16, bevel=0.003, segments=1)
    b.cylinder((0.72, 0.89, 0.12), (0.76, 0.94, 0.12), 0.035, sides=10)

    # Exhaust down the left side.
    b.use("Truck_Rust", "rust")
    b.tube([(-0.24, 0.76, 1.25), (-0.30, 0.62, 0.80), (-0.50, 0.60, 0.45), (-0.54, 0.60, -0.55),
            (-0.54, 0.70, -0.95), (-0.54, 0.72, -1.75), (-0.56, 0.66, -2.05), (-0.58, 0.64, -2.25)], 0.038, sides=10)
    b.cylinder((-0.55, 0.60, 0.20), (-0.55, 0.60, -0.45), 0.085, sides=14, bevel=0.025)
    b.use("Truck_Chrome", "chrome")
    b.tube([(-0.577, 0.643, -2.21), (-0.583, 0.637, -2.27)], 0.050, sides=12)

    # Front bumper: a heavy bar with chrome end caps and tow hooks.
    b.use("Truck_DarkMetal", "dark")
    b.box((-0.98, 0.735, 2.035), (0.98, 0.915, 2.15), bevel=0.042)
    for s in (-1, 1):
        b.box((0.36 * s - 0.06, 0.70, 1.96), (0.36 * s + 0.06, 0.84, 2.06), bevel=0.015)
    b.use("Truck_Chrome", "chrome")
    b.box((-0.99, 0.80, 2.135), (0.99, 0.85, 2.163), bevel=0.012)
    for s in (-1, 1):
        b.box((0.955 * s - 0.05, 0.722, 2.025), (0.955 * s + 0.05, 0.928, 2.168), bevel=0.04, segments=3)
    b.use("Truck_Rust", "rust")
    for s in (-1, 1):
        x = 0.30 * s
        b.tube([(x, 0.74, 2.13), (x, 0.73, 2.19), (x, 0.70, 2.205), (x, 0.67, 2.19), (x, 0.665, 2.16)], 0.02, sides=8)

    # Rear beam, lamps and tow ball.
    b.use("Truck_DarkMetal", "dark")
    b.box((-0.90, 0.80, -2.215), (0.90, 0.985, -2.12), bevel=0.024)
    b.box((-0.07, 0.68, -2.26), (0.07, 0.80, -2.12), bevel=0.02)
    for s in (-1, 1):
        x = 0.72 * s
        b.box((x - 0.125, 0.825, -2.245), (x + 0.125, 0.955, -2.21), bevel=0.02)
        b.use("Truck_BrakeLamp", "lamp")
        b.box((x - 0.10 + 0.045 * s, 0.845, -2.268), (x + 0.02 + 0.045 * s, 0.935, -2.24), bevel=0.018)
        b.use("Truck_Amber", "lamp")
        b.box((x - 0.04 - 0.065 * s, 0.845, -2.262), (x + 0.04 - 0.065 * s, 0.935, -2.24), bevel=0.016)
        b.use("Truck_DarkMetal", "dark")


# ---------------------------------------------------------------- fenders and running boards

def fenders(b):
    yc = WHEEL_R + TRAVEL
    front = arc(AXLE, yc, FRONT_ARCH + 0.024, 14, 158, 11) + [(0.755, 0.775), (0.66, 0.695)]
    back = arc(-AXLE, yc, REAR_ARCH + 0.022, 165, 22, 11) + [(-0.745, 0.775), (-0.65, 0.695)]
    for s in (-1, 1):
        b.use("Truck_Paint", "paint")
        xs = sorted((0.425 * s, 1.115 * s))
        b.prism(thicken(front, 0.024), xs[0], xs[1], bevel=0.018)
        # A raised lip along the outer edge catches the light.
        xs = sorted((1.085 * s, 1.135 * s))
        b.prism(thicken(front, 0.036), xs[0], xs[1], bevel=0.016)
        xs = sorted((0.66 * s, 1.10 * s))
        b.prism(thicken(back, 0.022), xs[0], xs[1], bevel=0.016)
        xs = sorted((1.072 * s, 1.122 * s))
        b.prism(thicken(back, 0.034), xs[0], xs[1], bevel=0.015)
        # Closes the wheel tub inside the bed.
        cap = arc(-AXLE, yc, REAR_ARCH + 0.012, 37, 143, 9)
        xs = sorted((0.655 * s, 0.695 * s))
        b.prism(cap, xs[0], xs[1], bevel=0.008, segments=1)

        b.use("Truck_DarkMetal", "dark")
        xs = sorted((0.86 * s, 1.11 * s))
        b.box((xs[0], 0.655, -0.69), (xs[1], 0.710, 0.69), bevel=0.016)
        for z in (-0.5, 0.5):
            xs = sorted((0.38 * s, 0.90 * s))
            b.box((xs[0], 0.66, z - 0.03), (xs[1], 0.70, z + 0.03), bevel=0.008, segments=1)
        b.use("Truck_Rust", "rust")
        for x in (0.915, 0.985, 1.055):
            b.box((x * s - 0.014, 0.708, -0.60), (x * s + 0.014, 0.724, 0.60), bevel=0.006, segments=1)

        # Mud flap behind the rear wheel.
        b.use("Truck_Rubber", "flap")
        xs = sorted((0.70 * s, 1.07 * s))
        b.box((xs[0], 0.40, -1.985), (xs[1], 0.90, -1.955), bevel=0.012)
        b.use("Truck_Chrome", "chrome")
        b.box((xs[0] + 0.03, 0.43, -1.997), (xs[1] - 0.03, 0.47, -1.982), bevel=0.006, segments=1)


# ---------------------------------------------------------------- hood and nose

def hood(b):
    b.use("Truck_Cream", "cream")
    b.box((-0.40, 0.95, 0.93), (0.40, 1.39, 1.93), bevel=0.04)
    top = [(-0.70, 1.355), (0.70, 1.355), (0.70, 1.455), (0.645, 1.522), (0.52, 1.55), (-0.52, 1.55),
           (-0.645, 1.522), (-0.70, 1.455)]
    b.prism(top, 0.94, 1.93, axis="z", bevel=0.022)
    nose = rounded([(-0.745, 0.95), (0.745, 0.95), (0.745, 1.50), (0.66, 1.565), (-0.66, 1.565), (-0.745, 1.50)], 0.07)
    b.prism(nose, 1.895, 2.025, axis="z", bevel=0.04, segments=3)

    # Chrome hinge strip, filler cap and side louvres.
    b.use("Truck_Chrome", "chrome")
    b.box((-0.022, 1.543, 0.95), (0.022, 1.566, 1.90), bevel=0.008)
    b.lathe([(0, 0.048), (0.022, 0.048), (0.028, 0.03), (0.055, 0.042), (0.075, 0.028), (0.08, 0)],
            centre=(0, 1.555, 1.94), axis=(0, 1, 0), sides=12, smooth=50)
    for s in (-1, 1):
        for z in (0.98, 1.88):
            b.box((0.69 * s - 0.018, 1.36, z - 0.02), (0.69 * s + 0.018, 1.45, z + 0.02), bevel=0.006, segments=1)
        b.use("Truck_DarkMetal", "dark")
        for i in range(6):
            z = 1.17 + i * 0.105
            xs = sorted((0.692 * s, 0.709 * s))
            b.box((xs[0], 1.375, z), (xs[1], 1.445, z + 0.035), bevel=0.007, segments=1)
        b.use("Truck_Chrome", "chrome")

    # Grille: dark core, chrome surround and upright bars.
    b.use("Truck_DarkMetal", "grille")
    b.prism(rect(-0.34, 1.00, 0.34, 1.47, 0.09), 2.018, 2.032, axis="z", bevel=0.004, segments=1)
    b.use("Truck_Chrome", "chrome")
    inner = rect(-0.33, 1.01, 0.33, 1.46, 0.085)
    b.prism(grow(inner, 0.04), 2.02, 2.070, axis="z", holes=[inner], bevel=0.014)
    for i in range(7):
        x = -0.255 + i * 0.085
        b.box((x - 0.016, 1.025, 2.028), (x + 0.016, 1.445, 2.056), bevel=0.012)

    for s in (-1, 1):
        x, y = 0.545 * s, 1.345
        b.use("Truck_Chrome", "chrome")
        lens = rect(x - 0.092, y - 0.085, x + 0.092, y + 0.085, 0.05, 4)
        b.prism(grow(lens, 0.035), 2.015, 2.082, axis="z", holes=[lens], bevel=0.016)
        b.use("Truck_Lamp", "lamp")
        b.prism(grow(lens, 0.004), 2.02, 2.068, axis="z", bevel=0.022, segments=3)
        b.use("Truck_Amber", "lamp")
        b.box((x - 0.065, 1.085, 2.015), (x + 0.065, 1.165, 2.052), bevel=0.028, segments=3)


# ---------------------------------------------------------------- cab

WIND_SLOPE = 0.132  # windscreen rake, metres back per metre up


def raked(v):
    x, y, z = v
    return (x, y, z - max(0.0, y - 1.58) * WIND_SLOPE)


def cab(b):
    b.use("Truck_Paint", "paint")
    # Back wall with its window.
    rear_hole = rect(-0.50, 1.73, 0.50, 2.10, 0.09)
    b.prism(rect(-0.905, 0.95, 0.905, 2.29, 0.05), -0.35, -0.285, axis="z", holes=[rear_hole], bevel=0.022)

    side = [(-0.287, 0.95), (0.815, 0.95), (0.95, 1.15), (0.95, 1.585), (0.857, 2.29), (-0.287, 2.29)]
    window = rounded([(-0.16, 1.66), (0.79, 1.66), (0.732, 2.13), (-0.16, 2.13)], 0.08)
    door = rounded([(-0.235, 1.04), (0.80, 1.04), (0.885, 1.165), (0.885, 1.585), (0.805, 2.21), (-0.235, 2.21)], 0.07)
    for s in (-1, 1):
        b.use("Truck_Paint", "paint")
        xs = sorted((0.838 * s, 0.898 * s))
        b.prism(side, xs[0], xs[1], holes=[window], bevel=0.02)
        xs = sorted((0.893 * s, 0.920 * s))
        b.prism(door, xs[0], xs[1], holes=[window], bevel=0.014)
        b.use("Truck_DarkMetal", "frame")
        xs = sorted((0.905 * s, 0.934 * s))
        b.prism(grow(window, 0.032), xs[0], xs[1], holes=[grow(window, -0.014)], bevel=0.011)
        b.use("Truck_Chrome", "chrome")
        xs = sorted((0.916 * s, 0.956 * s))
        b.box((xs[0], 1.515, -0.17), (xs[1], 1.550, 0.02), bevel=0.014)
        xs = sorted((0.916 * s, 0.928 * s))
        for y in (1.20, 1.98):  # hinges
            b.box((xs[0], y, 0.825), (xs[1], y + 0.09, 0.872), bevel=0.005, segments=1)

        # Mirrors.
        b.use("Truck_DarkMetal", "dark")
        b.tube([(0.90 * s, 1.60, 0.86), (1.05 * s, 1.64, 0.92), (1.11 * s, 1.72, 0.93)], 0.016, sides=8)
        b.tube([(0.90 * s, 2.02, 0.84), (1.05 * s, 1.98, 0.91), (1.11 * s, 1.92, 0.93)], 0.012, sides=8)
        xs = sorted((1.055 * s, 1.195 * s))
        b.box((xs[0], 1.66, 0.895), (xs[1], 1.97, 0.965), bevel=0.028)
        b.use("Truck_Chrome", "mirror")
        b.box((xs[0] + 0.018, 1.682, 0.884), (xs[1] - 0.018, 1.948, 0.900), bevel=0.007, segments=1)
        b.use("Truck_Amber", "lamp")
        b.box((0.66 * s - 0.05, 2.285, 0.88), (0.66 * s + 0.05, 2.33, 0.935), bevel=0.018)

    # Firewall (narrow at the bottom so steered wheels miss it) and cowl.
    b.use("Truck_Paint", "paint")
    fire = [(-0.42, 0.95), (0.42, 0.95), (0.42, 1.16), (0.84, 1.16), (0.84, 1.61), (-0.84, 1.61), (-0.84, 1.16),
            (-0.42, 1.16)]
    b.prism(fire, 0.875, 0.948, axis="z", bevel=0.016)
    b.box((-0.86, 1.55, 0.84), (0.86, 1.625, 0.975), bevel=0.022)
    b.use("Truck_DarkMetal", "dark")
    for x in (-0.55, -0.45, -0.35, 0.35, 0.45, 0.55):
        b.box((x - 0.028, 1.622, 0.885), (x + 0.028, 1.630, 0.955), bevel=0.003, segments=1)

    # Windscreen frame, raked.
    b.use("Truck_Paint", "paint")
    glass = rect(-0.745, 1.685, 0.745, 2.16, 0.09)
    b.prism(rect(-0.84, 1.60, 0.84, 2.29, 0.02, 1), 0.885, 0.945, axis="z", holes=[glass], warp=raked, bevel=0.018)
    b.use("Truck_DarkMetal", "frame")
    b.prism(grow(glass, 0.03), 0.935, 0.965, axis="z", holes=[grow(glass, -0.016)], warp=raked, bevel=0.011)
    b.box((-0.012, 1.69, 0.93), (0.012, 2.155, 0.955), bevel=0.006, segments=1, turn=euler(x=-7.5))
    for x in (-0.55, 0.17):
        b.tube([raked((x, 1.665, 0.975)), raked((x + 0.06, 1.71, 0.988)), raked((x + 0.40, 1.85, 0.978))], 0.008,
               sides=6)
        b.tube([raked((x + 0.22, 1.745, 0.982)), raked((x + 0.47, 1.90, 0.975))], 0.012, sides=6)

    # Roof and floor.
    b.use("Truck_Paint", "paint")
    b.box((-0.93, 2.255, -0.365), (0.93, 2.352, 0.935), bevel=0.042, segments=3)
    b.box((-0.90, 0.945, -0.33), (0.90, 1.045, 0.815), bevel=0.02)
    b.use("Truck_DarkMetal", "mat")
    b.box((-0.835, 1.040, -0.285), (0.835, 1.058, 0.82), bevel=0.004, segments=1)
    b.box((-0.41, 0.96, 0.80), (0.41, 1.056, 0.88), bevel=0.01, segments=1)
    b.use("Truck_DarkMetal", "frame")
    for s in (-1, 1):  # drip rails
        b.box((0.918 * s - 0.016, 2.262, -0.34), (0.918 * s + 0.016, 2.292, 0.90), bevel=0.01)


def snow_roof(b):
    """One soft slab of snow on the roof, a little overhang and a few drips."""
    import bmesh
    b.use("Truck_Snow", "snow")
    nx, nz = 18, 16
    x0, x1, z0, z1, base = -0.965, 0.965, -0.41, 0.985, 2.335
    rng = random.Random(11)
    bm = bmesh.new()

    def edge(t):  # denser near the rim so the edge rounds off
        return math.copysign(abs(t) ** 0.65, t)

    top, bottom = [], []
    for j in range(nz + 1):
        rt, rb = [], []
        for i in range(nx + 1):
            u, v = edge(i / nx * 2 - 1), edge(j / nz * 2 - 1)
            x = (x0 + x1) / 2 + u * (x1 - x0) / 2
            z = (z0 + z1) / 2 + v * (z1 - z0) / 2
            inset = 1.0
            if abs(u) > 0.999 and abs(v) > 0.999:
                inset = 0.962
            x, z = x * inset, (z - 0.29) * inset + 0.29
            fall = max(0.0, 1 - abs(u) ** 7) * max(0.0, 1 - abs(v) ** 7)
            lump = 0.018 * math.sin(x * 5.1 + 1.0) * math.cos(z * 6.3) + 0.012 * math.sin(x * 11 + z * 9)
            h = 0.050 + (0.100 + lump) * fall ** 0.5
            drop = 0.012 * (1 - fall) * (1 + math.sin(x * 17 + z * 23)) if fall < 0.2 else 0.0
            rt.append(bm.verts.new((x, base + h, z)))
            rb.append(bm.verts.new((x * 0.985, base - drop, (z - 0.29) * 0.985 + 0.29)))
        top.append(rt)
        bottom.append(rb)
    for j in range(nz):
        for i in range(nx):
            bm.faces.new((top[j][i], top[j][i + 1], top[j + 1][i + 1], top[j + 1][i]))
            bm.faces.new((bottom[j][i], bottom[j + 1][i], bottom[j + 1][i + 1], bottom[j][i + 1]))
    rim = ([(0, i) for i in range(nx)] + [(j, nx) for j in range(nz)]
           + [(nz, i) for i in range(nx, 0, -1)] + [(j, 0) for j in range(nz, 0, -1)])
    for k, (j, i) in enumerate(rim):
        jj, ii = rim[(k + 1) % len(rim)]
        bm.faces.new((top[j][i], bottom[j][i], bottom[jj][ii], top[jj][ii]))
    b.finish(bm, smooth=75)
    for x, z, size in ((-0.93, 0.10, 0.052), (-0.66, 0.955, 0.04), (0.935, 0.52, 0.045), (0.93, -0.18, 0.036),
                       (0.20, 0.96, 0.034), (0.36, -0.385, 0.05)):
        length = size * rng.uniform(1.6, 2.4)
        b.lathe([(-0.02, 0), (0.0, size), (length * 0.55, size * 0.72), (length, 0)], centre=(x, base + 0.02, z),
                axis=(0, -1, 0), sides=8, smooth=70)


def interior(b):
    b.use("Truck_Wood", "wooddark")
    b.box((-0.76, 1.055, -0.28), (0.76, 1.23, 0.14), bevel=0.014, grain=(1, 0, 0))
    b.use("Truck_Leather", "leather")
    for x0, x1 in ((-0.77, -0.01), (0.01, 0.77)):
        b.box((x0, 1.22, -0.285), (x1, 1.35, 0.20), bevel=0.05, segments=3)
        b.box((x0, 1.34, -0.29), (x1, 1.88, -0.17), bevel=0.05, segments=3, turn=euler(x=-4))
    b.use("Truck_Cream", "cream")
    b.box((-0.835, 1.42, 0.73), (0.835, 1.66, 0.88), bevel=0.045, segments=3)
    b.use("Truck_DarkMetal", "frame")
    b.box((-0.835, 1.645, 0.70), (0.835, 1.685, 0.89), bevel=0.018)
    for x, r in ((-0.56, 0.062), (-0.40, 0.075), (-0.24, 0.062)):
        b.use("Truck_Chrome", "chrome")
        b.lathe([(0, r + 0.014), (0.018, r + 0.014), (0.022, r), (0.012, r)], centre=(x, 1.55, 0.732),
                axis=(0, 0, -1), sides=14)
        b.use("Truck_Cream", "dial")
        b.cylinder((x, 1.55, 0.735), (x, 1.55, 0.72), r, sides=14, bevel=0.002)
        b.use("Truck_DarkMetal", "dark")
        b.box((x - 0.004, 1.548, 0.714), (x + 0.004, 1.55 + r * 0.75, 0.72), bevel=0.001, segments=1,
              turn=euler(z=(x + 0.40) * 160 + 35))
    b.use("Truck_DarkMetal", "dark")
    for x in (0.18, 0.55):
        b.box((x, 1.47, 0.712), (x + 0.22, 1.60, 0.735), bevel=0.01, segments=1)
    b.use("Truck_Chrome", "chrome")
    for x in (0.29, 0.66):
        b.cylinder((x, 1.535, 0.72), (x, 1.535, 0.695), 0.018, sides=8)

    # Column, gear lever and pedals. The steering wheel itself is its own node.
    b.use("Truck_DarkMetal", "dark")
    a = math.radians(STEERING_TILT)
    axis = Vector((0, -math.sin(a), math.cos(a)))
    p = Vector(STEERING_PIVOT)
    b.cylinder(p + axis * 0.02, p + axis * 0.40, 0.028, sides=10)
    b.tube([(0.03, 1.05, 0.50), (0.04, 1.30, 0.42), (0.05, 1.46, 0.36)], 0.017, sides=8)
    b.box((-0.05, 1.05, 0.44), (0.11, 1.09, 0.56), bevel=0.018)
    for x in (-0.58, -0.44, -0.29):
        b.box((x, 1.09, 0.74), (x + 0.08, 1.21, 0.775), bevel=0.012, turn=euler(x=30))
    b.use("Truck_Paint", "paint")
    b.lathe([(-0.045, 0), (-0.035, 0.032), (0.0, 0.044), (0.035, 0.032), (0.045, 0)], centre=(0.05, 1.49, 0.35),
            axis=(0, 1, 0), sides=12, smooth=70)


def steering_wheel(b):
    """Built in the node's own space: the ring lies in XY and turns about local Z."""
    b.use("Truck_DarkMetal", "wheelrim", node="SteeringWheel")
    ring = [(0.185 * math.cos(i * math.tau / 24), 0.185 * math.sin(i * math.tau / 24), 0) for i in range(24)]
    b.tube(ring, 0.022, sides=10, closed=True)
    b.use("Truck_Chrome", "chrome")
    for deg in (0, 180, 270):
        c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
        b.tube([(c * 0.03, s * 0.03, 0.025), (c * 0.11, s * 0.11, 0.008), (c * 0.176, s * 0.176, 0.0)], 0.011, sides=8)
    b.lathe([(-0.022, 0), (-0.018, 0.04), (0.012, 0.052), (0.045, 0.04), (0.05, 0)], centre=(0, 0, 0),
            axis=(0, 0, 1), sides=14, smooth=60)
    b.use("Truck_Paint", "paint")
    b.cylinder((0, 0, -0.035), (0, 0, -0.018), 0.026, sides=12)
    b.node = "Body"


def glass(b):
    b.use("Truck_Glass", "glass", node="Glass")
    for s in (-1, 1):
        x = 0.868 * s
        b.quad([(x, 1.63, -0.19), (x, 1.63, 0.83), (x, 2.16, 0.76), (x, 2.16, -0.19)], (s, 0, 0))
    b.quad([raked((-0.77, 1.66, 0.915)), raked((0.77, 1.66, 0.915)), raked((0.77, 2.185, 0.915)),
            raked((-0.77, 2.185, 0.915))], (0, 0, 1))
    b.quad([(-0.53, 1.70, -0.318), (0.53, 1.70, -0.318), (0.53, 2.13, -0.318), (-0.53, 2.13, -0.318)], (0, 0, -1))
    b.node = "Body"


# ---------------------------------------------------------------- the open wooden bed

def plank(b, lo, hi, rng, along, nails=(), kind="wood"):
    """One board, very slightly out of true, so the bed does not look extruded."""
    b.use("Truck_Wood", kind)
    j = 0.004
    lo = tuple(v + rng.uniform(-j, j) * (i != along) for i, v in enumerate(lo))
    hi = tuple(v + rng.uniform(-j, j) * (i != along) for i, v in enumerate(hi))
    grain = tuple(1 if i == along else 0 for i in range(3))
    b.box(lo, hi, bevel=0.012, grain=grain, nails=nails)


def bed(b):
    rng = random.Random(7)
    well = (-AXLE - 0.47, -AXLE + 0.47)
    # Floor: five long boards between the wheel tubs, plus one each side broken around the tub.
    edges = [-0.66, -0.396, -0.132, 0.132, 0.396, 0.66]
    for x0, x1 in zip(edges, edges[1:]):
        nails = [((x0 + x1) / 2 + d, BED_TOP, z) for d in (-0.07, 0.07) for z in (-2.08, -0.48)]
        plank(b, (x0 + 0.004, 1.055, BED_Z0), (x1 - 0.004, BED_TOP, BED_Z1), rng, 2, nails)
    for s in (-1, 1):
        xs = sorted((0.664 * s, BED_HALF * s))
        for z0, z1 in ((BED_Z0, well[0]), (well[1], BED_Z1)):
            plank(b, (xs[0], 1.055, z0), (xs[1], BED_TOP, z1), rng, 2)
    b.use("Truck_DarkMetal", "dark")
    b.box((-0.66, 1.036, BED_Z0), (0.66, 1.056, BED_Z1), bevel=0.003, segments=1)
    for s in (-1, 1):
        for z0, z1 in ((-2.20, well[0]), (well[1], -0.36)):
            xs = sorted((0.845 * s, 0.945 * s))
            b.box((xs[0], 1.015, z0), (xs[1], 1.118, z1), bevel=0.014)
    b.box((-0.945, 1.015, -2.215), (0.945, 1.105, -2.145), bevel=0.014)
    b.box((-0.945, 1.015, -0.405), (0.945, 1.105, -0.357), bevel=0.012)

    rows = [(1.135, 1.272), (1.322, 1.459), (1.512, SLAT_TOP)]
    posts = (-2.125, -1.35, -0.45)
    for s in (-1, 1):
        xs = sorted((BED_HALF * s, 0.902 * s))
        for r, (y0, y1) in enumerate(rows):
            spans = [(BED_Z0 - 0.02, well[0]), (well[1], -0.40)] if r == 0 else [(BED_Z0 - 0.02, -0.40)]
            for z0, z1 in spans:
                nails = [(0.902 * s, y0 + 0.068 + d, z) for z in posts if z0 < z < z1 for d in (-0.028, 0.028)]
                plank(b, (xs[0], y0, z0), (xs[1], y1, z1), rng, 2, nails)
        for k, z in enumerate(posts):
            base = 1.31 if k == 1 else 1.03
            xs = sorted((0.898 * s, 0.952 * s))
            b.use("Truck_Wood", "wooddark")
            b.box((xs[0], base, z - 0.042), (xs[1], 1.70, z + 0.042), bevel=0.014, grain=(0, 1, 0))
            b.use("Truck_DarkMetal", "iron")
            xs = sorted((0.894 * s, 0.965 * s))
            b.box((xs[0], base - 0.005, z - 0.052), (xs[1], base + 0.11, z + 0.052), bevel=0.012)
            xs = sorted((0.896 * s, 0.958 * s))
            b.box((xs[0], 1.685, z - 0.048), (xs[1], 1.715, z + 0.048), bevel=0.008, segments=1)

    # Headboard behind the cab and the tailgate.
    for y0, y1 in rows:
        plank(b, (-0.852, y0, -0.405), (0.852, y1, -0.362), rng, 0,
              [(x, y0 + 0.068, -0.405) for x in (-0.74, 0.74)])
        plank(b, (-0.852, y0, -2.197), (0.852, y1, BED_Z0), rng, 0,
              [(x + d, y0 + 0.068, -2.197) for x in (-0.66, 0.66) for d in (-0.02, 0.02)])
    for x in (-0.66, 0.66):
        b.use("Truck_DarkMetal", "iron")
        b.box((x - 0.04, 1.06, -2.228), (x + 0.04, 1.665, -2.195), bevel=0.008)
        b.cylinder((x - 0.07, 1.065, -2.22), (x + 0.07, 1.065, -2.22), 0.024, sides=10)
    b.use("Truck_DarkMetal", "iron")
    for s in (-1, 1):  # corner irons and latches
        for z in (-2.20, -0.385):
            xs = sorted((0.835 * s, 0.912 * s))
            b.box((xs[0], 1.09, z - 0.018), (xs[1], 1.69, z + 0.018), bevel=0.008, segments=1)
    b.use("Truck_Chrome", "chrome")
    for s in (-1, 1):
        b.tube([(0.77 * s, 1.56, -2.225), (0.83 * s, 1.56, -2.235), (0.89 * s, 1.565, -2.21)], 0.012, sides=8)


# ---------------------------------------------------------------- wheels

def wheel(b):
    """The right-hand wheel around its own centre, axle along X, outboard +X.

    Twenty-four tread blocks and six of everything on the hub: six-fold symmetry about the axle.
    """
    import bmesh
    b.use("Truck_Rubber", "rubber", node="Wheel_FR")
    profile = [(-0.150, 0.295), (-0.172, 0.34), (-0.178, 0.375), (-0.166, 0.385), (-0.178, 0.398), (-0.174, 0.445),
               (-0.150, 0.482), (-0.115, 0.494), (0.0, 0.490), (0.115, 0.494), (0.150, 0.482), (0.174, 0.445),
               (0.178, 0.398), (0.166, 0.385), (0.178, 0.375), (0.172, 0.34), (0.150, 0.295), (0.135, 0.29),
               (-0.135, 0.29), (-0.150, 0.295)]
    b.lathe(profile, sides=48, smooth=40)

    def lug(x0, x1, deg, skew):
        bm = bmesh.new()
        rows = []
        for x, shift in ((x0, 0.0), (x1, skew)):
            shoulder = 0.008 if abs(x) > 0.15 else 0.0
            col = []
            for r, half in ((0.478, 5.6), (WHEEL_R - shoulder, 4.3)):
                for side in (-1, 1):
                    a = math.radians(deg + shift + side * half)
                    col.append(bm.verts.new((x, r * math.cos(a), r * math.sin(a))))
            rows.append(col)
        p, q = rows
        for f in ((p[0], p[1], p[3], p[2]), (q[0], q[2], q[3], q[1]), (p[2], p[3], q[3], q[2]),
                  (p[0], q[0], q[1], p[1]), (p[1], q[1], q[3], p[3]), (p[0], p[2], q[2], q[0])):
            bm.faces.new(f)
        return b.finish(bm, bevel=0.006, segments=1, smooth=40)

    # All blocks on one side are the same shape, so they share texels.
    first = {}
    for i in range(24):
        deg = i * 15.0
        for side, args in enumerate(((0.012, 0.175, deg, 4.5), (-0.175, -0.012, deg + 7.5 + 4.5, -4.5))):
            part = lug(*args)
            if side in first:
                part.share = first[side]
            else:
                first[side] = part

    b.use("Truck_Rust", "rim")
    rim = [(-0.140, 0.0), (-0.140, 0.27), (-0.160, 0.29), (-0.135, 0.305), (0.135, 0.305), (0.176, 0.312),
           (0.182, 0.292), (0.166, 0.272), (0.128, 0.258), (0.108, 0.20), (0.112, 0.145), (0.138, 0.128),
           (0.142, 0.0)]
    b.lathe(rim, sides=30, smooth=35)
    b.use("Truck_DarkMetal", "hole")
    for i in range(6):
        a = math.radians(i * 60 + 30)
        y, z = 0.197 * math.cos(a), 0.197 * math.sin(a)
        b.cylinder((0.10, y, z), (0.1135, y, z), 0.043, sides=12, bevel=0.003)
    b.use("Truck_Chrome", "hub")
    b.lathe([(0.135, 0.092), (0.166, 0.088), (0.172, 0.062), (0.185, 0.052), (0.192, 0.03), (0.194, 0.0)], sides=18,
            smooth=45)
    b.use("Truck_DarkMetal", "iron")
    for i in range(6):
        a = math.radians(i * 60)
        y, z = 0.112 * math.cos(a), 0.112 * math.sin(a)
        b.cylinder((0.13, y, z), (0.166, y, z), 0.018, sides=6, bevel=0.004)
    b.node = "Body"


def build():
    b = Builder()
    chassis(b)
    fenders(b)
    hood(b)
    cab(b)
    snow_roof(b)
    interior(b)
    bed(b)
    steering_wheel(b)
    glass(b)
    wheel(b)
    return b.parts
