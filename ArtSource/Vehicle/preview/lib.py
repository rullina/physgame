"""Cycles helpers for the preview pictures, adapted from the project's winter-look renderer. Metres, z up."""
import math
import random
import sys

sys.dont_write_bytecode = True
import bpy
import numpy as np
from mathutils import Vector

VIEW = "AgX"
FOG = dict(density=0.0, colour=(0.5, 0.6, 0.7), base=0.0, falloff=0.0)


def srgb(h):
    c = [((h >> s) & 255) / 255 for s in (16, 8, 0)]
    return tuple((v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4) for v in c)


def reset(fog=None):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    FOG.update(dict(density=0.0, colour=(0.5, 0.6, 0.7), base=0.0, falloff=0.0))
    if fog:
        FOG.update(fog)


# ---------------------------------------------------------------- materials
def material(name, colour, rough=.8, metal=0.0, mottle=None, mottle_scale=.6, bump=0.0, bump_scale=8.0,
             streaks=0.0, emit=None, emit_strength=0.0, alpha=1.0, panels=None, custom=None, fog=True):
    """Principled surface with optional colour mottling, vertical water stains, formwork panels and distance haze."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    N, L = nt.nodes, nt.links.new
    bsdf = N["Principled BSDF"]
    out = N["Material Output"]
    bsdf.inputs["Base Color"].default_value = (*colour, 1)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    bsdf.inputs["Alpha"].default_value = alpha
    if emit:
        bsdf.inputs["Emission Color"].default_value = (*emit, 1)
        bsdf.inputs["Emission Strength"].default_value = emit_strength
    geo = N.new("ShaderNodeNewGeometry")

    def noise(scale, detail=8.0, rough_=.6, vec=None, stretch=None):
        n = N.new("ShaderNodeTexNoise")
        n.inputs["Scale"].default_value = scale
        n.inputs["Detail"].default_value = detail
        n.inputs["Roughness"].default_value = rough_
        src = geo.outputs["Position"]
        if stretch:
            mp = N.new("ShaderNodeVectorMath")
            mp.operation = "MULTIPLY"
            L(src, mp.inputs[0])
            mp.inputs[1].default_value = stretch
            src = mp.outputs[0]
        L(src, n.inputs["Vector"])
        return n.outputs["Fac"]

    def ramp(src, lo, hi):
        r = N.new("ShaderNodeMapRange")
        r.interpolation_type = "SMOOTHSTEP"
        r.inputs["From Min"].default_value, r.inputs["From Max"].default_value = lo, hi
        L(src, r.inputs["Value"])
        return r.outputs["Result"]

    def mix(a, b, fac):
        x = N.new("ShaderNodeMix")
        x.data_type = "RGBA"
        if isinstance(a, tuple):
            x.inputs[6].default_value = (*a, 1)
        else:
            L(a, x.inputs[6])
        if isinstance(b, tuple):
            x.inputs[7].default_value = (*b, 1)
        else:
            L(b, x.inputs[7])
        if isinstance(fac, float):
            x.inputs[0].default_value = fac
        else:
            L(fac, x.inputs[0])
        return x.outputs[2]

    col = colour
    if mottle:
        col = mix(col, mottle, ramp(noise(mottle_scale), .38, .66))
        col = mix(col, tuple(v * .72 for v in colour), ramp(noise(mottle_scale * 6.3), .5, .72))
    if streaks:
        s = ramp(noise(1.0, 6.0, .65, stretch=(.55, .55, .035)), .5, .7)
        k = N.new("ShaderNodeMath")
        k.operation = "MULTIPLY"
        L(s, k.inputs[0])
        k.inputs[1].default_value = streaks
        col = mix(col, tuple(v * .28 for v in colour), k.outputs[0])
    if panels:
        pw, ph, depth = panels
        sep = N.new("ShaderNodeSeparateXYZ")
        L(geo.outputs["Position"], sep.inputs[0])

        def seam(a, size):
            d = N.new("ShaderNodeMath")
            d.operation = "DIVIDE"
            L(a, d.inputs[0])
            d.inputs[1].default_value = size
            f = N.new("ShaderNodeMath")
            f.operation = "FRACT"
            L(d.outputs[0], f.inputs[0])
            return ramp(f.outputs[0], 0.0, depth / size)

        sx = N.new("ShaderNodeMath")
        sx.operation = "ADD"
        L(sep.outputs["X"], sx.inputs[0])
        L(sep.outputs["Y"], sx.inputs[1])
        a, b = seam(sx.outputs[0], pw), seam(sep.outputs["Z"], ph)
        both = N.new("ShaderNodeMath")
        both.operation = "MULTIPLY"
        L(a, both.inputs[0])
        L(b, both.inputs[1])
        col = mix(tuple(v * .45 for v in colour), col, both.outputs[0])
    if custom:
        col = custom(N, L, geo, col, noise, ramp, mix)
    if not isinstance(col, tuple):
        L(col, bsdf.inputs["Base Color"])
    if bump:
        b = N.new("ShaderNodeBump")
        b.inputs["Strength"].default_value = bump
        b.inputs["Distance"].default_value = .12
        L(noise(bump_scale, 10.0, .65), b.inputs["Height"])
        L(b.outputs["Normal"], bsdf.inputs["Normal"])
    if fog and FOG["density"]:
        lp = N.new("ShaderNodeLightPath")

        def op(kind, a, b=None):
            n = N.new("ShaderNodeMath")
            n.operation = kind
            for i, v in enumerate((a, b)):
                if v is None:
                    continue
                if isinstance(v, (int, float)):
                    n.inputs[i].default_value = v
                else:
                    L(v, n.inputs[i])
            return n.outputs[0]

        d = op("MULTIPLY", lp.outputs["Ray Length"], -FOG["density"])
        if FOG["falloff"]:
            sep = N.new("ShaderNodeSeparateXYZ")
            L(geo.outputs["Position"], sep.inputs[0])
            height = op("MAXIMUM", op("SUBTRACT", sep.outputs["Z"], FOG["base"]), 0.0)
            d = op("MULTIPLY", d, op("ADD", op("POWER", 2.718, op("MULTIPLY", height, -FOG["falloff"])), .18))
        f = op("MULTIPLY", op("SUBTRACT", 1.0, op("POWER", 2.718, d)), lp.outputs["Is Camera Ray"])
        em = N.new("ShaderNodeEmission")
        em.inputs["Color"].default_value = (*FOG["colour"], 1)
        ms = N.new("ShaderNodeMixShader")
        L(f, ms.inputs[0])
        L(bsdf.outputs[0], ms.inputs[1])
        L(em.outputs[0], ms.inputs[2])
        L(ms.outputs[0], out.inputs["Surface"])
    return m


def ghost(name, colour, alpha):
    """A faint copy: the in-world 'replay' image."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    N, L = nt.nodes, nt.links.new
    N.remove(N["Principled BSDF"])
    t, e, ms = N.new("ShaderNodeBsdfTransparent"), N.new("ShaderNodeEmission"), N.new("ShaderNodeMixShader")
    e.inputs["Color"].default_value = (*colour, 1)
    ms.inputs[0].default_value = alpha
    L(t.outputs[0], ms.inputs[1])
    L(e.outputs[0], ms.inputs[2])
    L(ms.outputs[0], N["Material Output"].inputs["Surface"])
    return m


# ---------------------------------------------------------------- geometry
def mesh(name, verts, faces, mat, smooth=False, shadow=True):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(map(float, v)) for v in verts], [], faces)
    me.update()
    if smooth:
        for p in me.polygons:
            p.use_smooth = True
    me.materials.append(mat)
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    if not shadow:
        o.visible_shadow = False
    return o


def box(c, size, mat, yaw=0.0, pitch=0.0, roll=0.0, bevel=.03, shadow=True):
    sx, sy, sz = (s / 2 for s in size)
    v = [(x, y, z) for x in (-sx, sx) for y in (-sy, sy) for z in (-sz, sz)]
    f = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    o = mesh("box", v, f, mat, shadow=shadow)
    o.location = c
    o.rotation_euler = (math.radians(roll), math.radians(pitch), math.radians(yaw))
    if bevel:
        b = o.modifiers.new("b", "BEVEL")
        b.width, b.segments = bevel, 2
    return o


def cyl(a, b, r, mat, sides=20, r2=None, caps=True, shadow=True):
    a, b = Vector(a), Vector(b)
    d = b - a
    d.normalize()
    u = d.orthogonal().normalized()
    w = d.cross(u)
    r2 = r if r2 is None else r2
    verts, faces = [], []
    for p, rad in ((a, r), (b, r2)):
        for i in range(sides):
            t = i * math.tau / sides
            verts.append(p + (u * math.cos(t) + w * math.sin(t)) * rad)
    for i in range(sides):
        j = (i + 1) % sides
        faces.append((i, j, sides + j, sides + i))
    if caps:
        faces.append(tuple(range(sides - 1, -1, -1)))
        faces.append(tuple(range(sides, 2 * sides)))
    o = mesh("cyl", verts, faces, mat, shadow=shadow)
    for p in o.data.polygons:
        p.use_smooth = len(p.vertices) == 4
    return o


def path(points, r, mat, sides=8, shadow=False):
    for a, b in zip(points, points[1:]):
        cyl(a, b, r, mat, sides, caps=False, shadow=shadow)


def sphere(c, r, mat, sub=4, shadow=True, scale=(1, 1, 1)):
    import bmesh
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
    me = bpy.data.meshes.new("s")
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = True
    me.materials.append(mat)
    o = bpy.data.objects.new("s", me)
    o.location, o.scale = c, scale
    bpy.context.scene.collection.objects.link(o)
    if not shadow:
        o.visible_shadow = False
    return o


def vnoise(x, y, seed=0):
    xi, yi = np.floor(x).astype(np.int64), np.floor(y).astype(np.int64)
    fx, fy = x - xi, y - yi

    def h(i, j):
        n = (i * 374761393 + j * 668265263 + seed * 2246822519) & 0x7FFFFFFF
        n = ((n ^ (n >> 13)) * 1274126177) & 0x7FFFFFFF
        return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0

    u, v = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    return (h(xi, yi) * (1 - u) + h(xi + 1, yi) * u) * (1 - v) + (h(xi, yi + 1) * (1 - u) + h(xi + 1, yi + 1) * u) * v


def ridged(x, y, octaves=6, seed=0):
    out, amp, f = 0, 1.0, 1.0
    for o in range(octaves):
        n = 1 - np.abs(2 * vnoise(x * f, y * f, seed + o) - 1)
        out = out + n * n * amp
        amp *= .5
        f *= 2.07
    return out / 1.9


def terrain(x0, x1, y0, y1, nx, ny, height, mat, smooth=False):
    xs, ys = np.linspace(x0, x1, nx), np.linspace(y0, y1, ny)
    X, Y = np.meshgrid(xs, ys)
    Z = height(X, Y)
    verts = np.stack((X, Y, Z), -1).reshape(-1, 3)
    faces = [(j * nx + i, j * nx + i + 1, (j + 1) * nx + i + 1, (j + 1) * nx + i) for j in range(ny - 1) for i in range(nx - 1)]
    return mesh("terrain", verts, faces, mat, smooth)


# ---------------------------------------------------------------- light, sky, camera
def sun(direction, strength, colour=(1, .95, .9), angle=.5):
    l = bpy.data.lights.new("sun", "SUN")
    l.energy, l.color, l.angle = strength, colour, math.radians(angle)
    o = bpy.data.objects.new("sun", l)
    bpy.context.scene.collection.objects.link(o)
    o.rotation_euler = Vector(direction).normalized().to_track_quat("Z", "Y").to_euler()
    return o


def area(c, target, size, strength, colour=(1, 1, 1)):
    l = bpy.data.lights.new("area", "AREA")
    l.energy, l.color, l.size = strength, colour, size
    o = bpy.data.objects.new("area", l)
    bpy.context.scene.collection.objects.link(o)
    o.location = c
    o.rotation_euler = (Vector(c) - Vector(target)).to_track_quat("Z", "Y").to_euler()
    return o


def sky(stops, strength=1.0, clouds=0.0, cloud_colour=(1, 1, 1), cloud_scale=2.0):
    """Gradient sky by view height (stops: (z, colour)), with optional soft cloud cover."""
    w = bpy.data.worlds.new("w")
    bpy.context.scene.world = w
    w.use_nodes = True
    N, L = w.node_tree.nodes, w.node_tree.links.new
    tc = N.new("ShaderNodeTexCoord")
    sep = N.new("ShaderNodeSeparateXYZ")
    L(tc.outputs["Generated"], sep.inputs[0])
    r = N.new("ShaderNodeValToRGB")
    els = r.color_ramp.elements
    while len(els) < len(stops):
        els.new(.5)
    for e, (z, colour) in zip(els, stops):
        e.position, e.color = z, (*colour, 1)
    L(sep.outputs["Z"], r.inputs[0])
    col = r.outputs[0]
    if clouds:
        mp = N.new("ShaderNodeVectorMath")
        mp.operation = "MULTIPLY"
        L(tc.outputs["Generated"], mp.inputs[0])
        mp.inputs[1].default_value = (1, 1, 3.2)
        n = N.new("ShaderNodeTexNoise")
        n.inputs["Scale"].default_value = cloud_scale
        n.inputs["Detail"].default_value = 12
        n.inputs["Roughness"].default_value = .62
        L(mp.outputs[0], n.inputs["Vector"])
        mr = N.new("ShaderNodeMapRange")
        mr.interpolation_type = "SMOOTHSTEP"
        mr.inputs["From Min"].default_value, mr.inputs["From Max"].default_value = .46, .72
        mr.inputs["To Max"].default_value = clouds
        L(n.outputs["Fac"], mr.inputs["Value"])
        mix = N.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        L(mr.outputs["Result"], mix.inputs[0])
        L(col, mix.inputs[6])
        mix.inputs[7].default_value = (*cloud_colour, 1)
        col = mix.outputs[2]
    bg = N["Background"]
    L(col, bg.inputs["Color"])
    bg.inputs["Strength"].default_value = strength


def camera(eye, target, lens=35, dof=None, fstop=4.0):
    c = bpy.data.cameras.new("c")
    c.lens = lens
    c.clip_end = 20000
    if dof:
        c.dof.use_dof, c.dof.focus_distance, c.dof.aperture_fstop = True, dof, fstop
    o = bpy.data.objects.new("c", c)
    bpy.context.scene.collection.objects.link(o)
    o.location = eye
    o.rotation_euler = (Vector(eye) - Vector(target)).to_track_quat("Z", "Y").to_euler()
    bpy.context.scene.camera = o


def render(path_, small, samples=96, exposure=0.0, look=None):
    s = bpy.context.scene
    s.render.engine = "CYCLES"
    s.cycles.samples = 24 if small else samples
    s.cycles.use_adaptive_sampling = True
    s.cycles.adaptive_threshold = .02
    s.cycles.use_denoising = True
    s.cycles.max_bounces = 6
    s.cycles.volume_bounces = 3
    s.cycles.transparent_max_bounces = 16
    s.render.resolution_x, s.render.resolution_y = (960, 540) if small else (1920, 1080)
    s.view_settings.view_transform = VIEW
    s.view_settings.exposure = exposure
    if look and VIEW == "AgX":
        s.view_settings.look = look
    s.render.image_settings.file_format = "PNG"
    s.render.image_settings.color_mode = "RGBA" if s.render.film_transparent else "RGB"
    s.render.filepath = path_
    bpy.ops.render.render(write_still=True)
