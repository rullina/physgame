#!/usr/bin/env python3
"""One picture of every model, read back from the exported FBX files.

    python3 ArtSource/World/preview/sheet.py OUTPUT.png [--lod N] [name ...]
"""

import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render import ROOT, Renderer, place  # noqa: E402
from scene import lin, triangle  # noqa: E402

CELL = (480, 400)


def floor(z):
    out = []
    a, b, c, d = (-40, -40, z), (40, -40, z), (40, 40, z), (-40, 40, z)
    triangle(out, a, b, c, lin(0x9A9D8C), 1, 0.15)
    triangle(out, a, c, d, lin(0x9A9D8C), 1, 0.15)
    return np.array(out, np.float32)


def main(argv):
    out, lod = argv[0], 0
    names = argv[1:]
    if names[:1] == ["--lod"]:
        lod, names = int(names[1]), names[2:]
    catalog = json.loads((ROOT / "Assets" / "Art" / "World" / "catalog.json").read_text())["models"]
    catalog = [m for m in catalog if not names or m["name"] in names]
    renderer = Renderer(*CELL, shadow=2048)
    columns = 6 if len(catalog) > 12 else max(1, min(4, len(catalog)))
    rows = (len(catalog) + columns - 1) // columns
    sheet = Image.new("RGB", (CELL[0] * columns, CELL[1] * rows), (20, 22, 26))
    try:
        font = ImageFont.truetype("DejaVuSans-Bold.ttf", 17)
    except OSError:
        font = ImageFont.load_default(17)
    for i, entry in enumerate(catalog):
        name = entry["name"]
        data = renderer.model(name)[lod]
        lo, hi = data[:, :3].min(0), data[:, :3].max(0)
        centre = (lo + hi) / 2
        size = float(np.linalg.norm(hi - lo)) / 2
        renderer.items = []
        renderer.add_raw(f"floor{name}", floor(float(min(lo[2], 0)) - 0.002))
        renderer.add(name, place(), lod)
        direction = np.array((0.62, -1.0, 0.55))
        direction /= np.linalg.norm(direction)
        eye = centre + direction * size * 3.0
        tile = renderer.render(eye, centre, None, fov=36, focus=centre, radius=max(2.0, size * 1.8))
        draw = ImageDraw.Draw(tile)
        text = f"{name}  {entry['triangles'][lod]:,} tris"
        draw.rectangle((0, 0, draw.textlength(text, font=font) + 20, 30), fill=(12, 14, 18))
        draw.text((10, 6), text, fill=(255, 255, 255), font=font)
        sheet.paste(tile, (CELL[0] * (i % columns), CELL[1] * (i // columns)))
    draw = ImageDraw.Draw(sheet)
    text = "Preview rendered outside Unity"
    w = draw.textlength(text, font=font)
    draw.rectangle((sheet.width - w - 24, sheet.height - 32, sheet.width, sheet.height), fill=(12, 14, 18))
    draw.text((sheet.width - w - 12, sheet.height - 26), text, fill=(255, 255, 255), font=font)
    sheet.save(out)
    print(out, sheet.size)


if __name__ == "__main__":
    main(sys.argv[1:])
