#!/usr/bin/env python3
"""Re-import every exported FBX and check what Unity will be handed.

    python3 ArtSource/World/check.py
"""

import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
WORLD = ROOT / "Assets" / "Art" / "World"
# Walked or waded through, so deliberately without colliders.
SOFT = {"Bush", "Fern", "GrassTuft", "GrassTall", "Flowers", "Mushrooms"}


def inspect(entry):
    name, problems = entry["name"], []
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.ops.import_scene.fbx(filepath=str(WORLD / "Models" / f"{name}.fbx"), colors_type="LINEAR")
    bpy.context.view_layer.update()
    objects = bpy.data.objects
    root = next(o for o in objects if o.parent is None)
    tris, lo, hi, colliders = [0, 0, 0], Vector((1e9,) * 3), Vector((-1e9,) * 3), 0
    for obj in objects:
        if obj is not root and not obj.name.startswith("COL_"):
            if any(abs(s - 1) > 1e-4 for s in obj.scale) or any(abs(a) > 1e-4 for a in obj.rotation_euler):
                problems.append(f"{obj.name} is rotated or scaled")
        if obj.type != "MESH":
            continue
        if obj.name.startswith("COL_"):
            colliders += 1
            continue
        level = int(obj.name.split("_LOD")[1][0])
        mesh = obj.data
        tris[level] += sum(len(p.vertices) - 2 for p in mesh.polygons)
        if len(mesh.uv_layers) != 2 or not mesh.color_attributes:
            problems.append(f"{obj.name} lacks UVs or vertex colour")
        for v in mesh.vertices:
            p = obj.matrix_world @ v.co
            if not all(math.isfinite(c) for c in p):
                problems.append(f"{obj.name} has a bad vertex")
                break
            if level == 0:
                for i in range(3):
                    lo[i], hi[i] = min(lo[i], p[i]), max(hi[i], p[i])
    if not all(tris) or not tris[0] >= tris[1] >= tris[2]:
        problems.append(f"detail levels out of order: {tris}")
    if tris != entry["triangles"]:
        problems.append(f"triangles {tris} differ from the catalogue {entry['triangles']}")
    size = [hi[i] - lo[i] for i in range(3)]
    if any(abs(size[i] - entry["size"][i]) > 0.02 for i in range(3)):
        problems.append(f"size {[round(s, 2) for s in size]} differs from {entry['size']}")
    if colliders != entry["colliders"]:
        problems.append(f"{colliders} colliders, catalogue says {entry['colliders']}")
    if name not in SOFT and not colliders:
        problems.append("no collider")
    for part in entry["movingParts"]:
        found = objects.get(part["name"])
        if found is None or (found.matrix_world.translation - Vector(part["pivot"])).length > 0.002:
            problems.append(f"moving part {part['name']} is missing or off its pivot")
    return problems


def main():
    models = json.loads((WORLD / "catalog.json").read_text())["models"]
    failed = 0
    for entry in models:
        for problem in inspect(entry):
            failed += 1
            print(f"{entry['name']}: {problem}", file=sys.stderr)
    totals = [sum(m["triangles"][i] for m in models) for i in range(3)]
    print(f"{len(models)} models, triangles per detail level {totals}, {failed} problems")
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
