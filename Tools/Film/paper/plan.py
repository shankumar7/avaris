"""Draws the plans of Avaris that lie on the paper: signs, wheels, dials, elevations and measures. All original."""
import re, math, random
from pathlib import Path
from PIL import Image, ImageDraw
HERE = Path(__file__).resolve().parent; S = 4096
SIGNS = dict(re.findall(r'\["(\w+)"\] = "([^"]+)"', (HERE.parents[2] / 'Assets/Avaris/Core/Glyphs.cs').read_text()))
r = random.Random(7)
WRITTEN = 'dawn zenith dusk night eye water gate mountain star spiral twin seed'.split()
im = Image.new('RGB', (S, S), 'white'); d = ImageDraw.Draw(im)
INK, FAINT, RED = (70, 72, 78), (165, 168, 174), (205, 40, 45)

def sign(name, x, y, s, w=5, c=INK):
    for part in SIGNS[name].split(';'):
        k, *v = part.split(); v = [float(a) for a in v]
        if k == 'L': d.line([x + v[0]*s, y - v[1]*s, x + v[2]*s, y - v[3]*s], c, w)
        elif k == 'A': d.arc([x + (v[0]-v[2])*s, y - (v[1]+v[2])*s, x + (v[0]+v[2])*s, y - (v[1]-v[2])*s], -v[4], -v[3], c, w)
        elif k == 'D': d.ellipse([x + (v[0]-v[2])*s, y - (v[1]+v[2])*s, x + (v[0]+v[2])*s, y - (v[1]-v[2])*s], c)
def ring(x, y, q, w=3, c=INK): d.ellipse([x-q, y-q, x+q, y+q], outline=c, width=w)
def ray(x, y, a, p, q, w=3, c=INK): d.line([x+math.cos(a)*p, y+math.sin(a)*p, x+math.cos(a)*q, y+math.sin(a)*q], c, w)
def wheel(x, y, q, teeth, c=INK):
    pts = []
    for i in range(teeth * 4):
        a = i / teeth / 4 * math.tau; k = q if i % 4 in (0, 1) else q * .92; pts.append((x + math.cos(a)*k, y + math.sin(a)*k))
    d.line(pts + pts[:1], c, 4); ring(x, y, q*.8); ring(x, y, q*.18, 5); ring(x, y, q*.08)
    for i in range(8):
        a = i / 8 * math.tau; ring(x+math.cos(a)*q*.52, y+math.sin(a)*q*.52, q*.13)
    d.line([x-q*1.15, y, x+q*1.15, y], FAINT, 2); d.line([x, y-q*1.15, x, y+q*1.15], FAINT, 2)
def dial(x, y, q):
    names = 'eye water gate mountain star spiral twin seed'.split()
    for k in (1, .97, .76, .74, .52, .50, .28): ring(x, y, q*k, 4 if k in (1, .76, .52, .28) else 2)
    for j, k in enumerate((.865, .63, .40)):
        for i in range(8):
            a = (i + j*3) / 8 * math.tau; sign(names[(i*3+j) % 8], x+math.cos(a)*q*k, y+math.sin(a)*q*k, q*.07, 5)
    for i in range(72): ray(x, y, i/72*math.tau, q*1.02, q*(1.08 if i % 6 == 0 else 1.045), 3)
def words(x, y, wide, rows, h=26, c=INK):
    """Lines of Avarian writing."""
    for j in range(rows):
        q = x
        while q < x + wide * (1 if j < rows-1 else .6):
            sign(r.choice(WRITTEN), q, y + j*h*1.9, h*.42, 3, c); q += h * r.choice([1, 1, 1, 1.9])
def measure(x0, y0, x1, y1, c=INK):
    d.line([x0, y0, x1, y1], c, 2); a = math.atan2(y1-y0, x1-x0)
    for x, y in ((x0, y0), (x1, y1)): d.line([x-math.sin(a)*16, y+math.cos(a)*16, x+math.sin(a)*16, y-math.cos(a)*16], c, 3); 
def gate(x, y, u):
    """The front of the gate of Awakening."""
    P = lambda *p: d.line([(x+a*u, y-b*u) for a, b in p], INK, 4)
    for s in (-1, 1):
        P((s*3.2, 0), (s*3.9, 8), (s*7.6, 8), (s*8.4, 0), (s*3.2, 0))
        for i in range(1, 8): d.line([x+s*(3.2+.0875*i)*u, y-i*u, x+s*(8.4-.1*i)*u, y-i*u], FAINT, 2)
    P((-2.9, 0), (-2.9, 5.6), (2.9, 5.6), (2.9, 0)); P((-2, 0), (-2, 5), (2, 5), (2, 0)); ring(x, y-2.6*u, 1.4*u, 4); ring(x, y-2.6*u, .9*u); ring(x, y-2.6*u, .4*u)
    for k in (1.9, 2.5): d.arc([x-k*u, y-(8.2+k)*u, x+k*u, y-(8.2-k)*u], -30+0, 285, INK, 4)
    for i in range(5): d.line([x-(3+i*.25)*u, y+i*.22*u, x+(3+i*.25)*u, y+i*.22*u], INK, 3)
    measure(x-8.4*u, y+2*u, x+8.4*u, y+2*u); measure(x-9.4*u, y, x-9.4*u, y-8*u)

for i in range(0, S, 256): d.line([i, 0, i, S], (222, 224, 228), 2); d.line([0, i, S, i], (222, 224, 228), 2)
wheel(620, 640, 420, 44); wheel(1190, 980, 200, 22); wheel(1130, 420, 120, 14)
dial(3180, 860, 640); gate(1080, 2560, 84); dial(2560, 2500, 300)
wheel(3560, 2140, 260, 28); wheel(3180, 2320, 150, 16)
words(1560, 220, 760, 7, 34); words(120, 1300, 900, 4); words(1960, 1650, 620, 6); words(3000, 2760, 900, 5, 34); words(140, 2960, 1100, 3)
# The sky over the city, and a map of its canals.
for q in (150, 260, 400, 560): ring(720, 3560, q, 3)
for i in range(24): ray(720, 3560, i/24*math.tau, 560, 600, 3)
pts = [(720+math.cos(a)*q, 3560+math.sin(a)*q) for a, q in ((.4, 150), (1.7, 260), (2.9, 400), (4.0, 560), (5.4, 400))]
for a, b in zip(pts, pts[1:]): d.line([a, b], INK, 3)
for p in pts: ring(*p, 16, 5)
for j in range(9):
    y = 3150 + j*92; x = 1560
    while x < 3900:
        w = r.choice([90, 140, 200, 260]); 
        if r.random() < .82: d.rectangle([x, y, min(x+w-14, 3900), y+78], outline=INK, width=3)
        if r.random() < .16: d.line([x, y, x+w-14, y+78], FAINT, 2)
        x += w
d.line([1500, 3600, 3960, 3410], RED, 7); d.line([1500, 3636, 3960, 3446], RED, 3)
# What somebody has marked in red.
ring(3180, 860, 700, 6, RED); d.line([2380, 860, 3980, 860], RED, 3); d.line([3180, 60, 3180, 1660], RED, 3)
d.rectangle([1540, 340, 2060, 384], fill=RED); d.line([200, 1090, 1040, 190], RED, 4); d.line([1080, 2700, 1080, 1700], RED, 4)
sign('eye', 1700, 1250, 120, 9, RED); d.rectangle([1950, 1812, 2360, 1850], fill=RED); ring(2560, 2500, 330, 5, RED)
im.save(HERE / 'plan.png')
