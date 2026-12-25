#!/usr/bin/env python3
"""Path-traced pictures of the exported truck: the FBX re-imported, dressed from the Unity .mat files.

    python render.py OUTDIR [hero] [turnaround] [--small]

This is Blender Cycles, not Unity. It shows the shapes, textures and material numbers that ship,
under its own light.
"""

import math
import random
import re
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE / "preview"))

import bpy
import numpy as np
from mathutils import Vector

import lib as L
import unity_assets as U
from lib import srgb

L.VIEW = "Khronos PBR Neutral"


# ---------------------------------------------------------------- the truck, from the shipped files

def read_mat(name):
    text = (U.MATERIALS / f"{name}.mat").read_text()
    floats = {k: float(v) for k, v in re.findall(r"^    - (_\w+): (-?[\d.]+)$", text, re.M)}
    colours = {k: tuple(map(float, v)) for k, *v in re.findall(
        r"- (_\w+): \{r: ([\d.]+), g: ([\d.]+), b: ([\d.]+), a: ([\d.]+)\}", text)}
    textured = {k for k in re.findall(r"- (_\w+):\n        m_Texture: \{fileID: 2800000", text)}
    return floats, colours, textured


def unity_material(mat):
    floats, colours, textured = read_mat(mat.name)
    mat.use_nodes = True
    nt = mat.node_tree
    N, link = nt.nodes, nt.links.new
    N.clear()
    out = N.new("ShaderNodeOutputMaterial")
    base = colours["_BaseColor"]
    linear = tuple((v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4) for v in base[:3])
    if floats["_Surface"] == 1:  # glass: see-through with a sky reflection
        tint = N.new("ShaderNodeBsdfTransparent")
        tint.inputs["Color"].default_value = (*(1 - base[3] + base[3] * v for v in linear), 1)
        gloss = N.new("ShaderNodeBsdfGlossy")
        gloss.inputs["Roughness"].default_value = 1 - floats["_Smoothness"]
        fresnel = N.new("ShaderNodeLayerWeight")
        fresnel.inputs["Blend"].default_value = 0.22
        mix = N.new("ShaderNodeMixShader")
        link(fresnel.outputs["Fresnel"], mix.inputs[0])
        link(tint.outputs[0], mix.inputs[1])
        link(gloss.outputs[0], mix.inputs[2])
        link(mix.outputs[0], out.inputs["Surface"])
        return
    bsdf = N.new("ShaderNodeBsdfPrincipled")
    link(bsdf.outputs[0], out.inputs["Surface"])
    bsdf.inputs["Metallic"].default_value = floats["_Metallic"]
    bsdf.inputs["Base Color"].default_value = (*linear, 1)
    bsdf.inputs["Roughness"].default_value = 1 - floats["_Smoothness"]
    if "_BaseMap" in textured:
        tex = N.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(str(U.COLOUR), check_existing=True)
        tex.image.alpha_mode = "CHANNEL_PACKED"
        link(tex.outputs["Color"], bsdf.inputs["Base Color"])
        rough = N.new("ShaderNodeMath")
        rough.operation = "SUBTRACT"
        rough.inputs[0].default_value = 1.0
        scaled = N.new("ShaderNodeMath")
        scaled.operation = "MULTIPLY"
        scaled.inputs[1].default_value = floats["_Smoothness"]
        link(tex.outputs["Alpha"], scaled.inputs[0])
        link(scaled.outputs[0], rough.inputs[1])
        link(rough.outputs[0], bsdf.inputs["Roughness"])
    if "_BumpMap" in textured:
        tex = N.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(str(U.NORMAL), check_existing=True)
        tex.image.colorspace_settings.name = "Non-Color"
        normal = N.new("ShaderNodeNormalMap")
        normal.inputs["Strength"].default_value = floats["_BumpScale"]
        link(tex.outputs["Color"], normal.inputs["Color"])
        link(normal.outputs[0], bsdf.inputs["Normal"])
    emission = colours["_EmissionColor"][:3]
    if max(emission) > 0:
        peak = max(1.0, max(emission))
        bsdf.inputs["Emission Color"].default_value = (*(v / peak for v in emission), 1)
        bsdf.inputs["Emission Strength"].default_value = peak


def load_truck():
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(U.FBX))
    new = [o for o in bpy.data.objects if o not in before]
    for mat in {slot.material for o in new if o.type == "MESH" for slot in o.material_slots}:
        mat.name = mat.name.split(".")[0]
        unity_material(mat)
    return next(o for o in new if o.parent is None)


def place(root, pos, yaw):
    """Put the truck (Unity +Z forward) heading `yaw` degrees from scene +X."""
    holder = bpy.data.objects.new("place", None)
    bpy.context.scene.collection.objects.link(holder)
    holder.location = pos
    holder.rotation_euler = (0, 0, math.radians(yaw + 90))
    root.parent = holder


# ---------------------------------------------------------------- winter roadside

M = {}


def mats():
    M.clear()

    def m(name, hexc, rough=.9, **kw):
        M[name] = L.material(name, srgb(hexc), rough, **kw)

    m("pine", 0x1F5E3C, mottle=srgb(0x2F7A45), mottle_scale=.4, bump=.3, bump_scale=14)
    m("larch", 0xE0921C, mottle=srgb(0xC96418), mottle_scale=.4, bump=.3, bump_scale=14)
    m("trunk", 0x7A4526, mottle=srgb(0x5A321E), mottle_scale=3, bump=.4, bump_scale=20)
    m("rock", 0xA08468, mottle=srgb(0x7D6658), mottle_scale=.7, bump=.55, bump_scale=6)
    m("snow", 0xF4F6FA, .7, mottle=srgb(0xDCE8F8), mottle_scale=.35, bump=.22, bump_scale=3.5)
    m("snowfar", 0xE8F0FA, .85, mottle=srgb(0xBFD4F0), mottle_scale=.04, bump=.3, bump_scale=.4)
    m("track", 0xAEB9CC, .55, mottle=srgb(0x8792A8), mottle_scale=2, bump=.6, bump_scale=12)
    m("oldwood", 0x96592F, mottle=srgb(0x724226), mottle_scale=2.2, bump=.55, bump_scale=18)
    m("paint2", 0x178C8C, .45, mottle=srgb(0x12727A), mottle_scale=2, bump=.2, bump_scale=14)
    m("parcel", 0xD9994C, mottle=srgb(0xC07E38), mottle_scale=3, bump=.2, bump_scale=20)
    m("parcel2", 0x2E8C86, mottle=srgb(0x23726E), mottle_scale=3, bump=.2, bump_scale=20)
    m("sack", 0xE2B04A, mottle=srgb(0xC4903A), mottle_scale=3, bump=.5, bump_scale=30)
    m("string", 0x8E2F26)
    M["spray"] = L.ghost("spray", (.80, .84, .9), .4)


def ground(x0, x1, y0, y1, step, height, mat, smooth=False, jitter=.25, seed=1):
    nx, ny = int((x1 - x0) / step) + 1, int((y1 - y0) / step) + 1
    X, Y = np.meshgrid(np.linspace(x0, x1, nx), np.linspace(y0, y1, ny))
    r = np.random.default_rng(seed)
    X = X + (r.random(X.shape) - .5) * step * jitter * 2
    Y = Y + (r.random(Y.shape) - .5) * step * jitter * 2
    Z = height(X, Y)
    verts = np.stack((X, Y, Z), -1).reshape(-1, 3)
    faces = []
    for j in range(ny - 1):
        for i in range(nx - 1):
            a, b, c, d = j * nx + i, j * nx + i + 1, (j + 1) * nx + i + 1, (j + 1) * nx + i
            faces += [(a, b, c), (a, c, d)]
    return L.mesh("ground", verts, faces, mat, smooth)


def roll(x, y, amp=1.0, f=.08, seed=2):
    return (L.vnoise(x * f, y * f, seed) - .5) * amp + (L.vnoise(x * f * 3, y * f * 3, seed + 1) - .5) * amp * .25


def lump(pos, size, mat, seed=0, rough=.28, sub=2):
    import bmesh
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)
    r = random.Random(seed)
    for v in bm.verts:
        v.co *= 1 + r.uniform(-rough, rough)
    me = bpy.data.meshes.new("lump")
    bm.to_mesh(me)
    bm.free()
    me.materials.append(mat)
    o = bpy.data.objects.new("lump", me)
    o.location, o.scale = pos, size if isinstance(size, tuple) else (size,) * 3
    o.rotation_euler = (r.uniform(-.2, .2), r.uniform(-.2, .2), r.uniform(0, 6.28))
    bpy.context.scene.collection.objects.link(o)


_pines = {}


def pine_mesh(kind, snowy, gold):
    r = random.Random(kind)
    verts, faces, ids = [], [], []

    def cone(z0, z1, rad, sides, jitter, m, twist):
        base = len(verts)
        for i in range(sides):
            a = i * math.tau / sides + twist
            k = rad * (1 + r.uniform(-jitter, jitter)) * (1.0 if i % 2 else .72)
            verts.append((math.cos(a) * k, math.sin(a) * k, z0 + r.uniform(-.12, .1)))
        verts.append((r.uniform(-.04, .04), r.uniform(-.04, .04), z1))
        for i in range(sides):
            faces.append((base + i, base + (i + 1) % sides, base + sides))
            ids.append(m)
        faces.append(tuple(base + i for i in range(sides))[::-1])
        ids.append(m)

    for i in range(7):
        t = i / 7
        z0, rad = .9 + i * .7, 1.55 * (1 - t) + .28
        cone(z0, z0 + 1.3 - t * .3, rad, 12, .18, 0, r.uniform(0, 6.28))
        if snowy:
            cone(z0 + .42, z0 + 1.36 - t * .3, rad * .66, 12, .22, 2, r.uniform(0, 6.28))
    base = len(verts)
    for z, rad in ((0, .2), (1.4, .13)):
        for i in range(7):
            a = i * math.tau / 7
            verts.append((math.cos(a) * rad, math.sin(a) * rad, z))
    for i in range(7):
        faces.append((base + i, base + (i + 1) % 7, base + 7 + (i + 1) % 7, base + 7 + i))
        ids.append(1)
    me = bpy.data.meshes.new("pine")
    me.from_pydata(verts, [], faces)
    for name in ("larch" if gold else "pine", "trunk", "snow"):
        me.materials.append(M[name])
    for p, m in zip(me.polygons, ids):
        p.material_index = m
    return me


def pine(pos, h, snowy=False, seed=0, gold=False):
    key = (seed % 4, snowy, gold)
    if key not in _pines:
        _pines[key] = pine_mesh(*key)
    o = bpy.data.objects.new("pine", _pines[key])
    o.location, o.scale = pos, (h / 6,) * 3
    o.rotation_euler = (0, 0, seed * 2.4)
    bpy.context.scene.collection.objects.link(o)


def cargo(tx, ty):
    """A few parcels in the bed (truck heading +X, so forward is +X and the bed floor is at 1.10)."""
    for dx, dy, z0, s, mat, yaw in ((-0.82, .30, 0, .50, "parcel", 14), (-1.38, -.22, 0, .56, "parcel2", -11),
                                    (-1.88, .40, 0, .40, "parcel", 31), (-1.40, -.20, .56, .42, "parcel", 17),
                                    (-0.80, .34, .50, .34, "parcel2", -24)):
        z = 1.10 + z0 + s / 2
        L.box((tx + dx, ty + dy, z), (s * 1.12, s, s), M[mat], yaw=yaw, bevel=.025)
        L.box((tx + dx, ty + dy, z), (.035, s * 1.02, s * 1.02), M["string"], yaw=yaw, bevel=.004)
        L.box((tx + dx, ty + dy, z), (s * 1.14, .035, s * 1.02), M["string"], yaw=yaw, bevel=.004)
    lump((tx - .72, ty - .40, 1.42), (.26, .24, .34), M["sack"], 5, .12, 3)


def hero(out, small):
    L.reset(fog=dict(density=.0028, colour=(.48, .62, .94), base=4, falloff=.02))
    mats()
    _pines.clear()
    ty = 1.0

    def h(x, y):
        road = np.clip((np.abs(y - 1.0) - 3.2) / 3.0, 0, 1)
        up = np.clip((y - 9) / 40, 0, 1) ** 1.3 * (1.2 + 2.4 * L.ridged(x * .05, y * .05, 5, 3))
        down = np.clip((-y - 13) / 10, 0, 1) * 6
        return roll(x, y, .9, .1) * road + up - down

    ground(-55, 55, -20, 60, .45, h, M["snow"], smooth=True, seed=3, jitter=.2)
    at = lambda x, y: float(h(np.float64(x), np.float64(y)))
    for dy in (-.88, .88):
        ground(-55, 55, ty + dy - .2, ty + dy + .2, .2, lambda x, y: h(x, y) + .02, M["track"], jitter=.12)

    def peaks(x, y):
        return np.clip((y - 60) / 90, 0, 1) * (L.ridged(x * .013, y * .013, 6, 8) * 46 + 3) - 4

    ground(-300, 300, 60, 300, 4.5, peaks, M["snowfar"], seed=4)
    r = random.Random(12)
    for _ in range(95):
        x, y = r.uniform(-58, 40), r.uniform(10, 46)
        gold = r.random() < .28
        pine((x, y, at(x, y) - .4), r.uniform(1.9, 4.2), snowy=not gold, seed=r.randrange(9), gold=gold)
    for x, y, s, gold in ((-7.6, 7.6, 3.4, True), (-9.6, 9.6, 4.4, False), (4.8, 9.0, 3.8, False), (7.2, 8.2, 2.8, True),
                           (-4.6, 11.5, 3.2, False), (1.4, 12.5, 2.6, True), (9.6, 10.5, 4.0, False)):
        pine((x, y, at(x, y) - .3), s, snowy=not gold, seed=int(abs(x * 3)), gold=gold)
    for _ in range(18):
        x, y = r.uniform(-25, 25), r.uniform(5.5, 9)
        if -11 < x < 1 or x > 6:
            continue  # brown lumps behind the bed read as loose boards
        lump((x, y, at(x, y)), (r.uniform(.3, .9), r.uniform(.3, .7), r.uniform(.2, .55)), M["rock"], r.randrange(99))

    tx = -0.25
    place(load_truck(), (tx, ty, 0.0), 0)
    cargo(tx, ty)

    bx, by = 3.55, -0.15
    L.cyl((bx, by, -.1), (bx, by, .75), .06, M["oldwood"], 8)
    L.box((bx, by, .93), (.66, .5, .38), M["paint2"], bevel=.04)
    L.box((bx, by, 1.14), (.72, .56, .07), M["snow"], bevel=.03)
    for i in range(12):
        x = -9 + i * 2.1
        L.cyl((x, -1.75, at(x, -1.75) - .2), (x, -1.75, at(x, -1.75) + .55), .055, M["oldwood"], 8)
        L.sphere((x, -1.75, at(x, -1.75) + .57), .068, M["snow"], 2, scale=(1, 1, .55))
    # Snow kicked up behind the wheels.
    for i in range(260):
        d = abs(r.gauss(0, 1.1))
        side = r.choice((-.88, .88))
        lump((tx - 1.85 - d, ty + side + r.gauss(0, .08 + d * .1), .04 + abs(r.gauss(0, .06 + d * .13))),
             r.uniform(.012, .05) * (1.2 - min(d, 2) * .3), M["spray"], i, sub=1)
    for i in range(420):  # loose snow along the ruts
        x, y = r.uniform(-9, 8), ty + r.choice((-1.16, -.6, .6, 1.16)) + r.gauss(0, .05)
        lump((x, y, at(x, y) + .01), r.uniform(.015, .05), M["snow"], i + 500, sub=1)

    L.sky([(0.0, (.80, .80, .94)), (.18, (.41, .47, .80)), (.6, (.015, .15, .66))], .85, clouds=.4,
          cloud_colour=(1.0, .80, .66), cloud_scale=1.7)
    L.sun((.02, -.82, .42), 4.6, (1.0, .70, .40), 1.2)
    L.area((7.0, -2.5, 2.2), (tx, ty, 1.2), 4.0, 90, (1.0, .82, .62))  # warm bounce on the nose
    target = Vector((tx + .35, ty, 1.72))
    az, dist = math.radians(34), 10.6
    eye = target + Vector((math.sin(az) * dist, -math.cos(az) * dist, 1.30))
    L.camera(eye, target, 47, dof=(Vector((tx + .6, ty - .9, 1.3)) - eye).length, fstop=3.5)
    L.render(str(out / "truck-hero.png"), small, 96, exposure=-.25)


# ---------------------------------------------------------------- turnaround

def turnaround(out, small):
    from PIL import Image, ImageDraw
    tiles = []
    views = (("front", 38, 1.9), ("side", 90, .5), ("rear", 218, 2.4), ("nose", 0, .9))
    back = np.linspace(np.array((203, 213, 229.)), np.array((163, 175, 196.)), 540)
    back = Image.fromarray(np.repeat(back[:, None], 960, axis=1).round().astype(np.uint8), "RGB")
    for name, az, lift in views:
        L.reset()
        place(load_truck(), (0, 0, 0), 0)
        floor = L.material("backdrop", srgb(0xB4BDCC), 1.0)
        L.mesh("floor", [(-60, -60, 0), (60, -60, 0), (60, 60, 0), (-60, 60, 0)], [(0, 1, 2, 3)],
               floor).is_shadow_catcher = True
        bpy.context.scene.render.film_transparent = True
        L.sky([(0.0, srgb(0xB9C2D1)), (.2, srgb(0xBFC9DA)), (.8, srgb(0x8FA9D0))], .9)
        a = math.radians(az)
        # Azimuth 0 looks at the nose, 90 at the right side. The key light follows the camera.
        def around(angle, r, z):
            return Vector((math.cos(angle) * r, -math.sin(angle) * r, z))
        L.sun(around(a - .6, 1.0, .85), 3.2, (1.0, .90, .78), 8)
        L.sun(around(a + 2.3, 1.0, .7), 1.6, (.75, .85, 1.0), 5)
        target = Vector((0, 0, 1.18))
        eye = target + around(a, 11.0, lift)
        L.camera(eye, target, 68 if name != "nose" else 76)
        path = out / f"_turn_{name}.png"
        L.render(str(path), False, 24 if small else 160, exposure=-.1)
        tiles.append(path)
    sheet = Image.new("RGB", (1920, 1080))
    for i, path in enumerate(tiles):
        tile = Image.open(path).convert("RGBA").resize((960, 540), Image.LANCZOS)
        under = back.convert("RGBA")
        under.alpha_composite(tile)
        sheet.paste(under.convert("RGB"), ((i % 2) * 960, (i // 2) * 540))
        path.unlink()
    d = ImageDraw.Draw(sheet)
    d.line([(960, 0), (960, 1080)], fill=(236, 238, 242), width=3)
    d.line([(0, 540), (1920, 540)], fill=(236, 238, 242), width=3)
    sheet.save(out / "truck-turnaround.png")


if __name__ == "__main__":
    args = sys.argv[1:]
    small = "--small" in args
    args = [a for a in args if a != "--small"]
    out = Path(args[0]).resolve()
    out.mkdir(parents=True, exist_ok=True)
    for shot in args[1:] or ("hero", "turnaround"):
        {"hero": hero, "turnaround": turnaround}[shot](out, small)
