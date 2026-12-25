#!/usr/bin/env python3
"""Make the shared surface-detail map: one tiling RGBA image, 0.5 is neutral.

R wood grain (runs along U), G stone, B metal, A fibre (rope, leaves, cloth).
One tile covers 2 m, so 1024 px gives about 5 mm per pixel.
"""

from pathlib import Path

import numpy as np
from PIL import Image

SIZE = 1024
OUT = Path(__file__).resolve().parents[2] / "Assets" / "Art" / "World" / "Textures" / "WorldDetail.png"


def noise(rng, fu, fv, sharp=1.6):
    """Periodic noise: fu and fv are feature counts across the tile."""
    spectrum = np.fft.fft2(rng.standard_normal((SIZE, SIZE)))
    f = np.fft.fftfreq(SIZE, 1 / SIZE)
    u, v = np.meshgrid(f, f)
    radius = np.sqrt((u / fu) ** 2 + (v / fv) ** 2)
    band = np.exp(-(radius - 1) ** 2 * sharp)
    out = np.real(np.fft.ifft2(spectrum * band))
    return (out / (out.std() + 1e-9)).astype(np.float32)


def scratches(rng, count, length, width, value):
    canvas = np.zeros((SIZE, SIZE), np.float32)
    for _ in range(count):
        x, y = rng.uniform(0, SIZE, 2)
        a = rng.uniform(0, np.pi)
        for t in np.linspace(0, rng.uniform(*length), 90):
            px, py = int(x + np.cos(a) * t) % SIZE, int(y + np.sin(a) * t) % SIZE
            for w in range(width):
                canvas[(py + w) % SIZE, px] = value
    return canvas


def wood(rng):
    v = np.linspace(0, 1, SIZE, endpoint=False, dtype=np.float32)[:, None]
    warp = noise(rng, 2, 5) * 0.012 + noise(rng, 5, 14) * 0.004
    rings = np.sin((v + warp) * 2 * np.pi * 34)
    lines = -np.clip(rings - 0.55, 0, None) * 0.55
    grain = noise(rng, 3, 90) * 0.035 + noise(rng, 10, 220) * 0.022
    blotch = noise(rng, 3, 8) * 0.035
    checks = -np.clip(noise(rng, 6, 70) - 2.1, 0, None) * 0.16
    return 0.53 + lines + grain + blotch + checks


def stone(rng):
    broad = noise(rng, 5, 5) * 0.038 + noise(rng, 13, 13) * 0.03
    fine = noise(rng, 48, 48) * 0.022 + noise(rng, 160, 160) * 0.018
    ridge = noise(rng, 7, 9, 2.4)
    cracks = -np.exp(-(ridge / 0.075) ** 2) * np.clip(noise(rng, 4, 4) - 0.2, 0, 1) * 0.24
    pits = -np.clip(noise(rng, 90, 90) - 2.0, 0, None) * 0.13
    return 0.51 + broad + fine + cracks + pits


def metal(rng):
    base = noise(rng, 6, 6) * 0.022 + noise(rng, 200, 200) * 0.012
    wear = np.clip(noise(rng, 11, 11) - 1.2, 0, None) * 0.06
    return 0.5 + base + wear + scratches(rng, 150, (14, 110), 1, 0.16)


def fibre(rng):
    strands = noise(rng, 9, 62) * 0.075 + noise(rng, 30, 180) * 0.04
    return 0.5 + strands + noise(rng, 4, 4) * 0.035


def main():
    channels = []
    for i, make in enumerate((wood, stone, metal, fibre)):
        image = make(np.random.default_rng(2600 + i))
        image = image - image.mean() + 0.5
        channels.append((np.clip(image, 0.08, 0.92) * 255 + 0.5).astype(np.uint8))
    OUT.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(np.dstack(channels), "RGBA").save(OUT)
    print(OUT, OUT.stat().st_size // 1024, "KB")


if __name__ == "__main__":
    main()
