#!/usr/bin/env python3
"""Draws the app icon: the broken ring of the portal over dark dunes. Original, no external sources.

    python3 Tools/generate_icon.py            needs numpy, and ffmpeg to write the PNG
"""
import subprocess
from pathlib import Path

import numpy as np

OUT = Path(__file__).resolve().parent.parent / "Assets/Avaris/Art/Icon/icon.png"
SIZE, FINE = 1024, 2  # Drawn twice as large, then halved, so that every edge is smooth.

n = SIZE * FINE
y, x = np.mgrid[0:n, 0:n] / n * 2 - 1
colour = lambda text: np.array([int(text[i:i + 2], 16) for i in (0, 2, 4)]) / 255
mix = lambda a, b, share: a + (b - a) * np.clip(share, 0, 1)[..., None]

# Dusk, brighter behind the ring.
centre = -0.10
radius = np.hypot(x, y - centre)
picture = mix(colour("12303c"), colour("d9894a"), (y + 1.0) / 1.75)
picture = mix(picture, colour("ffd9a0"), np.exp(-(radius / 0.55) ** 2) * 0.55)


def cover(mask, tone):
    global picture
    picture = np.where(mask[..., None], tone, picture)


# The ring, open at the upper right, lit from the left.
angle = np.degrees(np.arctan2(x, -(y - centre))) % 360  # Clockwise from the top.
ring = (radius > 0.45) & (radius < 0.66) & ((angle < 22) | (angle > 74))
light = np.clip(0.5 - 0.5 * (x * 0.8 + (y - centre) * 0.6) / np.maximum(radius, 0.01), 0, 1)
cover(ring, mix(colour("8a4f27"), colour("f2c98d"), light))
cover(ring & (radius < 0.485), mix(colour("5e3218"), colour("a8683a"), 1 - light))
cover(ring & (radius > 0.545) & (radius < 0.575), colour("2f8f8a"))
# The light that is still in it.
cover(radius < 0.17, colour("bff8f2"))
cover(radius < 0.13, colour("ffffff"))
glow = np.exp(-np.maximum(radius - 0.17, 0) / 0.085) * (radius >= 0.17) * (radius < 0.45)
picture = mix(picture, colour("8ff0e6"), glow * 0.75)

# Two dunes in front.
cover(y > 0.50 + 0.10 * np.sin(x * 2.2 + 0.6), colour("a5602f"))
cover(y > 0.68 - 0.13 * np.sin(x * 2.0 - 0.3), colour("4a2a1c"))

small = np.broadcast_to(picture, (n, n, 3)).reshape(SIZE, FINE, SIZE, FINE, 3).mean((1, 3))
OUT.parent.mkdir(parents=True, exist_ok=True)
subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{SIZE}x{SIZE}", "-i", "-", "-map_metadata", "-1", str(OUT)],
               input=(small * 255 + 0.5).astype(np.uint8).tobytes(), check=True)
print("icon written to", OUT)
