#!/usr/bin/env python3
"""Makes the trailer from the drawn pictures: titles, colour, grain, music.

    python3 cut.py PICTURES SPLASH.mp4 SONG OUT.mp4 [--from SECONDS] [--to SECONDS] [--still SECONDS,... FOLDER]

PICTURES holds what the workflow "Paper model" leaves: SHOT_FRAME.jpg. Needs numpy, opencv-python-headless, pillow and ffmpeg.
"""
import argparse, bisect, math, subprocess, tempfile, zlib
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from shots import SHOTS, BAR, FIRST, RATE, LAST, S, at_bar
HERE = Path(__file__).resolve().parent
WIDE, HIGH = 1920, 1080
RED = np.float32([38, 28, 214])   # Blue, green, red
norm = lambda v: v / np.linalg.norm(v)

# --- Titles: they stand in the space of the model, so that the camera passes them.
# shot, from and until (bars after the start of the shot), small line, large line, place on the picture where its left end stands (share of width and height,
# at the middle of its time), distance in metres, height of the letters as a share of the picture, turned, leaned and rolled by degrees
TITLES = [
    ('table', .75, 2.93, 'A GAME BY', 'SHANKUMAR', .165, .28, 5.0, .085, -14, -12, 2),
    ('street', .30, 2, 'THE LOST SANDS', 'STREET OF SHADOWS', .50, .80, 7.0, .066, -16, 0, 6),
    ('gate', .25, 2, 'THE LOST SANDS', 'THE GATE OF AWAKENING', .325, .87, 16, .066, 0, -30, 0),
    ('scales', .10, 1, 'THE LOST SANDS', 'THE WEIGHING HALL', .575, .60, 6.5, .064, -12, 0, 2),
    ('mill', .40, 2, 'THE SILENT FOREST', 'THE QUIET MILL', .36, .92, 9.0, .066, 0, 0, 0),
    ('granary', .10, 1, 'THE LOST SANDS', 'THE GRANARY OF HOURS', .06, .87, 4.0, .068, 14, 0, 6),
    ('colossus', .25, 1.5, 'THE LOST SANDS', 'THE BURIED COLOSSUS', .055, .86, 13, .070, 12, 0, 4),
    ('meridian', .10, 1, 'THE LOST SANDS', 'MERIDIAN', .07, .86, 16, .088, 0, -30, 5),
    ('roots', .10, 1, 'THE SILENT FOREST', 'ROOT AND LINTEL', .585, .84, 7, .070, -10, 0, 3),
    ('bridges', .10, 1, 'THE SILENT FOREST', 'THE TURNING BRIDGE', .07, .89, 11, .066, 8, -14, 3),
    ('still', .10, 1, 'THE SILENT FOREST', 'STILL WATER', .66, .52, 8, .066, -8, 0, 0),
    ('choir', .10, 1, 'THE SILENT FOREST', 'CANOPY CHOIR', .07, .27, 8, .078, 12, 0, 3),
    ('sluice', .10, 1, 'THE SILENT FOREST', 'THE LAST SLUICE', .355, .88, 11, .068, 0, -22, 0),
    ('maker', .20, 1.5, 'DEVELOPER', 'SHANKUMAR', .485, .50, 7.5, .118, -8, 0, 0),
    ('maker', .50, 1.5, '', 'GITHUB.COM/SHANKUMAR7', .485, .625, 7.5, .046, -8, 0, 0),
    ('finale', 1.5, 9, 'AVAILABLE FOR', 'MAC AND ANDROID', .026, .70, 0, .0530, 0, 0, 0),
    ('finale', 2.0, 9, 'ON GITHUB', 'DOWNLOAD NOW', .672, .70, 0, .0560, 0, 0, 0),
    ('finale', 2.25, 9, '', 'GITHUB.COM/SHANKUMAR7/AVARIS', .672, .770, 0, .0264, 0, 0, 0),
]
FONT = lambda size, kept={}: kept.setdefault(size, ImageFont.truetype(str(HERE / 'stencil.ttf'), size))
CAP = .73   # Height of a capital as a share of the font size

def spaced(text, size, gap):
    x, out = 0.0, []
    for c in text: out.append((c, x)); x += FONT(size).getlength(c) + size * gap
    return out, x - size * gap

def lettering(small, large, t, left, seed):
    """The title as a mask, t seconds after it began and with so many seconds left. One unit is the height of a capital."""
    U = 150; r = np.random.default_rng(seed); size = int(U / CAP); little = int(size * .34)
    big, wide = spaced(large, size, .045); line, _ = spaced(small, little, .10)
    x0, y0 = U * 3, U * 2.6; W, H = int(wide + U * 7), int(U * 5)
    im = Image.new('L', (W, H), 0); d = ImageDraw.Draw(im)
    def letters(items, size, y, first, lasts):
        for c, x in items:
            on = first + r.uniform(0, lasts); off = r.uniform(.0, .16); flick = r.uniform(.05, .11)
            if t < on or left < off: continue
            if on + flick < t < on + flick + .045: continue   # Every letter goes out once more before it stays.
            d.text((x0 + x, y), c, font=FONT(size), fill=255, anchor='ls')
    letters(big, size, y0, .10, .42); letters(line, little, y0 - U * 1.32, .02, .25)
    k = S(0, .42, t) * S(0, .14, left + .02); long = S(.1, 1.1, t) * S(0, .14, left + .02); w = max(3, U // 26)
    if small: d.line([x0 - U * .25, y0 + U * .30, x0 - U * .25 + (wide + U * .75) * k, y0 + U * .30], 255, w)
    if small: d.line([x0, y0 - U * 1.18, x0 + (little * len(small) * .52) * k, y0 - U * 1.18], 215, max(2, w // 2))
    if small: d.line([x0 + wide + U * .32, y0 + U * .30 - U * 1.05 * long, x0 + wide + U * .32, y0 + U * .30 + U * .5 * long], 235, max(2, w // 2))
    m = np.asarray(im, np.float32) / 255
    # Worn a little, like print on card.
    wear = cv2.resize(r.random((H // 5, W // 5)).astype(np.float32), (W, H), interpolation=cv2.INTER_CUBIC)
    return m * np.clip(1.32 - .55 * wear, .55, 1), (x0, y0, U)

def basis(camera):
    at, to, fov, roll, *_ = camera; at, to = np.array(at, float), np.array(to, float); f = norm(to - at)
    right = norm(np.cross(f, (0, 0, 1))); up = np.cross(right, f); a = math.radians(roll)
    return at, f, right * math.cos(a) + up * math.sin(a), up * math.cos(a) - right * math.sin(a), WIDE / 2 / math.tan(math.radians(fov) / 2)

def project(camera, points):
    at, f, r, u, z = basis(camera); p = np.asarray(points, float) - at; d = p @ f
    return np.float32(np.stack([WIDE / 2 + z * (p @ r) / d, HIGH / 2 - z * (p @ u) / d], -1))

def turned(v, axis, degrees):
    a = math.radians(degrees); return v * math.cos(a) + np.cross(axis, v) * math.sin(a) + axis * (axis @ v) * (1 - math.cos(a))

def paint(picture, mask, colour, strength=1.0):
    m = np.clip(mask, 0, 1)[..., None] * strength; return picture * (1 - m) + colour * m

def titles(picture, shot, seconds, camera, length):
    cover = np.zeros((HIGH, WIDE), np.float32)
    for i, (name, a, b, small, large, x, y, depth, high, yaw, lean, roll) in enumerate(TITLES):
        a, b = a * BAR, min(b * BAR, length + 9 if b * BAR >= length - .02 else b * BAR)
        if name != shot or not a <= seconds < b: continue
        mask, (x0, y0, U) = lettering(small, large, seconds - a, b - seconds, 100 + i); H, W = mask.shape
        here = np.float32([[0, 0], [W, 0], [W, H], [0, H]])
        if depth:
            at, f, r, u, z = basis(camera((a + min(b, length)) / 2)); size = high * HIGH * depth / z   # Metres
            p = at + depth * (f + r * (x - .5) * WIDE / z - u * (y - .5) * HIGH / z)
            r2 = turned(turned(r, f, -roll), u, -yaw); u2 = turned(turned(u, f, -roll), r2, lean)
            there = project(camera(seconds), [p + r2 * (q[0] - x0) / U * size - u2 * (q[1] - y0) / U * size for q in here])
        else: there = np.float32([[x * WIDE + (q[0] - x0) / U * high * HIGH, y * HIGH + (q[1] - y0) / U * high * HIGH] for q in here])
        cover = np.maximum(cover, cv2.warpPerspective(cv2.GaussianBlur(mask, (0, 0), .9), cv2.getPerspectiveTransform(here, there), (WIDE, HIGH), flags=cv2.INTER_AREA))
    shade = cv2.GaussianBlur(cover, (0, 0), 7)[..., None]   # The letters keep a little light from what is behind them.
    return paint(picture * (1 - .30 * shade), cover, RED), cover

def logo(picture, t, camera):
    """The sign of Avaris is the broken ring over the gate. It is measured in red, then lit, then named."""
    c, over = np.array((0, 14.0, 10.5)), np.zeros((HIGH, WIDE), np.float32); fine = 8
    def path(points, wide, k=1.0):
        q = points[:max(2, int(len(points) * k))]; cv2.polylines(over, [np.int32(q * 2 ** 4)], False, 1.0, wide, cv2.LINE_AA, 4)
    circle = lambda q, a=0.0, b=360.0, n=200: project(camera(t), [c + q * np.array((math.sin(math.radians(v)), 0, math.cos(math.radians(v)))) for v in np.linspace(a, b, n)])
    k = S(1.05, 2.3, t); out = 1 - .0 * t
    if k > 0:
        path(circle(4.08, 74, 74 + 308), 4, k); path(circle(5.2, -60, 300), 1, k); path(circle(2.62, 180, 540), 1, S(1.3, 2.4, t))
        for a, b in (((-15, 0), (15, 0)), ((0, -10.6), (0, 6.2))): path(project(camera(t), [c + np.array((a[0] + (b[0] - a[0]) * v, 0, a[1] + (b[1] - a[1]) * v)) for v in np.linspace(.5 - k / 2, .5 + k / 2, 30)]), 1)
    picture = paint(picture, cv2.GaussianBlur(over, (0, 0), .6), RED, .85 * (1 - .55 * S(2.6, 3.6, t)))
    # The name: letters far apart that come together, wiped in along a line.
    if t > 1.75:
        size, r = 236, np.random.default_rng(4); gap = .10 + .22 * (1 - S(1.75, 4.6, t)) ** 2; items, wide = spaced('AVARIS', size, gap); x0, y0 = WIDE / 2 - wide / 2, 318
        im = Image.new('L', (WIDE, HIGH), 0); d = ImageDraw.Draw(im)
        for i, (l, x) in enumerate(items):
            on = 1.8 + (.0, .30, .15, .45, .24, .38)[i]
            if t < on or on + .09 < t < on + .14: continue
            d.text((x0 + x, y0), l, font=FONT(size), fill=255, anchor='ls')
        d.line([WIDE / 2 - (wide / 2 + 90) * S(1.7, 2.6, t), y0 + 34, WIDE / 2 + (wide / 2 + 90) * S(1.7, 2.6, t), y0 + 34], 255, 5)
        for s in (-1, 1):
            q = WIDE / 2 + s * (wide / 2 + 62); v = S(2.2, 3.0, t); 
            if v > 0: d.line([q, y0 + 34 - 210 * v, q, y0 + 34 + 60 * v], 235, 2)
        m = np.asarray(im, np.float32) / 255; hit = math.exp(-max(0, t - 2.4) * 5) if t > 2.4 else 0
        picture = paint(picture, m, RED + np.float32([190, 200, 41]) * hit)
        picture += cv2.GaussianBlur(cv2.resize(m, (480, 270)), (0, 0), 9).repeat(4, 0).repeat(4, 1)[..., None] * RED * (.10 + .55 * hit)
    if t > 4.6:
        im = Image.new('L', (WIDE, HIGH), 0); d = ImageDraw.Draw(im); d.text((WIDE / 2, HIGH - 30), NOTICE, font=ImageFont.truetype(str(HERE.parents[2] / 'Assets/Avaris/Art/Fonts/Jost-Variable.ttf'), 19), fill=255, anchor='ms')
        picture = paint(picture, np.asarray(im, np.float32) / 255, np.float32([176, 172, 168]), .9 * S(4.6, 5.3, t))
    return picture
NOTICE = ('Music: “My Life Is Going On”, Cecilia Krull.   Avaris is not sponsored by or affiliated with Unity Technologies or its affiliates. '
          'Unity is a trademark or registered trademark of Unity Technologies or its affiliates in the U.S. and elsewhere.')

# --- Colour
class Grade:
    """Nearly black and white: blue-green in the dark, a breath of warmth in the light. Only red stays a colour."""
    def __init__(self):
        x = np.linspace(0, 1, 1024); c = np.clip((x - .022) * 1.16, 0, 1); c = c + .55 * (c * c * (3 - 2 * c) - c); c = np.clip(c, 0, 1) ** 1.02
        dark, light = np.clip(1 - x / .42, 0, 1) ** 1.2, np.clip((x - .5) / .5, 0, 1)
        self.table = np.stack([c * (1.045 + .10 * dark - .035 * light) + .010 * dark, c * (1.0 + .015 * dark - .012 * light) + .005 * dark, c * (.975 - .10 * dark + .035 * light) + .002 * dark], -1).astype(np.float32) * 255
        y, x = np.mgrid[-1:1:HIGH * 1j, -1:1:WIDE * 1j].astype(np.float32); self.corner = (1 - .42 * np.clip(x * x * .62 + y * y * .52 - .10, 0, 1) ** 1.25)[..., None]
        r = np.random.default_rng(5); self.grain = [cv2.GaussianBlur(r.normal(0, 1, (HIGH, WIDE)).astype(np.float32), (0, 0), .75)[..., None] for _ in range(8)]
    def __call__(self, p, number):
        light = p[..., 1] * .72 + p[..., 0] * .10 + p[..., 2] * .18; red = np.clip(p[..., 2] - np.maximum(p[..., 1], p[..., 0]) - 3, 0, 255)
        out = self.table[np.clip(light * 4.01, 0, 1023).astype(np.int32)]
        out[..., 2] += red * .95; out[..., 1] -= red * .10; out[..., 0] -= red * .06
        s = cv2.resize(out, (WIDE // 4, HIGH // 4), interpolation=cv2.INTER_AREA); s = s * np.clip((s.max(-1, keepdims=True) - 175) / 80, 0, 1)
        near, far = cv2.GaussianBlur(s, (0, 0), 4), cv2.GaussianBlur(s, (0, 0), 26)
        glow = near * .16 + far * .20 + far * np.float32([.02, .03, .13])   # Bright edges bleed a little red, as film does.
        return 255 - (255 - np.clip(out, 0, 255)) * (255 - np.clip(cv2.resize(glow, (WIDE, HIGH)), 0, 255)) / 255
    def finish(self, p, number):
        p = p * self.corner; l = p.mean(-1, keepdims=True) / 255
        return p + self.grain[number * 5 % 8] * (2.2 + 7.5 * np.sqrt(np.clip(l, 0, 1)) * (1 - .55 * l))

STATE = {}
def frame(number, pictures, splash):
    g = STATE.setdefault('grade', Grade()); name = next(n for n, (a, b, _) in SHOTS.items() if a <= number < b); a, b, shot = SHOTS[name]; k = number - a; t = k / RATE
    if not shot:   # What Unity shows stays exactly as it is.
        return cv2.imread(str(splash / f'{k + 1:04}.png'))
    have = STATE.setdefault(name, sorted(int(p.stem[len(name) + 1:]) for p in pictures.glob(name + '_*.*')))
    nearest = min(have, key=lambda h: abs(h - k)); p = cv2.imread(str(next(pictures.glob(f'{name}_{nearest:04}.*')))).astype(np.float32)
    p = cv2.resize(p, (WIDE, HIGH), interpolation=cv2.INTER_LANCZOS4); p = np.clip(p + .45 * (p - cv2.GaussianBlur(p, (0, 0), 1.3)), 0, 255)
    if name == 'finale' and t < 2.5:   # The quick way back at first is blurred as a shutter would do it, about the gate.
        rim = np.array([(-7, 14, 1), (7, 14, 1), (0, 14, 13)]); one, two = project(shot.camera(t), rim), project(shot.camera(t + .55 / RATE), rim); steps = int(np.clip(np.abs(two - one).max() / 1.5, 1, 14))
        if steps > 1: p = sum(cv2.warpAffine(p, cv2.getAffineTransform(one, one + (two - one) * i / (steps - 1)), (WIDE, HIGH), borderMode=cv2.BORDER_REPLICATE) for i in range(steps)) / steps
    p = g(p, number); p, _ = titles(p, name, t, shot.camera, shot.T)
    if name == 'finale': p = logo(p, t, shot.camera)
    # The camera breathes, and feels the beat once the drums are in.
    beats = (number / RATE - FIRST) / (BAR / 4); since = (beats - math.floor(beats)) * BAR / 4; loud = at_bar(12) - .02 <= number / RATE < at_bar(21)
    kick = (math.exp(-since * 9) * (.0055 if beats % 2 < 1 else .003)) if loud else 0; new = math.exp(-t * 7) * (.022 if name == 'colossus' else .010 if loud else 0)
    z = 1.006 + kick + new; dx, dy = .8 * math.sin(number * .37) + .5 * math.sin(number * .83), .8 * math.sin(number * .29 + 1) + .4 * math.sin(number * .71)
    p = cv2.warpAffine(p.astype(np.float32), np.float32([[z, 0, WIDE / 2 * (1 - z) + dx], [0, z, HIGH / 2 * (1 - z) + dy]]), (WIDE, HIGH), flags=cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)
    flash = math.exp(-t * 11) * (.55 if name == 'colossus' else .30 if name == 'finale' else 0)
    if flash > .01: p = p + (255 - p) * flash * np.float32([.92, .96, 1])
    end = min(1, (LAST - 1 - number) / RATE / .75)
    return np.clip(g.finish(p, number) * end + np.random.default_rng(number).random((HIGH, WIDE, 1)).astype(np.float32) - .5, 0, 255).round().astype(np.uint8)

def block(job):
    first, last, pictures, splash, out = job; cv2.setNumThreads(1)
    w = subprocess.Popen(['ffmpeg', '-v', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'bgr24', '-s', f'{WIDE}x{HIGH}', '-r', str(RATE), '-i', '-', '-vf', 'scale=out_color_matrix=bt709:out_range=tv:flags=accurate_rnd+full_chroma_int', '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '8',
                          '-pix_fmt', 'yuv420p', '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709', str(out)], stdin=subprocess.PIPE)
    for n in range(first, last): w.stdin.write(frame(n, pictures, splash).tobytes())
    w.stdin.close(); assert w.wait() == 0; return out

def main():
    o = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    for n in ('pictures', 'splash', 'song', 'out'): o.add_argument(n, type=Path)
    o.add_argument('--from', dest='first', type=float, default=0); o.add_argument('--to', dest='last', type=float, default=LAST / RATE); o.add_argument('--still'); o.add_argument('--quality', default='19')
    c = o.parse_args()
    with tempfile.TemporaryDirectory(dir=c.out.resolve().parent) as d:
        d = Path(d); subprocess.run(['ffmpeg', '-v', 'error', '-ss', '3.9', '-i', str(c.splash), '-frames:v', str(SHOTS['splash'][1] + 1), '-vf', f'scale={WIDE}:{HIGH}', str(d / '%04d.png')], check=True)
        if c.still:
            c.out.mkdir(exist_ok=True); times = [float(x) for x in c.still.split(',')]
            with ProcessPoolExecutor(4) as pool:
                for t, p in zip(times, pool.map(frame, [int(t * RATE) for t in times], [c.pictures] * len(times), [d] * len(times))): cv2.imwrite(str(c.out / f'{t:05.2f}.png'), p)
            return
        a, b = int(c.first * RATE), round(c.last * RATE); step = 40
        jobs = [(i, min(b, i + step), c.pictures, d, d / f'{i:05}.mp4') for i in range(a, b, step)]
        with ProcessPoolExecutor(4) as pool: parts = list(pool.map(block, jobs))
        (d / 'list').write_text(''.join(f"file '{p}'\n" for p in parts)); long = (b - a) / RATE
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'concat', '-safe', '0', '-i', str(d / 'list'), '-ss', str(a / RATE), '-i', str(c.song), '-map', '0:v', '-map', '1:a', '-af', f'apad,afade=t=out:st={max(0, long - .5):.2f}:d=0.5', '-t', f'{long:.4f}',
                        '-c:v', 'libx264', '-preset', 'slow', '-crf', c.quality, '-pix_fmt', 'yuv420p', '-profile:v', 'high', '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-c:a', 'aac', '-b:a', '256k', '-movflags', '+faststart', str(c.out)], check=True)
    print(c.out, f'{long:.2f} s')

if __name__ == '__main__': main()
