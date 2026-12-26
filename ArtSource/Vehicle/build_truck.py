#!/usr/bin/env python3
"""Build Assets/Art/Vehicle: the truck model, its texture atlas, URP materials and .meta files.

    python build_truck.py
"""

import math
import sys
from pathlib import Path

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))

import bpy
import numpy as np
from mathutils import Matrix
from PIL import Image

import atlas
import model
import unity_assets as U

NODES = ("Body", "Glass", "SteeringWheel", "Wheel_FL", "Wheel_FR", "Wheel_RL", "Wheel_RR")
PIVOTS = {"Body": (0, 0, 0), "Glass": (0, 0, 0), "SteeringWheel": model.STEERING_PIVOT, **model.WHEELS}


def mesh_data(name, parts, mirror):
    """Weld the parts of one node. `mirror` makes a left wheel from the right one.

    The FBX stores raw numbers (-x, y, z) because Unity flips X back on import.
    """
    flip = -1.0 if mirror else 1.0
    local = name != "Body" and name != "Glass"
    index, verts, polys, uvs, normals, mats, slots = {}, [], [], [], [], [], []
    seen = set()
    for part in parts:
        if part.mat not in slots:
            slots.append(part.mat)
    for part in parts:
        offset = 0 if local else np.asarray(PIVOTS[name])
        for fi, face in enumerate(part.faces):
            poly = []
            for v in part.verts[face] - offset:
                key = tuple(np.round((-v[0] * flip, v[1], v[2]), 5))
                i = index.get(key)
                if i is None:
                    i = index[key] = len(verts)
                    verts.append(key)
                poly.append(i)
            if len(set(poly)) != len(poly) or frozenset(poly) in seen:
                continue
            seen.add(frozenset(poly))
            corner_uv = part.uvs[fi]
            corner_n = [(-n[0] * flip, n[1], n[2]) for n in part.normals[fi]]
            order = range(len(poly))
            if not mirror:  # one reflection flips the winding, two restore it
                order = reversed(order)
            order = list(order)
            polys.append([poly[i] for i in order])
            uvs.extend(tuple(corner_uv[i]) for i in order)
            normals.extend(corner_n[i] for i in order)
            mats.append(slots.index(part.mat))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], polys)
    for slot in slots:
        mesh.materials.append(bpy.data.materials.get(slot) or bpy.data.materials.new(slot))
    mesh.polygons.foreach_set("material_index", mats)
    layer = mesh.uv_layers.new(name="UVMap")
    layer.data.foreach_set("uv", np.asarray(uvs, dtype=np.float32).ravel())
    mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
    mesh.normals_split_custom_set(normals)
    return mesh


def export(parts):
    bpy.ops.wm.read_factory_settings(use_empty=True)

    def add(name, data, parent, location):
        obj = bpy.data.objects.new(name, data)
        bpy.context.scene.collection.objects.link(obj)
        obj.parent = parent
        obj.location = location
        return obj

    # The exporter's axis conversion cancels the root's quarter turn, so Unity shows identity transforms.
    root = add("Truck", None, None, (0, 0, 0))
    root.rotation_euler = (math.radians(90), 0, 0)
    tris = {}
    for name in NODES:
        wheel = name.startswith("Wheel_")
        source = "Wheel_FR" if wheel else name
        mine = [p for p in parts if p.node == source]
        mesh = mesh_data(name, mine, mirror=wheel and name.endswith("L"))
        x, y, z = PIVOTS[name]
        obj = add(name, mesh, root, (-x, y, z))
        if name == "SteeringWheel":
            obj.rotation_euler = (math.radians(model.STEERING_TILT), 0, 0)
        tris[name] = sum(len(p.vertices) - 2 for p in mesh.polygons)
    bpy.context.view_layer.update()
    U.FBX.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=str(U.FBX), object_types={"EMPTY", "MESH"}, axis_forward="-Z", axis_up="Y",
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="OFF",
        use_tspace=False, add_leaf_bones=False, bake_anim=False, path_mode="STRIP")
    return tris


def main():
    parts = model.build()
    print("parts", len(parts))
    scale = atlas.unwrap(parts)
    print("texels per metre", round(scale))
    offsets = {name: np.asarray(PIVOTS[name], dtype=np.float64) for name in NODES}
    a = math.radians(model.STEERING_TILT)
    matrices = {"SteeringWheel": np.asarray(Matrix.Rotation(a, 3, "X"))}
    colour, normal = atlas.paint(parts, offsets, matrices, scale)
    U.TEXTURES.mkdir(parents=True, exist_ok=True)
    Image.fromarray(colour, "RGBA").save(U.COLOUR, optimize=True)
    Image.fromarray(normal, "RGB").save(U.NORMAL, optimize=True)
    tris = export(parts)
    U.write_all()
    print("triangles", tris, "total", sum(tris.values()))


if __name__ == "__main__":
    main()
