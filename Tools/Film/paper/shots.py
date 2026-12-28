"""The shots: what the camera does, how the light falls and what moves. Times are seconds from the start of a shot."""
import math
BPM = 100.0; BAR = 240 / BPM; FIRST = .69; RATE = 30; LAST = 1799   # The first beat of the song is at .69 s.
at_bar = lambda b: FIRST + b * BAR if b else 0.0
S = lambda a, b, t: (lambda x: x * x * (3 - 2 * x))(min(1, max(0, (t - a) / (b - a))))
mix = lambda a, b, k: tuple(p + (q - p) * k for p, q in zip(a, b)) if isinstance(a, tuple) else a + (b - a) * k
def turn(o, degrees, axis='Y', keep={}):
    """Turns a part about its own axis, from where it stood at first."""
    from mathutils import Matrix
    m = keep.setdefault(o.name, o.matrix_world.copy()); o.matrix_world = m @ Matrix.Rotation(math.radians(degrees), 4, axis)
def shift(o, by, keep={}):
    from mathutils import Matrix
    m = keep.setdefault(o.name, o.matrix_world.copy()); o.matrix_world = Matrix.Translation(by) @ m
def spin(o, degrees, centre, axis, keep={}):
    from mathutils import Matrix, Vector
    m = keep.setdefault(o.name, o.matrix_world.copy()); c = Matrix.Translation(centre); o.matrix_world = c @ Matrix.Rotation(math.radians(degrees), 4, axis) @ c.inverted() @ m

class Shot:
    level = '1-1'; skip = (); plan_size = 9.0; samples = 40
    def __init__(self, seconds): self.T = seconds
    def camera(self, t): ...  # at, to, field of view, roll, focus, lens opening
    def light(self, m): ...
    def move(self, m, t): ...

class Table(Shot):
    """The plans on the table, seen very near, with cut parts lying on them."""
    skip = ('Ground', 'Paving', 'Temple', 'Sanctum', 'Shrine', 'Ruins', 'Horizon')
    def camera(self, t):
        k = t / self.T; return mix((-3.6, -4.9, 1.5), (-1.6, -4.5, 1.9), k), mix((-.9, -.8, 0), (.5, -.2, 0), k), 42, -8 + 4 * k, mix((-1.5, -1.9, .1), (.9, -.9, .1), S(.8, self.T, t)), .13
    def light(self, m):
        import bpy, numpy as np
        from mathutils import Matrix, Vector
        for l in m.parts.values():
            for o in l: o.hide_render = True
        def lay(name, n, x, y, angle=0, up=0, size=1.0, flat=True):
            o = m.parts[name][n]; o.hide_render = False
            v = np.array([p.co[:] for p in o.data.vertices]); c = Vector((v.min(0) + v.max(0)) / 2)
            turned = Matrix.Rotation(math.radians(-90), 4, 'X') if flat else Matrix.Identity(4)
            z = -min((turned @ (p.co - c)).z for p in o.data.vertices)
            o.matrix_world = Matrix.Translation((x, y, up + z * size)) @ Matrix.Rotation(math.radians(angle), 4, 'Z') @ Matrix.Scale(size, 4) @ turned @ Matrix.Translation(-c)
        lay('Ring 1', 0, 1.1, .5, 20); lay('Ring 2', 0, 1.1, .5, 65, .02); lay('Ring 3', 0, 1.1, .5, -30, .04); lay('Crystal', 0, -.95, -1.75, 38, 0, .32)
        lay('Pillar 1', 0, -2.4, .9, 74, 0, .5); lay('Pillar 4', 0, -3.0, 2.3, 60, 0, .5); lay('Singing stone 3', 0, -.35, -2.35, -50, 0, .34); lay('west', 0, 2.7, -1.6, -28, 0, .5); lay('Weight 1', 0, -2.9, -1.0, 24, 0, .55, False)
        me = bpy.data.meshes.new('table'); me.from_pydata([(-14, -9, 0), (14, -9, 0), (14, 14, 0), (-14, 14, 0)], [], [(0, 1, 2, 3)]); o = bpy.data.objects.new('table', me)
        me.materials.append(m.mats['Pale']); m.scene.collection.objects.link(o)
        m.lamp('key', (-6, 3.5, 2.0), (0, -.6, 0), 0, .4, (.86, .93, 1)); m.lamp('rim', (5, 6, 1.2), (0, 0, 0), 0, .4, (.95, .93, 1))
    def move(self, m, t):
        k = S(0, 2.0, t) * (1 - .92 * S(self.T - .6, self.T, t)); m.scene.objects['key'].data.energy = 520 * k; m.scene.objects['rim'].data.energy = 130 * k; m.fill(.004 + .045 * k)
        m.reveal(-.1 + 1.4 * S(.0, 4.0, t))

class Street(Shot):
    """The houses of the street by night. Light wanders over them."""
    level = '1-3'
    def camera(self, t):
        k = t / self.T; return mix((.9, -29.6, 1.15), (.5, -26.6, 1.35), k), mix((-3.4, -21.5, 2.0), (-2.6, -18.5, 1.9), k), 52, 11 - 3 * k, (-4.2, -21.0, 1.6), .10
    def light(self, m):
        m.fill(.010); m.shine(0)
        for o in m.parts['Flame'][:4]: o.hide_render = False
        for i, y in enumerate((-28.4, -23.4, -18.4)): m.lamp(f'w{i}', (7.6, y, 5.4), (-4.9, y + 2.2, .9), 900, .06, (.88, .95, 1), 26, 'SPOT')
        m.lamp('end', (0, 6, 6), (0, -14, 0), 2500, .3, (.9, .95, 1), 50, 'SPOT')
    def move(self, m, t):
        on = S(0, .35, t); m.reveal(-.2 + 1.4 * S(.3, 3.2, t)); m.shine(9 * S(.9, 1.3, t) * (1 + .12 * math.sin(t * 19) * math.sin(t * 7.3)))
        for i, y in enumerate((-28.4, -23.4, -18.4)): m.lamp(f'w{i}', (7.6, y + t * .35, 5.4), (-4.9, y + 1.6 + t * .75, .9), 1700 * on, .05, (.88, .95, 1), 26, 'SPOT')

class Gate(Shot):
    """Straight at the gate, everything even."""
    skip = ('Horizon',)
    def camera(self, t):
        k = t / self.T; return mix((0, -24.5, 1.25), (0, -20.2, 1.55), k), (0, 14, mix(5.6, 5.9, k)), 58, 0, (0, 6, 2), .10
    def light(self, m): m.fill(.10, (.88, .92, 1)); m.sun('s', (.62, .42, -.55), 2.2, 1.0); m.shine(5)
    def move(self, m, t):
        m.reveal(-.2 + 1.5 * S(.2, 3.4, t)); a = math.radians(24 + 26 * t / self.T); m.sun('s', (math.sin(a), math.cos(a) * .7, -.5), 2.2, 1.0)
        for i, n in enumerate((3, 2, 1, 2)): turn(m.parts['Drum'][i], -90 + 90 * S(.6 + .6 * i, 1.5 + .6 * i, t), 'Z')

class Scales(Shot):
    level = '1-2'
    def camera(self, t):
        k = t / self.T; return mix((-3.3, -5.6, 1.25), (-2.2, -5.9, 1.5), k), (.35, 1, 2.55), 58, -4 + 2 * k, (0, 1, 2.8), .12
    def light(self, m): m.fill(.06, (.9, .93, 1)); m.sun('s', (.6, .55, -.62), 2.5, .7)
    def move(self, m, t):
        m.reveal(-.1 + 1.3 * S(0, 1.8, t)); a = 5 * math.sin(t * 1.7) ; c = (0, 1.1, 5.0)
        spin(m.parts['Beam'][0], a, c, 'Y'); k = math.sin(math.radians(a)) * 2.35; shift(m.parts['West pan'][0], (0, 0, k)); shift(m.parts['East pan'][0], (0, 0, -k))

class Mill(Shot):
    """From the dark through the door of the mill to the lit stone."""
    level = '2-4'; skip = ('Undergrowth',)
    def camera(self, t):
        k = S(-1, self.T + 1, t); return mix((0, -15.6, 1.75), (0, -12.6, 1.65), k), (0, 0, 1.62), 46, 0, (0, .5, 1.5), .12
    def light(self, m):
        for o in m.parts['Mill door']: o.hide_render = True
        m.fill(.002); m.lamp('in', (-3.6, 3.2, 6.8), (.2, .4, .6), 900, .8, (.95, .95, 1), 70); m.lamp('in2', (4.6, 1.8, 6), (0, 1, 1), 220, 1.2, (.86, .92, 1), 90)
    def move(self, m, t):
        m.reveal(-.1 + 1.3 * S(0, 3, t)); k = S(0, .7, t); m.scene.objects['in'].data.energy = 1700 * k; m.scene.objects['in2'].data.energy = 380 * k
        spin(m.parts['Running stone'][0], 26 * t, (0, .5, 1), 'Z')

class Granary(Shot):
    level = '1-4'
    def camera(self, t):
        k = t / self.T; return mix((-2.6, 9.3, 1.3), (-1.5, 9.0, 1.7), k), (.25, 13.4, 2.65), 50, 8 - 4 * k, (0, 13.2, 2.6), .10
    def light(self, m): m.fill(.10, (.9, .93, 1)); m.sun('s', (.75, .32, -.5), 4.0, .6)
    def move(self, m, t):
        m.reveal(1.2)
        for i, (a, b) in enumerate(((45, 0), (-90, .3), (45, .6), (-45, .9))): turn(m.parts[f'Ring {i+1}'][0], a * S(b, b + 1.2, t), 'Y')

class Colossus(Shot):
    """The drop: it opens its eyes."""
    level = '1-5'; skip = ('Horizon',)
    def camera(self, t):
        k = 1 - (1 - t / self.T) ** 1.6; return mix((-2.8, -9.5, 2.2), (-1.4, -7.4, 3.0), k), mix((.8, 9, 8.9), (.8, 9, 9.6), k), 56, -5 + 4 * k, (0, 8, 9.5), .14
    def light(self, m):
        m.fill(.006)
        for n in ('Eye 1', 'Eye 2'): m.parts[n][0].hide_render = False
        m.lamp('left', (-19, 8, 15), (0, 9, 8.5), 1000, .8, (.93, .96, 1), 60); m.lamp('right', (17, 12, 13), (0, 9, 9), 260, 1.0, (.8, .9, 1), 60)
    def move(self, m, t):
        k = S(.0, .5, t); m.reveal(1.1 * S(.4, 2.4, t))
        for n in ('Lid 1', 'Lid 2'): shift(m.parts[n][0], (0, .0, 1.15 * k))
        m.shine(9 * S(.1, .35, t)); m.scene.objects['left'].data.energy = 1050 * (.35 + .65 * S(0, .4, t))

class Meridian(Shot):
    """A day passes over the great dial."""
    level = '1-6'; skip = ('Horizon',)
    def camera(self, t):
        k = t / self.T; return mix((-10, -24, 9.6), (-7.5, -23, 10.8), k), (.5, -2.0, 1.9), 54, 6 - 3 * k, (0, -5, 1), .22
    def light(self, m): m.fill(.035, (.85, .92, 1)); m.sun('s', (1, 0, -.6), 1.9, .5)
    def move(self, m, t):
        a = math.radians(-70 + 140 * t / self.T); m.sun('s', (-math.sin(a), -math.cos(a) * .55, -.36), 1.9, .5); m.reveal(1.2)
        spin(m.parts['Clock hand'][0], -200 * t / self.T, (0, -3, 0), 'Z')

class Roots(Shot):
    """The wall of roots, with the light behind it."""
    level = '2-1'
    def camera(self, t):
        k = t / self.T; return mix((-1.9, -15.6, 1.15), (-.9, -13.8, 1.4), k), (.1, -5, 2.2), 56, 5 - 4 * k, (0, -6, 1.7), .10
    def light(self, m): m.fill(.006); m.lamp('back', (0, 2.5, 2.6), (0, -8, 1.6), 4200, .5, (.93, .97, 1), 130); m.lamp('front', (-9, -14, 6), (0, -6, 1), 110, 1.2, (.8, .88, 1), 60)
    def move(self, m, t):
        m.reveal(1.2); m.scene.objects['back'].location.x = -1.8 + 3.6 * t / self.T

class Bridges(Shot):
    """The lake from above."""
    level = '2-2'; skip = ('Crowns',)
    def camera(self, t):
        k = t / self.T; return mix((-6.5, .5, 9.0), (-4.0, 1.2, 9.6), k), (0, 12.6, .2), 60, -4 + 5 * k, (0, 12, .4), .2
    def light(self, m): m.fill(.03, (.85, .92, 1)); m.sun('s', (.75, -.35, -.5), 2.6, .5); m.shine(1.2)
    def move(self, m, t):
        m.reveal(1.2); spin(m.parts['Bridge 1'][0], -34 * S(.1, self.T + .3, t), (0, 6.2, 0), 'Z')

class Still(Shot):
    """The ring over the still pool."""
    level = '2-3'
    def camera(self, t):
        k = t / self.T; return mix((-1.0, 3.4, .8), (0, 5.2, .95), k), (0, 14, 1.2), 50, 0, (0, 14, 1.5), .08
    def light(self, m):
        m.fill(.008); m.sun('s', (.55, .5, -.5), 1.3, .8, (.9, .95, 1)); m.lamp('ring', (-7, 6, 6), (0, 14, 1.4), 900, .3, (.95, .97, 1), 22, 'SPOT'); m.lamp('back', (3, 24, 5), (0, 14, 1), 900, .6, (.93, .97, 1), 60)
        for n in ('Water shore', 'Water shimmer'):
            for o in m.parts.get(n, []): o.hide_render = True
        for n in ('Portal rim', 'Portal surface'): m.parts[n][0].hide_render = False
    def move(self, m, t): m.reveal(1.2); m.shine(.3 + 3.2 * S(.2, 1.1, t))

class Choir(Shot):
    level = '2-5'
    def camera(self, t):
        k = t / self.T; return mix((7.0, 7.2, 3.6), (6.0, 8.2, 3.9), k), (-.5, 18, 2.6), 58, -5 + 3 * k, (.5, 15, 2.4), .14
    def light(self, m): m.fill(.05, (.85, .92, 1)); m.sun('s', (-.45, .5, -.6), 5, .6); m.shine(5)
    def move(self, m, t): m.reveal(1.2)

class Sluice(Shot):
    level = '2-6'
    def camera(self, t):
        k = t / self.T; return mix((-1.7, -31.5, 1.5), (-.6, -28.6, 1.7), k), (0, -8, 2.2), 54, 0, (0, -14, 2), .12
    def light(self, m): m.fill(.008, (.8, .9, 1)); m.shine(12); m.lamp('back', (3, -4, 7), (0, -20, 1), 900, .8, (.9, .95, 1), 70); m.lamp('wall', (-10, -26, 7), (0, -13, 2), 500, .5, (.9, .95, 1), 50)
    def move(self, m, t):
        m.reveal(1.2); m.shine(12 * S(0, .3, t) * (1 + .1 * math.sin(t * 17)))

class Maker(Shot):
    """One pillar near, the temple far and soft: the name of the maker."""
    skip = ('Horizon',)
    def camera(self, t):
        k = t / self.T; return mix((-2.6, -19.6, 1.7), (-2.2, -19.3, 1.8), k), mix((-3.3, -10, 3.0), (-3.0, -10, 3.0), k), 54, 0, (-4.3, -13.6, 2.4), .34
    def light(self, m):
        m.fill(.02, (.88, .92, 1)); m.lamp('key', (-15, -19, 8), (-4.4, -13, 2), 620, .5, (.97, .97, 1), 40); m.lamp('far', (14, -2, 12), (0, 14, 3), 420, 1.5, (.85, .92, 1), 60)
        m.shine(3)
    def move(self, m, t):
        m.reveal(1.1); turn(m.parts['Drum'][3], -90 + 90 * S(.3, 1.6, t), 'Z')

class Finale(Shot):
    """Back from the gate until the whole temple stands there, small, in the dark. Then its light comes on."""
    skip = ('Horizon', 'Stela', 'Pillar 1', 'Pillar 2', 'Pillar 3', 'Pillar 4', 'Drum')
    def camera(self, t):
        k = 1 - (1 - min(1, t / 6.0)) ** 2.8; return mix((0, -7, 2.4), (0, -45.0, 3.4), k), mix((0, 14, 6.6), (0, 14, 15.4), k), mix(52, 63, k), 0, (0, 10, 5), mix(.10, .28, k)
    def light(self, m):
        m.fill(.002); m.lamp('key', (-26, -6, 22), (0, 12, 3), 0, 1.0, (.98, .97, 1), 42); m.lamp('side', (24, -2, 12), (0, 12, 4), 300, 1.0, (.82, .9, 1), 42)
        m.lamp('crystal', (0, 13.6, 10.5), (0, 0, 0), 0, .3, (1, 1, 1), None, 'POINT')
    def move(self, m, t):
        m.scene.objects['key'].data.energy = 1900 * (.35 + .65 * S(0, 1.2, t)); m.reveal(1.2 - 1.6 * S(1.2, 4, t))
        on = S(2.38, 2.6, t); m.shine(14 * on); m.scene.objects['crystal'].data.energy = 420 * on
        for i, (a, b) in enumerate(((90, .2), (-135, .4), (180, .6))): turn(m.parts[f'Ring {i+1}'][0], a * S(b, b + 1.6, t), 'Y')
        turn(m.parts['Crystal'][0], 20 * t, 'Z')

# Name, first bar, shot. Everything comes in on bar 12, at 29.49 s; the last chord is on bar 23.
ORDER = [('splash', 0, None), ('table', 1, Table), ('street', 4, Street), ('gate', 6, Gate), ('scales', 8, Scales), ('mill', 9, Mill), ('granary', 11, Granary), ('colossus', 12, Colossus),
         ('meridian', 13.5, Meridian), ('roots', 14.5, Roots), ('bridges', 15.5, Bridges), ('still', 16.5, Still), ('choir', 17.5, Choir), ('sluice', 18.5, Sluice), ('maker', 19.5, Maker), ('finale', 21, Finale)]
START = [round(at_bar(b) * RATE) for _, b, _ in ORDER] + [LAST]
SHOTS = {n: (START[i], START[i+1], c((START[i+1] - START[i]) / RATE) if c else None) for i, (n, _, c) in enumerate(ORDER)}

if __name__ == '__main__':
    import sys, time, os
    from model import Model
    name, wanted, wide, samples, out = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4]), sys.argv[5]
    a, b, shot = SHOTS[name]; n = b - a
    if ':' in wanted: frames = range(*[int(x) for x in wanted.split(':')])          # Frames of the shot
    else: frames = [min(n - 1, int(float(x) * n)) for x in wanted.split(',')]      # Shares of the shot
    m = Model(shot.level, shot.skip, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'plan.png'), shot.plan_size); shot.light(m); os.makedirs(out, exist_ok=True)
    for f in frames:
        path = f'{out}/{name}_{f:04}.' + ('png' if wide < 1000 else 'jpg')
        t = time.time(); shot.move(m, f / RATE); at, to, fov, roll, focus, stop = shot.camera(f / RATE); m.look(at, to, fov, roll, focus, stop)
        m.render(path, wide, wide * 9 // 16, samples, f); print('frame', name, f, round(time.time() - t, 1), flush=True)
