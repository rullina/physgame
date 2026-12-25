#!/usr/bin/env python3
"""Generate every model in the world kit.

    pip install bpy numpy pillow
    python3 ArtSource/World/build.py              # everything
    python3 ArtSource/World/build.py Winch Oak    # only these
"""

import json
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

import bpy  # noqa: E402,F401  (makes mathutils importable)

from kit import machines, nature, props, structures  # noqa: E402
from kit.core import Asset, bake_ao, export, occluders  # noqa: E402

OUT = HERE.parents[1] / "Assets" / "Art" / "World"
CATALOG = OUT / "catalog.json"


def build(name, fn, category, options):
    lods = []
    tree = None
    for level in range(3):
        asset = Asset(name, category, level, **options)
        fn(asset)
        # Every level takes its shading from the detailed shape, so switching LOD does not flicker.
        tree = tree or occluders(asset)
        bake_ao(asset, tree)
        lods.append(asset)
    return export(lods, OUT / "Models" / f"{name}.fbx")


def main(only):
    (OUT / "Models").mkdir(parents=True, exist_ok=True)
    catalog = {}
    if CATALOG.exists():
        catalog = {e["name"]: e for e in json.loads(CATALOG.read_text())["models"]}
    every = nature.ASSETS + structures.ASSETS + machines.ASSETS + props.ASSETS
    unknown = set(only) - {n for n, *_ in every}
    if unknown:
        raise SystemExit(f"unknown model: {', '.join(sorted(unknown))}")
    for name, fn, category, options in every:
        if only and name not in only:
            continue
        start = time.time()
        entry = catalog[name] = build(name, fn, category, options)
        print(f"{name:18s} tris {entry['triangles']}  {time.time() - start:.1f}s", flush=True)
    ordered = [catalog[n] for n, *_ in every if n in catalog]
    CATALOG.write_text(json.dumps({"models": ordered}, indent=1) + "\n")


if __name__ == "__main__":
    main(sys.argv[1:])
