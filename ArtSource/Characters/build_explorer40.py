"""Builds the second explorer, the 40+ climber, and exports Explorer40.fbx beside Explorer.fbx.

    blender -b -P ArtSource/Characters/build_explorer40.py
    python ArtSource/Characters/build_explorer40.py

Her look follows Docs/Studies/imagegen: the woman in duo-25plus-40plus.png, dressed as the alpine
partner in row 03 of wardrobe-03.png. She shares the skeleton, proportions and hands of
build_explorer.py, and adds three ponytail bones.
"""

import math
import sys
from pathlib import Path

import bpy  # noqa: F401  (the bpy module provides mathutils)
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import build_explorer as base  # noqa: E402
from build_explorer import (INK, MATTE, METAL, NOSE, PARKA_ROWS, SKIN, add, bridge, buff_weights, catmull,  # noqa: E402
                            chain, ellipsoid, ladder, lathe, lin, on_surface, patch, rigid, smooth01,
                            torso_weights, tube)

OUTPUT = base.OUTPUT.with_name("Explorer40.fbx")

PLUM, PLUM_DARK, PLUM_DEEP = lin(0x74374F), lin(0x5E2B40), lin(0x4B2233)
IVORY, IVORY_SHADE = lin(0xF8E2BC), lin(0xE9CFA6)
HAIR, HAIR_DARK = lin(0xA63C22), lin(0x852D1B)
SHELL, SHELL_DARK = lin(0x8FCFC4), lin(0x6AAAA1)
CHARCOAL, CHARCOAL_LIGHT, GRAPHITE = lin(0x383033), lin(0x453C40), lin(0x57525A)
BOOT, BOOT_DARK, SOLE = lin(0x6E354C), lin(0x572839), lin(0x302A2F)
AQUA = lin(0xAEE3DC)

# Ponytail joints: root on the back of the head, then up, over and down to the curl.
TAIL = [(.04, .12, 1.38), (.17, .28, 1.49), (.29, .33, 1.29), (.40, .37, 1.13)]
BONES = {
    "Ponytail1": (TAIL[0], TAIL[1], "Head"),
    "Ponytail2": (TAIL[1], TAIL[2], "Ponytail1"),
    "Ponytail3": (TAIL[2], TAIL[3], "Ponytail2"),
}

# (z, rx, ry): a smooth bare egg with no ears and no separate neck.
HEAD_ROWS = [(.93, .240, .200), (.96, .268, .224), (1.048, .290, .252), (1.14, .281, .246), (1.22, .262, .234),
             (1.30, .228, .205), (1.36, .175, .158), (1.40, .106, .096), (1.416, .012, .012)]


def head_point(angle, z, offset=0.0):
    """A point on or above the head. angle -90 degrees is the front."""
    rx, ry = base.interp(HEAD_ROWS, z)
    p = Vector((rx * math.cos(angle), ry * math.sin(angle), z))
    return p + (p - Vector((0, 0, 1.15))).normalized() * offset


def front_y(x, z):
    rx, ry = base.interp(HEAD_ROWS, z)
    return -ry * math.sqrt(max(0.0, 1 - (x / rx) ** 2))


def band(surface, rows, low, high, inner, outer, segments=64, steps=6):
    """A closed sheet over a surface between two height curves given per angle in degrees."""
    rings = []
    for layer, offset in enumerate((inner, outer)):
        order = range(steps, -1, -1) if layer == 0 else range(steps + 1)
        for j in order:
            ring = []
            for k in range(segments):
                degrees = 360 * k / segments
                z0, z1 = low(degrees), high(degrees)
                z = z0 + (z1 - z0) * j / steps
                edge = .45 if layer and j in (0, steps) else 1.0  # Rounded rim.
                ring.append(surface(rows, math.radians(degrees), z, offset * edge))
            rings.append(ring)
    return bridge(rings)


def curve(table):
    """Piecewise linear value over 0..360 degrees."""
    def at(degrees):
        for (a, va), (b, vb) in zip(table, table[1:]):
            if a <= degrees <= b:
                return va + (vb - va) * (degrees - a) / (b - a)
        return table[-1][1]
    return at


def build_head():
    head = rigid("Head")
    add("Skin", *lathe([(z, rx, ry, 0) for z, rx, ry in HEAD_ROWS], 44),
        SKIN, lambda p: ladder(p, [(.94, "Neck"), (1.04, "Head")]), facet=.3)
    for s in (1, -1):
        x, z = s * .070, 1.202
        add("Skin", *ellipsoid((x, front_y(x, z) - .001, z), (.022, .016, .035), 16, 10), INK, head,
            alpha=MATTE, facet=0, jitter=0)
        # A small glint keeps her eyes lively.
        add("Skin", *ellipsoid((x + .006, front_y(x, z) - .016, z + .012), (.0055, .004, .0065), 8, 6),
            lin(0xFFF6EA), head, alpha=MATTE, facet=0, jitter=0)
        # Soft, low-arched brows, her left one a touch higher: calm and curious.
        lift = .004 if s > 0 else 0.0
        pts = []
        for i in range(9):
            t = i / 8
            bx = s * (.044 + .064 * t)
            bz = 1.256 + lift + .011 * math.sin(math.pi * t) - .004 * t
            pts.append((bx, front_y(bx, bz) - .006, bz))
        radii = [.0045 + .0026 * math.sin(math.pi * (i / 8 * .8 + .1)) for i in range(9)]
        add("Skin", *tube(pts, radii, 8), HAIR_DARK, rigid("LeftBrow" if s > 0 else "RightBrow"), alpha=MATTE, jitter=0)
    add("Skin", *ellipsoid((0, front_y(0, 1.140) - .022, 1.140), (.045, .044, .040), 22, 14), NOSE, head, facet=.2)
    base.build_mouth(front_y, top=1.064, width=.052, depth=.038)


def build_hair():
    head = rigid("Head")
    # Lower hairline by angle: 0 is her left side, 90 the back, 180 her right, 270 the front.
    low = curve([(0, 1.255), (45, 1.165), (90, 1.135), (135, 1.160), (180, 1.175), (212, 1.182), (226, 1.262),
                 (250, 1.292), (284, 1.356), (298, 1.318), (326, 1.285), (360, 1.255)])
    add("Hair", *band(lambda rows, a, z, o: head_point(a, z, o), None, low, lambda d: 1.414, .002, .021,
                      segments=72, steps=9), HAIR, head, facet=.75, alpha=MATTE)
    # The swept forelock, a few angular strands over the hairline.
    for offset, drop, width in ((.024, 0.0, .021), (.026, .030, .013)):
        strand = []
        for degrees, z in ((292, 1.362), (268, 1.318), (246, 1.286), (228, 1.250), (214, 1.196)):
            strand.append(head_point(math.radians(degrees), z + drop * (1 if degrees > 230 else .4), offset))
        path = catmull(strand, 4)
        radii = [width * math.sin(math.pi * (.16 + .80 * (1 - i / (len(path) - 1)))) + .004 for i in range(len(path))]
        add("Hair", *tube(path, radii, 6), HAIR if drop else HAIR_DARK, head, facet=.8, alpha=MATTE)


def build_ponytail():
    pts = [(.030, .095, 1.375), (.092, .185, 1.490), (.175, .278, 1.508), (.243, .340, 1.425), (.285, .335, 1.290),
           (.305, .340, 1.180), (.368, .372, 1.118), (.420, .385, 1.148)]
    radii = [.058, .118, .152, .140, .104, .066, .030, .004]
    rows = catmull([(*p, r) for p, r in zip(pts, radii)], 4)
    rings = []
    for i, (x, y, z, r) in enumerate(rows):
        a, b = rows[max(0, i - 1)], rows[min(len(rows) - 1, i + 1)]
        tangent = Vector((b[0] - a[0], b[1] - a[1], b[2] - a[2])).normalized()
        side = tangent.cross(Vector((0, 0, 1)) if abs(tangent.z) < .9 else Vector((0, 1, 0)))
        side = Vector((1, 0, 0)) - tangent * tangent.x  # Keep the flat side facing sideways.
        side.normalize()
        up = tangent.cross(side).normalized()
        ring = []
        for k in range(10):
            angle = math.tau * k / 10
            lock = 1 + .07 * math.cos(angle * 3 + i * .35)
            ring.append(Vector((x, y, z)) + (side * math.cos(angle) * 1.22 + up * math.sin(angle) * .94) * r * lock)
        rings.append(ring)
    sway = chain(TAIL, ["Ponytail1", "Ponytail2", "Ponytail3"], .07)

    def weights(p):
        root = smooth01((Vector(p) - Vector(TAIL[0])).length / .10)
        out = {k: v * root for k, v in sway(p).items()}
        out["Head"] = out.get("Head", 0) + 1 - root
        return out

    add("Hair", *bridge(rings), HAIR, weights, facet=.7, ao="tail", alpha=MATTE)
    # The band that ties it.
    centre, axis = Vector((.052, .143, 1.437)), (Vector(pts[2]) - Vector(pts[0])).normalized()
    u = axis.orthogonal().normalized()
    v = axis.cross(u)
    loop = [centre + (u * math.cos(math.tau * i / 28) + v * math.sin(math.tau * i / 28)) * .081 for i in range(28)]
    add("Hair", *tube(loop, .015, 8, loop=True), PLUM_DEEP, weights, ao="tail", alpha=MATTE)


HELMET_ROWS = [(1.335, .262, .240), (1.365, .270, .249), (1.42, .240, .222), (1.47, .178, .165),
               (1.503, .096, .090), (1.516, .014, .014)]
# Tipped back so the forelock shows.
TILT = Matrix.Rotation(math.radians(-19), 3, "X")
PIVOT = Vector((0, 0, 1.39))


def tipped(p):
    return PIVOT + TILT @ (Vector(p) - PIVOT) + Vector((0, .018, 0))


def add_tipped(verts, faces, color, **kwargs):
    add("Helmet", [tipped(v) for v in verts], faces, color, rigid("Head"), **kwargs)


def build_helmet():
    rows = [(z, rx, ry, 0) for z, rx, ry in HELMET_ROWS]
    add_tipped(*lathe([(1.332, .240, .220, 0)] + rows, 44, per_span=3), SHELL, facet=.45)
    add_tipped(*lathe([(1.318, .236, .216, 0), (1.325, .262, .241, 0), (1.343, .276, .255, 0), (1.357, .266, .246, 0),
                       (1.359, .24, .22, 0)], 44, per_span=2), SHELL_DARK)
    # Three slanted vents on each side.
    for s in (1, -1):
        for k, degrees in enumerate((-42, -8, 26)):
            a = math.radians(degrees if s > 0 else 180 - degrees)
            top = on_surface(HELMET_ROWS, a + s * .10, 1.452 - k * .004, -.004)
            low = on_surface(HELMET_ROWS, a - s * .02, 1.388, -.004)
            mid = on_surface(HELMET_ROWS, a + s * .045, 1.421, .006)
            add_tipped(*tube([low, mid, top], [.014, .017, .011], 8), INK, alpha=MATTE)


def build_collar():
    def front(degrees):
        return max(0.0, 1 - abs(degrees - 270) / 26)

    rows = [(.90, .30, .265), (.93, .322, .282), (.99, .318, .278), (1.02, .29, .252)]
    add("Collar", *band(on_surface, rows, lambda d: .915 - .015 * front(d), lambda d: 1.004 - .03 * front(d), -.004, .028,
                        segments=72, steps=5), IVORY, buff_weights, alpha=MATTE)
    welt = [on_surface(rows, math.radians(d), 1.004 - .03 * front(d), .016) for d in range(0, 360, 5)]
    add("Collar", *tube(welt, .009, 6, loop=True), IVORY_SHADE, buff_weights, alpha=MATTE)


def build_smock():
    body = [(.503, .350, .270, 0), (.506, .372, .290, 0), (.58, .398, .318, -.002), (.65, .402, .326, -.006),
            (.717, .396, .328, -.008), (.852, .364, .306, 0), (.96, .322, .268, 0), (1.02, .236, .223, 0),
            (1.028, .12, .11, 0)]

    def creases(a, z):
        low = max(0.0, 1 - abs(z - .60) / .09)
        return 1 + .012 * low * math.sin(a * 9 + z * 60)

    add("Smock", *lathe(body, 48, per_span=3, shape=creases), PLUM, torso_weights, facet=.4)
    add("Smock", *lathe([(.494, .352, .272, 0), (.502, .378, .296, 0), (.528, .389, .308, -.001), (.536, .36, .28, 0)], 64,
                        per_span=1), PLUM_DARK, torso_weights, alpha=MATTE)

    def yoke_low(degrees):
        dip = max(0.0, 1 - abs(degrees - 270) / 50)
        back = max(0.0, 1 - abs(degrees - 90) / 40)
        return .872 - .088 * dip - .026 * back

    add("Smock", *band(on_surface, PARKA_ROWS, yoke_low, lambda d: 1.015, -.004, .011, segments=72, steps=6),
        IVORY, torso_weights, alpha=MATTE)
    front = math.radians(-90)
    zs = [.79 + i * (.985 - .79) / 10 for i in range(11)]
    add("Smock", *tube([on_surface(PARKA_ROWS, front, z, .015) for z in zs], .0075, 8), PLUM_DEEP, torso_weights, alpha=MATTE)
    pull = on_surface(PARKA_ROWS, front, .915, .030)
    add("Smock", *ellipsoid(pull + Vector((0, 0, -.016)), (.010, .006, .026), 10, 6, e=.5), AQUA, torso_weights)
    # Front pouch with its flap.
    add("Smock", *patch(PARKA_ROWS, -120, -60, .575, .720, .014, .026, round_=.35, nu=14), PLUM_DARK, torso_weights,
        alpha=MATTE)
    add("Smock", *patch(PARKA_ROWS, -123, -57, .698, .750, .026, .026, round_=.45, nu=14, nv=4), PLUM, torso_weights,
        alpha=MATTE)


def build_sleeves():
    base.build_sleeves(sleeve=PLUM, cuff=PLUM_DARK, cap=IVORY)


def build_legs():
    base.build_legs(color=CHARCOAL, patch_color=CHARCOAL_LIGHT)


def build_hips():
    base.build_hips(CHARCOAL)


def build_boots():
    base.build_boots(boot=BOOT, dark=BOOT_DARK, sole=SOLE, collar=BOOT_DARK, lace_color=AQUA)


def build_harness():
    hips = rigid("Hips")
    belt = base.BELT_ROWS
    add("Harness", *lathe([(.446, .346, .268, 0), (.452, .370, .290, 0), (.500, .382, .299, 0), (.507, .358, .278, 0)], 56,
                          per_span=1), GRAPHITE, hips, alpha=MATTE)
    buckle = on_surface(belt, math.radians(-90), .476, .017)
    add("Harness", *ellipsoid(buckle, (.047, .014, .033), 16, 8, e=.3), METAL, hips)
    add("Harness", *ellipsoid(buckle + Vector((0, -.011, 0)), (.025, .008, .015), 12, 6, e=.3), CHARCOAL, hips, alpha=MATTE)
    for side, s in (("Left", 1), ("Right", -1)):
        def strap_weights(p, side=side):
            t = smooth01((.455 - p[2]) / .12)
            return {"Hips": 1 - t, side + "UpperLeg": t}

        centre = Vector((s * .175, -.005, .335))
        loop = [centre + Vector((.128 * math.cos(math.tau * i / 32), .130 * math.sin(math.tau * i / 32),
                                 .008 * math.sin(math.tau * i / 32))) for i in range(32)]
        add("Harness", *tube(loop, .020, 8, loop=True), GRAPHITE, rigid(side + "UpperLeg"), ao=side + "Leg", alpha=MATTE)
        # Risers from the belt down to the leg loop, front and back.
        for degrees, end in ((-90 + s * 16, (s * .215, -.128, .345)), (90 - s * 16, (s * .215, .122, .345))):
            top = on_surface(belt, math.radians(degrees), .462, .012)
            end = Vector(end)
            mid = top.lerp(end, .5) + Vector((0, -.022 if degrees < 0 else .022, 0))
            add("Harness", *tube(catmull([top, mid, end], 5), .016, 6), GRAPHITE, strap_weights, alpha=MATTE)
    # Two carabiners on her left hip.
    for degrees in (-55, -38):
        a = math.radians(degrees)
        anchor = on_surface(belt, a, .462, .024)
        normal = Vector((math.cos(a), math.sin(a), 0))
        across = Vector((0, 0, 1)).cross(normal).normalized()
        ring = []
        for i in range(28):
            t = math.tau * i / 28
            width = .024 * (1 - .30 * max(0.0, math.sin(t)))  # Narrower at the top.
            ring.append(anchor + across * (width * math.cos(t)) + Vector((0, 0, -.038 + .046 * math.sin(t))))
        add("Harness", *tube(ring, .0125, 8, loop=True), AQUA, hips)
        add("Harness", *tube([anchor + Vector((0, 0, .03)) - normal * .03, anchor + Vector((0, 0, -.004))], .013, 6),
            GRAPHITE, hips, alpha=MATTE)
    # Chalk bag in the small of her back.
    bag = Vector((0, .335, .0))
    add("Harness", *lathe([(.368, .038, .032, 0), (.378, .068, .052, 0), (.40, .075, .058, 0), (.475, .072, .056, 0),
                           (.486, .068, .052, 0)], 28, bag, per_span=2), SHELL, hips)
    add("Harness", *lathe([(.474, .076, .060, 0), (.480, .083, .065, 0), (.497, .080, .062, 0), (.500, .056, .044, 0)], 28,
                          bag, per_span=1), GRAPHITE, hips, alpha=MATTE)


def build():
    import wardrobe
    return base.assemble([build_head, build_hair, build_ponytail, base.build_hands], {
        "Alpine": [build_helmet, build_collar, build_smock, build_sleeves, build_hips, build_legs, build_boots,
                   build_harness],
        "Field": wardrobe.HER_FIELD, "Winter": wardrobe.HER_WINTER, "Workshop": wardrobe.HER_WORKSHOP}, BONES)


if __name__ == "__main__":
    rig_object, mesh_objects = build()
    base.export(rig_object, mesh_objects, OUTPUT)
    base.report(OUTPUT, rig_object, mesh_objects)
