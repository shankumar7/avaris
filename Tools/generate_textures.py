"""Generates every texture in Assets/Avaris/Art/Textures. Original, tileable, no external sources.
Usage: python3 Tools/generate_textures.py"""
import pathlib, struct, zlib
import numpy as np

OUT = pathlib.Path(__file__).resolve().parent.parent / "Assets" / "Avaris" / "Art" / "Textures"
N = 512
rng = np.random.default_rng(7)

def fbm(beta, low=1, high=None, stretch=(1.0, 1.0), size=N):
    """Tileable noise from a filtered spectrum, normalised to 0..1."""
    f = np.fft.fftfreq(size) * size
    fy, fx = np.meshgrid(f * stretch[1], f * stretch[0], indexing="ij")
    r = np.hypot(fx, fy); r[0, 0] = 1
    amp = r ** (-beta); amp[r < low] = 0
    if high: amp[r > high] = 0
    n = np.fft.ifft2(np.fft.fft2(rng.standard_normal((size, size))) * amp).real
    lo, hi = np.percentile(n, [0.5, 99.5])
    return np.clip((n - lo) / (hi - lo), 0, 1)

def normal_map(h, strength):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength
    n = np.dstack([-dx, dy, np.ones_like(h)])  # OpenGL convention: +Y up
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 0.5 + 0.5

def save(name, img):
    a = (np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8)
    if a.ndim == 2: a = np.dstack([a] * 3)
    h, w, _ = a.shape
    raw = b"".join(b"\0" + a[y].tobytes() for y in range(h))
    chunk = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    (OUT / name).write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0))
                             + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))

OUT.mkdir(parents=True, exist_ok=True)

def detail_grey(signal, contrast):
    """Neutral grey detail map centred at 0.5 for URP/Lit _DetailAlbedoMap."""
    return np.clip(0.5 + (signal - signal.mean()) * contrast, 0.0, 1.0)

# Sandstone. Broad mineral beds with a broken lip and occasional shallow pores.
# Keep the relief quiet on the faces that carry inscriptions.
grain = fbm(0.6, 24)
blotch = fbm(1.6, 1, 32)
strata = fbm(1.2, 3, 72, stretch=(6.0, 1.0))
pits = np.clip((fbm(1.0, 12, 64) - 0.74) * 4, 0, 1)
beds = 0.5 + 0.5 * np.tanh((strata + 0.22 * (blotch - 0.5) - 0.49) * 5)
stone = 0.42 * beds + 0.42 * blotch + 0.16 * grain - 0.34 * pits
save("stone_detail.png", detail_grey(stone, 0.22))
save("stone_normal.png", normal_map(stone, 1.65))

# Sand. Two overlapping sets of wind ridges fork where their phases drift apart.
# A steep lee face catches the raking sun. Finer grains mostly affect colour.
y, x = np.mgrid[0:N, 0:N] / N
warp = fbm(2.1, 1, 9) - 0.5
warp2 = fbm(1.9, 1, 12) - 0.5
wind = fbm(1.8, 1, 8)
phase = 2 * np.pi * (14 * y + 1.35 * warp + 0.28 * np.sin(2 * np.pi * x))
cross = 2 * np.pi * (16 * y + x + 1.5 * warp2)
ripple = (0.65 + 0.35 * wind) * np.sin(phase + 0.48 * np.sin(phase))
ripple += (0.85 - 0.70 * wind) * np.sin(cross)
sand_fine = fbm(0.35, 30)
sand_broad = fbm(1.7, 1, 40)
grit = fbm(0.4, 30)
save("sand_normal.png", normal_map(ripple + 0.18 * grit, 0.88))
save("sand_detail.png", detail_grey(0.25 * sand_fine + 0.40 * sand_broad + 0.14 * ripple, 0.24))

# Neutral greyscale cloud noise used by the portal surface and water drift (V4).
save("noise.png", np.clip(0.55 * fbm(1.5, 1) + 0.45 * fbm(1.2, 3), 0.0, 1.0))

# Bark and timber share a warm grain. Broad plates split along the trunk, with
# finer fibres that follow the same bend. V points up on vertical mesh faces.
rng = np.random.default_rng(19)
bend = fbm(1.7, 1, 10, stretch=(1, 2)) - 0.5
fibres = fbm(1.0, 8, 125, stretch=(1, 10))
plates = fbm(1.3, 3, 42, stretch=(1, 6))
flow = 2 * np.pi * (13 * x + 1.45 * bend + 0.52 * plates)
splits = (0.5 + 0.5 * np.cos(flow)) ** 5
grain = 0.5 + 0.5 * np.cos(3 * flow + 4 * fibres)
flecks = fbm(0.7, 25, 180, stretch=(1, 3))
cracks = np.clip((fibres + 0.35 * flecks - 0.85) * 5, 0, 1)
wood = 0.44 * plates + 0.19 * fibres + 0.12 * grain + 0.16 * flecks
wood -= 0.23 * cracks + splits * (0.12 + 0.45 * fibres)
save("bark_detail.png", detail_grey(wood, 0.36))
save("bark_normal.png", normal_map(wood, 1.35))

# Moss. Rounded cushions sit in darker seams, with short tufts over their tops.
rng = np.random.default_rng(29)
growth = fbm(1.7, 2, 10)
patches = fbm(1.1, 6, 32)
tufts = fbm(0.8, 35, 145)
cushions = np.sqrt(np.clip(1.3 * patches + 0.4 * growth - 0.36, 0, 1))
moss = 0.42 * cushions + 0.32 * growth + 0.26 * tufts
save("moss_detail.png", detail_grey(moss, 0.38))
save("moss_normal.png", normal_map(moss, 1.55))

# Slow water. Two scales of crossing wavelets give broken reflections without
# sharp granular highlights. StillSheet uses a clear tint instead of this map.
rng = np.random.default_rng(37)
swell = fbm(1.5, 3, 14, stretch=(2, 1), size=256)
wavelets = fbm(1.2, 12, 38, stretch=(1, 2), size=256)
save("water_normal.png", normal_map(swell + 0.25 * wavelets, 0.95))

# Light hammer marks bend the reflection on gold without darkening small glyphs.
rng = np.random.default_rng(43)
dents = fbm(0.8, 6, 15, size=128)
gold = 1 - np.square(np.clip(1.25 * dents - 0.16, 0, 1))
save("gold_normal.png", normal_map(gold, 0.29))
print("textures written to", OUT)
