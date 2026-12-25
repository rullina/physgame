"""Small mesh builders for the truck.

Everything is authored in Unity coordinates: metres, +X right, +Y up, +Z forward. Each builder
returns a Part: welded vertices, faces whose winding is outward in these numbers, per-corner normals
and a flag on bevel faces (the texture painter wears them). build_truck.py mirrors X on export.
"""

import math

import bmesh
import numpy as np
from mathutils import Matrix, Vector
from mathutils.geometry import tessellate_polygon


class Part:
    def __init__(self, node, mat, kind, verts, faces, normals, wear, grain, nails=()):
        self.node, self.mat, self.kind = node, mat, kind
        self.verts, self.faces, self.normals, self.wear = verts, faces, normals, wear
        self.grain, self.nails = grain, list(nails)
        self.share = None  # an identical part whose texels this one reuses


def euler(x=0.0, y=0.0, z=0.0):
    """Unity order (Z, then X, then Y), degrees."""
    return (Matrix.Rotation(math.radians(y), 3, "Y") @ Matrix.Rotation(math.radians(x), 3, "X")
            @ Matrix.Rotation(math.radians(z), 3, "Z"))


class Builder:
    def __init__(self):
        self.parts = []
        self.node, self.mat, self.kind = "Body", "Truck_Paint", "paint"

    def use(self, mat, kind, node=None):
        self.mat, self.kind = mat, kind
        if node:
            self.node = node

    # ---- core ---------------------------------------------------------------------------

    def finish(self, bm, *, bevel=0.0, segments=2, smooth=50.0, grain=(1, 0, 0), recalc=True, nails=()):
        bm.normal_update()
        if recalc:
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        worn = set()
        if bevel > 0:
            bm.normal_update()
            sharp = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(28)]
            if sharp:
                out = bmesh.ops.bevel(bm, geom=sharp, offset=bevel, segments=segments, affect="EDGES",
                                      profile=0.5, clamp_overlap=True)
                worn = set(out["faces"])
        bm.normal_update()
        bm.verts.index_update()
        limit = math.cos(math.radians(smooth))
        area = {f: f.calc_area() for f in bm.faces}
        verts = np.array([v.co[:] for v in bm.verts], dtype=np.float64)
        faces, normals, wear = [], [], []
        for f in bm.faces:
            if area[f] < 1e-9:
                continue
            corner = []
            for v in f.verts:
                n = Vector((0, 0, 0))
                for g in v.link_faces:
                    if g.normal.dot(f.normal) >= limit:
                        # Big flat faces dominate, so panels stay flat and only the bevels roll over.
                        n += g.normal * area[g]
                n = n.normalized() if n.length > 1e-12 else f.normal
                corner.append(n[:])
            faces.append([v.index for v in f.verts])
            normals.append(corner)
            wear.append(f in worn)
        bm.free()
        part = Part(self.node, self.mat, self.kind, verts, faces, normals, wear, Vector(grain).normalized(), nails)
        self.parts.append(part)
        return part

    # ---- solids -------------------------------------------------------------------------

    def box(self, lo, hi, *, bevel=0.012, segments=None, turn=None, **kw):
        """Axis box from corner lo to corner hi, optionally turned about its centre."""
        segments = segments or (2 if bevel > 0.015 else 1)
        lo, hi = Vector(lo), Vector(hi)
        size, centre = hi - lo, (hi + lo) / 2
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1)
        bmesh.ops.scale(bm, vec=size, verts=bm.verts)
        m = turn or Matrix.Identity(3)
        for v in bm.verts:
            v.co = m @ v.co + centre
        if "grain" not in kw:
            axis = Vector((0, 0, 0))
            axis[max(range(3), key=lambda i: size[i])] = 1
            kw["grain"] = m @ axis
        return self.finish(bm, bevel=min(bevel, min(size) * 0.42), segments=segments, **kw)

    def prism(self, outline, lo, hi, *, axis="x", holes=(), bevel=0.012, segments=None, warp=None, **kw):
        """Extrude a 2D outline. axis x: points are (z, y); axis y: (x, z); axis z: (x, y)."""
        segments = segments or (2 if bevel > 0.015 else 1)
        def at(p, d):
            a, b = p
            v = {"x": (d, b, a), "y": (a, d, b), "z": (a, b, d)}[axis]
            return Vector(warp(v) if warp else v)

        loops = [list(outline)] + [list(h) for h in holes]
        flat = [p for loop in loops for p in loop]
        tris = tessellate_polygon([[Vector((p[0], p[1], 0)) for p in loop] for loop in loops])
        bm = bmesh.new()
        low = [bm.verts.new(at(p, lo)) for p in flat]
        high = [bm.verts.new(at(p, hi)) for p in flat]
        for t in tris:
            for ring in (low, high):
                try:
                    bm.faces.new([ring[i] for i in t])
                except ValueError:
                    pass
        start = 0
        for loop in loops:
            n = len(loop)
            for i in range(n):
                a, b = start + i, start + (i + 1) % n
                bm.faces.new((low[a], low[b], high[b], high[a]))
            start += n
        bm.normal_update()
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(0.5), verts=bm.verts[:], edges=bm.edges[:])
        return self.finish(bm, bevel=bevel, segments=segments, **kw)

    def lathe(self, profile, *, centre=(0, 0, 0), axis=(1, 0, 0), sides=24, phase=0.0, **kw):
        """Revolve (offset along axis, radius) rows. Radius 0 ends close the shape."""
        centre, axis = Vector(centre), Vector(axis).normalized()
        u = axis.orthogonal().normalized()
        w = axis.cross(u)
        bm = bmesh.new()
        rings = []
        for off, r in profile:
            if r < 1e-6:
                rings.append([bm.verts.new(centre + axis * off)])
            else:
                rings.append([bm.verts.new(centre + axis * off + (u * math.cos(a) + w * math.sin(a)) * r)
                              for a in (phase + k * math.tau / sides for k in range(sides))])
        for a, b in zip(rings, rings[1:]):
            for k in range(sides):
                m = (k + 1) % sides
                quad = [a[k % len(a)], a[m % len(a)], b[m % len(b)], b[k % len(b)]]
                quad = list(dict.fromkeys(quad))
                if len(quad) > 2:
                    bm.faces.new(quad)
        kw.setdefault("smooth", 42.0)
        return self.finish(bm, **kw)

    def cylinder(self, a, b, r, *, sides=16, bevel=0.008, **kw):
        a, b = Vector(a), Vector(b)
        d = b - a
        kw.setdefault("grain", d)
        length = d.length
        return self.lathe([(0, 0), (0, r), (length, r), (length, 0)], centre=a, axis=d, sides=sides,
                          bevel=min(bevel, r * 0.4), **kw)

    def tube(self, points, radius, *, sides=8, closed=False, **kw):
        pts = [Vector(p) for p in points]
        n = len(pts)
        bm = bmesh.new()
        side = None
        rings = []
        for i, p in enumerate(pts):
            if closed:
                t = (pts[(i + 1) % n] - pts[i - 1]).normalized()
            else:
                t = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized()
            if side is None:
                side = t.orthogonal().normalized()
            else:
                side = (side - t * side.dot(t)).normalized()
            other = t.cross(side)
            rings.append([bm.verts.new(p + (side * math.cos(a) + other * math.sin(a)) * radius)
                          for a in (k * math.tau / sides for k in range(sides))])
        for i in range(n if closed else n - 1):
            a, b = rings[i], rings[(i + 1) % n]
            for k in range(sides):
                m = (k + 1) % sides
                bm.faces.new((a[k], a[m], b[m], b[k]))
        if not closed:
            bm.faces.new(rings[0][::-1])
            bm.faces.new(rings[-1])
        kw.setdefault("grain", pts[-1] - pts[0] if not closed else Vector((1, 0, 0)))
        return self.finish(bm, **kw)

    def quad(self, corners, outward, **kw):
        """A single sheet (glass)."""
        bm = bmesh.new()
        verts = [bm.verts.new(c) for c in corners]
        face = bm.faces.new(verts)
        face.normal_update()
        if face.normal.dot(Vector(outward)) < 0:
            face.normal_flip()
        return self.finish(bm, recalc=False, **kw)


# ---- outlines --------------------------------------------------------------------------

def rounded(points, radius, steps=3):
    """Round the corners of a convex or mildly concave 2D polygon."""
    out = []
    n = len(points)
    for i in range(n):
        p, a, b = Vector(points[i]), Vector(points[i - 1]), Vector(points[(i + 1) % n])
        u, v = (a - p).normalized(), (b - p).normalized()
        angle = math.acos(max(-1.0, min(1.0, u.dot(v))))
        if angle > math.radians(170) or radius <= 0:
            out.append((p.x, p.y))
            continue
        reach = min(radius / math.tan(angle / 2), (a - p).length * 0.45, (b - p).length * 0.45)
        s, e = p + u * reach, p + v * reach
        for k in range(steps + 1):
            t = k / steps
            q = s * (1 - t) ** 2 + p * 2 * t * (1 - t) + e * t ** 2
            out.append((q.x, q.y))
    return out


def rect(x0, y0, x1, y1, radius=0.0, steps=3):
    return rounded([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], radius, steps)


def grow(loop, d):
    """Offset a closed 2D polygon outward by d."""
    pts = [Vector(p) for p in loop]
    n = len(pts)
    area = sum(pts[i].x * pts[(i + 1) % n].y - pts[(i + 1) % n].x * pts[i].y for i in range(n))
    sign = 1.0 if area > 0 else -1.0
    out = []
    for i in range(n):
        e0, e1 = (pts[i] - pts[i - 1]).normalized(), (pts[(i + 1) % n] - pts[i]).normalized()
        n0, n1 = Vector((e0.y, -e0.x)) * sign, Vector((e1.y, -e1.x)) * sign
        m = (n0 + n1)
        m = m / max(1e-6, m.length_squared) * 2 if m.length > 1e-6 else n0
        q = pts[i] + m * d
        out.append((q.x, q.y))
    return out


def thicken(path, half):
    """A 2D polyline turned into a closed band outline."""
    pts = [Vector(p) for p in path]
    left, right = [], []
    for i, p in enumerate(pts):
        a, b = pts[max(i - 1, 0)], pts[min(i + 1, len(pts) - 1)]
        t = (b - a).normalized()
        n = Vector((-t.y, t.x))
        left.append(tuple(p + n * half))
        right.append(tuple(p - n * half))
    return left + right[::-1]
