"""Mesh building, baked shading and FBX export shared by every model in the world kit.

Units are metres, Z is up and a model's origin sits where it touches the ground.
Vertex colours are linear RGB with alpha 0.55 (matte, lit), the convention of Meadow/Alpine.
UV0 is in metres / TILE with U along the grain. UV1.x picks the surface-detail channel,
UV1.y is how strongly it shows.
"""

import math
import random
import zlib

import bmesh
import bpy
from mathutils import Matrix, Quaternion, Vector, noise
from mathutils.bvhtree import BVHTree

TILE = 2.0
ALPHA = 0.55
WOOD, STONE, METAL, FIBRE = 0, 1, 2, 3
UP = Vector((0, 0, 1))

# sRGB hex. Shared with the meadow generator and the Gorge Crossing level where a role matches.
PALETTE = {
    "rock": 0x928F90, "rock_dark": 0x6C707C, "rock_warm": 0xA49A8C, "strata": 0x7D6F68,
    "cliff": 0x72788A, "cliff_light": 0x9B9A9C, "ruin": 0xAAA08C, "ruin_dark": 0x827A6C,
    "turf": 0x6E9A2E, "turf_light": 0x9CBB3C, "moss": 0x5F7F2A, "soil": 0x6E4B33,
    "bark": 0x6A432C, "bark_dark": 0x4A2F22, "pine": 0x2F6B45, "pine_dark": 0x1D4A35,
    "pine_light": 0x6A9C3E, "leaf": 0x5D8F2C, "leaf_light": 0x93B437, "autumn": 0xD08A24,
    "fern": 0x4F8A2E, "grass": 0x769C30, "timber": 0x8A5A34, "timber_dark": 0x613C27,
    "plank": 0xB9854E, "end_grain": 0xC99A64, "pale": 0xD9AE76, "iron": 0x3F3B49,
    "steel": 0x767582, "rope": 0xC99A45, "red": 0xD8412A, "cream": 0xF4DDAA, "gold": 0xE9A91C,
    "teal": 0x1D6B80, "petal": 0xF1EBDD, "yellow": 0xF2C21E, "purple": 0x8A5FB0,
    "cap": 0xC4492F, "sack": 0xB39566, "glow": 0xFFD98A,
}


def linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def rgb(name_or_hex, shade=1.0):
    v = PALETTE[name_or_hex] if isinstance(name_or_hex, str) else name_or_hex
    return tuple(linear(((v >> s) & 255) / 255) * shade for s in (16, 8, 0))


def mix(a, b, t):
    t = max(0.0, min(1.0, t))
    return tuple(x + (y - x) * t for x, y in zip(a, b))


def mul(c, k):
    return (c[0] * k, c[1] * k, c[2] * k)


def stable_seed(*parts):
    return zlib.crc32(":".join(str(p) for p in parts).encode())


def rot(x=0.0, y=0.0, z=0.0):
    """Euler degrees to a 3x3 rotation."""
    return (Matrix.Rotation(math.radians(z), 3, "Z") @ Matrix.Rotation(math.radians(y), 3, "Y")
            @ Matrix.Rotation(math.radians(x), 3, "X"))


def align(a, b):
    """Rotation that turns direction a onto direction b."""
    return Vector(a).normalized().rotation_difference(Vector(b).normalized()).to_matrix()


class Node:
    """A rigid piece of a model. Extra nodes are moving parts with their own pivot."""

    def __init__(self, name, pivot):
        self.name, self.pivot = name, Vector(pivot)
        self.faces = []  # (corner positions, corner normals, corner colours, corner uvs, channel, strength, ao)


class Asset:
    def __init__(self, name, category, lod, *, dynamic=False, mass=None, grounded=True):
        self.name, self.category, self.lod = name, category, lod
        self.dynamic, self.mass, self.grounded = dynamic, mass, grounded
        self.nodes = [Node("Body", (0, 0, 0))]
        self.node = self.nodes[0]
        self.colliders = []  # (kind, node name, data)
        self._streams = {}

    def rng(self, key):
        """A random stream per key, so dropping detail at a lower LOD keeps the same shape."""
        if key not in self._streams:
            self._streams[key] = random.Random(stable_seed(self.name, key))
        return self._streams[key]

    def use(self, name="Body", pivot=(0, 0, 0)):
        for n in self.nodes:
            if n.name == name:
                self.node = n
                return n
        self.node = Node(name, pivot)
        self.nodes.append(self.node)
        return self.node

    # ---- raw faces ----------------------------------------------------------------------

    def face(self, pts, colour, channel=STONE, strength=0.6, normals=None, uvs=None, grain=None,
             ao=True):
        pts = [Vector(p) for p in pts]
        n = newell(pts)
        if n.length < 1e-10:
            return
        n.normalize()
        if normals is None:
            normals = [n] * len(pts)
        if isinstance(colour[0], (int, float)):
            colour = [colour] * len(pts)
        if uvs is None:
            uvs = box_uv(pts, n, grain)
        self.node.faces.append((pts, list(normals), list(colour), uvs, channel, strength, ao))

    def emit(self, bm, colour_fn, channel, strength, smooth=False, grain=None, ao=True,
             offset=(0, 0, 0), uv_shift=(0, 0)):
        """Copy a bmesh into the current node. colour_fn(position, normal, face) -> linear rgb."""
        bm.normal_update()
        off = Vector(offset)
        for f in bm.faces:
            pts = [v.co + off for v in f.verts]
            fn = f.normal.copy()
            if fn.length < 1e-8:
                continue
            if smooth:
                normals = [v.normal.copy() if v.normal.dot(fn) > 0.55 else fn for v in f.verts]
            else:
                normals = [fn] * len(pts)
            cols = [colour_fn(p, normals[i], f) for i, p in enumerate(pts)]
            uvs = [(u + uv_shift[0], v + uv_shift[1]) for u, v in box_uv(pts, fn, grain)]
            self.node.faces.append((pts, normals, cols, uvs, channel, strength, ao))

    # ---- solid primitives ---------------------------------------------------------------

    def box(self, centre, size, colour, *, turn=None, channel=WOOD, strength=0.75, bevel=None,
            jitter=0.0, grain=None, wear=1.22, end=None, key="box", shade=0.08, cuts=0.6, mossy=False):
        """A chamfered, slightly irregular block. Chamfers are lighter, as if worn."""
        r = self.rng(key)
        turn = turn or Matrix.Identity(3)
        sx, sy, sz = size
        tone = 1 + r.uniform(-shade, shade)
        shift = (r.random(), r.random())
        seed = r.randrange(1 << 30)
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1)
        bmesh.ops.scale(bm, vec=(sx, sy, sz), verts=bm.verts)
        corner = random.Random(seed)
        if jitter:
            for v in bm.verts:
                v.co += Vector([corner.uniform(-jitter, jitter) for _ in range(3)])
        if self.lod == 0 and cuts:
            longest = max(range(3), key=lambda i: size[i])
            count = int(size[longest] / cuts)
            if count:
                edges = [e for e in bm.edges
                         if abs((e.verts[0].co - e.verts[1].co)[longest]) > size[longest] * 0.5]
                bmesh.ops.subdivide_edges(bm, edges=edges, cuts=count, use_grid_fill=True)
        width = min(size) * 0.09 if bevel is None else bevel
        width = min(width, min(size) * 0.3)
        worn = set()
        if self.lod == 0 and width > 0.004:
            bm.normal_update()
            sharp = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > 0.5]
            out = bmesh.ops.bevel(bm, geom=sharp, offset=width, segments=1, affect="EDGES",
                                  profile=0.5, clamp_overlap=True)
            worn = set(out["faces"])
        base = rgb(colour, tone) if isinstance(colour, (str, int)) else mul(colour, tone)
        ends = None if end is None else rgb(end, tone)
        axis = Vector((0, 0, 0))
        axis[max(range(3), key=lambda i: size[i])] = 1
        local_grain = Vector(grain) if grain else axis
        bm.normal_update()
        faces = []
        for f in bm.faces:
            c = base
            if f in worn:
                c = mul(base, wear)
            elif ends is not None and abs(f.normal.dot(local_grain)) > 0.8:
                c = ends
            facing = (turn @ f.normal).z
            if mossy and facing > 0.35:
                patch = noise.noise((Vector(centre) + turn @ f.calc_center_median()) * 2.7)
                if patch > -0.12:
                    c = mix(c, rgb("turf" if patch > 0.2 else "moss"), 0.95 if facing > 0.75 else 0.7)
            faces.append(c)
        colours = dict(zip(bm.faces, faces))
        centre = Vector(centre)
        bmesh.ops.transform(bm, matrix=Matrix.Translation(centre) @ turn.to_4x4(), verts=bm.verts)
        self.emit(bm, lambda p, n, f: colours[f], channel, strength,
                  grain=turn @ local_grain, uv_shift=shift)
        bm.free()

    def beam(self, a, b, width, height, colour, *, roll=0.0, key="beam", **kw):
        """A squared timber from a to b."""
        a, b = Vector(a), Vector(b)
        along = b - a
        turn = align((0, 0, 1), along) @ rot(z=roll)
        self.box((a + b) / 2, (width, height, along.length), colour, turn=turn, key=key,
                 grain=(0, 0, 1), **kw)

    def tube(self, points, radii, colour, *, sides=10, channel=FIBRE, strength=0.6, caps=True,
             smooth=True, key="tube", shade=0.0, end=None, lumpy=0.0, ao=True, closed=False):
        """A round sweep along points. radii is one number or one per point."""
        pts = [Vector(p) for p in points]
        if isinstance(radii, (int, float)):
            radii = [radii] * len(pts)
        if self.lod:
            sides = min(sides, max(3 if max(radii) < 0.1 else 6, sides // (2 if self.lod == 1 else 3)))
            step = 2 if self.lod == 1 else 4
            if len(pts) > 3:
                keep = list(range(0, len(pts) - 1, step)) + [len(pts) - 1]
                if closed:
                    keep = list(range(0, len(pts), step))
                pts = [pts[i] for i in keep]
                radii = [radii[i] for i in keep]
        r = self.rng(key)
        tone = 1 + r.uniform(-shade, shade)
        seed = Vector((r.uniform(0, 50), r.uniform(0, 50), r.uniform(0, 50)))
        frames, side = [], None
        n = len(pts)
        for i, p in enumerate(pts):
            if closed:
                t = (pts[(i + 1) % n] - pts[i - 1]).normalized()
            else:
                t = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized()
            if side is None:
                side = t.orthogonal().normalized()
            else:
                side = (side - t * side.dot(t)).normalized()
            frames.append((side.copy(), t.cross(side).normalized()))
        rings = []
        for i, p in enumerate(pts):
            u, v = frames[i]
            ring = []
            for k in range(sides):
                a = k * math.tau / sides
                d = u * math.cos(a) + v * math.sin(a)
                k2 = 1 + (noise.noise(p * 2.3 + d * 1.7 + seed) * lumpy if lumpy else 0)
                ring.append((p + d * radii[i] * k2, d))
            rings.append(ring)
        base = (lambda i: mul(colour(i / max(1, n - 1)), tone)) if callable(colour) else (
            lambda i: rgb(colour, tone))
        length = 0.0
        around = math.tau * max(radii) / TILE
        for i in range(n if closed else n - 1):
            j = (i + 1) % n
            nxt = length + (pts[j] - pts[i]).length / TILE
            for k in range(sides):
                m = (k + 1) % sides
                quad = [rings[i][k], rings[i][m], rings[j][m], rings[j][k]]
                v0, v1 = k / sides * around, (k + 1) / sides * around
                uvs = [(length, v0), (length, v1), (nxt, v1), (nxt, v0)]
                normals = [q[1] for q in quad] if smooth else None
                cols = [base(i), base(i), base(j), base(j)]
                self.face([q[0] for q in quad], cols, channel, strength, normals, uvs, ao=ao)
            length = nxt
        if caps and not closed:
            for i, flip in ((0, True), (n - 1, False)):
                if radii[i] < 1e-4:
                    continue
                ring = [q[0] for q in rings[i]]
                if flip:
                    ring.reverse()
                c = rgb(end, tone) if end else base(i)
                self.face(ring, c, channel, strength, ao=ao)

    def lathe(self, profile, *, centre=(0, 0, 0), turn=None, sides=20, channel=STONE,
              strength=0.6, smooth=True, key="lathe", colour_at=None):
        """Revolve (radius, height, colour) rows about the local Z axis."""
        if self.lod:
            sides = min(sides, max(6, sides // (2 if self.lod == 1 else 3)))
        turn = turn or Matrix.Identity(3)
        centre = Vector(centre)

        def at(r, z, k):
            a = k * math.tau / sides
            return centre + turn @ Vector((math.cos(a) * r, math.sin(a) * r, z))

        for i in range(len(profile) - 1):
            (r0, z0, c0), (r1, z1, c1) = profile[i], profile[i + 1]
            slope = Vector((z1 - z0, r0 - r1)).normalized()
            for k in range(sides):
                ks = [k, k + 1, k + 1, k]
                rows = [(r0, z0), (r0, z0), (r1, z1), (r1, z1)]
                pts = [at(r, z, kk) for (r, z), kk in zip(rows, ks)]
                if colour_at:
                    cols = [rgb(colour_at((k + 0.5) / sides, (z0 + z1) / 2, c0))] * 4
                else:
                    cols = [rgb(c0), rgb(c0), rgb(c1), rgb(c1)]
                normals = None
                if smooth:
                    normals = []
                    for kk in ks:
                        a = kk * math.tau / sides
                        normals.append(turn @ Vector((math.cos(a) * slope.x, math.sin(a) * slope.x,
                                                      slope.y)))
                if r0 < 1e-5:
                    pts, cols = pts[1:], cols[1:]
                    normals = normals[1:] if normals else None
                elif r1 < 1e-5:
                    pts, cols = pts[:3], cols[:3]
                    normals = normals[:3] if normals else None
                grain = turn @ Vector((0, 0, 1))
                self.face(pts, cols, channel, strength, normals, grain=grain)

    def ball(self, centre, radius, colour, *, scale=(1, 1, 1), sides=16, rows=10, **kw):
        if self.lod == 2:
            rows = min(rows, max(4, rows // 3))
        elif self.lod == 1:
            rows = min(rows, max(4, rows // 2))
        profile = []
        for i in range(rows + 1):
            a = math.pi * i / rows - math.pi / 2
            profile.append((max(0.0, math.cos(a)) * radius if 0 < i < rows else 0.0,
                            math.sin(a) * radius, colour))
        turn = kw.pop("turn", Matrix.Identity(3)) @ Matrix.Diagonal(Vector(scale))
        self.lathe(profile, centre=centre, turn=turn, sides=sides, **kw)

    def rock(self, centre, size, *, colour="rock", moss=0.0, turf=False, strata=0.0, turn=None,
             key="rock", cube=False, cuts=None, facets=14, rough=0.16, flat_top=None,
             flat_base=None):
        """A faceted boulder or cliff block: noise, then planar fractures, then moss and wear.

        size is the half extent. moss is the share of up-facing surface that greens over.
        """
        r = self.rng(key)
        seed = Vector((r.uniform(0, 90), r.uniform(0, 90), r.uniform(0, 90)))
        tone = 1 + r.uniform(-0.08, 0.08)
        planes = []
        for i in range(facets):
            n = Vector((r.gauss(0, 1), r.gauss(0, 1), r.gauss(0, 1))).normalized()
            if cube and i % 2 == 0:
                n = Vector((r.gauss(0, 1), r.gauss(0, 1), r.gauss(0, 0.15))).normalized()
            planes.append((n, r.uniform(0.68, 0.93) * (1.22 if cube else 1.0)))
        bm = bmesh.new()
        if cube:
            bmesh.ops.create_cube(bm, size=2)
            grid = (cuts if cuts is not None else 11, 5, 2)[self.lod]
            bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=grid, use_grid_fill=True)
            for v in bm.verts:
                v.co = v.co.lerp(v.co.normalized() * 1.35, 0.22)
        else:
            small = max(size) < 0.35
            bmesh.ops.create_icosphere(bm, subdivisions=(4, 3, 2)[self.lod] - small, radius=1)
        size = Vector(size)
        turn = turn or Matrix.Identity(3)
        for v in bm.verts:
            p = v.co.copy()
            d = p.normalized()
            p *= 1 + rough * 1.6 * noise.noise(d * 1.3 + seed) + rough * 0.6 * noise.noise(d * 3.1 + seed)
            for n, dist in planes:
                over = p.dot(n) - dist
                if over > 0:
                    p -= n * over * 0.96
            p += d * rough * 0.18 * noise.noise(p * 5.0 + seed)
            p = Vector((p.x * size.x, p.y * size.y, p.z * size.z))
            if flat_top is not None and p.z > flat_top:
                p.z = flat_top + (p.z - flat_top) * 0.08
            if flat_base is not None and p.z < -flat_base:
                p.z = -flat_base
            v.co = turn @ p
        centre = Vector(centre)
        bm.normal_update()
        edge = {}
        for v in bm.verts:
            if v.link_edges:
                avg = sum((e.other_vert(v).co - v.co for e in v.link_edges), Vector()) / len(v.link_edges)
                length = sum(e.calc_length() for e in v.link_edges) / len(v.link_edges)
                edge[v.co.to_tuple(4)] = -avg.dot(v.normal) / max(length, 1e-5)
        base = rgb(colour, tone)
        band = rgb("strata", tone)
        green, green_light, soil = rgb("turf" if turf else "moss"), rgb("turf_light"), rgb("soil")
        top = max(v.co.z for v in bm.verts)

        def paint(p, n, f):
            world = p
            local = p - centre
            mid = f.calc_center_median()
            c = base
            if strata:
                wave = noise.noise(Vector((world.x * 0.12, world.y * 0.12, world.z * 1.6)) + seed)
                c = mix(c, band, max(0.0, wave) * 2.2 * strata)
                c = mul(c, 1 + 0.10 * math.sin(world.z * 4.3 + noise.noise(world * 0.6) * 3))
            c = mul(c, 1 + 0.13 * noise.noise(world * 1.9 + seed))
            convex = edge.get(local.to_tuple(4), 0.0)
            c = mul(c, 1 + max(-0.18, min(0.34, convex * 0.9)))
            patch = noise.noise(mid * 0.9 + seed) * 0.5 + noise.noise(mid * 3.0 + seed) * 0.25
            if turf and (n.z > 0.62 or (n.z > 0.25 and local.z > top - 0.22 + patch * 0.3)):
                g = mix(green, green_light, 0.5 + 1.6 * noise.noise(world * 0.35 + seed))
                return mul(g, 1 + 0.12 * noise.noise(world * 3.0))
            if turf and local.z > top - 0.55 + patch * 0.4 and n.z > -0.2:
                return soil
            if moss and n.z + patch * 0.9 > 1.02 - moss * 0.75:
                return mix(green, green_light, noise.noise(world * 2.2 + seed) + 0.3)
            return c

        bmesh.ops.translate(bm, vec=centre, verts=bm.verts)
        self.emit(bm, paint, STONE, 0.85, uv_shift=(r.random(), r.random()))
        bm.free()

    # ---- colliders ----------------------------------------------------------------------

    def col_box(self, centre, size, turn=None):
        self.colliders.append(("Box", self.node.name, (Vector(centre), Vector(size),
                                                       turn or Matrix.Identity(3))))

    def col_sphere(self, centre, radius):
        self.colliders.append(("Sphere", self.node.name, (Vector(centre), radius)))

    def col_capsule(self, a, b, radius):
        self.colliders.append(("Capsule", self.node.name, (Vector(a), Vector(b), radius)))

    def col_hull(self, points):
        self.colliders.append(("Hull", self.node.name, [Vector(p) for p in points]))

    def col_cylinder(self, centre, radius, depth, turn=None, sides=12):
        turn = turn or Matrix.Identity(3)
        pts = []
        for z in (-depth / 2, depth / 2):
            for k in range(sides):
                a = k * math.tau / sides
                pts.append(Vector(centre) + turn @ Vector((math.cos(a) * radius,
                                                            math.sin(a) * radius, z)))
        self.col_hull(pts)

    def col_mesh(self):
        """Use the lowest LOD as a non-convex collider. Static scenery only."""
        self.colliders.append(("Mesh", self.node.name, None))


def newell(pts):
    n = Vector((0, 0, 0))
    for i, p in enumerate(pts):
        q = pts[(i + 1) % len(pts)]
        n.x += (p.y - q.y) * (p.z + q.z)
        n.y += (p.z - q.z) * (p.x + q.x)
        n.z += (p.x - q.x) * (p.y + q.y)
    return n


def box_uv(pts, n, grain=None):
    g = Vector(grain) if grain is not None else None
    if g is not None:
        g = g - n * g.dot(n)
    if g is None or g.length < 0.2:
        ref = Vector((1, 0, 0)) if abs(n.x) < 0.8 else Vector((0, 1, 0))
        g = ref - n * ref.dot(n)
    g.normalize()
    h = n.cross(g)
    return [(p.dot(g) / TILE, p.dot(h) / TILE) for p in pts]


# ---- ambient occlusion -----------------------------------------------------------------

def hemisphere(count):
    out = []
    golden = math.pi * (3 - math.sqrt(5))
    for i in range(count):
        z = math.sqrt(1 - (i + 0.5) / count)  # cosine weighted
        s = math.sqrt(1 - z * z)
        out.append(Vector((math.cos(i * golden) * s, math.sin(i * golden) * s, z)))
    return out


RAYS = hemisphere(28)


def occluders(asset):
    verts, polys = [], []
    for node in asset.nodes:
        for pts, *_ in node.faces:
            start = len(verts)
            verts.extend(pts)
            polys.append(list(range(start, start + len(pts))))
    if asset.grounded and not asset.dynamic:
        start = len(verts)
        verts.extend(Vector(p) for p in ((-60, -60, -0.01), (60, -60, -0.01), (60, 60, -0.01), (-60, 60, -0.01)))
        polys.append([start, start + 1, start + 2, start + 3])
    return BVHTree.FromPolygons(verts, polys)


def bake_ao(asset, tree, reach=1.4, amount=0.62):
    cache = {}
    for node in asset.nodes:
        baked = []
        for pts, normals, cols, uvs, channel, strength, ao in node.faces:
            if not ao:
                baked.append((pts, normals, cols, uvs, channel, strength, ao))
                continue
            mid = sum(pts, Vector()) / len(pts)
            out = []
            for p, n, c in zip(pts, normals, cols):
                key = (p.to_tuple(3), n.to_tuple(2))
                k = cache.get(key)
                if k is None:
                    basis = UP.rotation_difference(n).to_matrix()
                    start = p.lerp(mid, 0.02) + n * 0.012
                    blocked = 0.0
                    for d in RAYS:
                        hit = tree.ray_cast(start, basis @ d, reach)
                        if hit[0] is not None:
                            blocked += 1 - 0.6 * hit[3] / reach
                    k = cache[key] = 1 - amount * blocked / len(RAYS)
                # Shadowed creases drift cool, matching the meadow's cool shadows.
                out.append((c[0] * k ** 1.12, c[1] * k ** 1.04, c[2] * k ** 0.92))
            baked.append((pts, normals, out, uvs, channel, strength, ao))
        node.faces = baked


# ---- export ----------------------------------------------------------------------------
# The FBX must hold plain Y-up numbers with unrotated nodes, so Unity shows identity transforms.
# Everything under the root is therefore written already converted to (x, z, -y), and the root
# carries the opposite quarter turn, which the exporter's axis conversion cancels. (Blender's own
# bake_space_transform option misplaces parts nested under a child, which moving parts are.)
Y_UP = Matrix(((1, 0, 0), (0, 0, 1), (0, -1, 0)))


def up(v):
    return Vector((v[0], v[2], -v[1]))


def up_matrix(m):
    c = Y_UP.to_4x4()
    return c @ m @ c.inverted()

def material():
    m = bpy.data.materials.get("WorldKit")
    if m is None:
        m = bpy.data.materials.new("WorldKit")
        m.use_nodes = True
        tree = m.node_tree
        attr = tree.nodes.new("ShaderNodeAttribute")
        attr.attribute_name = "Col"
        bsdf = tree.nodes.get("Principled BSDF")
        bsdf.inputs["Roughness"].default_value = 0.85
        tree.links.new(attr.outputs["Color"], bsdf.inputs["Base Color"])
    return m


def mesh_object(name, faces, origin, parent):
    """Weld identical corners so the FBX stays small, then write colours, UVs and normals."""
    index, verts, polys = {}, [], []
    for pts, *_ in faces:
        poly = []
        for p in pts:
            key = up(p - origin).to_tuple(4)
            i = index.get(key)
            if i is None:
                i = index[key] = len(verts)
                verts.append(key)
            poly.append(i)
        polys.append(poly)
    keep, seen = [], set()
    for j, poly in enumerate(polys):
        # Degenerate and coincident faces would be thrown away on import.
        if len(set(poly)) == len(poly) and frozenset(poly) not in seen:
            seen.add(frozenset(poly))
            keep.append(j)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], [polys[j] for j in keep])
    mesh.materials.append(material())
    colour = mesh.color_attributes.new("Col", "FLOAT_COLOR", "CORNER")
    uv0 = mesh.uv_layers.new(name="UVMap")
    uv1 = mesh.uv_layers.new(name="Surface")
    cols, a, b, normals = [], [], [], []
    for j in keep:
        pts, ns, cs, uvs, channel, strength, _ = faces[j]
        for n, c, uv in zip(ns, cs, uvs):
            cols.extend((min(c[0], 1), min(c[1], 1), min(c[2], 1), ALPHA))
            a.extend(uv)
            b.extend((channel, strength))
            normals.append(up(n))
    colour.data.foreach_set("color", cols)
    mesh.uv_layers["UVMap"].data.foreach_set("uv", a)
    mesh.uv_layers["Surface"].data.foreach_set("uv", b)
    del uv0, uv1
    mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
    mesh.normals_split_custom_set(normals)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.parent = parent
    return obj


def plain_object(name, verts, faces, parent, matrix):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([tuple(up(v)) for v in verts], [], faces)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.parent = parent
    obj.matrix_local = up_matrix(matrix)
    return obj


CUBE_FACES = [[0, 2, 3, 1], [4, 5, 7, 6], [0, 1, 5, 4], [2, 6, 7, 3], [0, 4, 6, 2], [1, 3, 7, 5]]


def cube_verts(size):
    return [Vector((((i & 1) - 0.5) * size.x, (((i >> 1) & 1) - 0.5) * size.y,
                    (((i >> 2) & 1) - 0.5) * size.z)) for i in range(8)]


def hull_mesh(points):
    bm = bmesh.new()
    for p in points:
        bm.verts.new(p)
    bm.verts.ensure_lookup_table()
    out = bmesh.ops.convex_hull(bm, input=bm.verts[:])
    drop = [v for v in out.get("geom_interior", []) if isinstance(v, bmesh.types.BMVert)]
    if drop:
        bmesh.ops.delete(bm, geom=list(set(drop)), context="VERTS")
    bm.verts.index_update()
    verts = [v.co.copy() for v in bm.verts]
    faces = [[v.index for v in f.verts] for f in bm.faces]
    bm.free()
    return verts, faces


def export(lods, path):
    """Write the three LOD builds of one model, plus its colliders, as one FBX."""
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)
    first = lods[0]
    name = first.name

    def empty(label, parent, location):
        obj = bpy.data.objects.new(label, None)
        bpy.context.scene.collection.objects.link(obj)
        obj.parent = parent
        obj.location = location if parent is None else up(location)
        return obj

    root = empty(name, None, (0, 0, 0))
    root.rotation_euler = (math.radians(90), 0, 0)
    holders, tris = {}, [0, 0, 0]
    for node in first.nodes:
        holders[node.name] = root if node.name == "Body" else empty(node.name, root, node.pivot)
    for level, asset in enumerate(lods):
        for node in asset.nodes:
            if not node.faces:
                continue
            label = f"{name}_{node.name}_LOD{level}"
            obj = mesh_object(label, node.faces, node.pivot, holders[node.name])
            tris[level] += sum(len(p.vertices) - 2 for p in obj.data.polygons)
    count = 0
    for kind, node_name, data in first.colliders:
        count += 1
        label = f"COL_{kind}_{node_name}_{count:02d}"
        parent = holders[node_name]
        pivot = next(n.pivot for n in first.nodes if n.name == node_name)
        if kind == "Box":
            centre, size, turn = data
            plain_object(label, cube_verts(size), CUBE_FACES, parent,
                         Matrix.Translation(centre - pivot) @ turn.to_4x4())
        elif kind == "Sphere":
            centre, radius = data
            v = cube_verts(Vector((radius * 2,) * 3))
            plain_object(label, v, CUBE_FACES, parent, Matrix.Translation(centre - pivot))
        elif kind == "Capsule":
            a, b, radius = data
            along = b - a
            size = Vector((radius * 2, radius * 2, along.length + radius * 2))
            plain_object(label, cube_verts(size), CUBE_FACES, parent,
                         Matrix.Translation((a + b) / 2 - pivot) @ align((0, 0, 1), along).to_4x4())
        elif kind == "Hull":
            verts, faces = hull_mesh([p - pivot for p in data])
            plain_object(label, verts, faces, parent, Matrix.Identity(4))
        else:
            low = next(n for n in lods[2].nodes if n.name == node_name)
            verts, faces = [], []
            for pts, *_ in low.faces:
                start = len(verts)
                verts.extend(p - pivot for p in pts)
                faces.append(list(range(start, start + len(pts))))
            plain_object(label, verts, faces, parent, Matrix.Identity(4))
    bpy.context.view_layer.update()
    lo, hi = Vector((1e9,) * 3), Vector((-1e9,) * 3)
    for node in first.nodes:
        for pts, *_ in node.faces:
            for p in pts:
                for i in range(3):
                    lo[i], hi[i] = min(lo[i], p[i]), max(hi[i], p[i])
    bpy.ops.export_scene.fbx(
        filepath=str(path), object_types={"EMPTY", "MESH"}, axis_forward="-Z", axis_up="Y",
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        colors_type="LINEAR", mesh_smooth_type="OFF", use_tspace=False, add_leaf_bones=False,
        bake_anim=False, path_mode="STRIP")
    return {
        "name": name, "category": first.category, "dynamic": first.dynamic,
        "mass": first.mass or 0, "triangles": tris, "colliders": count,
        "size": [round(hi[i] - lo[i], 2) for i in (0, 1, 2)],
        "movingParts": [{"name": n.name, "pivot": [round(v, 3) for v in n.pivot]} for n in first.nodes[1:]],
    }
