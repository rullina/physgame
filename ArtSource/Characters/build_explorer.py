"""Builds the rigged explorer and exports Assets/Art/Characters/Explorer/Resources/Explorer.fbx.

Run from the repository root with Blender 5.x or the bpy module:
    blender -b -P ArtSource/Characters/build_explorer.py
    python ArtSource/Characters/build_explorer.py

Shapes and colours start from Explorer25 in Assets/Editor/MeadowStudio.cs.
Blender space: Z up, the explorer faces -Y, its left is +X. Units are metres.
Vertex colours are linear; vertex alpha selects the Meadow/Alpine shading mode.
"""

import math
import random
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

TAU = math.tau
OUTPUT = Path(__file__).resolve().parents[2] / "Assets/Art/Characters/Explorer/Resources/Explorer.fbx"

RIM, MATTE = 1.0, 0.6  # Alpine shader: alpha over .8 adds rim light and a highlight.


def lin(code):
    def channel(c):
        c /= 255
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (channel(code >> 16), channel(code >> 8 & 255), channel(code & 255))


SKIN, NOSE, INK = lin(0xFF943D), lin(0xF77A30), lin(0x331F20)
BROW = lin(0x6A3520)
TEAL, TEAL_DARK, CUFF = lin(0x14627B), lin(0x115369), lin(0x103E50)
PANTS, LEG, PATCH = lin(0x383444), lin(0x494350), lin(0x3D3846)
BOOT, BOOT_DARK, SOCK, SOLE = lin(0x58392C), lin(0x452B22), lin(0x734935), lin(0x302932)
CREAM, CREAM_LIGHT, HELMET, HELMET_DARK = lin(0xFFE4AD), lin(0xFFEAC3), lin(0xE43B22), lin(0x602725)
ROPE, ROPE_DARK, METAL, LACE = lin(0xFFB034), lin(0xE8901F), lin(0xB9BEC6), lin(0xD9A15C)

# ---------------------------------------------------------------- skeleton

# name: (head, tail, parent). Right side is mirrored from Left.
CENTER_BONES = {
    "Hips": ((0, 0, .47), (0, 0, .58), None),
    "Spine": ((0, 0, .58), (0, 0, .74), "Hips"),
    "Chest": ((0, 0, .74), (0, 0, .95), "Spine"),
    "Neck": ((0, 0, .95), (0, 0, 1.01), "Chest"),
    "Head": ((0, 0, 1.01), (0, 0, 1.45), "Neck"),
}
LEFT_BONES = {
    "Shoulder": ((.10, 0, .90), (.30, 0, .885), "Chest"),
    "UpperArm": ((.30, 0, .885), (.445, .022, .725), "Shoulder"),
    "LowerArm": ((.445, .022, .725), (.492, -.008, .572), "UpperArm"),
    "Hand": ((.492, -.008, .572), (.502, -.015, .485), "LowerArm"),
    "Fingers1": ((.510, -.012, .482), (.500, -.012, .425), "Hand"),
    "Fingers2": ((.500, -.012, .425), (.455, -.012, .410), "Fingers1"),
    "Thumb1": ((.458, -.068, .535), (.428, -.108, .492), "Hand"),
    "Thumb2": ((.428, -.108, .492), (.428, -.112, .435), "Thumb1"),
    "UpperLeg": ((.170, 0, .450), (.180, -.016, .287), "Hips"),
    "LowerLeg": ((.180, -.016, .287), (.186, .004, .125), "UpperLeg"),
    "Foot": ((.186, .004, .125), (.186, -.170, .045), "LowerLeg"),
    "Brow": ((.069, -.205, 1.222), (.069, -.265, 1.222), "Head"),
}


def mirror(p):
    return (-p[0], p[1], p[2])


def bone_table(extra=None):
    """extra adds unpaired bones of one character, such as a ponytail."""
    bones = dict(CENTER_BONES)
    for side, flip in (("Left", False), ("Right", True)):
        for name, (head, tail, parent) in LEFT_BONES.items():
            if parent not in CENTER_BONES:
                parent = side + parent
            bones[side + name] = (mirror(head) if flip else head, mirror(tail) if flip else tail, parent)
    bones.update(extra or {})
    return bones


# ---------------------------------------------------------------- weights

def smooth01(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


def rigid(bone):
    return lambda p: {bone: 1.0}


def ladder(p, steps):
    """Weights along height: steps is [(z, bone)], blended between neighbours."""
    z = p[2]
    if z <= steps[0][0]:
        return {steps[0][1]: 1.0}
    for (z0, a), (z1, b) in zip(steps, steps[1:]):
        if z <= z1:
            t = smooth01((z - z0) / (z1 - z0))
            return {a: 1 - t, b: t} if a != b else {a: 1.0}
    return {steps[-1][1]: 1.0}


def torso_weights(p):
    return ladder(p, [(.50, "Hips"), (.63, "Spine"), (.70, "Spine"), (.82, "Chest")])


def buff_weights(p):
    return ladder(p, [(.93, "Chest"), (1.0, "Neck")])


def chain(points, bones, blend):
    """Smooth skinning along a limb. points are the joints, bones the segments between them."""
    pts = [Vector(p) for p in points]

    def weigh(p):
        p = Vector(p)
        best = None
        walked = 0.0
        joints = [0.0]
        for a, b in zip(pts, pts[1:]):
            d = b - a
            t = (p - a).dot(d) / d.length_squared
            clamped = max(0.0, min(1.0, t))
            dist = (p - (a + d * clamped)).length
            if best is None or dist < best[0]:
                best = (dist, walked + d.length * t)
            walked += d.length
            joints.append(walked)
        s = best[1]
        weights = {bones[0]: 1.0}
        for i in range(1, len(bones)):
            t = smooth01((s - (joints[i] - blend)) / (2 * blend))
            if t <= 0:
                continue
            for key in list(weights):
                weights[key] *= 1 - t
            weights[bones[i]] = weights.get(bones[i], 0) + t
        return weights

    return weigh


def nearest_segments(bones, power=6):
    """Soft distance weighting, used for the fused hands."""
    table = bone_table()

    def weigh(p):
        p = Vector(p)
        scores = {}
        for name in bones:
            a, b = Vector(table[name][0]), Vector(table[name][1])
            d = b - a
            t = max(0.0, min(1.0, (p - a).dot(d) / d.length_squared))
            scores[name] = 1.0 / max(.004, (p - (a + d * t)).length) ** power
        top = sorted(scores.items(), key=lambda kv: -kv[1])[:3]
        total = sum(v for _, v in top)
        return {k: v / total for k, v in top if v / total > .01}

    return weigh


# ---------------------------------------------------------------- shapes

PARTS = []
OUTFIT = None  # Set while building clothes, so their objects and contact shading stay separate per outfit.
OUTFITS = ("Alpine", "Field", "Winter", "Workshop")


def add(obj, verts, faces, color, weights, alpha=RIM, facet=.35, ao="body", jitter=.022):
    verts = [Vector(v) for v in verts]
    faces = [list(f) for f in faces]
    volume = 0.0
    for f in faces:
        for i in range(1, len(f) - 1):
            volume += verts[f[0]].dot(verts[f[i]].cross(verts[f[i + 1]]))
    if volume < 0:
        faces = [f[::-1] for f in faces]
    if OUTFIT:
        obj, ao = f"{OUTFIT}_{obj}", f"{OUTFIT}:{ao}"
    PARTS.append(dict(obj=obj, verts=verts, faces=faces, color=color, weights=weights,
                      alpha=alpha, facet=facet, ao=ao, jitter=jitter))


def bridge(rings, close=True, cap=True):
    """Faces between equal-length vertex rings, with flat fan caps."""
    n = len(rings[0])
    verts = [v for ring in rings for v in ring]
    faces = []
    for j in range(len(rings) - 1):
        for k in range(n if close else n - 1):
            a, b = j * n + k, j * n + (k + 1) % n
            faces.append([a, b, b + n, a + n])
    if cap:
        for j, order in ((0, -1), (len(rings) - 1, 1)):
            center = sum(rings[j], Vector()) / n
            verts.append(center)
            c = len(verts) - 1
            for k in range(n):
                a, b = j * n + k, j * n + (k + 1) % n
                faces.append([c, b, a] if order < 0 else [c, a, b])
    return verts, faces


def catmull(rows, per_span):
    """Catmull-Rom resampling of tuples."""
    out = []
    for i in range(len(rows) - 1):
        p0, p1 = rows[max(0, i - 1)], rows[i]
        p2, p3 = rows[i + 1], rows[min(len(rows) - 1, i + 2)]
        for s in range(per_span):
            t = s / per_span
            out.append(tuple(
                .5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)
                for a, b, c, d in zip(p0, p1, p2, p3)))
    out.append(tuple(rows[-1]))
    return out


def lathe(rows, segments, origin=(0, 0, 0), per_span=2, shape=None):
    """rows: (z, rx, ry, dy) rings from bottom to top; dy < 0 pushes the ring forward."""
    ox, oy, oz = origin
    rings = []
    for z, rx, ry, dy in catmull(rows, per_span):
        ring = []
        for k in range(segments):
            a = TAU * k / segments
            s = shape(a, z) if shape else 1.0
            ring.append(Vector((ox + max(rx, .001) * math.cos(a) * s, oy + dy + max(ry, .001) * math.sin(a) * s, oz + z)))
        rings.append(ring)
    return bridge(rings)


def ellipsoid(center, radii, segments=20, rings=12, rot=None, e=1.0):
    """e < 1 gives a rounded box (superellipsoid)."""
    rot = rot or Matrix.Identity(3)

    def power(v):
        return math.copysign(abs(v) ** e, v)

    out = []
    for j in range(rings + 1):
        lat = -math.pi / 2 + math.pi * j / rings
        lat = max(-math.pi / 2 + .03, min(math.pi / 2 - .03, lat))
        ring = []
        for k in range(segments):
            a = TAU * k / segments
            local = Vector((radii[0] * power(math.cos(a)) * power(math.cos(lat)),
                            radii[1] * power(math.sin(a)) * power(math.cos(lat)),
                            radii[2] * power(math.sin(lat))))
            ring.append(Vector(center) + rot @ local)
        out.append(ring)
    return bridge(out)


def tube(points, radius, segments=10, loop=False, profile=None, caps="round"):
    """Sweeps a circle (or profile(angle, index)) along points with parallel-transport frames."""
    pts = [Vector(p) for p in points]
    n = len(pts)
    radii = radius if isinstance(radius, (list, tuple)) else [radius] * n

    def tangent(i):
        a = pts[(i - 1) % n] if loop else pts[max(0, i - 1)]
        b = pts[(i + 1) % n] if loop else pts[min(n - 1, i + 1)]
        return (b - a).normalized()

    t = tangent(0)
    normal = t.orthogonal().normalized()
    rings = []
    for i in range(n):
        t2 = tangent(i)
        normal = (t.rotation_difference(t2) @ normal).normalized()
        t = t2
        binormal = t.cross(normal).normalized()
        ring = []
        for k in range(segments):
            a = TAU * k / segments
            s = profile(a, i) if profile else 1.0
            ring.append(pts[i] + (normal * math.cos(a) + binormal * math.sin(a)) * radii[i] * s)
        rings.append(ring)
    if loop:
        rings.append(rings[0])
        return bridge(rings, cap=False)
    if caps == "round":
        def dome(i, direction):
            out = []
            center = pts[i]
            for step in (.5, .87):
                out.append([center + (v - center) * math.sqrt(1 - step * step) + direction * radii[i] * step
                            for v in rings[i]])
            return out
        head = dome(0, -tangent(0))
        tail = dome(n - 1, tangent(n - 1))
        rings = head[::-1] + rings + tail
    return bridge(rings)


def interp(rows, z):
    """Linear interpolation of (z, rx, ry) rows."""
    if z <= rows[0][0]:
        return rows[0][1], rows[0][2]
    for a, b in zip(rows, rows[1:]):
        if z <= b[0]:
            t = (z - a[0]) / (b[0] - a[0])
            return a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t
    return rows[-1][1], rows[-1][2]


def on_surface(rows, angle, z, offset):
    """A point offset from an elliptical lathe surface. angle -90 degrees is the front."""
    rx, ry = interp(rows, z)
    p = Vector((rx * math.cos(angle), ry * math.sin(angle), z))
    n = Vector((math.cos(angle) / rx, math.sin(angle) / ry, 0)).normalized()
    return p + n * offset


def patch(rows, a0, a1, z0, z1, offset, thickness, round_=.35, nu=10, nv=6):
    """A rounded slab wrapped on a lathe surface: pockets, bands, badges. Angles in degrees."""
    def outline(u, v):
        # Pull the corners of the unit square inward.
        x, y = u * 2 - 1, v * 2 - 1
        sx = x * math.sqrt(1 - round_ * y * y / 2)
        sy = y * math.sqrt(1 - round_ * x * x / 2)
        return (sx + 1) / 2, (sy + 1) / 2

    verts, faces = [], []
    for layer, push in enumerate((offset - thickness, offset)):
        for j in range(nv + 1):
            for i in range(nu + 1):
                u, v = outline(i / nu, j / nv)
                edge = min(i, nu - i, j, nv - j) == 0
                lift = push - (thickness * .45 if layer and edge else 0)
                verts.append(on_surface(rows, math.radians(a0 + (a1 - a0) * u), z0 + (z1 - z0) * v, lift))
    stride = (nu + 1) * (nv + 1)
    for layer in (0, 1):
        for j in range(nv):
            for i in range(nu):
                a = layer * stride + j * (nu + 1) + i
                quad = [a, a + 1, a + nu + 2, a + nu + 1]
                faces.append(quad if layer else quad[::-1])
    border = ([(i, 0) for i in range(nu)] + [(nu, j) for j in range(nv)] +
              [(i, nv) for i in range(nu, 0, -1)] + [(0, j) for j in range(nv, 0, -1)])
    for index, (i, j) in enumerate(border):
        k, l = border[(index + 1) % len(border)]
        a, b = j * (nu + 1) + i, l * (nu + 1) + k
        faces.append([a, b, b + stride, a + stride])
    return verts, faces


def fused(primitives, voxel, triangles):
    """Unions primitives with a voxel remesh and reduces to about the requested triangle count."""
    verts, faces = [], []
    for v, f in primitives:
        base = len(verts)
        verts += [Vector(p) for p in v]
        faces += [[base + i for i in face] for face in f]
    mesh = bpy.data.meshes.new("fuse")
    mesh.from_pydata(verts, [], faces)
    obj = bpy.data.objects.new("fuse", mesh)
    bpy.context.collection.objects.link(obj)
    remesh = obj.modifiers.new("remesh", "REMESH")
    remesh.mode, remesh.voxel_size = "VOXEL", voxel
    smooth = obj.modifiers.new("smooth", "SMOOTH")
    smooth.factor, smooth.iterations = .6, 4
    graph = bpy.context.evaluated_depsgraph_get()
    dense = obj.evaluated_get(graph).to_mesh()
    dense.calc_loop_triangles()
    count = len(dense.loop_triangles)
    obj.evaluated_get(graph).to_mesh_clear()
    decimate = obj.modifiers.new("decimate", "DECIMATE")
    decimate.ratio = min(1.0, triangles / count)
    graph = bpy.context.evaluated_depsgraph_get()
    result = obj.evaluated_get(graph).to_mesh()
    out_v = [v.co.copy() for v in result.vertices]
    out_f = [list(p.vertices) for p in result.polygons]
    obj.evaluated_get(graph).to_mesh_clear()
    bpy.data.objects.remove(obj)
    bpy.data.meshes.remove(mesh)
    return out_v, out_f


# ---------------------------------------------------------------- the explorer

# (z, rx, ry) used for surface-mounted details.
PARKA_ROWS = [(.505, .372, .290), (.58, .398, .318), (.717, .396, .328), (.852, .364, .306), (.96, .322, .268), (1.02, .236, .223)]


HEAD_ROWS = [(.93, .235, .196), (.96, .268, .224), (1.048, .294, .253), (1.14, .280, .247), (1.216, .263, .238),
             (1.315, .239, .210), (1.36, .204, .180), (1.392, .140, .124), (1.408, .012, .012)]


def face_y(x, z):
    """How far forward the front of the head is at (x, z)."""
    rx, ry = interp(HEAD_ROWS, z)
    return -ry * math.sqrt(max(0.0, 1 - (x / rx) ** 2))


def build_head():
    head = rigid("Head")
    add("Skin", *lathe([(z, rx, ry, 0) for z, rx, ry in HEAD_ROWS], 40),
        SKIN, lambda p: ladder(p, [(.94, "Neck"), (1.04, "Head")]), facet=.3)
    for s in (1, -1):
        add("Skin", *ellipsoid((s * .272, 0, 1.150), (.069, .079, .087), 22, 14), SKIN, head, facet=.3)
        add("Skin", *ellipsoid((s * .318, -.018, 1.148), (.026, .040, .048), 14, 8), lin(0xE97B33), head, alpha=MATTE)
        # Large eyes set low keep him young.
        x, z = s * .070, 1.206
        add("Skin", *ellipsoid((x, face_y(x, z) - .001, z), (.024, .017, .036), 16, 10), INK, head,
            alpha=MATTE, facet=0, jitter=0)
        add("Skin", *ellipsoid((x + .007, face_y(x, z) - .0175, z + .013), (.0065, .004, .0075), 8, 6),
            lin(0xFFF6EA), head, alpha=MATTE, facet=0, jitter=0)
        # Short, thin, nearly level brows: relaxed.
        pts = []
        for i in range(9):
            t = i / 8
            bx = s * (.040 + .060 * t)
            bz = 1.262 + .010 * math.sin(math.pi * t) - .003 * t
            pts.append((bx, face_y(bx, bz) - .006, bz))
        radii = [.0060 + .0028 * math.sin(math.pi * (i / 8 * .8 + .1)) for i in range(9)]
        add("Skin", *tube(pts, radii, 8), BROW, rigid("LeftBrow" if s > 0 else "RightBrow"), alpha=MATTE, jitter=0)
    nose = [(x, -.270 + abs(x) * .06, 1.142) for x in (-.058, -.028, 0, .028, .058)]
    add("Skin", *tube(nose, [.041, .040, .039, .040, .041], 20), NOSE, head, facet=.25)
    build_mouth(face_y, z=1.050, size=1.15)


MOUTH_STYLES = ("small closed smile", "wide closed smile", "closed smile with a lower lip", "open smile")
MOUTH = 0  # Index into MOUTH_STYLES, for both explorers.


def build_mouth(front, z, size):
    """A simple mouth without teeth, well below the nose so it never reads as a moustache.

    front(x, z) gives the depth of the face, z is the middle of the mouth and size scales its width.
    """
    head = rigid("Head")
    line, inside, coral = lin(0x6E2416), lin(0x4A1610), lin(0xD6584C)

    def at(x, height, out=.005):
        return Vector((x, front(x, height) - out, height))

    def stroke(width, curve, thick, color=line, lift=0.0):
        pts, radii = [], []
        for i in range(15):
            u = i / 7 - 1
            pts.append(at(u * width, z + lift + curve * (u * u - .3)))
            radii.append(thick * (.45 + .55 * math.sqrt(max(0.0, 1 - u * u))))
        add("Skin", *tube(pts, radii, 8), color, head, alpha=MATTE, jitter=0)

    if MOUTH == 0:
        stroke(.042 * size, .020, .0090)
    elif MOUTH == 1:
        stroke(.070 * size, .032, .0085)
        for s in (-1, 1):  # A small crease at each corner.
            x, high = s * .070 * size, z + .032 * .7
            add("Skin", *tube([at(x - s * .006, high + .011), at(x + s * .002, high), at(x + s * .004, high - .012)],
                              [.0035, .0062, .0035], 8), line, head, alpha=MATTE, jitter=0)
    elif MOUTH == 2:
        stroke(.052 * size, .022, .0080)
        add("Skin", *ellipsoid(at(0, z - .019, .002), (.027 * size, .007, .0095), 16, 8), coral, head, alpha=MATTE,
            jitter=0)
    else:
        width, depth, top = .048 * size, .032 * size, z + .010

        def edges(u):
            lift = .014 * u * u  # Corners up.
            return top + lift, top + lift - depth * (1 - u * u)

        rings = []
        for i in range(17):
            u = (i / 8 - 1) * .98
            high, low = edges(u)
            rings.append([at(u * width, high, .004), at(u * width, low, .004), at(u * width, low, -.008),
                          at(u * width, high, -.008)])
        add("Skin", *bridge(rings), inside, head, alpha=MATTE, facet=0, jitter=0)
        tongue = edges(0)[1] + .009
        add("Skin", *ellipsoid(at(0, tongue, .004), (width * .50, .006, .0080), 16, 8), coral, head, alpha=MATTE,
            facet=0, jitter=0)
        lips = [at((i / 8 - 1) * width, edges(i / 8 - 1)[0], .006) for i in range(17)]
        lips += [at((i / 8 - 1) * width, edges(i / 8 - 1)[1], .006) for i in range(15, 0, -1)]
        add("Skin", *tube(lips, .0056, 8, loop=True), line, head, alpha=MATTE, jitter=0)


def dipped(v):
    """Pulls the top of a collar down and forward at the front: clear of the mouth, and outside the jacket."""
    front = max(0.0, -v.y / max(.001, math.hypot(v.x, v.y))) ** 4
    drop = front * smooth01((v.z - .91) / .10)
    return Vector((v.x, v.y - .030 * drop, v.z - .095 * drop))


def build_buff():
    def folds(rows, phase, amount):
        def shape(a, z):
            return 1 + amount * math.sin(a * 3 + phase + z * 70) * math.sin(a * 7 - z * 40)
        verts, faces = lathe(rows, 40, per_span=2, shape=shape)
        return [dipped(v) for v in verts], faces

    add("Buff", *folds([(.915, .292, .258, 0), (.93, .338, .298, 0), (.955, .354, .308, 0),
                        (.985, .340, .292, 0), (1.0, .300, .262, 0)], 0, .016), CREAM, buff_weights, alpha=MATTE)
    add("Buff", *folds([(.985, .298, .264, -.003), (1.0, .328, .290, -.005), (1.035, .336, .299, -.006),
                        (1.065, .318, .283, -.003), (1.078, .280, .244, 0)], 2.1, .014),
        CREAM_LIGHT, buff_weights, alpha=MATTE)


HELMET_ROWS = [(1.265, .318, .294), (1.293, .322, .300), (1.334, .307, .285), (1.398, .277, .252),
               (1.454, .222, .202), (1.492, .148, .136), (1.508, .072, .066)]


HAT_TILT = Matrix.Rotation(math.radians(-13), 3, "X")
HAT_PIVOT = Vector((0, 0, 1.30))


def tipped(p, tilt=HAT_TILT, pivot=HAT_PIVOT):
    """Tips headwear back, raising its front edge."""
    return pivot + tilt @ (Vector(p) - pivot)


def add_hat(obj, verts, faces, color, **kwargs):
    add(obj, [tipped(v) for v in verts], faces, color, rigid("Head"), **kwargs)


def build_helmet():
    head = rigid("Head")
    rows = [(z, rx, ry, 0) for z, rx, ry in HELMET_ROWS] + [(1.513, .012, .012, 0)]
    add_hat("Helmet", *lathe([(1.262, .300, .278, 0)] + rows, 40, per_span=3), HELMET, facet=.2)
    add_hat("Helmet", *lathe([(1.242, .292, .268, 0), (1.248, .313, .289, 0), (1.268, .326, .302, 0),
                          (1.282, .318, .296, 0), (1.284, .29, .27, 0)], 48, per_span=2), HELMET_DARK)
    # Raised centre ridge from front to back.
    ridge = []
    for i in range(-10, 11):
        angle = math.radians(-90 if i < 0 else 90)
        z = 1.513 - (abs(i) / 10) ** 1.8 * .213
        ridge.append(on_surface(HELMET_ROWS, angle, min(z, 1.506), .002) if i else Vector((0, 0, 1.512)))
    add_hat("Helmet", *tube(ridge, .016, 10), lin(0xC92F1A))
    for sx in (1, -1):
        for sy in (-1, 1):
            a = math.atan2(sy * .75, sx * .66)
            base = on_surface(HELMET_ROWS, a, 1.342, -.008)
            tip = on_surface(HELMET_ROWS, a, 1.371, .014)
            add_hat("Helmet", *tube([base, tip], .019, 10), INK, alpha=MATTE)
        for k in (-1, 1):
            slot = [on_surface(HELMET_ROWS, math.radians((0 if sx > 0 else 180) + k * 11 + d), 1.355 + d * .0004, .001)
                    for d in (-6, 0, 6)]
            add_hat("Helmet", *tube(slot, .0085, 8), HELMET_DARK, alpha=MATTE)
    # Buckled straps in front of each ear, tucked into the buff.
    for s in (1, -1):
        for start in (-.105, -.045):
            strap = [tuple(tipped((s * .300, start, 1.262))), (s * .296, -.098, 1.185), (s * .288, -.118, 1.11),
                     (s * .275, -.130, 1.03)]
            add("Helmet", *tube(catmull(strap, 4), .0075, 6), SOLE, head, alpha=MATTE)
        add("Helmet", *ellipsoid((s * .292, -.108, 1.155), (.011, .015, .018), 12, 8, e=.4), INK, head, alpha=MATTE)


def build_parka():
    rows = [(.503, .350, .270, 0), (.506, .372, .290, 0), (.58, .398, .318, -.002), (.65, .402, .326, -.006),
            (.717, .396, .328, -.008), (.852, .364, .306, 0), (.96, .322, .268, 0), (1.02, .236, .223, 0), (1.028, .12, .11, 0)]

    def creases(a, z):
        low = max(0.0, 1 - abs(z - .60) / .09)
        return 1 + .012 * low * math.sin(a * 11 + z * 55)

    add("Parka", *lathe(rows, 48, per_span=3, shape=creases), TEAL, torso_weights, facet=.4)
    # Ribbed hem.
    add("Parka", *lathe([(.492, .352, .272, 0), (.500, .380, .298, 0), (.522, .390, .309, -.001), (.538, .383, .305, 0),
                         (.543, .34, .27, 0)], 96, per_span=1, shape=lambda a, z: 1 + .006 * math.sin(a * 48)),
        CUFF, torso_weights, alpha=MATTE)
    # Zipper.
    front = math.radians(-90)
    zs = [.54 + i * (.93 - .54) / 26 for i in range(27)]
    add("Parka", *tube([on_surface(PARKA_ROWS, front, z, .006) for z in zs], .0085, 8), CUFF, torso_weights, alpha=MATTE)
    for i in range(34):
        z = .545 + i * .0113
        p = on_surface(PARKA_ROWS, front, z, .0145)
        add("Parka", *ellipsoid(p + Vector(((-1) ** i * .0035, 0, 0)), (.0066, .004, .0038), 6, 3, e=.4),
            METAL, torso_weights, jitter=0)
    pull = on_surface(PARKA_ROWS, front, .915, .022)
    add("Parka", *ellipsoid(pull + Vector((0, 0, -.014)), (.010, .006, .024), 10, 6, e=.5), METAL, torso_weights)
    for s in (1, -1):
        def span(a, b):
            return (-90 + s * a, -90 + s * b) if s > 0 else (-90 + s * b, -90 + s * a)
        a0, a1 = span(14, 46)
        add("Parka", *patch(PARKA_ROWS, a0, a1, .558, .655, .016, .026, round_=.5), TEAL_DARK, torso_weights, alpha=MATTE)
        add("Parka", *patch(PARKA_ROWS, a0 - 1, a1 + 1, .640, .676, .025, .022, round_=.6, nv=3), CUFF, torso_weights, alpha=MATTE)
        snap = on_surface(PARKA_ROWS, math.radians(-90 + s * 30), .655, .028)
        add("Parka", *ellipsoid(snap, (.012, .009, .012), 10, 6), METAL, torso_weights)
        # Side seams.
        side = math.radians(-90 + s * 88)
        seam = [on_surface(PARKA_ROWS, side, .545 + i * .032, .001) for i in range(13)]
        add("Parka", *tube(seam, .0065, 6), CUFF, torso_weights, alpha=MATTE)
    # Rescue badge on the explorer's right chest: a mountain on cream.
    add("Parka", *patch(PARKA_ROWS, -126, -108, .845, .912, .012, .016, round_=.7), CREAM, torso_weights, alpha=MATTE)
    peak = [(-123, .860), (-117, .896), (-114.5, .878), (-113, .886), (-110.5, .860)]
    front_face = [on_surface(PARKA_ROWS, math.radians(a), z, .018) for a, z in peak]
    back_face = [on_surface(PARKA_ROWS, math.radians(a), z, .009) for a, z in peak]
    add("Parka", *bridge([back_face, front_face]), HELMET, torso_weights, alpha=MATTE, jitter=0)


def build_sleeves(sleeve=TEAL, cuff=CUFF, cap=TEAL):
    for side, s in (("Left", 1), ("Right", -1)):
        pts = [(s * p[0], p[1], p[2]) for p in
               ((.285, 0, .895), (.374, .006, .815), (.445, .022, .725), (.470, .012, .655), (.490, -.006, .585))]
        path = catmull(pts, 4)
        radii = [.112 - .006 * i / (len(path) - 1) for i in range(len(path))]
        elbow = Vector((s * .445, .022, .725))
        # Two bunched folds at the elbow so the bend has spare cloth.
        for i, p in enumerate(path):
            d = (Vector(p) - elbow).length
            radii[i] *= 1 + .045 * math.exp(-((d - .028) / .012) ** 2)
        joints = [(s * .30, 0, .885), (s * .445, .022, .725), (s * .492, -.008, .572)]
        weights = chain(joints, [side + "UpperArm", side + "LowerArm"], .055)
        add("Parka", *tube(path, radii, 20), sleeve, weights, ao=side + "Arm", facet=.4)
        # Shoulder cap that stays with the shoulder so raising the arm leaves no gap.
        add("Parka", *ellipsoid((s * .292, 0, .884), (.112, .112, .112), 20, 12), cap,
            lambda p, side=side: {"Chest": .35, side + "UpperArm": .65}, ao=side + "Arm", facet=.4)
        cuff_axis = (Vector((s * .492, -.008, .572)) - Vector((s * .470, .012, .655))).normalized()
        start = Vector((s * .483, .000, .612))
        add("Parka", *tube([start, start + cuff_axis * .052], .117, 28, caps="flat"), cuff,
            rigid(side + "LowerArm"), ao=side + "Arm", alpha=MATTE)


def build_hands():
    for side, s in (("Left", 1), ("Right", -1)):
        def m(p):
            return (s * p[0], p[1], p[2])
        shapes = [ellipsoid(m((.492, -.012, .520)), (.074, .102, .082), 24, 14),
                  tube([m((.490, -.008, .585)), m((.494, -.012, .540))], .070, 16)]
        for y in (-.064, -.002, .060):
            drop = .006 if y > .03 else 0
            finger = [m((.515, y, .500 + drop)), m((.511, y, .450 + drop)), m((.492, y, .416 + drop)), m((.458, y, .410 + drop))]
            shapes.append(tube(catmull(finger, 3), .0335, 14))
        thumb = [m((.462, -.060, .540)), m((.430, -.104, .500)), m((.426, -.112, .462)), m((.432, -.110, .440))]
        shapes.append(tube(catmull(thumb, 3), [.047] * 4 + [.042] * 3 + [.038] * 3, 14))
        shapes.append(ellipsoid(m((.463, -.052, .470)), (.048, .056, .060), 14, 9))
        bones = [side + n for n in ("Hand", "Fingers1", "Fingers2", "Thumb1", "Thumb2", "LowerArm")]
        add("Skin", *fused(shapes, .0062, 1800), SKIN, nearest_segments(bones), ao=side + "Arm", facet=.3)


BELT_ROWS = [(.35, .264, .209), (.37, .264, .209), (.448, .356, .276), (.53, .378, .292), (.57, .38, .29)]


def build_hips(color=PANTS):

    def pants_weights(p):
        side = "Left" if p[0] > 0 else "Right"
        down = smooth01((.47 - p[2]) / .10) * smooth01((abs(p[0]) - .03) / .12)
        return {"Hips": 1 - .75 * down, side + "UpperLeg": .75 * down}

    add("Pants", *lathe([(.348, .10, .08, 0), (.362, .235, .185, 0), (.40, .318, .246, 0), (.448, .356, .276, 0),
                         (.53, .378, .292, 0), (.575, .34, .27, 0)], 44), color, pants_weights, alpha=MATTE)


def build_belt():
    hips = rigid("Hips")
    belt = BELT_ROWS
    add("Pants", *lathe([(.452, .350, .270, 0), (.456, .368, .287, 0), (.486, .377, .294, 0), (.490, .362, .28, 0)], 56,
                        per_span=2), SOLE, hips, alpha=MATTE)
    buckle = on_surface(belt, math.radians(-90), .471, .014)
    add("Pants", *ellipsoid(buckle, (.042, .014, .028), 16, 8, e=.3), METAL, hips)
    add("Pants", *ellipsoid(buckle + Vector((0, -.010, 0)), (.022, .008, .013), 12, 6, e=.3), SOLE, hips, alpha=MATTE)
    for angle in (-130, -50, 50, 130):
        a = math.radians(angle)
        add("Pants", *tube([on_surface(belt, a, .447, .012), on_surface(belt, a, .495, .012)], .012, 8), PATCH, hips, alpha=MATTE)


def build_legs(color=LEG, patch_color=PATCH):
    for side, s in (("Left", 1), ("Right", -1)):
        pts = [(s * x, y, z) for x, y, z in
               ((.166, 0, .47), (.175, -.008, .375), (.180, -.016, .287), (.183, -.006, .215), (.186, .004, .15))]
        path = catmull(pts, 5)
        radii = []
        for i, p in enumerate(path):
            t = i / (len(path) - 1)
            r = .128 - .020 * t
            radii.append(r * (1 + .035 * math.exp(-((abs(p[2] - .287) - .03) / .012) ** 2)))
        joints = [(s * .17, 0, .45), (s * .18, -.016, .287), (s * .186, .004, .125)]
        weights = chain(joints, [side + "UpperLeg", side + "LowerLeg"], .045)
        add("Pants", *tube(path, radii, 20), color, weights, ao=side + "Leg", alpha=MATTE, facet=.4)
        # Reinforced knee patch, so the bend reads at a distance.
        knee_rows = [(.23, .113, .113), (.287, .121, .121), (.34, .123, .123)]
        verts, faces = patch(knee_rows, -130, -50, .250, .326, .0045, .016, round_=.8, nu=10, nv=8)
        verts = [v + Vector((s * .180, -.014, 0)) for v in verts]
        add("Pants", verts, faces, patch_color, weights, ao=side + "Leg", alpha=MATTE)


def build_boots(boot=BOOT, dark=BOOT_DARK, sole=SOLE, collar=SOCK, lace_color=LACE):
    for side, s in (("Left", 1), ("Right", -1)):
        foot = rigid(side + "Foot")
        x = s * .186
        ao = side + "Leg"

        def boot_weights(p, side=side):
            t = smooth01((p[2] - .15) / .08)
            return {side + "Foot": 1 - t, side + "LowerLeg": t}

        origin = (x, 0, 0)
        add("Boots", *lathe([(.014, .115, .160, -.04), (.018, .140, .183, -.04), (.040, .148, .192, -.04),
                             (.058, .146, .188, -.04), (.064, .12, .16, -.04)], 36, origin, per_span=2),
            sole, foot, alpha=MATTE, ao=ao)
        for i, y in enumerate((-.175, -.112, -.049, .045, .100)):
            width = (.090, .118, .126, .122, .095)[i]
            add("Boots", *ellipsoid((x, y, .014), (width, .021, .014), 16, 8, e=.3), sole, foot, alpha=MATTE, ao=ao)
        add("Boots", *lathe([(.052, .128, .172, -.04), (.063, .140, .183, -.041), (.098, .143, .182, -.042),
                             (.130, .134, .165, -.030), (.155, .127, .150, -.020), (.188, .123, .128, 0),
                             (.228, .128, .128, 0), (.236, .10, .10, 0)], 36, origin), boot, boot_weights, ao=ao)
        # Stitched welt, toe cap and collar.
        welt = [(x + .141 * math.cos(TAU * i / 40), -.04 + .184 * math.sin(TAU * i / 40), .067) for i in range(40)]
        add("Boots", *tube(welt, .0085, 8, loop=True), dark, foot, alpha=MATTE, ao=ao)
        add("Boots", *ellipsoid((x, -.158, .084), (.104, .072, .040), 24, 12), dark, foot, ao=ao)
        add("Boots", *lathe([(.188, .128, .134, 0), (.196, .142, .147, 0), (.226, .145, .149, 0), (.240, .134, .139, 0),
                             (.243, .112, .116, 0)], 32, origin, per_span=2), collar, boot_weights, alpha=MATTE, ao=ao)
        # Laces over the instep.
        rows = [(.102, -.214), (.128, -.190), (.152, -.168), (.172, -.147)]
        for (z, y) in rows:
            for k in (-1, 1):
                add("Boots", *ellipsoid((x + k * .047, y + .006, z), (.0095, .007, .0095), 8, 4), METAL, boot_weights, ao=ao)
        for (z0, y0), (z1, y1) in zip(rows, rows[1:]):
            for k in (-1, 1):
                lace = [(x + k * .047, y0, z0), (x, (y0 + y1) / 2 - .012, (z0 + z1) / 2), (x - k * .047, y1, z1)]
                add("Boots", *tube(catmull(lace, 4), .0065, 5), lace_color, boot_weights, alpha=MATTE, ao=ao)
        add("Boots", *tube([(x - .03, .125, .19), (x - .022, .152, .235), (x + .022, .152, .235), (x + .03, .125, .19)],
                           .010, 8), sole, boot_weights, alpha=MATTE, ao=ao)


def rope_point(angle, k, lift=0.0):
    """Coil from the left shoulder to the right hip, seated on the parka. angle 0 is the right side."""
    z = .735 + .185 * -math.cos(angle) - .025 * math.sin(angle) ** 2 + k * .045
    a = angle + math.pi  # angle pi on the body is the explorer's right (-X).
    return on_surface(PARKA_ROWS, a, z, .020 + lift + .004 * abs(k))


def build_rope():
    for k in (-1, 0, 1):
        count = 96
        pts = [rope_point(TAU * i / count, k + .06 * math.sin(TAU * i / count * 3 + k)) for i in range(count)]

        def twist(a, i):
            return 1 + .085 * math.cos(3 * a - i * TAU / 96 * 16)

        add("Rope", *tube(pts, .0235, 10, loop=True, profile=twist), ROPE, torso_weights, alpha=MATTE, facet=.5)
    # Whipping where the coil is tied, and a carabiner.
    for angle in (math.radians(112), math.radians(292)):
        for i in range(3):
            a = angle + i * .045
            band = [rope_point(a, k, .024) for k in (-1.35, -.7, 0, .7, 1.35)]
            inner = [rope_point(a, k, -.004) for k in (1.35, .7, 0, -.7, -1.35)]
            add("Rope", *tube(catmull(band + inner + [band[0]], 2), .0085, 6), ROPE_DARK, torso_weights, alpha=MATTE)


# ---------------------------------------------------------------- assembly

def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_armature(extra=None):
    data = bpy.data.armatures.new("ExplorerRig")
    rig = bpy.data.objects.new("ExplorerRig", data)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    bones = bone_table(extra)
    for name, (head, tail, _) in bones.items():
        bone = data.edit_bones.new(name)
        bone.head, bone.tail = head, tail
    for name, (head, tail, parent) in bones.items():
        bone = data.edit_bones[name]
        if parent:
            bone.parent = data.edit_bones[parent]
        # Bone Z points forward (or up for bones that point forward), the same rule on both sides.
        up = Vector((0, -1, 0)) if abs((Vector(tail) - Vector(head)).normalized().y) < .7 else Vector((0, 0, 1))
        bone.align_roll(up)
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig


def ambient_occlusion():
    """Baked contact shading. Limbs only shade themselves, so moving an arm leaves no print on the parka."""
    rng = random.Random(7)
    directions = []
    while len(directions) < 40:
        v = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1)))
        if .1 < v.length <= 1:
            directions.append(v.normalized())
    trees = {}
    for group in {p["ao"] for p in PARTS}:
        verts, faces = [], []
        for part in PARTS:
            if part["ao"] != group:
                continue
            base = len(verts)
            verts += part["verts"]
            faces += [[base + i for i in f] for f in part["faces"]]
        trees[group] = BVHTree.FromPolygons(verts, faces)
    for part in PARTS:
        normals = [Vector() for _ in part["verts"]]
        for f in part["faces"]:
            pts = [part["verts"][i] for i in f]
            n = sum((pts[i].cross(pts[(i + 1) % len(pts)]) for i in range(len(pts))), Vector())
            for i in f:
                normals[i] += n
        tree = trees[part["ao"]]
        shade = []
        for v, n in zip(part["verts"], normals):
            n = n.normalized() if n.length > 0 else Vector((0, 0, 1))
            origin = v + n * .004
            blocked = total = 0.0
            for d in directions:
                if d.dot(n) < 0:
                    d = -d
                weight = d.dot(n)
                total += weight
                hit = tree.ray_cast(origin, d, .11)
                if hit[0] is not None:
                    blocked += weight * (1 - hit[3] / .11 * .6)
            shade.append(1 - .58 * min(1.0, blocked / total * 1.15))
        part["shade"] = shade


def make_mesh(name, rig):
    parts = [p for p in PARTS if p["obj"] == name]
    verts, faces, info = [], [], []
    for part in parts:
        base = len(verts)
        verts += part["verts"]
        for f in part["faces"]:
            faces.append([base + i for i in f])
            info.append(part)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    assert len(mesh.polygons) == len(faces), name
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)

    rng = random.Random(name)
    shade = [s for part in parts for s in part["shade"]]
    colors = mesh.color_attributes.new("Color", "FLOAT_COLOR", "CORNER")
    for poly in mesh.polygons:
        part = info[poly.index]
        tone = 1 + rng.uniform(-part["jitter"], part["jitter"])
        for loop in poly.loop_indices:
            vertex = mesh.loops[loop].vertex_index
            s = shade[vertex] * tone
            # Shadowed cloth and skin lean warm rather than grey.
            colors.data[loop].color = (part["color"][0] * s ** .85, part["color"][1] * s, part["color"][2] * s ** 1.05,
                                       part["alpha"])
    mesh.color_attributes.active_color = colors

    vertex_normals = [v.normal.copy() for v in mesh.vertices]
    loop_normals = []
    for poly in mesh.polygons:
        facet = info[poly.index]["facet"]
        for loop in poly.loop_indices:
            smooth = vertex_normals[mesh.loops[loop].vertex_index]
            # Hard edges stay hard, curved surfaces keep a little faceting.
            if smooth.dot(poly.normal) < .55:
                loop_normals.append(poly.normal.copy())
            else:
                loop_normals.append(smooth.lerp(poly.normal, facet).normalized())
    for poly in mesh.polygons:
        poly.use_smooth = True
    mesh.normals_split_custom_set(loop_normals)

    groups = {}
    index = 0
    for part in parts:
        for v in part["verts"]:
            weights = {k: w for k, w in part["weights"](v).items() if w > .001}
            total = sum(weights.values())
            for bone, w in weights.items():
                group = groups.get(bone) or groups.setdefault(bone, obj.vertex_groups.new(name=bone))
                group.add([index], w / total, "REPLACE")
            index += 1
    obj.parent = rig
    modifier = obj.modifiers.new("Armature", "ARMATURE")
    modifier.object = rig
    return obj


def assemble(shared, outfits, extra_bones=None):
    """Runs the builders in a fresh scene: shared ones once, then each outfit's. Returns (rig, meshes)."""
    global OUTFIT
    clear_scene()
    PARTS.clear()
    OUTFIT = None
    for builder in shared:
        builder()
    for name in OUTFITS:
        OUTFIT = name
        for builder in outfits[name]:
            builder()
    OUTFIT = None
    ambient_occlusion()
    rig = make_armature(extra_bones)
    return rig, [make_mesh(n, rig) for n in dict.fromkeys(part["obj"] for part in PARTS)]


def build():
    import wardrobe
    return assemble([build_head, build_hands], {
        "Alpine": [build_buff, build_helmet, build_parka, build_sleeves, build_hips, build_belt, build_legs, build_boots,
                   build_rope],
        "Field": wardrobe.HIS_FIELD, "Winter": wardrobe.HIS_WINTER, "Workshop": wardrobe.HIS_WORKSHOP})


def export(rig, meshes, path=OUTPUT):
    path.parent.mkdir(parents=True, exist_ok=True)
    # Turn the data -90 degrees about X and the object +90 back, so the exporter's axis
    # conversion cancels out and Unity imports unrotated transforms at scale 1.
    turn = Matrix.Rotation(math.radians(-90), 4, "X")
    rig.data.transform(turn)
    for obj in meshes:
        obj.data.transform(turn)
    rig.matrix_world = turn.inverted()
    bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(
        filepath=str(path), object_types={"ARMATURE", "MESH"}, axis_forward="-Z", axis_up="Y",
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", add_leaf_bones=False,
        primary_bone_axis="Y", secondary_bone_axis="X", use_armature_deform_only=False, bake_anim=False,
        mesh_smooth_type="OFF", colors_type="LINEAR", use_mesh_modifiers=False)
    rig.data.transform(turn.inverted())
    for obj in meshes:
        obj.data.transform(turn.inverted())
    rig.matrix_world = Matrix.Identity(4)
    bpy.context.view_layer.update()


def report(path, rig, meshes):
    print(f"Exported {path} | {len(rig.data.bones)} bones")
    for outfit in OUTFITS:
        shown = [o for o in meshes if "_" not in o.name or o.name.startswith(outfit + "_")]
        print(f"  {outfit}: {sum(len(p.vertices) - 2 for o in shown for p in o.data.polygons)} triangles")


def main():
    rig, meshes = build()
    export(rig, meshes)
    report(OUTPUT, rig, meshes)


if __name__ == "__main__":
    # Run through the importable module so that wardrobe.py adds to the same part list.
    sys.path.insert(0, str(Path(__file__).resolve().parent))
    import build_explorer
    build_explorer.main()
