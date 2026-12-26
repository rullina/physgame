#!/usr/bin/env python3
"""Re-import Truck.fbx and verify it against the layout contract, in Unity coordinates.

    python check.py

Also pushes every wheel through its travel (and the front pair through full steering lock) and counts
triangles that cross the body or glass. The static axle ends inside the hubs are left out of that test.
"""

import math
import sys
from pathlib import Path

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))

import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

import model
import unity_assets as U

failures = []


def expect(ok, text):
    print(("ok    " if ok else "FAIL  ") + text)
    if not ok:
        failures.append(text)


def unity(v):
    """Blender world space after import back to Unity space."""
    return Vector((-v.x, v.z, -v.y))


def triangles(obj):
    mesh = obj.data
    mesh.calc_loop_triangles()
    verts = [unity(obj.matrix_world @ v.co) for v in mesh.vertices]
    return verts, [list(t.vertices) for t in mesh.loop_triangles]


def bounds(verts):
    return (Vector([min(v[i] for v in verts) for i in range(3)]), Vector([max(v[i] for v in verts) for i in range(3)]))


def show(v):
    return "(" + ", ".join(f"{x:.3f}" for x in v) + ")"


def file_transforms():
    """The numbers in the FBX itself, which is what Unity reads: the root must come out as identity."""
    from io_scene_fbx import parse_fbx
    tree, _ = parse_fbx.parse(str(U.FBX))
    objects = next(e for e in tree.elems if e.id == b"Objects")
    out = {}
    for e in objects.elems:
        if e.id != b"Model":
            continue
        props = {}
        for block in e.elems:
            if block.id == b"Properties70":
                for p in block.elems:
                    props[p.props[0].decode()] = list(p.props[4:])
        out[e.props[1].split(b"\x00")[0].decode()] = props
    return out


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(U.FBX))
    bpy.context.view_layer.update()
    objects = {o.name: o for o in bpy.data.objects}
    names = {"Body", "Glass", "SteeringWheel", *model.WHEELS}
    for name, props in file_transforms().items():
        turn = props.get("Lcl Rotation", [0, 0, 0])
        size = props.get("Lcl Scaling", [1, 1, 1])
        pre = props.get("PreRotation", [0, 0, 0])
        want = model.STEERING_TILT if name == "SteeringWheel" else 0
        ok = (all(abs(a - b) < 1e-3 for a, b in zip(turn, (want, 0, 0))) and all(abs(v) < 1e-3 for v in pre)
              and all(abs(v - 1) < 1e-4 for v in size))
        expect(ok, f"file node {name}: rotation {show(turn)} scale {show(size)}")
    roots = [o for o in objects.values() if o.parent is None]
    expect(len(roots) == 1 and set(objects) == names | {roots[0].name}, f"nodes: {sorted(objects)}")
    expect(all(o.type in ("MESH", "EMPTY") for o in objects.values()), "no cameras or lights")
    expect(not any(n.startswith("COL") or "Collider" in n for n in objects), "no collider meshes")
    for name in sorted(names):
        o = objects[name]
        loc, rot, scale = o.matrix_world.decompose()
        p = unity(loc)
        expected = model.WHEELS.get(name) or (model.STEERING_PIVOT if name == "SteeringWheel" else (0, 0, 0))
        expect((p - Vector(expected)).length < 1e-3, f"{name} origin {show(p)}")
        expect(all(abs(s - 1) < 1e-4 for s in scale), f"{name} scale {show(scale)}")
        if name == "SteeringWheel":
            # The node's own +Z is the file's +Z, which is what Unity calls local forward.
            axis = unity(rot @ Vector((0, 0, 1)))
            angle = math.radians(model.STEERING_TILT)
            want = Vector((0, -math.sin(angle), math.cos(angle)))
            expect((axis - want).length < 1e-3, f"SteeringWheel local Z (column axis) {show(axis)}")
        else:
            expect(o.matrix_local.to_quaternion().angle < 1e-4, f"{name} unrotated under the root")

    geo = {name: triangles(objects[name]) for name in names}
    body_lo, body_hi = bounds([v for n in ("Body", "Glass") for v in geo[n][0]])
    print("      body bounds", show(body_lo), show(body_hi))
    expect(2.14 <= body_hi.z <= 2.23, f"front-most point (bumper and hooks) z {body_hi.z:.3f}")

    for name, centre in model.WHEELS.items():
        verts = geo[name][0]
        lo, hi = bounds(verts)
        local = [v - Vector(centre) for v in verts]
        radius = max(math.hypot(v.y, v.z) for v in local)
        expect(abs(radius - model.WHEEL_R) < 0.002, f"{name} radius {radius:.3f}, width {hi.x - lo.x:.3f}")
        # A sixth of a turn must map the mesh onto itself.
        turn = Matrix.Rotation(math.radians(60), 3, "X")
        seen = {(round(v.x, 3), round(v.y, 3), round(v.z, 3)) for v in local}
        worst = 0.0
        for v in local[::7]:
            q = turn @ v
            if (round(q.x, 3), round(q.y, 3), round(q.z, 3)) not in seen:
                worst = max(worst, min((q - w).length for w in local))
        expect(worst < 0.003, f"{name} six-fold symmetric about X (worst {worst:.4f} m)")

    # Deck height and the open width between the slats, by ray.
    verts, tris = geo["Body"]
    tree = BVHTree.FromPolygons(verts, tris)
    for x, z in ((0.0, -1.0), (0.46, -1.9), (-0.5, -0.7), (0.0, -1.35)):
        hit = tree.ray_cast(Vector((x, 1.9, z)), Vector((0, -1, 0)))[0]
        expect(hit is not None and abs(hit.y - model.BED_TOP) < 0.008, f"bed floor at x {x} z {z}: y {hit.y:.3f}")
    for y in (1.20, 1.39, 1.58):
        right = tree.ray_cast(Vector((0, y, -0.95 if y > 1.3 else -0.6)), Vector((1, 0, 0)))[0]
        left = tree.ray_cast(Vector((0, y, -0.95 if y > 1.3 else -0.6)), Vector((-1, 0, 0)))[0]
        width = right.x - left.x if right and left else 0
        expect(abs(width - 1.70) < 0.02, f"inner width at y {y}: {width:.3f}")

    # Wheel clearance.
    kept = []
    for t in tris:
        hub = any(all(abs(verts[i].x) <= 0.725 and math.hypot(verts[i].y - 0.52, verts[i].z - z) < 0.2 for i in t)
                  for z in (-model.AXLE, model.AXLE))
        if not hub:
            kept.append(t)
    glass_v, glass_t = geo["Glass"]
    solid = BVHTree.FromPolygons(verts + glass_v, kept + [[i + len(verts) for i in t] for t in glass_t])
    for name, centre in model.WHEELS.items():
        wverts, wtris = geo[name]
        local = [v - Vector(centre) for v in wverts]
        front = centre[2] > 0
        total, worst = 0, None
        for travel in (0.0, 0.05, 0.10, 0.15, model.TRAVEL):
            for steer in ((-35, -25, -12, 0, 12, 25, 35) if front else (0,)):
                turn = Matrix.Rotation(math.radians(steer), 3, "Y")
                moved = [turn @ v + Vector(centre) + Vector((0, travel, 0)) for v in local]
                pairs = BVHTree.FromPolygons(moved, wtris).overlap(solid)
                if len(pairs) > total:
                    total, worst = len(pairs), (travel, steer, sum((moved[i] for i in wtris[pairs[0][0]]), Vector()) / 3)
        expect(total == 0, f"{name} clear through travel 0..{model.TRAVEL}" + (" and steer +-35" if front else "")
               + ("" if not total else f": {total} crossings at travel {worst[0]}, steer {worst[1]}, {show(worst[2])}"))

    total = sum(len(t) for _, t in geo.values())
    print("      triangles", total, {n: len(t) for n, (_, t) in sorted(geo.items())})
    mats = {s.material.name for o in objects.values() if o.type == "MESH" for s in o.material_slots}
    expect(mats <= set(U.MATS), f"materials: {sorted(mats)}")
    meta = U.FBX.with_name("Truck.fbx.meta").read_text()
    expect(all(U.guid(U.MATERIALS / f"{m}.mat") in meta for m in mats), "every FBX material is remapped in Truck.fbx.meta")
    expect(all(p.with_name(p.name + ".meta").exists() for p in U.VEHICLE.rglob("*") if p.suffix != ".meta"),
           "every asset and folder has a .meta")
    print("\n" + ("ALL CHECKS PASSED" if not failures else f"{len(failures)} FAILED"))
    sys.exit(1 if failures else 0)


if __name__ == "__main__":
    main()
