"""Field naturalist, winter trekker and workshop outfits for both explorers.

The looks follow Docs/Studies/imagegen: rows 04 and 05 of wardrobe-03.png and row 02 of wardrobe-01.png.
The alpine outfits live beside each character in build_explorer.py and build_explorer40.py.
"""

import math

from mathutils import Matrix, Vector

import build_explorer as base
import build_explorer40 as her
from build_explorer import (INK, MATTE, METAL, PARKA_ROWS, SKIN, add, bridge, buff_weights, catmull, chain, dipped,
                            ellipsoid, face_y, lathe, lin, on_surface, patch, rigid, smooth01, torso_weights, tube)

BODY = [(.503, .350, .270, 0), (.506, .372, .290, 0), (.58, .398, .318, -.002), (.65, .402, .326, -.006),
        (.717, .396, .328, -.008), (.852, .364, .306, 0), (.96, .322, .268, 0), (1.02, .236, .223, 0),
        (1.028, .12, .11, 0)]


# ---------------------------------------------------------------- shared pieces

def torso(color, puff=1.0, hem=None):
    rows = [(z, rx * (puff if .5 < z < .99 else 1), ry * (puff if .5 < z < .99 else 1), dy) for z, rx, ry, dy in BODY]
    add("Top", *lathe(rows, 48), color, torso_weights, facet=.4, alpha=MATTE)
    if hem:
        add("Top", *lathe([(.494, .352, .272, 0), (.502, .380 * puff, .298 * puff, 0), (.530, .390 * puff, .309 * puff, 0),
                           (.540, .36, .28, 0)], 64, per_span=1), hem, torso_weights, alpha=MATTE)


def surface(degrees, z, out, puff=1.0):
    rows = [(h, rx * puff, ry * puff) for h, rx, ry in PARKA_ROWS]
    return on_surface(rows, math.radians(degrees), z, out)


def ribbon(obj, points, width, thick, color, weights, alpha=MATTE):
    """A flat strap. points are (position, outward normal)."""
    rings = []
    for i, (p, n) in enumerate(points):
        a, b = points[max(0, i - 1)][0], points[min(len(points) - 1, i + 1)][0]
        along = (b - a).normalized()
        n = (n - along * n.dot(along)).normalized()
        side = along.cross(n).normalized() * width / 2
        rise = n * thick / 2
        rings.append([p - side - rise, p + side - rise, p + side + rise, p - side + rise])
    add(obj, *bridge(rings), color, weights, alpha=alpha, facet=1, jitter=.01)


def strap(obj, path, width, color, out=.022, puff=1.0, weights=torso_weights, thick=.014):
    """A strap lying on the torso. path lists (degrees, z); -90 is the front."""
    pts = []
    for degrees, z in catmull(path, 6):
        p = surface(degrees, z, out, puff)
        n = Vector((math.cos(math.radians(degrees)), math.sin(math.radians(degrees)), smooth01((z - .9) / .1) * 1.5))
        pts.append((p, n.normalized()))
    ribbon(obj, pts, width, thick, color, weights)


def sleeves(color, cuff, short=False, fur=None):
    """Sleeves over both arms. Short ones end at the elbow above a bare forearm."""
    for side, s in (("Left", 1), ("Right", -1)):
        joints = [(s * .30, 0, .885), (s * .445, .022, .725), (s * .492, -.008, .572)]
        weights = chain(joints, [side + "UpperArm", side + "LowerArm"], .055)
        arm = side + "Arm"
        pts = [(s * x, y, z) for x, y, z in
               ((.285, 0, .895), (.374, .006, .815), (.445, .022, .725), (.470, .012, .655), (.490, -.006, .585))]
        path = catmull(pts, 4)
        add("Sleeves", *ellipsoid((s * .292, 0, .884), (.112, .112, .112), 20, 12), color,
            lambda p, side=side: {"Chest": .35, side + "UpperArm": .65}, ao=arm, facet=.4, alpha=MATTE)
        if short:
            end = 8  # Just above the elbow.
            add("Sleeves", *tube(path[:end + 1], .110, 20, caps="flat"), color, weights, ao=arm, alpha=MATTE, facet=.4)
            axis = (Vector(path[end]) - Vector(path[end - 2])).normalized()
            start = Vector(path[end]) - axis * .030
            add("Sleeves", *tube([start, start + axis * .048], .119, 28, caps="flat"), cuff, weights, ao=arm, alpha=MATTE)
            radii = [.090 - .012 * i / (len(path) - 1) for i in range(len(path))]
            add("Sleeves", *tube(path[5:], radii[5:], 18), SKIN, weights, ao=arm, facet=.3)
        else:
            radii = [.112 - .006 * i / (len(path) - 1) for i in range(len(path))]
            add("Sleeves", *tube(path, radii, 20), color, weights, ao=arm, alpha=MATTE, facet=.4)
            axis = (Vector(joints[2]) - Vector((s * .470, .012, .655))).normalized()
            start = Vector((s * .483, .000, .612))
            if fur:
                around = axis.orthogonal().normalized()
                other = axis.cross(around)
                centre = start + axis * .026
                loop = [centre + (around * math.cos(math.tau * i / 24) + other * math.sin(math.tau * i / 24)) * .096
                        for i in range(24)]
                add("Sleeves", *tube(loop, .040, 10, loop=True, profile=lambda a, i: 1 + .10 * math.sin(a * 3 + i * 2.1)),
                    fur, rigid(side + "LowerArm"), ao=arm, alpha=MATTE, facet=.6)
            else:
                add("Sleeves", *tube([start, start + axis * .052], .117, 28, caps="flat"), cuff,
                    rigid(side + "LowerArm"), ao=arm, alpha=MATTE)


def trousers(color, patch_color=None):
    base.build_hips(color)
    base.build_legs(color=color, patch_color=patch_color or color)


def pockets(color, flap, puff=1.0, z0=.575, z1=.69, spread=(14, 46)):
    for s in (1, -1):
        a0, a1 = sorted((-90 + s * spread[0], -90 + s * spread[1]))
        rows = [(h, rx * puff, ry * puff) for h, rx, ry in PARKA_ROWS]
        add("Top", *patch(rows, a0, a1, z0, z1, .016, .028, round_=.45), color, torso_weights, alpha=MATTE)
        add("Top", *patch(rows, a0 - 1, a1 + 1, z1 - .018, z1 + .022, .027, .024, round_=.55, nv=3), flap, torso_weights,
            alpha=MATTE)


def shirt_collar(color, shade, degrees=(26, 24)):
    """Two folded collar points under the chin."""
    for s in (1, -1):
        tip = surface(-90 + s * degrees[0], .895, .022)
        a = surface(-90 + s * 3, .962, .030)
        b = surface(-90 + s * (degrees[1] + 14), 1.000, .024)
        front = [a, b, tip]
        back = [v - Vector((0, -.022, .004)) for v in front]
        add("Top", *bridge([back, front]), color, buff_weights, alpha=MATTE, facet=1)
    welt = [surface(d, .985, .012) for d in range(-90 + 34, 270 - 33, 6)]
    add("Top", *tube(welt, .020, 8), shade, buff_weights, alpha=MATTE)


def buttons(color, zs, out=.012):
    for z in zs:
        add("Top", *ellipsoid(surface(-90, z, out), (.016, .009, .016), 10, 6), color, torso_weights)


# ---------------------------------------------------------------- field naturalist

KHAKI, KHAKI_DARK, OLIVE, OLIVE_DARK = lin(0xE6C796), lin(0xCFAE7A), lin(0x45522F), lin(0x343F24)
LEATHER, LEATHER_DARK, BROWN_BOOT = lin(0x8A4B25), lin(0x5E3018), lin(0x5E3A26)


def his_field_top():
    torso(KHAKI, hem=KHAKI_DARK)
    sleeves(KHAKI, KHAKI_DARK, short=True)
    shirt_collar(KHAKI, KHAKI_DARK)
    pockets(KHAKI, KHAKI_DARK, z0=.73, z1=.82, spread=(13, 42))
    front = [(-90, z) for z in (.55, .66, .77, .88, .95)]
    strap("Top", front, .030, KHAKI_DARK, out=.004, thick=.008)
    buttons(LEATHER_DARK, (.60, .69, .78, .87), out=.012)


def his_field_legs():
    trousers(OLIVE, OLIVE_DARK)
    add("Pants", *lathe([(.452, .350, .270, 0), (.456, .368, .287, 0), (.492, .378, .295, 0), (.497, .362, .28, 0)], 48,
                        per_span=1), LEATHER_DARK, rigid("Hips"), alpha=MATTE)
    add("Pants", *ellipsoid(on_surface(base.BELT_ROWS, math.radians(-90), .474, .014), (.040, .012, .028), 16, 8, e=.3),
        lin(0xC8A45A), rigid("Hips"))


def his_field_boots():
    base.build_boots(boot=BROWN_BOOT, dark=lin(0x472A1B), sole=base.SOLE, collar=lin(0x6E4630), lace_color=base.LACE)


def field_hat():
    crown, band_color = lin(0xD2AC74), lin(0x4A5530)
    tilt = Matrix.Rotation(math.radians(-9), 3, "X")

    def hat(verts, faces, color, **kwargs):
        add("Hat", [base.tipped(v, tilt, Vector((0, 0, 1.31))) for v in verts], faces, color, rigid("Head"), alpha=MATTE,
            **kwargs)

    hat(*lathe([(1.292, .262, .240, 0), (1.35, .258, .236, 0), (1.42, .232, .212, 0), (1.462, .170, .155, 0),
                (1.474, .08, .072, 0), (1.466, .012, .012, 0)], 40, per_span=2), crown, facet=.35)
    hat(*lathe([(1.290, .24, .22, 0), (1.292, .270, .248, 0), (1.342, .267, .245, 0), (1.344, .24, .22, 0)], 40,
               per_span=1), band_color)

    def wave(a, z):
        return 1 + .025 * math.sin(a * 2 + .6)

    hat(*lathe([(1.296, .24, .22, 0), (1.270, .390, .365, 0), (1.276, .430, .405, 0), (1.292, .405, .380, 0),
                (1.306, .262, .240, 0)], 56, per_span=2, shape=wave), crown, facet=.35)


def binoculars():
    case, rim = lin(0x3A3230), lin(0x241F1F)
    weights = rigid("Chest")
    for s in (1, -1):
        x = s * .052
        add("Gear", *tube([(x, -.335, .735), (x, -.378, .735)], .045, 16, caps="flat"), case, torso_weights, alpha=MATTE)
        add("Gear", *tube([(x, -.372, .735), (x, -.402, .735)], .052, 18, caps="flat"), rim, torso_weights, alpha=MATTE)
        add("Gear", *ellipsoid((x, -.400, .735), (.040, .012, .040), 14, 8), lin(0x6D8CA0), torso_weights)
        add("Gear", *tube([(x * 1.2, -.33, .78), (x * 1.2, -.352, .80)], .022, 10), case, torso_weights, alpha=MATTE)
        strap("Gear", [(-90 + s * 9, .765), (-90 + s * 22, .87), (-90 + s * 42, .96), (-90 + s * 75, 1.0)], .030,
              LEATHER_DARK, out=.028)
    add("Gear", *ellipsoid((0, -.352, .742), (.040, .024, .022), 10, 6, e=.5), rim, weights, alpha=MATTE)


def canteen():
    hips = torso_weights
    centre = surface(203, .545, .065)
    normal = Vector((centre.x, centre.y, 0)).normalized()
    turn = normal.to_track_quat("Y", "Z").to_matrix()
    add("Gear", *ellipsoid(centre, (.098, .052, .098), 24, 12, turn, e=.75), lin(0x66743A), hips, alpha=MATTE)
    add("Gear", *tube([centre + Vector((0, 0, .09)), centre + Vector((0, 0, .128))], .026, 12, caps="flat"), INK, hips,
        alpha=MATTE)
    # Strap from his left shoulder across to the right hip, front and back.
    strap("Gear", [(355, .99), (320, .91), (285, .80), (250, .69), (222, .60), (205, .58)], .034, LEATHER, out=.020)
    strap("Gear", [(5, .99), (40, .91), (80, .80), (120, .69), (160, .60), (200, .58)], .034, LEATHER, out=.020)


HIS_FIELD = [his_field_top, his_field_legs, his_field_boots, field_hat, binoculars, canteen]

IVORY_SHIRT, IVORY_EDGE, TEAL_SCARF = lin(0xF6E4BF), lin(0xE4CC9E), lin(0x2AA3A0)
CARGO, CARGO_DARK, OCHRE, OCHRE_DARK = lin(0x1F4D50), lin(0x163A3E), lin(0xD99A34), lin(0xB27A20)


def her_field_top():
    torso(IVORY_SHIRT, hem=IVORY_EDGE)
    sleeves(IVORY_SHIRT, IVORY_EDGE, short=True)
    pockets(IVORY_SHIRT, IVORY_EDGE, z0=.69, z1=.775, spread=(15, 42))
    buttons(IVORY_EDGE, (.57, .65, .73), out=.010)


def neckerchief():
    for middle, low in ((270, .845), (90, .83)):
        front = [surface(middle - 24, .992, .032), surface(middle + 24, .992, .032), surface(middle, low, .030)]
        back = [surface(middle - 24, .992, .008), surface(middle + 24, .992, .008), surface(middle, low, .008)]
        add("Scarf", *bridge([back, front]), TEAL_SCARF, torso_weights, alpha=MATTE, facet=1)
    roll = [surface(d, .995, .022) for d in range(0, 360, 8)]
    add("Scarf", *tube(roll, .018, 8, loop=True), TEAL_SCARF, buff_weights, alpha=MATTE)


def her_field_legs():
    base.build_hips(CARGO)
    for side, s in (("Left", 1), ("Right", -1)):
        joints = [(s * .17, 0, .45), (s * .18, -.016, .287), (s * .186, .004, .125)]
        weights = chain(joints, [side + "UpperLeg", side + "LowerLeg"], .045)
        ao = side + "Leg"
        add("Pants", *tube([(s * .166, 0, .46), (s * .176, -.010, .372), (s * .180, -.015, .305)], [.134, .130, .127], 22,
                           caps="flat"), CARGO, weights, ao=ao, alpha=MATTE, facet=.4)
        add("Pants", *tube([(s * .180, -.014, .318), (s * .180, -.016, .292)], .136, 26, caps="flat"), CARGO_DARK, weights,
            ao=ao, alpha=MATTE)
        add("Pants", *tube(catmull([(s * .178, -.012, .34), (s * .180, -.016, .287), (s * .183, -.006, .215),
                                    (s * .186, .004, .15)], 5), .098, 20), SKIN, weights, ao=ao, facet=.3)
        add("Pants", *ellipsoid((s * .292, -.02, .385), (.030, .075, .058), 16, 8, e=.45), CARGO_DARK, weights, ao=ao,
            alpha=MATTE)


def her_field_boots():
    base.build_boots(boot=BROWN_BOOT, dark=lin(0x472A1B), sole=base.SOLE, collar=IVORY_SHIRT, lace_color=base.LACE)


def sunglasses():
    frame, lens = lin(0x35292A), lin(0x2B3E4A)
    head = rigid("Head")
    centres = []
    for s in (1, -1):
        c = her.head_point(math.radians(270 + s * 19), 1.362, .040)
        normal = (c - Vector((0, .02, 1.25))).normalized()
        turn = normal.to_track_quat("Y", "Z").to_matrix()
        add("Glasses", *ellipsoid(c, (.052, .010, .046), 20, 8, turn), lens, head)
        rim = [c + turn @ Vector((.056 * math.cos(math.tau * i / 24), .004, .050 * math.sin(math.tau * i / 24)))
               for i in range(24)]
        add("Glasses", *tube(rim, .0095, 8, loop=True), frame, head, alpha=MATTE)
        centres.append(c + turn @ Vector((-s * .052, 0, .008)))
    add("Glasses", *tube([centres[0], (centres[0] + centres[1]) / 2 + Vector((0, -.012, .012)), centres[1]], .008, 6),
        frame, head, alpha=MATTE)


def satchel():
    # Strap from her right shoulder across to the left hip, front and back.
    strap("Gear", [(185, .99), (220, .91), (255, .80), (290, .69), (325, .60), (385, .545)], .036, LEATHER, out=.020)
    strap("Gear", [(175, .99), (140, .91), (110, .80), (80, .69), (55, .60), (25, .545)], .036, LEATHER, out=.020)
    centre = surface(32, .470, .060)
    normal = Vector((centre.x, centre.y, 0)).normalized()
    turn = normal.to_track_quat("Y", "Z").to_matrix()
    add("Gear", *ellipsoid(centre, (.105, .052, .085), 24, 12, turn, e=.35), OCHRE, torso_weights, alpha=MATTE)
    add("Gear", *ellipsoid(centre + turn @ Vector((0, .040, .038)), (.110, .022, .052), 24, 10, turn, e=.35), OCHRE_DARK,
        torso_weights, alpha=MATTE)
    add("Gear", *ellipsoid(centre + turn @ Vector((0, .064, .018)), (.016, .010, .016), 10, 6), METAL, torso_weights)
    for dx, lift in ((-.030, .118), (.034, .104)):
        tipped = turn @ Matrix.Rotation(math.radians(dx * 220), 3, "Y")
        add("Gear", *ellipsoid(centre + turn @ Vector((dx, .002, lift)), (.038, .012, .060), 12, 8, tipped, e=.2),
            lin(0xFFF4DC), torso_weights, alpha=MATTE)


HER_FIELD = [her_field_top, neckerchief, her_field_legs, her_field_boots, sunglasses, satchel]


# ---------------------------------------------------------------- winter trekker

NAVY, NAVY_DARK, FLEECE, DEEP_TEAL = lin(0x34498F), lin(0x27376F), lin(0xFBEBCB), lin(0x243B45)
BEANIE, BEANIE_DARK, TAN, TAN_DARK = lin(0xB23A30), lin(0x8C2A24), lin(0xE0A458), lin(0xA9712F)
CRANBERRY, CRANBERRY_DARK, WINE, WINE_DARK = lin(0xA52F3B), lin(0x83222E), lin(0x612339), lin(0x47182A)
ICE, CHAR = lin(0xC4E3E8), lin(0x3A3438)


def winter_coat(color, dark):
    torso(color, puff=1.035, hem=dark)
    sleeves(color, dark, fur=FLEECE)
    pockets(color, dark, puff=1.035)
    strap("Top", [(-90, z) for z in (.55, .68, .81, .90)], .024, dark, out=.006, puff=1.035, thick=.010)
    rows = [(.88, .30, .265), (.92, .335, .295), (.985, .32, .28), (1.03, .28, .245)]

    def fluff(verts):
        out = []
        for v in verts:
            wobble = 1 + .030 * math.sin(math.atan2(v.y, v.x) * 17 + v.z * 90) * math.sin(v.z * 130)
            out.append(dipped(Vector((v.x * wobble, v.y * wobble, v.z))))
        return out

    verts, faces = her.band(on_surface, rows, lambda d: .925, lambda d: 1.02, -.008, .048, segments=72, steps=6)
    add("Top", fluff(verts), faces, FLEECE, buff_weights, alpha=MATTE, facet=.55)


def his_winter_top():
    winter_coat(NAVY, NAVY_DARK)


def his_winter_legs():
    trousers(DEEP_TEAL)


def his_winter_boots():
    base.build_boots(boot=CHAR, dark=lin(0x2C272B), sole=FLEECE, collar=lin(0x4A4347), lace_color=base.LACE)


def beanie():
    tilt = Matrix.Rotation(math.radians(-10), 3, "X")
    head = rigid("Head")

    def hat(verts, faces, color, **kwargs):
        add("Hat", [base.tipped(v, tilt) for v in verts], faces, color, head, alpha=MATTE, **kwargs)

    def ribs(a, z):
        return 1 + .016 * math.sin(a * 28)

    hat(*lathe([(1.262, .278, .256, 0), (1.31, .281, .258, 0), (1.37, .250, .229, 0), (1.43, .182, .166, 0),
                (1.466, .090, .082, 0), (1.476, .012, .012, 0)], 112, per_span=2, shape=ribs), BEANIE, facet=.5)
    hat(*lathe([(1.246, .260, .238, 0), (1.248, .293, .270, 0), (1.300, .295, .272, 0), (1.303, .262, .240, 0)], 112,
               per_span=1, shape=ribs), BEANIE_DARK, facet=.5)
    verts, faces = ellipsoid((0, 0, 1.522), (.070, .070, .066), 24, 16)
    centre = Vector((0, 0, 1.522))
    bumpy = [centre + (v - centre) * (1 + .09 * math.sin(v.x * 260) * math.sin(v.y * 260) * math.sin(v.z * 260) +
                                      .05 * math.sin(v.x * 140 + v.z * 170)) for v in verts]
    hat(bumpy, faces, FLEECE, facet=.7)


def goggles(z, lens_color, band_rows, tilt=None):
    """Snow or workshop goggles on the forehead, with a band around the head. band_rows is (z, rx, ry)."""
    head = rigid("Head")
    frame = lin(0x3B3235)

    def move(p):
        return base.tipped(p, tilt) if tilt else Vector(p)

    for s in (1, -1):
        rx, ry = base.interp(band_rows, z)
        a = math.radians(270 + s * 19)
        c = move(on_surface(band_rows, a, z, .030))
        normal = (move(on_surface(band_rows, a, z, .2)) - c).normalized()
        turn = normal.to_track_quat("Y", "Z").to_matrix()
        add("Goggles", *tube([c - normal * .030, c + normal * .010], .054, 20, caps="flat"), frame, head, alpha=MATTE)
        add("Goggles", *ellipsoid(c + normal * .010, (.042, .012, .042), 20, 8, turn), lens_color, head)
    ring = [move(on_surface(band_rows, math.tau * i / 48, z, .006)) for i in range(48)]
    add("Goggles", *tube(ring, .018, 8, loop=True), frame, head, alpha=MATTE)
    bridge_at = move(on_surface(band_rows, math.radians(270), z, .040))
    add("Goggles", *ellipsoid(bridge_at, (.022, .010, .012), 10, 6, e=.5), frame, head, alpha=MATTE)


def snow_goggles():
    goggles(1.315, lin(0x7E93A8), [(1.25, .295, .272), (1.31, .282, .260), (1.37, .250, .230)],
            Matrix.Rotation(math.radians(-10), 3, "X"))


def snowshoes():
    """Two racquets crossed on his back."""
    for s in (1, -1):
        lean = math.radians(46) * s
        axis = Vector((math.sin(lean), 0, math.cos(lean)))
        side = Vector((math.cos(lean), 0, -math.sin(lean)))
        centre = Vector((s * .085, .375 + s * .018, .775))

        def at(u, v):
            p = centre + side * u + axis * v
            return Vector((p.x, p.y - .22 * p.x * p.x, p.z))

        frame = [at(.108 * math.cos(math.tau * i / 36) * (1 - .12 * max(0, -math.sin(math.tau * i / 36))),
                    .075 + .175 * math.sin(math.tau * i / 36)) for i in range(36)]
        add("Gear", *tube(frame, .020, 8, loop=True), TAN, torso_weights, alpha=MATTE)
        add("Gear", *tube([at(0, -.095), at(0, -.20), at(0, -.30)], .021, 8), TAN, torso_weights, alpha=MATTE)
        for v in (-.02, .075, .17):
            half = .105 * math.sqrt(max(0, 1 - ((v - .075) / .175) ** 2))
            add("Gear", *tube([at(-half, v), at(half, v)], .0075, 6), TAN_DARK, torso_weights, alpha=MATTE)
        for u in (-.04, .04):
            add("Gear", *tube([at(u, -.075), at(u, .225)], .0075, 6), TAN_DARK, torso_weights, alpha=MATTE)
        strap("Gear", [(-90 + s * 34, .66), (-90 + s * 40, .80), (-90 + s * 52, .93), (-90 + s * 80, .995)], .034,
              LEATHER_DARK, out=.022, puff=1.035)
    add("Gear", *ellipsoid((0, .405, .775), (.060, .030, .036), 12, 8, e=.4), LEATHER_DARK, torso_weights, alpha=MATTE)


HIS_WINTER = [his_winter_top, his_winter_legs, his_winter_boots, beanie, snow_goggles, snowshoes]


def her_winter_top():
    winter_coat(CRANBERRY, CRANBERRY_DARK)


def her_winter_legs():
    trousers(CHAR)


def her_winter_boots():
    base.build_boots(boot=WINE, dark=WINE_DARK, sole=FLEECE, collar=FLEECE, lace_color=ICE)


def ear_warmers():
    head = rigid("Head")
    for s in (1, -1):
        add("Hat", *ellipsoid((s * .272, -.005, 1.165), (.052, .086, .098), 24, 14), FLEECE, head, alpha=MATTE, facet=.4)
    arc = []
    for i in range(21):
        a = math.pi * i / 20
        x = .278 * math.cos(a)
        z = 1.20 + .242 * math.sin(a)
        arc.append((x, .012, z))
    add("Hat", *tube(arc, .022, 10), IVORY_EDGE, head, alpha=MATTE)


def backpack():
    back = torso_weights
    add("Gear", *ellipsoid((0, .392, .715), (.200, .095, .165), 28, 16, e=.55), WINE, back, alpha=MATTE, facet=.4)
    add("Gear", *ellipsoid((0, .470, .745), (.125, .030, .070), 20, 10, e=.45), WINE_DARK, back, alpha=MATTE)
    add("Gear", *tube([(-.215, .447, .555), (.215, .447, .555)], .062, 20, caps="flat"), ICE, back, alpha=MATTE)
    for s in (1, -1):
        for r in (.036, .018):
            ring = [(s * .218, .447 + r * math.cos(math.tau * i / 18), .555 + r * math.sin(math.tau * i / 18))
                    for i in range(18)]
            add("Gear", *tube(ring, .006, 6, loop=True), lin(0x8FB9C2), back, alpha=MATTE)
        ring = [(s * .115, .447 + .068 * math.cos(math.tau * i / 24), .555 + .068 * math.sin(math.tau * i / 24))
                for i in range(24)]
        add("Gear", *tube(ring, .015, 8, loop=True), WINE_DARK, back, alpha=MATTE)
        strap("Gear", [(-90 + s * 40, .62), (-90 + s * 36, .78), (-90 + s * 46, .92), (-90 + s * 78, .998),
                       (-90 + s * 120, .93), (-90 + s * 150, .85)], .040, WINE, out=.024, puff=1.035)


HER_WINTER = [her_winter_top, her_winter_legs, her_winter_boots, ear_warmers, backpack]


# ---------------------------------------------------------------- workshop

CREAM_TEE, CREAM_EDGE = lin(0xF9E6C2), lin(0xE7CB98)
RED, RED_DARK, BLUE, BLUE_DARK = lin(0xB8352B), lin(0x932720), lin(0x2F52A0), lin(0x223E80)
GOLD, MUSTARD, MUSTARD_DARK, DARK_BOOT = lin(0xF2B230), lin(0xE0A030), lin(0xB67C1E), lin(0x43363A)


def overalls(color, dark, pocket):
    torso(CREAM_TEE)
    sleeves(CREAM_TEE, CREAM_EDGE, short=True)
    collar = [surface(d, .995, .012) for d in range(0, 360, 8)]
    add("Top", *tube(collar, .017, 8, loop=True), CREAM_EDGE, buff_weights, alpha=MATTE)
    trousers(color, dark)
    add("Bib", *lathe([(.49, .364, .284, 0), (.51, .384, .302, 0), (.585, .412, .331, -.002), (.648, .414, .337, -.006),
                       (.668, .392, .318, -.006)], 56, per_span=1), color, torso_weights, alpha=MATTE, facet=.4)
    add("Bib", *patch(PARKA_ROWS, -127, -53, .640, .855, .022, .028, round_=.18, nu=16, nv=10), color, torso_weights,
        alpha=MATTE)
    add("Bib", *patch(PARKA_ROWS, -112, -68, .670, .770, .036, .020, round_=.3), pocket, torso_weights, alpha=MATTE)
    for s in (1, -1):
        add("Bib", *ellipsoid(surface(-90 + s * 29, .828, .034), (.024, .013, .024), 14, 8), GOLD, torso_weights)
        # Over each shoulder and crossing on the back.
        turn = 360 if s < 0 else 0  # Angles keep running the same way round, so the strap never doubles back.
        strap("Bib", [(-90 + s * 30, .835), (-90 + s * 46, .93), (-90 + s * 66, .998), (-90 + s * 110, .985),
                      (90 + s * 36 - turn, .90), (90 - turn, .79 + s * .004), (90 - s * 38 - turn, .66)], .052, color,
              out=.022 + .004 * (s > 0))


def his_workshop():
    overalls(RED, RED_DARK, RED_DARK)


def his_workshop_boots():
    base.build_boots(boot=DARK_BOOT, dark=lin(0x2F2528), sole=base.SOLE, collar=DARK_BOOT, lace_color=base.LACE)


def work_goggles():
    goggles(1.318, lin(0x8FA6B8), [(1.216, .263, .238), (1.315, .239, .210), (1.36, .204, .180)])


HIS_WORKSHOP = [his_workshop, his_workshop_boots, work_goggles]


def her_workshop():
    overalls(BLUE, BLUE_DARK, GOLD)


def her_workshop_boots():
    base.build_boots(boot=MUSTARD, dark=MUSTARD_DARK, sole=base.SOLE, collar=MUSTARD_DARK, lace_color=FLEECE)


def pencil():
    head = rigid("Head")
    at = Vector((.155, .115, 1.418))
    axis = Vector((.85, -.30, .42)).normalized()
    ends = [at + axis * t for t in (-.085, -.065, .075, .105, .118)]
    add("Pencil", *tube(ends[1:3], .019, 6, caps="flat"), lin(0xF6C52E), head, facet=1)
    add("Pencil", *tube(ends[0:2], .0195, 8, caps="flat"), lin(0xF08D8D), head, alpha=MATTE)
    add("Pencil", *tube(ends[2:4], [.019, .007], 6, caps="flat"), lin(0xE8C9A0), head, facet=1, alpha=MATTE)
    add("Pencil", *tube(ends[3:], [.007, .0012], 6, caps="flat"), INK, head, facet=1, alpha=MATTE)


HER_WORKSHOP = [her_workshop, her_workshop_boots, pencil]
