#!/usr/bin/env python3
"""A sample gorge built from the kit, drawn outside Unity.

    python3 ArtSource/World/preview/scene.py OUTPUT_FOLDER

The ground, river, far mountains and label are stand-ins made here; they are not part of the kit.
The explorer is read from the existing meadow meshes for scale.
"""

import math
import random
import re
import sys
from pathlib import Path

import numpy as np
from PIL import ImageDraw, ImageFont

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render import ROOT, Renderer, place  # noqa: E402

TURF, TURF_LIGHT, TURF_DARK = 0x6E9A2E, 0x97B83A, 0x4F7A28
PATH, STONE, CLIFF, WATER, DEEP, FOAM = 0xC9A26C, 0x8E8C8C, 0x5E6678, 0x2794C9, 0x14628F, 0xD8F2FF


def lin(value):
    c = np.array([(value >> s) & 255 for s in (16, 8, 0)], np.float32) / 255
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4).astype(np.float32)


def value_noise(x, y):
    def h(i, j):
        n = (i * 374761393 + j * 668265263) & 0xFFFFFFFF
        n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
        return (n & 0xFFFF) / 65535

    i, j = math.floor(x), math.floor(y)
    fx, fy = x - i, y - j
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a = h(i, j) + (h(i + 1, j) - h(i, j)) * fx
    b = h(i, j + 1) + (h(i + 1, j + 1) - h(i, j + 1)) * fx
    return a + (b - a) * fy


def triangle(out, a, b, c, colour, channel=1, strength=0.5):
    a, b, c = (np.array(p, np.float32) for p in (a, b, c))
    n = np.cross(b - a, c - a)
    n /= np.linalg.norm(n) + 1e-9
    for p in (a, b, c):
        out.append((*p, *n, *colour, p[0] / 4, p[1] / 4, channel, strength))


def path_distance(x, y):
    centre = -0.3 + math.sin(y * 0.35) * 0.55 if y < 18 else -0.3 + (y - 18) * 0.45 + math.sin(y * 0.3) * min(1, (y - 18) / 3)
    return abs(x - centre)


def sheet(x0, x1, y0, y1, height, step=0.45, jitter=0.0, seed=1):
    """A gently rolling grassy shelf with a trodden path."""
    r = random.Random(seed)
    nx, ny = max(1, int((x1 - x0) / step)), max(1, int((y1 - y0) / step))
    pts = {}
    for i in range(nx + 1):
        for j in range(ny + 1):
            inner = 0 < i < nx and 0 < j < ny
            x = x0 + (x1 - x0) * i / nx + (r.uniform(-1, 1) * step * 0.25 if inner else 0)
            y = y0 + (y1 - y0) * j / ny + (r.uniform(-1, 1) * step * 0.25 if inner else 0)
            pts[i, j] = (x, y, height(x, y) + r.uniform(-jitter, jitter))
    out = []
    for i in range(nx):
        for j in range(ny):
            for tri in (((i, j), (i + 1, j), (i + 1, j + 1)), ((i, j), (i + 1, j + 1), (i, j + 1))):
                a, b, c = (pts[k] for k in tri)
                x, y = (a[0] + b[0] + c[0]) / 3, (a[1] + b[1] + c[1]) / 3
                k = value_noise(x * 0.33, y * 0.33)
                colour = lin(TURF) * (1 - k) + lin(TURF_LIGHT) * k
                k2 = value_noise(x * 1.3 + 9, y * 1.3)
                colour = colour * (0.86 + 0.28 * k2)
                edge = path_distance(x, y) + (value_noise(x * 1.7, y * 1.7) - 0.5) * 0.9
                if edge < 0.72:
                    colour = lin(PATH) * (0.82 + 0.34 * value_noise(x * 3.1, y * 3.1))
                    if edge > 0.55:
                        colour = colour * 0.55 + lin(TURF_DARK) * 0.45
                triangle(out, a, b, c, colour)
    return np.array(out, np.float32)


def water():
    out = []
    step = 0.8
    r = random.Random(3)
    xs, ys = np.arange(-60, 60, step), np.arange(2, 74, step)
    for x in xs:
        for y in ys:
            flow = value_noise(x * 1.1, y * 0.25) * 0.7 + value_noise(x * 2.7, y * 0.9) * 0.3
            colour = lin(DEEP) * (1 - flow) + lin(WATER) * flow
            if flow > 0.68 and r.random() < 0.55:
                colour = lin(FOAM) * r.uniform(0.6, 1.0)
            z = [-7.6 + value_noise((x + dx) * 0.7, (y + dy) * 0.7) * 0.25
                 for dx, dy in ((0, 0), (step, 0), (step, step), (0, step))]
            a, b, c, d = ((x, y, z[0]), (x + step, y, z[1]), (x + step, y + step, z[2]), (x, y + step, z[3]))
            triangle(out, a, b, c, colour, 3, 0.15)
            triangle(out, a, c, d, colour, 3, 0.15)
    return np.array(out, np.float32)


def mountains():
    """Broken, snow-topped peaks far behind the gorge."""
    out = []
    r = random.Random(11)
    for x, y, h, w in ((-75, 150, 52, 55), (-22, 175, 68, 60), (38, 160, 46, 48), (92, 165, 62, 60),
                       (-130, 120, 44, 55), (140, 130, 40, 55), (6, 205, 80, 70)):
        sides, levels = 17, 6
        spur = [r.uniform(0.68, 1.3) for _ in range(sides)]
        rings = []
        for level in range(levels):
            f = level / levels
            ring = []
            for k in range(sides):
                a = k * math.tau / sides + level * 0.09
                reach = w * (1 - f) ** 1.15 * (spur[k] * 0.75 + r.uniform(0.17, 0.33))
                ring.append((x + math.cos(a) * reach, y + math.sin(a) * reach * 0.6,
                             -10 + (h + 10) * f + r.uniform(-3.5, 3.5) * (level > 0)))
            rings.append(ring)
        rings.append([(x + r.uniform(-2, 2), y, h)] * sides)
        for level in range(levels):
            for k in range(sides):
                m = (k + 1) % sides
                low, high = rings[level], rings[level + 1]
                for tri in ((low[k], low[m], high[m]), (low[k], high[m], high[k])):
                    z = sum(p[2] for p in tri) / 3
                    snow = z > h * 0.55 + r.uniform(-5, 5)
                    colour = lin(0xDCE2EC) if snow else lin(0x66707E if z > h * 0.25 else 0x55746C)
                    triangle(out, *tri, colour * r.uniform(0.86, 1.14))
    return np.array(out, np.float32)


def explorer():
    """The saved meadow explorer: position, normal and linear colour per vertex."""
    out = []
    for name in ("Parka", "Buff", "Face", "Helmet", "Climbing rope", "Sleeve and hand L",
                 "Sleeve and hand R", "Boot and leg L", "Boot and leg R"):
        text = (ROOT / "Assets" / "MeadowArt" / f"{name}.asset").read_text()
        count = int(re.search(r"m_VertexCount: (\d+)", text).group(1))
        raw = bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]+)", text).group(1))
        data = np.frombuffer(raw, np.float32).reshape(count, -1)
        indices = np.frombuffer(bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]+)", text).group(1)),
                                np.uint16)
        v = data[indices]
        swap = [0, 2, 1]  # Unity is y up and faces +z; the layout is z up and faces +y.
        part = np.zeros((len(v), 13), np.float32)
        part[:, 0:3], part[:, 3:6], part[:, 6:9] = v[:, swap], v[:, [3, 5, 4]], v[:, 6:9]
        part[:, 11] = 3
        out.append(part)
    return np.vstack(out)


def ground_near(x, y):
    fall = max(0.0, abs(x) - 6) * 0.06
    bumps = (value_noise(x * 0.4, y * 0.4) - 0.5) * 0.22
    flat = min(1.0, path_distance(x, y) / 1.5)
    return bumps * flat + fall * value_noise(x * 0.2, y * 0.2) * 2


def ground_far(x, y):
    rise = max(0.0, y - 21) * 0.16 + max(0.0, abs(x + 0.3) - 7) * 0.16
    return rise * min(1.0, path_distance(x, y) / 3 + 0.35) + (value_noise(x * 0.3, y * 0.3) - 0.5) * 0.4 * min(1, max(0, y - 18.5))


def build(renderer):
    put = renderer.add
    renderer.add_raw("water", water())
    renderer.add_raw("mountains", mountains())
    renderer.add_raw("near", sheet(-16, 16, -16, 5.6, ground_near, seed=2))
    renderer.add_raw("far", sheet(-13, 13, 18.2, 44, ground_far, step=0.7, seed=4))
    hero = place(-0.95, -0.35, ground_near(-0.95, -0.35), yaw=-4)
    renderer.add_raw("explorer", explorer(), hero)
    r = random.Random(8)

    # Gorge walls. A cliff model faces -y; its top sits at its height.
    for x in (-13.0, -5.2, 5.2, 13.0):
        put("CliffWall", place(x, 4.0, -8.0 - r.uniform(0.2, 0.5), yaw=180))
    for x in (-9.0, 0.0, 9.0):
        put("CliffWall", place(x, 19.9, -8.25 - r.uniform(0.0, 0.3)))
    put("CliffTall", place(-13.5, 23, -7.5, yaw=32))
    put("CliffTall", place(14.0, 24, -7.5, yaw=-34))
    put("CliffTall", place(-17.5, 11, -8.0, yaw=72, scale=1.1))
    put("CliffTall", place(18.0, 12, -8.5, yaw=-74, scale=1.15))
    for x, y, yaw, s in ((-21, 32, 40, 1.6), (22, 34, -44, 1.7), (-27, 50, 25, 2.2), (30, 56, -30, 2.4),
                         (-19, 72, 12, 2.0), (16, 78, -10, 1.8), (-40, 84, 30, 3.0), (44, 90, -28, 3.2)):
        put("CliffWall", place(x, y, -9, yaw=yaw, scale=s), 1)
        for i in range(7):
            put("PineTall" if i % 2 else "PineMedium",
                place(x + r.uniform(-4, 4) * s, y + r.uniform(0.3, 2.0) * s, -9.4 + 7.3 * s,
                      yaw=r.uniform(0, 360), scale=r.uniform(0.8, 1.2)), 1)
    put("RockSpire", place(-6.4, 12.5, -8.4, scale=1.25))
    put("RockSpire", place(8.4, 10.4, -9.0, yaw=70, scale=1.1))
    for _ in range(26):
        put(r.choice(("RockLarge", "RockMedium", "RockSlab")),
            place(r.uniform(-13, 13), r.uniform(6.5, 17.5), -7.8, yaw=r.uniform(0, 360),
                  scale=r.uniform(0.6, 1.3)))

    # The bridge.
    put("BridgeGate", place(-0.3, 5.3, 0.0))
    put("BridgeSpan", place(-0.3, 5.45, -0.02))
    put("BridgeSpan", place(-0.3, 9.45, -0.02))
    put("BridgeSpan", place(-0.3, 13.45, -0.02))
    put("BridgeGate", place(-0.3, 18.35, 0.0, yaw=180))
    for x, y in ((-1.9, 4.9), (1.3, 4.9), (-3.6, 5.1), (3.1, 5.2)):
        put("RopePost", place(x, y, ground_near(x, y), yaw=r.uniform(-8, 8)))

    def stand(name, x, y, yaw=0.0, scale=1.0, lift=0.0, lod=0):
        z = ground_near(x, y) if y < 7 else ground_far(x, y)
        put(name, place(x, y, z + lift, yaw, scale), lod)

    # Right of the path: the winch and its cargo.
    stand("Winch", 2.35, 1.7, yaw=-32)
    stand("CrateLarge", 4.3, 2.8, yaw=14)
    stand("CrateSmall", 4.25, 2.75, yaw=38, lift=1.0)
    stand("CrateSmall", 3.45, 3.45, yaw=-12)
    stand("Barrel", 5.15, 2.0)
    stand("Barrel", 5.6, 2.75)
    stand("Sack", 4.55, 1.55, yaw=30)
    stand("RopeCoil", 1.45, 0.35, yaw=60)
    stand("Lantern", 1.65, 4.25, yaw=180)
    stand("Plank", 3.2, -0.2, yaw=24)
    stand("ElasticBall", 1.25, 2.95, yaw=20)

    # Left of the path: ruins and the old oak.
    stand("RuinArch", -5.0, 3.0, yaw=34)
    stand("RuinColumn", -6.9, 0.8)
    stand("RuinColumnBroken", -3.55, 0.9, yaw=24)
    stand("Signpost", -2.15, 2.4, yaw=12)
    stand("Stump", -3.9, -1.5, scale=0.85)
    stand("Mushrooms", -3.2, -1.7)
    stand("LogFallen", -6.0, -0.9, yaw=62)

    stand("RockLarge", -7.4, -2.6, yaw=40, scale=1.15)
    stand("RockMedium", -3.7, -3.4, yaw=10)
    stand("RockLarge", 7.6, 0.6, yaw=200)
    stand("RockMedium", 4.3, -2.0, yaw=130, scale=0.9)
    stand("RockSmall", 2.6, -2.9, yaw=60)
    stand("PineTall", -9.0, -1.0, yaw=20)
    stand("PineMedium", -8.4, 4.4, yaw=100)
    stand("Oak", 8.3, 4.2, yaw=40)
    stand("PineTall", 10.5, -0.5, yaw=200)
    stand("PineMedium", 9.0, -4.5, yaw=80)
    stand("PineMedium", -7.6, -6.0, yaw=10)
    stand("PineYoung", 6.7, 4.6)
    stand("PineYoung", -6.9, 5.0, yaw=50)

    for i in range(900):
        x, y = r.uniform(-9, 9), r.uniform(-9, 5.3)
        if path_distance(x, y) < 0.95:
            continue
        kind = r.choices(("GrassTuft", "Fern", "Flowers", "GrassTall", "Bush"), (74, 9, 11, 3, 3))[0]
        if kind != "GrassTuft" and (abs(x) < 2.6 and y < 3 or 1.0 < x < 6.2 and -1 < y < 4.4):
            continue
        stand(kind, x, y, yaw=r.uniform(0, 360), scale=r.uniform(0.7, 1.15),
              lod=0 if y < 2 else 1)

    # Far shelf.
    stand("RuinWall", -5.2, 22.0, yaw=16, lod=1)
    stand("RuinWallLow", 5.6, 21.4, yaw=-22, lod=1)
    stand("RuinStairs", 2.6, 24.5, yaw=-12)
    stand("WaterWheel", 7.6, 17.2, yaw=90, lift=-3.0)
    stand("Crane", 4.2, 20.0, yaw=-30)
    stand("Trebuchet", -3.9, 27.0, yaw=200)
    stand("AutumnTree", -8.4, 21.0, yaw=10)
    stand("DeadTree", 8.8, 23.0, yaw=60)
    for i in range(130):
        x, y = r.uniform(-13, 13), r.uniform(19.5, 43)
        if path_distance(x, y) < 2.2 or (abs(x) < 7.5 and y < 31):
            continue
        stand(r.choice(("PineTall", "PineMedium", "PineMedium", "PineYoung", "Oak")), x, y,
              yaw=r.uniform(0, 360), scale=r.uniform(0.8, 1.2), lod=1)
    for i in range(260):
        x, y = r.uniform(-10, 10), r.uniform(18.6, 30)
        if path_distance(x, y) > 1.0:
            stand(r.choice(("GrassTuft", "GrassTuft", "GrassTuft", "Bush", "Fern", "RockSmall")), x, y,
                  yaw=r.uniform(0, 360), lod=1)


def label(image, path):
    draw = ImageDraw.Draw(image)
    text = "Preview rendered outside Unity"
    size = round(image.height * 0.022)
    try:
        font = ImageFont.truetype("DejaVuSans-Bold.ttf", size)
    except OSError:
        font = ImageFont.load_default(size)
    w = draw.textlength(text, font=font)
    pad = size // 2
    draw.rectangle((image.width - w - pad * 3, image.height - size - pad * 3, image.width, image.height - pad),
                   fill=(12, 14, 18))
    draw.text((image.width - w - pad * 1.5, image.height - size - pad * 2.1), text, fill=(255, 255, 255),
              font=font)
    image.save(path)


VIEWS = {
    "gorge": dict(eye=(0.6, -6.6, 4.7), target=(-0.35, 7.5, 0.1), fov=54, focus=(0, 9, 0), radius=32),
    "yard": dict(eye=(-0.6, -3.1, 2.25), target=(3.0, 2.6, 0.55), fov=48, focus=(2, 3, 0), radius=12),
    "ruins": dict(eye=(1.0, -3.4, 2.0), target=(-4.6, 2.4, 1.05), fov=50, focus=(-4, 2, 0), radius=12),
}


def main(out, views):
    renderer = Renderer(1920, 1080)
    build(renderer)
    for name in views or VIEWS:
        path = Path(out) / f"{name}.png"
        path.parent.mkdir(parents=True, exist_ok=True)
        label(renderer.render(path=None, **VIEWS[name]), path)
        print(path)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2:])
